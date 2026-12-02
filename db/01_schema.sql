-- 01_schema.sql — таблиці, ключі та обмеження цілісності

CREATE EXTENSION IF NOT EXISTS pg_trgm;

-- Жанри
CREATE TABLE genres (
    genre_id    SERIAL       CONSTRAINT gen_pk PRIMARY KEY,
    name        VARCHAR(50)  NOT NULL CONSTRAINT gen_name_unq UNIQUE,
    description TEXT
);

-- Автори
CREATE TABLE authors (
    author_id   SERIAL       CONSTRAINT aut_pk PRIMARY KEY,
    last_name   VARCHAR(50)  NOT NULL,
    first_name  VARCHAR(50)  NOT NULL,
    middle_name VARCHAR(50),
    birth_year  SMALLINT     CONSTRAINT aut_birth_chk CHECK (birth_year > 0),
    country     VARCHAR(60)
);

-- Книги
CREATE TABLE books (
    book_id          SERIAL        CONSTRAINT bok_pk PRIMARY KEY,
    title            VARCHAR(200)  NOT NULL,
    isbn             VARCHAR(17)   CONSTRAINT bok_isbn_unq UNIQUE,
    genre_id         INT           NOT NULL
                     CONSTRAINT bok_gen_fk REFERENCES genres (genre_id) ON DELETE RESTRICT,
    publisher        VARCHAR(100),
    publish_year     SMALLINT      CONSTRAINT bok_year_chk  CHECK (publish_year BETWEEN 1450 AND 2100),
    pages            SMALLINT      CONSTRAINT bok_pages_chk CHECK (pages > 0),
    total_copies     INT           NOT NULL DEFAULT 1
                     CONSTRAINT bok_total_chk CHECK (total_copies >= 0),
    available_copies INT           NOT NULL DEFAULT 1,
    CONSTRAINT bok_avail_chk CHECK (available_copies BETWEEN 0 AND total_copies)
);

-- Книги — автори (M:N)
CREATE TABLE book_authors (
    book_id   INT NOT NULL
              CONSTRAINT bka_bok_fk REFERENCES books (book_id) ON DELETE CASCADE,
    author_id INT NOT NULL
              CONSTRAINT bka_aut_fk REFERENCES authors (author_id) ON DELETE RESTRICT,
    CONSTRAINT bka_pk PRIMARY KEY (book_id, author_id)
);

-- Читачі
CREATE SEQUENCE reader_card_seq;

CREATE TABLE readers (
    reader_id     SERIAL        CONSTRAINT rdr_pk PRIMARY KEY,
    card_number   VARCHAR(10)   NOT NULL
                  DEFAULT 'R-' || lpad(nextval('reader_card_seq')::TEXT, 6, '0')
                  CONSTRAINT rdr_card_unq UNIQUE
                  CONSTRAINT rdr_card_chk CHECK (card_number ~ '^R-[0-9]{6}$'),
    last_name     VARCHAR(50)   NOT NULL,
    first_name    VARCHAR(50)   NOT NULL,
    middle_name   VARCHAR(50),
    birth_date    DATE,
    phone         VARCHAR(20)   CONSTRAINT rdr_phone_chk CHECK (phone ~ '^\+?[0-9 ()-]{7,20}$'),
    email         VARCHAR(100)  CONSTRAINT rdr_email_unq UNIQUE
                  CONSTRAINT rdr_email_chk CHECK (email ~* '^[^@\s]+@[^@\s]+\.[^@\s]+$'),
    address       VARCHAR(200),
    registered_at DATE          NOT NULL DEFAULT current_date,
    is_blocked    BOOLEAN       NOT NULL DEFAULT FALSE,
    CONSTRAINT rdr_birth_chk CHECK (birth_date IS NULL OR birth_date < registered_at)
);

-- Бібліотекарі
CREATE TABLE librarians (
    librarian_id SERIAL       CONSTRAINT lib_pk PRIMARY KEY,
    last_name    VARCHAR(50)  NOT NULL,
    first_name   VARCHAR(50)  NOT NULL,
    middle_name  VARCHAR(50),
    position     VARCHAR(50)  NOT NULL DEFAULT 'бібліотекар'
                 CONSTRAINT lib_pos_chk
                 CHECK (position IN ('бібліотекар', 'старший бібліотекар', 'завідувач')),
    login        VARCHAR(30)  NOT NULL CONSTRAINT lib_login_unq UNIQUE,
    hired_at     DATE         NOT NULL DEFAULT current_date,
    is_active    BOOLEAN      NOT NULL DEFAULT TRUE
);

-- Видачі
CREATE TABLE loans (
    loan_id      SERIAL        CONSTRAINT lon_pk PRIMARY KEY,
    book_id      INT           NOT NULL
                 CONSTRAINT lon_bok_fk REFERENCES books (book_id) ON DELETE RESTRICT,
    reader_id    INT           NOT NULL
                 CONSTRAINT lon_rdr_fk REFERENCES readers (reader_id) ON DELETE RESTRICT,
    librarian_id INT           NOT NULL
                 CONSTRAINT lon_lib_fk REFERENCES librarians (librarian_id) ON DELETE RESTRICT,
    issued_at    DATE          NOT NULL DEFAULT current_date,
    due_date     DATE          NOT NULL,
    returned_at  DATE,
    fine_amount  NUMERIC(8, 2) NOT NULL DEFAULT 0
                 CONSTRAINT lon_fine_chk CHECK (fine_amount >= 0),
    fine_paid    BOOLEAN       NOT NULL DEFAULT FALSE,
    CONSTRAINT lon_due_chk CHECK (due_date > issued_at),
    CONSTRAINT lon_ret_chk CHECK (returned_at IS NULL OR returned_at >= issued_at)
);

-- Один читач не може одночасно мати два примірники однієї книги
CREATE UNIQUE INDEX lon_active_unq ON loans (book_id, reader_id) WHERE returned_at IS NULL;
