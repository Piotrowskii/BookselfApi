CREATE EXTENSION IF NOT EXISTS postgres_fdw;
       
CREATE SERVER IF NOT EXISTS archive_server
       FOREIGN DATA WRAPPER postgres_fdw
       OPTIONS (host 'localhost', dbname 'bookself_archive', port '5432');
       
CREATE USER MAPPING IF NOT EXISTS FOR CURRENT_USER
       SERVER archive_server
       OPTIONS (user 'postgres', password 'postgres');
       
CREATE SCHEMA IF NOT EXISTS archive;
IMPORT FOREIGN SCHEMA public
       LIMIT TO (books)
       FROM SERVER archive_server
       INTO archive;
       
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