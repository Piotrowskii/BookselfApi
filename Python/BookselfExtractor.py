import json
import os
import re
import time
import traceback
import uuid
from datetime import datetime, timezone

import psycopg2
import psycopg2.extras
from pymarc import MARCReader

# DB config
DB_NAME = "bookself_isbn"
DB_CONFIG = {
    "user": "postgres",
    "password": "postgres",
    "host": "localhost",
    "port": "5432"
}

# Only ISBN-13
CONVERT_ISBN10 = True     # True: Converts ISBN-10 -> ISBN-13. False: Skips ISBN-10
VALIDATE_CHECKSUM = True  # True: skips invalid ISBNs

# Source enum values
SOURCE_OPEN_LIBRARY = 1
SOURCE_POLISH_NATIONAL_LIBRARY = 2

# Imput files
PNL_FILE = "bibs-all.marc"
OL_AUTHORS_FILE = "ol_dump_authors_2026-09-30.txt"
OL_WORKS_FILE = "ol_dump_works_2026-09-30.txt"
OL_EDITIONS_FILE = "ol_dump_editions_2026-09-30.txt"

BATCH_SIZE = 5000
UNKNOWN_TITLE = "Unknown Title"

# Index (Isbn, Source), multiple versions of the same book can exist
INSERT_PNL = """
    INSERT INTO "IsbnBooks"
        ("Id", "Isbn", "Title", "Description", "Publisher", "YearPublished", "Language",
         "CoverUrl", "Authors", "Subjects", "Source", "UpdatedAt", "LastCheckedAt")
    VALUES
        (%(id)s, %(isbn)s, %(title)s, %(description)s, %(publisher)s, %(year)s, %(language)s,
         %(cover_url)s, %(authors)s::text[], %(subjects)s::text[], %(source)s, %(now)s, %(now)s)
    ON CONFLICT ("Isbn", "Source") DO NOTHING;
"""

# For Open Library one ISBN can have multiple releases. Info about those is combined into one.
INSERT_OL = """
    INSERT INTO "IsbnBooks"
        ("Id", "Isbn", "Title", "Description", "Publisher", "YearPublished", "Language",
         "CoverUrl", "Authors", "Subjects", "Source", "UpdatedAt", "LastCheckedAt")
    VALUES
        (%(id)s, %(isbn)s, %(title)s, %(description)s, %(publisher)s, %(year)s, %(language)s,
         %(cover_url)s, %(authors)s::text[], %(subjects)s::text[], %(source)s, %(now)s, %(now)s)
    ON CONFLICT ("Isbn", "Source") DO UPDATE SET
        "Title" = CASE WHEN "IsbnBooks"."Title" = 'Unknown Title' THEN EXCLUDED."Title" ELSE "IsbnBooks"."Title" END,
        "Description" = COALESCE("IsbnBooks"."Description", EXCLUDED."Description"),
        "Publisher" = COALESCE("IsbnBooks"."Publisher", EXCLUDED."Publisher"),
        "YearPublished" = COALESCE("IsbnBooks"."YearPublished", EXCLUDED."YearPublished"),
        "Language" = COALESCE("IsbnBooks"."Language", EXCLUDED."Language"),
        "CoverUrl" = COALESCE("IsbnBooks"."CoverUrl", EXCLUDED."CoverUrl"),
        "Authors" = CASE WHEN cardinality("IsbnBooks"."Authors") = 0 THEN EXCLUDED."Authors" ELSE "IsbnBooks"."Authors" END,
        "Subjects" = CASE WHEN cardinality("IsbnBooks"."Subjects") = 0 THEN EXCLUDED."Subjects" ELSE "IsbnBooks"."Subjects" END;
"""


# --- HELPERS ---

def new_uuid():
    """UUID v7"""
    native = getattr(uuid, "uuid7", None)
    if native:
        return native()
    ts_ms = time.time_ns() // 1_000_000
    b = bytearray(ts_ms.to_bytes(6, "big") + os.urandom(10))
    b[6] = (b[6] & 0x0F) | 0x70
    b[8] = (b[8] & 0x3F) | 0x80
    return uuid.UUID(bytes=bytes(b))


def clean(text):
    if text is None:
        return None
    if not isinstance(text, str):
        text = str(text)
    text = text.replace("\x00", "").strip()
    return text or None


def clean_list(items):
    result = []
    for item in items or []:
        item = clean(item)
        if item and item not in result:
            result.append(item)
    return result


def isbn_10_to_13(isbn10):
    core = "978" + isbn10[:-1]
    total = sum((1 if i % 2 == 0 else 3) * int(d) for i, d in enumerate(core))
    return core + str((10 - (total % 10)) % 10)


def is_valid_isbn13(isbn):
    total = sum((1 if i % 2 == 0 else 3) * int(d) for i, d in enumerate(isbn[:12]))
    return (10 - (total % 10)) % 10 == int(isbn[12])


