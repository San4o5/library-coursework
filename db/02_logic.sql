-- 02_logic.sql — функції, представлення, тригери та процедури

-- Функції
CREATE OR REPLACE FUNCTION calc_fine(p_due_date DATE, p_return_date DATE DEFAULT current_date)
RETURNS NUMERIC(8, 2)
LANGUAGE sql IMMUTABLE AS
$$
    SELECT (GREATEST(p_return_date - p_due_date, 0) * 5.00)::NUMERIC(8, 2);
$$;

CREATE OR REPLACE FUNCTION reader_active_loans(p_reader_id INT)
RETURNS INT
LANGUAGE sql STABLE AS
$$
    SELECT count(*)::INT
    FROM loans
    WHERE reader_id = p_reader_id
      AND returned_at IS NULL;
$$;

CREATE OR REPLACE FUNCTION reader_debt(p_reader_id INT)
RETURNS NUMERIC(10, 2)
LANGUAGE sql STABLE AS
$$
    SELECT COALESCE(SUM(
               CASE
                   WHEN returned_at IS NULL THEN calc_fine(due_date, current_date)
                   WHEN NOT fine_paid       THEN fine_amount
                   ELSE 0
               END), 0)::NUMERIC(10, 2)
    FROM loans
    WHERE reader_id = p_reader_id;
$$;

CREATE OR REPLACE FUNCTION book_authors_list(p_book_id INT)
RETURNS TEXT
LANGUAGE sql STABLE AS
$$
    SELECT string_agg(a.last_name || ' ' || left(a.first_name, 1) || '.'
                          || COALESCE(' ' || left(a.middle_name, 1) || '.', ''),
                      ', ' ORDER BY a.last_name)
    FROM book_authors ba
    JOIN authors a ON a.author_id = ba.author_id
    WHERE ba.book_id = p_book_id;
$$;

CREATE OR REPLACE FUNCTION search_books(p_query TEXT)
RETURNS TABLE (
    book_id          INT,
    title            VARCHAR,
    authors          TEXT,
    genre            VARCHAR,
    publish_year     SMALLINT,
    available_copies INT,
    total_copies     INT
)
LANGUAGE sql STABLE AS
$$
    SELECT b.book_id, b.title, book_authors_list(b.book_id), g.name,
           b.publish_year, b.available_copies, b.total_copies
    FROM books b
    JOIN genres g ON g.genre_id = b.genre_id
    WHERE b.title ILIKE '%' || p_query || '%'
       OR g.name  ILIKE '%' || p_query || '%'
       OR EXISTS (SELECT 1
                  FROM book_authors ba
                  JOIN authors a ON a.author_id = ba.author_id
                  WHERE ba.book_id = b.book_id
                    AND (a.last_name ILIKE '%' || p_query || '%'
                      OR a.first_name ILIKE '%' || p_query || '%'))
    ORDER BY b.title;
$$;

-- Представлення
CREATE OR REPLACE VIEW v_catalog AS
SELECT b.book_id,
       b.title,
       book_authors_list(b.book_id) AS authors,
       g.name                       AS genre,
       b.publisher,
       b.publish_year,
       b.total_copies,
       b.available_copies,
       b.available_copies > 0       AS is_available
FROM books b
JOIN genres g ON g.genre_id = b.genre_id;

CREATE OR REPLACE VIEW v_active_loans AS
SELECT l.loan_id,
       r.card_number,
       r.last_name || ' ' || r.first_name                   AS reader_name,
       b.title                                              AS book_title,
       lb.last_name || ' ' || left(lb.first_name, 1) || '.' AS librarian_name,
       l.issued_at,
       l.due_date,
       GREATEST(current_date - l.due_date, 0)               AS days_overdue,
       calc_fine(l.due_date, current_date)                  AS current_fine
FROM loans l
JOIN readers    r  ON r.reader_id     = l.reader_id
JOIN books      b  ON b.book_id       = l.book_id
JOIN librarians lb ON lb.librarian_id = l.librarian_id
WHERE l.returned_at IS NULL;

-- Тригери
CREATE OR REPLACE FUNCTION trg_books_copies()
RETURNS TRIGGER
LANGUAGE plpgsql AS
$$
BEGIN
    IF TG_OP = 'INSERT' THEN
        NEW.available_copies := NEW.total_copies;
    ELSE
        NEW.available_copies := OLD.available_copies + (NEW.total_copies - OLD.total_copies);
        IF NEW.available_copies < 0 THEN
            RAISE EXCEPTION 'Не можна зменшити кількість примірників до %: на руках у читачів %',
                NEW.total_copies, OLD.total_copies - OLD.available_copies;
        END IF;
    END IF;
    RETURN NEW;
END;
$$;

CREATE TRIGGER trg_books_copies
    BEFORE INSERT OR UPDATE OF total_copies ON books
    FOR EACH ROW EXECUTE FUNCTION trg_books_copies();

CREATE OR REPLACE FUNCTION trg_loans_fine()
RETURNS TRIGGER
LANGUAGE plpgsql AS
$$
BEGIN
    IF TG_OP = 'INSERT' AND NEW.due_date IS NULL THEN
        NEW.due_date := NEW.issued_at + 14;
    END IF;

    IF NEW.returned_at IS NOT NULL
       AND (TG_OP = 'INSERT' OR OLD.returned_at IS NULL) THEN
        NEW.fine_amount := calc_fine(NEW.due_date, NEW.returned_at);
    ELSIF TG_OP = 'UPDATE' AND NEW.returned_at IS NULL AND OLD.returned_at IS NOT NULL THEN
        NEW.fine_amount := 0;
        NEW.fine_paid   := FALSE;
    END IF;
    RETURN NEW;
