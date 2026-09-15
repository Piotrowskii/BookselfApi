@echo off
setlocal

where pg_restore >nul 2>nul
if %errorlevel% equ 0 goto :tools_found

set "PG_BIN_DIR="
if exist "C:\Program Files\PostgreSQL\" (
    for /d %%v in ("C:\Program Files\PostgreSQL\*") do (
        if exist "%%v\bin\pg_restore.exe" (
            set "PG_BIN_DIR=%%v\bin"
        )
    )
)

if "%PG_BIN_DIR%"=="" (
    echo ERROR: PostgreSQL tools not found.
    echo Ask @RadnyM for help.
    pause
    exit /b 1
)

set PATH=%PG_BIN_DIR%;%PATH%

set "SQL_SCRIPT=%~dp0import-books.sql"
if not exist "%SQL_SCRIPT%" (
    echo ERROR: SQL script not found.
    echo Checked in: %SQL_SCRIPT%
    echo Ask @RadnyM for help.
    pause
    exit /b 1
)

set "DUMP_PATH=%~1"
if "%DUMP_PATH%"=="" set "DUMP_PATH=%~dp0bookself_books_dump.backup"

if not exist "%DUMP_PATH%" (
    echo ERROR: %DUMP_PATH% not found.
    echo Download the file and put it in the Scripts folder.
    pause
    exit /b 1
)

if "%PGPASSWORD%"=="" (
    set /p PGPASSWORD="Password for 'postgres' user: "
) else (
    echo The password was retrieved from a system environment variable.
)

echo Starting import. This may take a while...
echo DO NOT CLOSE THIS WINDOW

createdb -U postgres bookself_archive 2>nul

echo [1/2] Restoring database from backup file into a temporary database...
pg_restore -U postgres -d bookself_archive --no-privileges "%DUMP_PATH%"

echo [2/2] Cpying data to bookself database...
psql -U postgres -d bookself -f "%SQL_SCRIPT%"

echo Import complete.
echo If everything works you can delete the 'bookself_archive' database.
pause