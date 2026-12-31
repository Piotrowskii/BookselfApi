[English](#english) · [Polski](#polski)

<a id="polski"></a>
# \[PL\] Bookself API *(nazwa robocza)*
Warstwa serwerowa dla aplikacji Bookself, zbudowana w oparciu o ASP.NET Core, Entity Framework Core oraz ASP.NET Core Identity. Odpowiada za uwierzytelnianie użytkowników, zarządzanie profilami, funkcje społecznościowe (znajomi, podgląd bibliotek) oraz dwukierunkową synchronizację danych w architekturze offline-first.

### 📋 Główne funkcje
<ul>
  <li><strong>Autoryzacja</strong> - rejestracja, logowanie i zarządzanie kontem w oparciu o ASP.NET Core Identity.</li>
  <li><strong>Synchronizacja</strong> - dwukierunkowa wymiana zmian z aplikacją mobilną w architekturze offline-first.</li>
  <li><strong>Profile</strong> - zarządzanie danymi profilu, zdjęciem profilowym, ustawieniami oraz widocznością kolekcji.</li>
  <li><strong>Osiągnięcia</strong> - naliczanie statystyk czytelnictwa, odznak i postępów.</li>
  <li><strong>System znajomych</strong> - zapraszanie, zarządzanie relacjami oraz podgląd profili i bibliotek znajomych.</li>
  <li><strong>Pobieranie danych po ISBN</strong> - agregacja i ujednolicanie metadanych książek z Biblioteki Narodowej, Google Books, e-ISBN oraz Open Library.</li>
</ul>

### ⚙️ Konfiguracja
<p>Przed uruchomieniem serwera należy skonfigurować odpowiednie ustawienia w pliku <code>appsettings.Development.json</code>:</p>
<ul>
  <li><strong>Połączenie z PostgreSQL (wymagane)</strong> – w sekcji <code>ConnectionStrings</code>, pod kluczem <code>DefaultConnection</code>. Należy podać dane połączenia z bazą danych, takie jak host, nazwa użytkownika, hasło oraz nazwa bazy danych.</li>
  <li><strong>Klucz tokenów (wymagane)</strong> – pod kluczem <code>TokenKey</code>. Należy ustawić długi, losowy sekret wykorzystywany do podpisywania tokenów.</li>
  <li><strong>Google Books (opcjonalne)</strong> – pod kluczem <code>GoogleBooksApiKey</code>. Klucz API jest wymagany do działania integracji z Google Books.</li>
  <li><strong>Cloudinary (opcjonalne)</strong> – w sekcji <code>CloudinarySettings</code>. Należy skonfigurować następujące wartości: <code>CloudName</code>, <code>ApiKey</code>, <code>ApiSecret</code>. Konfiguracja Cloudinary jest wymagana do obsługi zdjęć profilowych.</li>
</ul>

### 🚀 Jak uruchomić
```bash
# Aktualizacja bazy danych (migracje EF Core)
dotnet ef database update

# Uruchomienie serwera
dotnet run
```
<br><br>

<a id="english"></a>
# \[EN\] Bookself API *(working title)*

Backend service for the Bookself application, built with ASP.NET Core, Entity Framework Core, and ASP.NET Core Identity. It handles user authentication, profile management, social features (friends, library previews), and two-way data synchronization in an offline-first architecture.

### 📋 Key Features
<ul>
  <li><strong>Authorization</strong> - registration, login, and account management powered by ASP.NET Core Identity.</li>
  <li><strong>Synchronization</strong> - two-way data exchange with the mobile app in an offline-first architecture.</li>
  <li><strong>Profiles</strong> - profile data, avatar, settings, and collection visibility management.</li>
  <li><strong>Achievements</strong> - tracking reading stats, badges, and progress.</li>
  <li><strong>Friends system</strong> - invitations, relationship management, and viewing friends' profiles and libraries.</li>
  <li><strong>ISBN metadata lookup</strong> - aggregating and normalizing book metadata from Biblioteka Narodowa, Google Books, e-ISBN, and Open Library.</li>
</ul>

### ⚙️ Configuration
<p>Before starting the server, configure the appropriate settings in the <code>appsettings.Development.json</code> file:</p>
<ul>
  <li><strong>PostgreSQL connection (required)</strong> – in the <code>ConnectionStrings</code> section, under the <code>DefaultConnection</code> key. Provide the database connection details, such as host, username, password, and database name.</li>
  <li><strong>Token key (required)</strong> – under the <code>TokenKey</code> key. Set a long, randomly generated secret used for signing tokens.</li>
  <li><strong>Google Books (optional)</strong> – under the <code>GoogleBooksApiKey</code> key. The API key is required for the Google Books integration to work.</li>
  <li><strong>Cloudinary (optional)</strong> – in the <code>CloudinarySettings</code> section. Configure the following values: <code>CloudName</code>, <code>ApiKey</code>, and <code>ApiSecret</code>. Cloudinary configuration is required for profile picture management.</li>
</ul>

### 🚀 Getting Started
```bash
# Apply database migrations (EF Core)
dotnet ef database update

# Run the server
dotnet run
```
<br><br>

# How to import database backup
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