def is_valid_isbn10(isbn):
    total = sum((10 - i) * (10 if c == "X" else int(c)) for i, c in enumerate(isbn))
    return total % 11 == 0


def extract_valid_isbn13(isbn_raw):
    if not isbn_raw:
        return None

    cleaned = re.sub(r"[^0-9X]", "", str(isbn_raw).upper())

    if len(cleaned) == 13 and cleaned.isdigit():
        if VALIDATE_CHECKSUM and not is_valid_isbn13(cleaned):
            return None
        return cleaned

    if CONVERT_ISBN10 and len(cleaned) == 10 and cleaned[:-1].isdigit():
        if VALIDATE_CHECKSUM and not is_valid_isbn10(cleaned):
            return None
        return isbn_10_to_13(cleaned)

    return None


def format_author_name(name):
    if not name:
        return None
    name = name.strip().rstrip(",.").strip()
    parts = name.split(",")
    if len(parts) == 2:
        return f"{parts[1].strip()} {parts[0].strip()}"
    return name


def extract_year(year_raw):
    if not year_raw:
        return None
    match = re.search(r"\d{4}", str(year_raw))
    return int(match.group()) if match else None


def make_row(isbn, title, description, publisher, year, language, cover_url,
             authors, subjects, source, now):
    return {
        "id": new_uuid(),
        "isbn": isbn,
        "title": clean(title) or UNKNOWN_TITLE,
        "description": clean(description),
        "publisher": clean(publisher),
        "year": year,
        "language": clean(language),
        "cover_url": clean(cover_url),
        "authors": clean_list(authors),
        "subjects": clean_list(subjects),
        "source": source,
        "now": now,
    }


def flush(conn, cursor, query, rows):
    if not rows:
        return
    psycopg2.extras.execute_batch(cursor, query, rows, page_size=1000)
    conn.commit()
    rows.clear()


# --- POLISH NATIONAL LIBRARY ---

def import_polish_national_library(conn, cursor):
    print("Began importing Polish National Library data...")

    rows = []
    count = 0
    now = datetime.now(timezone.utc)

    with open(PNL_FILE, "rb") as fh:
        reader = MARCReader(fh, to_unicode=True, force_utf8=True)
        for record in reader:
            if record is None:
                continue
            try:
                # 020 - ISBN
                isbn = None
                if "020" in record and "a" in record["020"]:
                    isbn = extract_valid_isbn13(record["020"]["a"])
                if not isbn:
                    continue

                # 245 - title
                title = None
                if "245" in record:
                    parts = [record["245"][c] for c in ("a", "b") if c in record["245"]]
                    title = re.sub(r"\s*[/=:]\s*$", "", " ".join(parts).strip())

                # 100 - main author, 700 - coauthor
                authors = []
                if "100" in record and "a" in record["100"]:
                    authors.append(format_author_name(record["100"]["a"]))
                for field in record.get_fields("700"):
                    if "a" in field:
                        authors.append(format_author_name(field["a"]))

                # 260 / 264 - publisher and year
                publisher, year = None, None
                pub_fields = record.get_fields("260", "264")
                if pub_fields:
                    f = pub_fields[0]
                    publisher = f["b"].strip(" ,;:") if "b" in f else None
                    year = extract_year(f["c"]) if "c" in f else None

                # 650 - subjects
                subjects = [f["a"].strip(" .") for f in record.get_fields("650") if "a" in f]

                # 041 - language
                language = record["041"]["a"] if "041" in record and "a" in record["041"] else None

                rows.append(make_row(isbn, title, None, publisher, year, language, None,
                                     authors, subjects, SOURCE_POLISH_NATIONAL_LIBRARY, now))
                count += 1
            except Exception:
                continue

            if len(rows) >= BATCH_SIZE:
                flush(conn, cursor, INSERT_PNL, rows)
            if count % 10000 == 0:
                print(f"Processed {count} records from Polish National Library...")

    flush(conn, cursor, INSERT_PNL, rows)
    print(f"Finished importing Polish National Library data. Processed: {count} records.")


# --- OPEN LIBRARY ---

def iter_ol_dump(path):
    with open(path, "r", encoding="utf-8") as f:
        for line in f:
            parts = line.split("\t", 4)
            if len(parts) < 5:
                continue
            try:
                yield parts[1], json.loads(parts[4])
            except Exception:
                continue


def parse_ol_description(desc):
    if isinstance(desc, dict):
        desc = desc.get("value")
    return desc if isinstance(desc, str) else None


