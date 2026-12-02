-- perf_data.sql — генерація даних для перевірки індексів

INSERT INTO genres (name)
SELECT 'Жанр ' || i FROM generate_series(1, 30) AS i;

INSERT INTO authors (last_name, first_name, birth_year, country)
SELECT 'Автор_' || i, 'Ім''я_' || (i % 500), 1900 + i % 100, 'Україна'
FROM generate_series(1, 20000) AS i;

INSERT INTO books (title, isbn, genre_id, publisher, publish_year, pages, total_copies)
SELECT 'Книга ' || i || ' '
           || (ARRAY['про море', 'про війну', 'про кохання', 'про космос', 'про місто', 'про ліс'])[1 + i % 6]
           || ' ' || substr(md5(i::TEXT), 1, 6),
       '978-' || lpad(i::TEXT, 13, '0'),
       1 + i % 30, 'Видавництво ' || i % 50, 1950 + i % 75, 100 + i % 500, 3 + i % 5
FROM generate_series(1, 200000) AS i;

UPDATE books SET title = 'Кобзар (ювілейне видання)' WHERE book_id = 123456;

INSERT INTO book_authors (book_id, author_id)
SELECT i, 1 + (i * 7) % 20000 FROM generate_series(1, 200000) AS i;
INSERT INTO book_authors (book_id, author_id)
SELECT i, 1 + (i * 13 + 5) % 20000 FROM generate_series(1, 200000, 4) AS i
ON CONFLICT DO NOTHING;

INSERT INTO readers (last_name, first_name, registered_at)
SELECT 'Читач_' || i, 'Ім''я_' || i % 300, current_date - 2000
FROM generate_series(1, 100000) AS i;

INSERT INTO librarians (last_name, first_name, login)
SELECT 'Бібліотекар_' || i, 'Ім''я', 'lib' || i FROM generate_series(1, 20) AS i;

INSERT INTO loans (book_id, reader_id, librarian_id, issued_at, due_date, returned_at)
SELECT 1 + (random() * 199999)::INT, 1 + (random() * 99999)::INT, 1 + (random() * 19)::INT,
       d, d + 14, d + (random() * 20)::INT
FROM (SELECT current_date - 30 - (random() * 1800)::INT AS d
      FROM generate_series(1, 1000000)) AS s;

INSERT INTO loans (book_id, reader_id, librarian_id, issued_at, due_date)
SELECT i * 10, i * 5, 1 + i % 20, current_date - i % 40, current_date - i % 40 + 14
FROM generate_series(1, 20000) AS i;

VACUUM ANALYZE;
