## How to import database backup
1. Make sure you have around 40 GB of free disk space (on the same drive where the Bookself db is)
2. Make sure you have some free time (It took me around 3.5-4 hours on my SATA SSD. It might take you more (or less) depending on your PC specs.) The process is fully automated so you can just leave the PC on overnight.
3. Make sure you are on the Main branch: 'git checkout main' and 'git pull origin main'
4. Make sure you updated the database: 'dotnet ef database drop', 'dotnet ef database update'
5. Check just to make sure that everything works (app buIlds, the database exists ect.)
6. Download the bookself_books_dump.backup 3.2 GB (ask @RadnyM for download link)
7. Put the bookself_books_dump.backup into the 'Scripts' folder.
8. Run the import-books.bat
9. You will be asked for 'postgres' user password. I'm assuming that your postgres settings are:
- host: localhost
- port: 5432
- user: postgres

If not ask @RadnyM for help

10. Do not close the window.
11. Pray that it works and you won't just waste a lot of time for nothing.

When it's done it should say:
"Import complete. 
If everything works you can delete the 'bookself_archive' database."
It does not mean that the import was successful so check in PgAdmin that it worked just to make sure.
If it works - congrats! You can delete the 'bookself_archive' database.
