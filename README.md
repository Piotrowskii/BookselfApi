## How to import database backup
The backup (`bookself_full.backup`) contains the whole bookself database: books (Polish National Library + Open Library), members, users, bookshelves, achievements etc. Restoring it replaces your local database

## Before you start
1. Make sure you have 4.4 GB free space to download the backup and at least 20 GB free space for the database.
2. Make sure you are on main branch and have all the changes: `git checkout main` , `git pull origin main`
3. Delete the database and update it just to make sure everything works: `dotnet ef database drop` , `dotnet ef database update`

## Restoring the backup using pgAdmin
1. Download the `bookself_full.backup` and put it anywhere (ask @RadnyM for the download link)
2. Delete your current database: right click `bookself` -> **Delete**.
3. Create an empty database: right click **Databases** -> **Create** -> **Database...**, name it `bookself`.
4. Right click the new bookself database -> **Restore...**
     - **Format:** `Custom or tar`
     - **Filename:** path to `bookself_full.backup`
     - **Data Options** tab (or **Restore options**): under **Do not save** tick **Owner** and **Privelage**
5. Click **Restore** and wait for it to finish (might take a while)

After it's done restoring check if the data is there. Right click `bookself` -> Query Tool and run: `SELECT COUNT(*) FROM "IsbnBooks";`
You can also try searching for a book using the `GET/api/Books/local/{isbn}` endpoint
