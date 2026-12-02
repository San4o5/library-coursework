-- 04_roles.sql — ролі та права доступу

-- Групові ролі
CREATE ROLE library_admin NOLOGIN;
CREATE ROLE library_staff NOLOGIN;
CREATE ROLE library_guest NOLOGIN;

DO $$
BEGIN
    EXECUTE format('REVOKE CONNECT ON DATABASE %I FROM PUBLIC', current_database());
    EXECUTE format('GRANT CONNECT ON DATABASE %I TO library_admin, library_staff, library_guest',
                   current_database());
END;
$$;

GRANT USAGE ON SCHEMA public TO library_admin, library_staff, library_guest;

REVOKE EXECUTE ON PROCEDURE issue_book(INT, INT, INT, INT, INT) FROM PUBLIC;
REVOKE EXECUTE ON PROCEDURE return_book(INT, DATE, NUMERIC)     FROM PUBLIC;
REVOKE EXECUTE ON PROCEDURE pay_fine(INT)                       FROM PUBLIC;

-- Адміністратор
GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES    IN SCHEMA public TO library_admin;
GRANT USAGE, SELECT                  ON ALL SEQUENCES IN SCHEMA public TO library_admin;
GRANT EXECUTE                        ON ALL ROUTINES  IN SCHEMA public TO library_admin;

-- Бібліотекар: журнал видач змінює лише через процедури
GRANT SELECT ON ALL TABLES IN SCHEMA public TO library_staff;
GRANT INSERT, UPDATE ON genres, authors, books, readers TO library_staff;
GRANT INSERT, DELETE ON book_authors                    TO library_staff;
GRANT USAGE, SELECT  ON ALL SEQUENCES IN SCHEMA public  TO library_staff;
GRANT EXECUTE ON PROCEDURE issue_book(INT, INT, INT, INT, INT),
                           return_book(INT, DATE, NUMERIC),
                           pay_fine(INT)
              TO library_staff;

-- Читач
GRANT SELECT ON genres, authors, books, book_authors, v_catalog TO library_guest;

-- Користувачі
CREATE ROLE admin_user     LOGIN PASSWORD 'admin_pass'     IN ROLE library_admin;
CREATE ROLE librarian_user LOGIN PASSWORD 'librarian_pass' IN ROLE library_staff;
CREATE ROLE guest_user     LOGIN PASSWORD 'guest_pass'     IN ROLE library_guest;
CREATE ROLE library_app    LOGIN PASSWORD 'app_pass'       IN ROLE library_admin;
