-- perf_queries.sql — запити для порівняння до і після індексів

-- Історія видач читача
EXPLAIN ANALYZE
SELECT l.loan_id, b.title, l.issued_at, l.returned_at
FROM loans l
JOIN books b ON b.book_id = l.book_id
WHERE l.reader_id = 4242
ORDER BY l.issued_at DESC;

-- Статистика видач книги
EXPLAIN ANALYZE
SELECT count(*), sum(fine_amount)
FROM loans
WHERE book_id = 77777;

-- Прострочені видачі
EXPLAIN ANALYZE
SELECT loan_id, reader_id, due_date
FROM loans
WHERE returned_at IS NULL AND due_date < current_date
ORDER BY due_date
LIMIT 50;

-- Пошук за фрагментом назви
EXPLAIN ANALYZE
SELECT book_id, title
FROM books
WHERE title ILIKE '%кобзар%';

-- Книги автора
EXPLAIN ANALYZE
SELECT b.title
FROM authors a
JOIN book_authors ba ON ba.author_id = a.author_id
JOIN books b         ON b.book_id     = ba.book_id
WHERE a.last_name = 'Автор_4242';
