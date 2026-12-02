-- 03_indexes.sql — індекси

CREATE INDEX idx_loans_reader        ON loans (reader_id);
CREATE INDEX idx_loans_book          ON loans (book_id);
CREATE INDEX idx_loans_librarian     ON loans (librarian_id);
CREATE INDEX idx_loans_overdue       ON loans (due_date) WHERE returned_at IS NULL;
CREATE INDEX idx_books_genre         ON books (genre_id);
CREATE INDEX idx_book_authors_author ON book_authors (author_id);
CREATE INDEX idx_books_title_trgm    ON books USING gin (title gin_trgm_ops);
CREATE INDEX idx_authors_name        ON authors (last_name, first_name);
CREATE INDEX idx_readers_name        ON readers (last_name, first_name);
