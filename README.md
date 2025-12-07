## BlitzDeutsch

**BlitzDeutsch** is a small ASP.NET Core MVC app that lets you log in and import German vocabulary from `.docx` files into a SQLite database.

### Features

- **Login landing page** using cookie authentication
  - Default user is seeded into SQLite:
    - **Username**: `sumon`
    - **Password**: `gegangen`
  - Password is stored as a **BCrypt hash**.
- **DOCX upload page**
  - Reads all tables in the document with the first 3 columns:
    - German
    - Pronunciation
    - English
  - **Header rows** that exactly match `German / Pronunciation / English` (case-insensitive) are skipped.
  - Strips whitespace around extracted text.
  - Validation rules:
    - Missing German/Pronunciation/English → row marked as **failed**.
    - German already exists (case-insensitive) → row treated as **duplicate**.
  - Unique constraint on `German` enforced at database level.
  - Summary page shows:
    - Total data rows processed
    - Rows inserted
    - Rows skipped as duplicates
    - Rows skipped due to missing columns / parse errors
    - List of duplicate words and failed-row descriptions
- **Test mode**
  - If you do **not** upload a file, the app reads:
    - `../upload/German_nn_voca.docx` (relative to the solution root).

### Prerequisites

- .NET 9 SDK installed
- SQLite (no separate install needed; DB is just a file)

### How to Run

1. Open a terminal in the solution root:

```bash
cd c:\Users\sumon\source\repos\BlitzDeutsch
```

2. Run the web project:

```bash
dotnet run --project BlitzDeutsch.Web
```

3. Open a browser and navigate to:

```text
https://localhost:5001
```

You should see the **login page**.

### Database & Migrations (EF Core)

The app uses **SQLite** with Entity Framework Core. Connection string is configured in `appsettings.json`:

```json
"ConnectionStrings": {
  "DefaultConnection": "Data Source=blitzdeutsch.db"
}
```

Create or update migrations using:

```bash
cd BlitzDeutsch.Web
dotnet ef migrations add InitialCreate
dotnet ef database update
```

> Note: The app also calls `Database.Migrate()` on startup, so the DB and schema will be created automatically if you just run the app.

### Authentication

- Cookie-based auth (`Microsoft.AspNetCore.Authentication.Cookies`).
- Landing page: redirects to `/Account/Login`.
- After successful login, user is redirected to `/Upload/Index`.

### DOCX Parsing

- Implemented with **Open XML SDK** (`DocumentFormat.OpenXml`).
- Reads all `Table` elements in the document body.
- For each row:
  - Takes the first three cells as German/Pronunciation/English.
  - Header rows with exact `German / Pronunciation / English` are skipped.
  - Rows with any missing required column are counted as **failed**.
  - Case-insensitive duplicate detection against existing DB entries.
- Errors while reading a DOCX file are captured and shown on the result page.

### Project Structure (key parts)

- `BlitzDeutsch.Web/Program.cs` – app startup, DI, DB & auth configuration, seeding default user.
- `BlitzDeutsch.Web/Data/ApplicationDbContext.cs` – EF Core context (Users, WordEntries, unique index on German).
- `BlitzDeutsch.Web/Models/AppUser.cs` – user entity.
- `BlitzDeutsch.Web/Models/WordEntry.cs` – vocabulary entity.
- `BlitzDeutsch.Web/Services/IDocxImportService.cs` & `OpenXmlDocxImportService.cs` – DOCX import pipeline.
- `BlitzDeutsch.Web/Controllers/AccountController.cs` – login/logout.
- `BlitzDeutsch.Web/Controllers/UploadController.cs` – upload page and result.
- `BlitzDeutsch.Web/ViewModels/LoginViewModel.cs` – login form model.
- `BlitzDeutsch.Web/ViewModels/UploadResultViewModel.cs` – summary data for result view.

### Notes

- The UI uses Bootstrap with a clean, minimal layout.
- Error messages are displayed on the upload and login pages as validation summaries.


