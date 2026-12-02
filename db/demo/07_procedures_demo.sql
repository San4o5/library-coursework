-- 07_procedures_demo.sql — демонстрація процедур, тригерів і транзакцій

BEGIN;

SELECT book_id, title, total_copies, available_copies FROM books WHERE book_id = 1;
CALL issue_book(6, 1, 3, 14, NULL);
SELECT book_id, title, total_copies, available_copies FROM books WHERE book_id = 1;

SELECT loan_id, due_date, returned_at, fine_amount FROM loans WHERE loan_id = 38;
CALL return_book(38, current_date, NULL);
SELECT loan_id, due_date, returned_at, fine_amount, fine_paid FROM loans WHERE loan_id = 38;

CALL pay_fine(38);
SELECT loan_id, fine_amount, fine_paid FROM loans WHERE loan_id = 38;

SAVEPOINT sp;

CALL issue_book(1, 2, 3, 14, NULL);
ROLLBACK TO SAVEPOINT sp;

CALL issue_book(6, 32, 3, 14, NULL);
ROLLBACK TO SAVEPOINT sp;

CALL issue_book(15, 2, 3, 14, NULL);
ROLLBACK TO SAVEPOINT sp;

CALL issue_book(6, 2, 4, 14, NULL);
ROLLBACK TO SAVEPOINT sp;

UPDATE books SET total_copies = 0 WHERE book_id = 5;
ROLLBACK TO SAVEPOINT sp;

ROLLBACK;

SELECT book_id, title, available_copies FROM books WHERE book_id = 1;
SELECT loan_id, returned_at, fine_amount, fine_paid FROM loans WHERE loan_id = 38;