END;
$$;

CREATE TRIGGER trg_loans_fine
    BEFORE INSERT OR UPDATE OF returned_at ON loans
    FOR EACH ROW EXECUTE FUNCTION trg_loans_fine();

CREATE OR REPLACE FUNCTION trg_loans_copies()
RETURNS TRIGGER
LANGUAGE plpgsql AS
$$
BEGIN
    IF TG_OP = 'INSERT' AND NEW.returned_at IS NULL THEN
        UPDATE books SET available_copies = available_copies - 1 WHERE book_id = NEW.book_id;
    ELSIF TG_OP = 'UPDATE' AND OLD.returned_at IS NULL AND NEW.returned_at IS NOT NULL THEN
        UPDATE books SET available_copies = available_copies + 1 WHERE book_id = NEW.book_id;
    ELSIF TG_OP = 'UPDATE' AND OLD.returned_at IS NOT NULL AND NEW.returned_at IS NULL THEN
        UPDATE books SET available_copies = available_copies - 1 WHERE book_id = NEW.book_id;
    ELSIF TG_OP = 'DELETE' AND OLD.returned_at IS NULL THEN
        UPDATE books SET available_copies = available_copies + 1 WHERE book_id = OLD.book_id;
    END IF;
    RETURN NULL;
END;
$$;

CREATE TRIGGER trg_loans_copies
    AFTER INSERT OR UPDATE OF returned_at OR DELETE ON loans
    FOR EACH ROW EXECUTE FUNCTION trg_loans_copies();

-- Процедури
CREATE OR REPLACE PROCEDURE issue_book(
    p_reader_id    INT,
    p_book_id      INT,
    p_librarian_id INT,
    p_days         INT DEFAULT 14,
    INOUT p_loan_id INT DEFAULT NULL
)
LANGUAGE plpgsql
SECURITY DEFINER SET search_path = public AS
$$
DECLARE
    c_max_books CONSTANT INT := 5;
    v_reader    readers%ROWTYPE;
    v_available INT;
    v_lib_ok    BOOLEAN;
BEGIN
    IF p_days NOT BETWEEN 1 AND 60 THEN
        RAISE EXCEPTION 'Термін видачі має бути від 1 до 60 днів (передано %)', p_days;
    END IF;

    SELECT * INTO v_reader FROM readers WHERE reader_id = p_reader_id FOR UPDATE;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'Читача з id=% не знайдено', p_reader_id;
    END IF;
    IF v_reader.is_blocked THEN
        RAISE EXCEPTION 'Читач % заблокований — видача неможлива', v_reader.card_number;
    END IF;
    IF reader_active_loans(p_reader_id) >= c_max_books THEN
        RAISE EXCEPTION 'Читач % вже має % книг на руках (ліміт %)',
            v_reader.card_number, c_max_books, c_max_books;
    END IF;

    SELECT is_active INTO v_lib_ok FROM librarians WHERE librarian_id = p_librarian_id;
    IF NOT FOUND OR NOT v_lib_ok THEN
        RAISE EXCEPTION 'Бібліотекар з id=% не знайдений або неактивний', p_librarian_id;
    END IF;

    SELECT available_copies INTO v_available FROM books WHERE book_id = p_book_id FOR UPDATE;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'Книгу з id=% не знайдено', p_book_id;
    END IF;
    IF v_available = 0 THEN
        RAISE EXCEPTION 'Немає вільних примірників книги id=%', p_book_id;
    END IF;

    IF EXISTS (SELECT 1 FROM loans
               WHERE reader_id = p_reader_id AND book_id = p_book_id AND returned_at IS NULL) THEN
        RAISE EXCEPTION 'Читач % вже має цю книгу на руках', v_reader.card_number;
    END IF;

    INSERT INTO loans (book_id, reader_id, librarian_id, issued_at, due_date)
    VALUES (p_book_id, p_reader_id, p_librarian_id, current_date, current_date + p_days)
    RETURNING loan_id INTO p_loan_id;
END;
$$;

CREATE OR REPLACE PROCEDURE return_book(
    p_loan_id     INT,
    p_return_date DATE DEFAULT current_date,
    INOUT p_fine  NUMERIC DEFAULT NULL
)
LANGUAGE plpgsql
SECURITY DEFINER SET search_path = public AS
$$
BEGIN
    UPDATE loans
    SET returned_at = p_return_date
    WHERE loan_id = p_loan_id
      AND returned_at IS NULL
    RETURNING fine_amount INTO p_fine;

    IF NOT FOUND THEN
        IF EXISTS (SELECT 1 FROM loans WHERE loan_id = p_loan_id) THEN
            RAISE EXCEPTION 'Видача id=% вже закрита', p_loan_id;
        END IF;
        RAISE EXCEPTION 'Видачу id=% не знайдено', p_loan_id;
    END IF;
END;
$$;

CREATE OR REPLACE PROCEDURE pay_fine(p_loan_id INT)
LANGUAGE plpgsql
SECURITY DEFINER SET search_path = public AS
$$
BEGIN
    UPDATE loans
    SET fine_paid = TRUE
    WHERE loan_id = p_loan_id
      AND returned_at IS NOT NULL
      AND fine_amount > 0
      AND NOT fine_paid;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'Для видачі id=% немає несплаченого штрафу', p_loan_id;
    END IF;
END;
$$;
