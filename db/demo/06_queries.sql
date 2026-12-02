-- 06_queries.sql — інформаційно-пошукові запити

-- Пошук книг
SELECT * FROM search_books('фент');

-- Книги на руках
SELECT l.loan_id,
       r.card_number,
       r.last_name || ' ' || r.first_name AS reader,
       b.title,
       lb.last_name                       AS librarian,
       l.issued_at,
       l.due_date,
       GREATEST(current_date - l.due_date, 0) AS days_overdue
FROM loans l
JOIN readers    r  ON r.reader_id     = l.reader_id
JOIN books      b  ON b.book_id       = l.book_id
JOIN librarians lb ON lb.librarian_id = l.librarian_id
WHERE l.returned_at IS NULL
ORDER BY days_overdue DESC, l.due_date;

-- Книги, які жодного разу не видавались
SELECT b.book_id, b.title, g.name AS genre
FROM books b
JOIN genres g     ON g.genre_id = b.genre_id
LEFT JOIN loans l ON l.book_id  = b.book_id
WHERE l.loan_id IS NULL
ORDER BY b.title;

-- Найпопулярніші книги
SELECT b.title,
       book_authors_list(b.book_id) AS authors,
       count(*)                     AS loans_count
FROM loans l
JOIN books b ON b.book_id = l.book_id
GROUP BY b.book_id, b.title
HAVING count(*) >= 2
ORDER BY loans_count DESC, b.title;

-- Популярність жанрів
SELECT g.name                                                       AS genre,
       count(l.loan_id)                                             AS loans_count,
       round(100.0 * count(l.loan_id) / sum(count(l.loan_id)) OVER (), 1) AS share_pct
FROM genres g
LEFT JOIN books b ON b.genre_id = g.genre_id
LEFT JOIN loans l ON l.book_id  = b.book_id
GROUP BY g.genre_id, g.name
ORDER BY loans_count DESC;

-- Читачі, які беруть книги частіше за середнього
SELECT r.card_number, r.last_name, r.first_name, count(*) AS loans_count
FROM readers r
JOIN loans l ON l.reader_id = r.reader_id
GROUP BY r.reader_id
HAVING count(*) > (SELECT avg(cnt)
                   FROM (SELECT count(*) AS cnt FROM loans GROUP BY reader_id) t)
ORDER BY loans_count DESC;

-- Автори, чиї книги зараз на руках
SELECT a.last_name, a.first_name
FROM authors a
WHERE EXISTS (SELECT 1
              FROM book_authors ba
              JOIN loans l ON l.book_id = ba.book_id
              WHERE ba.author_id = a.author_id
                AND l.returned_at IS NULL)
ORDER BY a.last_name;

-- Читачі, які брали книги з програмування
SELECT DISTINCT r.card_number, r.last_name, r.first_name
FROM readers r
WHERE r.reader_id IN (SELECT l.reader_id
                      FROM loans l
                      JOIN books b ON b.book_id = l.book_id
                      WHERE b.genre_id = (SELECT genre_id FROM genres WHERE name = 'Програмування'))
ORDER BY r.last_name;

-- Боржники
SELECT card_number,
       last_name || ' ' || first_name AS reader,
       reader_active_loans(reader_id) AS books_on_hand,
       reader_debt(reader_id)         AS debt,
       is_blocked
FROM readers
WHERE reader_debt(reader_id) > 0
ORDER BY debt DESC;

-- Навантаження бібліотекарів за 90 днів
WITH recent AS (
    SELECT librarian_id, count(*) AS issued
    FROM loans
    WHERE issued_at >= current_date - 90
    GROUP BY librarian_id
)
SELECT lb.last_name || ' ' || lb.first_name AS librarian,
       lb.position,
       COALESCE(rc.issued, 0)               AS issued_90d,
       lb.is_active
FROM librarians lb
LEFT JOIN recent rc ON rc.librarian_id = lb.librarian_id
ORDER BY issued_90d DESC;
