\set ON_ERROR_STOP on

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM information_schema.columns
        WHERE table_name = 'IsbnBooks' AND column_name = 'Subjects'
    ) THEN
        RAISE EXCEPTION '"Subject" column not found in IsbnBooks. Make sure you did "dotnet ef database update"';
END IF;
END $$;

CREATE EXTENSION IF NOT EXISTS postgres_fdw;

DROP SERVER IF EXISTS archive_server CASCADE;

CREATE SERVER archive_server
    FOREIGN DATA WRAPPER postgres_fdw
    OPTIONS (host 'localhost', dbname 'bookself_archive', port '5432');

CREATE USER MAPPING IF NOT EXISTS FOR CURRENT_USER
    SERVER archive_server
    OPTIONS (user 'postgres', password 'postgres');

DROP SCHEMA IF EXISTS archive CASCADE;
CREATE SCHEMA archive;

CREATE FOREIGN TABLE archive.books (
    isbn            varchar(13),
    title           text,
    subjects        text[],
    description     text,
    publisher       text,
    year_published  integer,
    language        varchar(50),
    cover_url       varchar(255),
    authors         text[],
    source          text
)
    SERVER archive_server
    OPTIONS (schema_name 'public', table_name 'books');

INSERT INTO "IsbnBooks" ("Isbn", "Title", "Description", "Publisher", "YearPublished",
                         "Language", "CoverUrl", "Authors", "Subjects", "Source")
SELECT
    b.isbn,
    COALESCE(b.title, 'Unknown Title'),
    b.description,
    b.publisher,
    b.year_published,
    b.language,
    b.cover_url,
    COALESCE(b.authors, '{}'),
    COALESCE(b.subjects, '{}'),
    CASE b.source
        WHEN 'Open Library' THEN 'OpenLibrary'
        WHEN 'Polish National Library' THEN 'PolishNationalLibrary'
        ELSE NULL
        END
FROM archive.books b
    ON CONFLICT ("Isbn") DO NOTHING;

DROP SCHEMA archive CASCADE;
DROP SERVER archive_server CASCADE;