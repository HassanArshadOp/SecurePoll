# SecurePoll – ASP.NET Core MVC Polling Application

A complete, production-ready polling web application built with ASP.NET Core 8 MVC.

---

## Features

| Feature | Detail |
|---|---|
| **Poll creation** | Registered users can create up to **5 polls** |
| **Options** | 2–10 answer options per poll |
| **CAPTCHA** | Per-poll toggle to require Google reCAPTCHA v3 for voters |
| **Voter name stored** | Every vote records the voter's name (and optional email) |
| **Multiple-vote mode** | Poll creator can allow unlimited votes per person |
| **Poll expiry** | Optional close date/time per poll |
| **Open/Close toggle** | Creator can open or close a poll at any time |
| **Dashboard** | Shows all your polls, stats, recent votes, quota bar |
| **Results page** | Live bar chart showing percentages and recent voters |
| **Guest voting** | Anyone can vote without creating an account |
| **Share link** | One-click copy of the direct voting link |

---

## Technology Stack

- **ASP.NET Core 8 MVC**
- **Entity Framework Core 8** (SQL Server)
- **ASP.NET Core Identity** (authentication)
- **Bootstrap 5.3** + **Bootstrap Icons**
- **Google reCAPTCHA v3** (optional)

---

## Project Structure

```
SecurePoll/
├── Controllers/
│   ├── AccountController.cs    # Register, Login, Logout
│   ├── HomeController.cs       # Entry redirect
│   └── PollsController.cs      # All poll logic
├── Data/
│   └── ApplicationDbContext.cs # EF Core context
├── Models/
│   ├── ApplicationUser.cs      # Identity user + FullName
│   ├── Poll.cs                 # Poll entity
│   ├── Vote.cs                 # PollOption + Vote entities
│   └── ViewModels/
│       └── ViewModels.cs       # All view models
├── Services/
│   └── CaptchaService.cs       # Google reCAPTCHA v3 verifier
├── Views/
│   ├── Polls/
│   │   ├── Index.cshtml        # Browse all polls
│   │   ├── Dashboard.cshtml    # Creator dashboard
│   │   ├── Create.cshtml       # Create new poll
│   │   ├── Vote.cshtml         # Cast a vote
│   │   └── Results.cshtml      # Live results
│   ├── Account/
│   │   ├── Login.cshtml
│   │   └── Register.cshtml
│   └── Shared/
│       ├── _Layout.cshtml
│       └── _ValidationScriptsPartial.cshtml
├── wwwroot/
│   ├── css/site.css
│   └── js/site.js
├── Program.cs
├── appsettings.json
└── SecurePoll.csproj
```

---

## Quick Start

### 1. Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- SQL Server (LocalDB works for development)

### 2. Configure Connection String

Edit `appsettings.json`:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=SecurePollDb;Trusted_Connection=True;"
}
```

For a full SQL Server instance:
```
"Server=YOUR_SERVER;Database=SecurePollDb;User Id=sa;Password=YOUR_PASSWORD;TrustServerCertificate=True"
```

### 3. Configure reCAPTCHA (optional but recommended)

1. Go to [https://www.google.com/recaptcha/admin](https://www.google.com/recaptcha/admin)
2. Create a **reCAPTCHA v3** site (add your domain + `localhost`)
3. Copy your Site Key and Secret Key into `appsettings.json`:

```json
"ReCaptcha": {
  "SiteKey": "6Lc...",
  "SecretKey": "6Lc..."
}
```

> If keys are left as placeholder values, CAPTCHA checks will be skipped silently.

### 4. Run Database Migrations

```bash
dotnet tool install --global dotnet-ef   # (first time only)
dotnet ef migrations add InitialCreate
dotnet ef database update
```

> The app also calls `db.Database.Migrate()` on startup, so the DB is created automatically.

### 5. Run the Application

```bash
dotnet run
```

Open `https://localhost:5001` in your browser.

---

## Database Schema

```
AspNetUsers (ApplicationUser)
  ├── Id (PK)
  ├── FullName
  ├── Email / UserName / ...Identity fields...
  └── Polls → Poll[]

Poll
  ├── Id (PK)
  ├── Title
  ├── Description
  ├── RequireCaptcha (bool)
  ├── AllowMultipleVotes (bool)
  ├── ExpiresAt (nullable DateTime)
  ├── IsActive (bool)
  ├── CreatedAt
  ├── CreatedByUserId (FK → AspNetUsers)
  ├── Options → PollOption[]
  └── Votes → Vote[]

PollOption
  ├── Id (PK)
  ├── OptionText
  ├── PollId (FK → Poll)
  └── Votes → Vote[]

Vote
  ├── Id (PK)
  ├── VoterName          ← always stored
  ├── VoterEmail         ← optional
  ├── IpAddress          ← for duplicate detection on guest votes
  ├── VotedAt
  ├── PollId (FK → Poll)
  ├── PollOptionId (FK → PollOption)
  └── UserId (FK → AspNetUsers, nullable for guests)
```

---

## Deployment

### Publish to a folder

```bash
dotnet publish -c Release -o ./publish
```

### IIS Deployment

1. Install the [.NET 8 Hosting Bundle](https://dotnet.microsoft.com/download/dotnet/8.0) on the server
2. Create an IIS website pointing to the publish folder
3. Set the application pool to **No Managed Code**
4. Ensure the SQL Server connection string points to your production DB

### Azure App Service

```bash
az webapp up --name SecurePoll --resource-group MyRG --runtime DOTNET:8
```

---

## Key Business Rules

- **Max 5 polls per registered user** – enforced in both GET (redirect) and POST (validation)
- **Voter name is always stored** – required field on every vote form
- **Duplicate vote prevention** – by `UserId` for logged-in users, by `IpAddress` for guests (unless `AllowMultipleVotes` is on)
- **CAPTCHA is per-poll** – the creator decides when creating the poll; verified server-side via reCAPTCHA v3
- **Any visitor can vote** – no account required to participate
# SecurePoll
