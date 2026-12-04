[Back to README](../README.md) · [Architecture →](architecture.md)

# Getting Started

## Prerequisites

| Tool | Version | Notes |
|------|---------|-------|
| .NET SDK | 8.0.x | `dotnet --list-sdks` |
| PostgreSQL | 13+ | Any local or remote instance |
| `dotnet-ef` | 9.0.x | Pinned in `.config/dotnet-tools.json`, installed by `dotnet tool restore` |

All commands below run from the solution folder (the one containing `ReflectionCorner.sln`).

## 1. Restore tools and packages

```bash
dotnet tool restore
dotnet restore
```

## 2. Configure the database connection

The connection string is **not** stored in `appsettings.json` (it only holds a placeholder). In development, keep it in User Secrets:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" \
  "Host=localhost;Port=5432;Database=ReflectionCorner;Username=postgres;Password=<your password>" \
  --project ReflectionCorner/ReflectionCorner/ReflectionCorner.csproj
```

The app refuses to start with a clear error if the value is missing. Other environments can use the `ConnectionStrings__DefaultConnection` environment variable. See [Configuration](configuration.md).

## 3. Create the database

```bash
dotnet ef database update --project ReflectionCorner/ReflectionCorner/ReflectionCorner.csproj
```

This creates the `ReflectionCorner` database (if needed) and applies every migration in `Infrastructure/Migrations/`.

## 4. Run the app

```bash
dotnet run --project ReflectionCorner/ReflectionCorner/ReflectionCorner.csproj --launch-profile http
```

| Profile | URL |
|---------|-----|
| `http` | <http://localhost:5098> |
| `https` | <https://localhost:7198> |

## 5. Verify it works

1. Open the URL and choose **Sign Up**.
2. Create an account. You are sent to **Log In** with an "Account created successfully!" message.
3. Log in. You land on `/home` with "Logged in successfully!".
4. Refresh the page. You stay logged in (the session is a cookie).
5. Add a review via **Add Review**. It appears in **My Reviews** and, if public, in the **Latest** feed.

## Existing data from older versions

- Accounts created before password hashing still work. The plain-text password is accepted once at login and immediately replaced with a hash.
- Episode reviews get their `EpisodeNumber` back-filled from titles like `Episode 3: Pilot` by the `AddReviewEpisodeNumber` migration.

## See Also

- [Configuration](configuration.md) — all settings and where they come from
- [Architecture](architecture.md) — how the code is organised
- [Testing](testing.md) — run the test suite