def import_open_library(conn, cursor):
    print("Loading Open Library dictionaries into RAM (this may take a while)...")

    authors_map = {}
    for key, data in iter_ol_dump(OL_AUTHORS_FILE):
        name = data.get("name")
        if name:
            authors_map[key] = name.strip()
    print(f"Loaded {len(authors_map)} authors.")

    works_map = {}
    for key, data in iter_ol_dump(OL_WORKS_FILE):
        desc = parse_ol_description(data.get("description"))
        subjects = data.get("subjects") or []
        if desc or subjects:
            works_map[key] = (desc, subjects)
    print(f"Loaded {len(works_map)} works.")

    print("Open Library dictionaries loaded. Starting edition processing...")

    rows = []
    count = 0
    now = datetime.now(timezone.utc)

    for _, data in iter_ol_dump(OL_EDITIONS_FILE):
        try:
            isbns = []
            for field in ("isbn_13", "isbn_10"):
                for raw in data.get(field) or []:
                    isbn = extract_valid_isbn13(raw)
                    if isbn and isbn not in isbns:
                        isbns.append(isbn)
            if not isbns:
                continue

            title = data.get("title")
            publishers = data.get("publishers") or [None]
            publisher = publishers[0]
            year = extract_year(data.get("publish_date"))

            language = None
            languages = data.get("languages") or []
            if languages and isinstance(languages[0], dict):
                language = (languages[0].get("key") or "").split("/")[-1] or None

            cover_url = None
            covers = data.get("covers") or []
            if covers and isinstance(covers[0], int) and covers[0] > 0:
                cover_url = f"https://covers.openlibrary.org/b/id/{covers[0]}-L.jpg"

            authors = []
            for auth in data.get("authors") or []:
                key = auth.get("key") or (auth.get("author") or {}).get("key")
                if key in authors_map:
                    authors.append(authors_map[key])

            description = parse_ol_description(data.get("description"))
            subjects = list(data.get("subjects") or [])
            works = data.get("works") or []
            if works:
                work = works_map.get(works[0].get("key"))
                if work:
                    description = description or work[0]
                    subjects.extend(work[1])

            for isbn in isbns:
                rows.append(make_row(isbn, title, description, publisher, year, language,
                                     cover_url, authors, subjects, SOURCE_OPEN_LIBRARY, now))
            count += 1
        except Exception:
            continue

        if len(rows) >= BATCH_SIZE:
            flush(conn, cursor, INSERT_OL, rows)
        if count % 10000 == 0:
            print(f"Processed {count} editions from Open Library...")

    flush(conn, cursor, INSERT_OL, rows)
    print(f"Finished importing Open Library. Processed {count} editions with a valid ISBN.")


# --- DATABASE SETUP ---

CREATE_TABLE = """
    CREATE TABLE IF NOT EXISTS "IsbnBooks" (
        "Id" uuid NOT NULL,
        "Isbn" text NOT NULL,
        "Title" text NOT NULL,
        "Description" text NULL,
        "Publisher" text NULL,
        "YearPublished" integer NULL,
        "Language" text NULL,
        "CoverUrl" text NULL,
        "Authors" text[] NOT NULL,
        "Subjects" text[] NOT NULL,
        "Source" integer NOT NULL,
        "UpdatedAt" timestamp with time zone NOT NULL,
        "LastCheckedAt" timestamp with time zone NOT NULL,
        CONSTRAINT "PK_IsbnBooks" PRIMARY KEY ("Id"),
        CONSTRAINT "CK_IsbnBooks_Isbn13" CHECK ("Isbn" ~ '^[0-9]{13}$')
    );
    CREATE UNIQUE INDEX IF NOT EXISTS "IX_IsbnBooks_Isbn_Source"
        ON "IsbnBooks" ("Isbn", "Source");
"""


def setup_database():
    admin = psycopg2.connect(dbname="postgres", **DB_CONFIG)
    admin.autocommit = True
    try:
        with admin.cursor() as cur:
            cur.execute("SELECT 1 FROM pg_database WHERE datname = %s", (DB_NAME,))
            if cur.fetchone() is None:
                cur.execute(f'CREATE DATABASE "{DB_NAME}"')
                print(f"Created database '{DB_NAME}'.")
            else:
                print(f"Database '{DB_NAME}' already exists.")
    finally:
        admin.close()

    conn = psycopg2.connect(dbname=DB_NAME, **DB_CONFIG)
    with conn.cursor() as cur:
        cur.execute(CREATE_TABLE)
    conn.commit()
    return conn


# --- MAIN EXECUTION ---

if __name__ == "__main__":
    psycopg2.extras.register_uuid()

    conn = None
    cursor = None
    try:
        conn = setup_database()
        cursor = conn.cursor()

        import_polish_national_library(conn, cursor)
        import_open_library(conn, cursor)

        print("Database import completed successfully.")
    except Exception:
        if conn:
            conn.rollback()
        print("An error occurred:")
        traceback.print_exc()
    finally:
        if cursor:
            cursor.close()
        if conn:
            conn.close()