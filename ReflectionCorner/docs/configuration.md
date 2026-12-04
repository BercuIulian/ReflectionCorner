[← Architecture](architecture.md) · [Back to README](../README.md) · [Testing →](testing.md)

# Configuration

## Connection String

| Key | Source | Required |
|-----|--------|----------|
| `ConnectionStrings:DefaultConnection` | User Secrets (Development) or env var `ConnectionStrings__DefaultConnection` | Yes |

`appsettings.json` contains only a placeholder with an empty password. On startup, `Program.cs` throws `[Program] Missing ConnectionStrings:DefaultConnection…` if the value is missing or still has an empty password.

```bash
# Development
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<connection string>" --project ReflectionCorner/ReflectionCorner/ReflectionCorner.csproj

# Any environment
export ConnectionStrings__DefaultConnection="Host=…;Database=ReflectionCorner;Username=…;Password=…"
```

## Logging

Logging uses `ILogger<T>` with structured messages prefixed by `[ClassName.Method]`. Levels are configured in `appsettings*.json`:

```json
"Logging": {
  "LogLevel": {
    "Default": "Information",
    "Microsoft.AspNetCore": "Warning",
    "Microsoft.EntityFrameworkCore.Database.Command": "Warning"
  }
}
```

| Level | Used for |
|-------|----------|
| Information | Sign-in/out, registration, create/update/delete of reviews and types, searches (criteria flags only) |
| Warning | Failed logins, ownership violations, validation failures, duplicate names |
| Error | Unexpected exceptions |

Passwords, password hashes and connection strings are never logged. Set `Default` to `Warning` to reduce output without code changes; set `Microsoft.EntityFrameworkCore.Database.Command` to `Information` to see generated SQL.

## Authentication Cookie

Configured in `Program.cs` (`AddCookie`):

| Setting | Value |
|---------|-------|
| Cookie name | `ReflectionCorner.Auth` |
| Lifetime | 14 days, sliding |
| `HttpOnly` | true |
| `SameSite` | Lax |
| `Secure` | Same as request (HTTPS in production) |
| Login path | `/login` |

## Launch Profiles

`Properties/launchSettings.json` defines `http` (port 5098) and `https` (ports 7198/5098), both with `ASPNETCORE_ENVIRONMENT=Development`. User Secrets are only loaded in Development.

## See Also

- [Getting Started](getting-started.md) — first-time setup
- [Architecture](architecture.md) — where these settings are used
