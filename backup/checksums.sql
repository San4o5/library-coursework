-- checksums.sql — кількість рядків і контрольна сума кожної таблиці
SELECT 'genres', count(*), md5(string_agg(t::text, '|' ORDER BY t.genre_id)) FROM genres t
UNION ALL
SELECT 'authors', count(*), md5(string_agg(t::text, '|' ORDER BY t.author_id)) FROM authors t
UNION ALL
SELECT 'books', count(*), md5(string_agg(t::text, '|' ORDER BY t.book_id)) FROM books t
UNION ALL
SELECT 'book_authors', count(*), md5(string_agg(t::text, '|' ORDER BY t.book_id, t.author_id)) FROM book_authors t
UNION ALL
SELECT 'readers', count(*), md5(string_agg(t::text, '|' ORDER BY t.reader_id)) FROM readers t
UNION ALL
SELECT 'librarians', count(*), md5(string_agg(t::text, '|' ORDER BY t.librarian_id)) FROM librarians t
UNION ALL
SELECT 'loans', count(*), md5(string_agg(t::text, '|' ORDER BY t.loan_id)) FROM loans t;
