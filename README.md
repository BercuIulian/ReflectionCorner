# ReflectionCorner

> A personal review journal for movies, TV shows, episodes — and anything else you want to review.

ReflectionCorner is a Blazor Server web app where users write reviews with ratings, keep them public or private, define their own review categories, and browse or search what others have shared.

## Quick Start

```bash
dotnet tool restore
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=ReflectionCorner;Username=postgres;Password=<your password>" --project src/ReflectionCorner/ReflectionCorner.csproj
dotnet ef database update --project src/ReflectionCorner/ReflectionCorner.csproj
dotnet run --project src/ReflectionCorner/ReflectionCorner.csproj --launch-profile http
```

Open <http://localhost:5098>, sign up, and log in. The full walkthrough is in [Getting Started](docs/getting-started.md).

## Key Features

- **Reviews** — movies, TV shows, episodes (linked to their show) and custom types, with 1–5 star ratings
- **Custom review types** — each user defines their own categories (books, podcasts, games…)
- **Privacy controls** — per-review public/private flag plus a "Share my journal" switch that hides all your reviews at once
- **Latest feed & search** — newest public reviews, search by title, author or type
- **Journal-style UI** — light and dark themes, remembered between visits
- **Secure accounts** — hashed passwords, cookie sessions that survive page reloads, ownership checks on every edit and delete

## Tech Stack

| Area | Technology |
|------|------------|
| Runtime | .NET 8 |
| UI | Blazor Server + MudBlazor 8 |
| Data | EF Core 9 + PostgreSQL (Npgsql) |
| Tests | xUnit + SQLite in-memory |

## Project Layout

```
ReflectionCorner.sln
src/
  ReflectionCorner/            # web app
    Modules/                   # Accounts, ReviewTypes, Reviews, Search
    Shared/                    # layouts, theme and shared components
    Infrastructure/            # EF Core, migrations, authentication
tests/
  ReflectionCorner.Tests/      # service tests
docs/                          # documentation
```

---

## Documentation

| Guide | Description |
|-------|-------------|
| [Getting Started](docs/getting-started.md) | Prerequisites, database setup, first run |
| [Architecture](docs/architecture.md) | Modules, dependency rules, UI conventions, authentication flow |
| [Configuration](docs/configuration.md) | Connection string, logging, cookie settings |
| [Testing](docs/testing.md) | Running and writing service tests |
