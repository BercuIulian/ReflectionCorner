[← Getting Started](getting-started.md) · [Back to README](../README.md) · [Configuration →](configuration.md)

# Architecture

ReflectionCorner follows **Structured Modules**: each feature area owns its pages, services and models. Shared UI and cross-cutting infrastructure live outside the modules.

## Folder Structure

```
ReflectionCorner/ReflectionCorner/   (web project)
├── Program.cs                    # composition root: auth, DbContext factory, Add*Module()
├── _Imports.razor                # Razor usings shared by every folder
├── Components/App.razor          # router (AuthorizeRouteView → RedirectToLogin)
├── Pages/_Host.cshtml            # Blazor Server host page (ServerPrerendered)
├── Modules/
│   ├── Accounts/                 # sign-up, login, profile, account deletion, AuthEndpoints (cookie sign-in/out)
│   ├── ReviewTypes/              # user-defined review categories
│   ├── Reviews/                  # create/edit/delete reviews, My Reviews, Latest feed
│   └── Search/                   # search across visible reviews
├── Shared/
│   ├── Layout/                   # MainLayout (MudBlazor providers, navbar, logout)
│   ├── Components/               # StarRating, RedirectToLogin
│   └── Pages/                    # LandingPage (/), Home (/home)
└── Infrastructure/
    ├── Data/                     # ApplicationDbContext + IEntityTypeConfiguration classes
    ├── Migrations/               # EF Core migrations (namespace ReflectionCorner.Migrations)
    └── Auth/                     # ICurrentUser, LoginTicketStore (no module dependencies)
```

Each module has the same internal layout:

| Folder | Contents |
|--------|----------|
| `Models/` | Entity, request/DTO types, module-specific query helpers |
| `Services/` | `I<Name>Service` interface + `internal` implementation |
| `Pages/` | Routable Razor pages (+ scoped `.razor.css`) |
| `Components/` | Module-private components (e.g. `DeleteAccountDialog`) |
| `<Name>Module.cs` | `Add<Name>Module()` service registration |

## Dependency Rules

```
Pages / Components ──► I<Module>Service ──► IDbContextFactory<ApplicationDbContext>
        │                     │
        └──► ICurrentUser ◄───┘ (pages pass the user id to services)
```

- ✅ Pages inject service interfaces, `ICurrentUser`, `NavigationManager`, `ISnackbar`, `IDialogService`.
- ✅ Services create one short-lived `ApplicationDbContext` per operation through `IDbContextFactory`.
- ✅ Modules may call another module's **interface** (Reviews uses `IReviewTypeService.IsOwnedByAsync`).
- ❌ No `.razor` file injects `ApplicationDbContext`.
- ❌ Services never use UI types (`ISnackbar`, `NavigationManager`); they return result objects with user-facing messages.
- ❌ No page parses identity claims; only `ICurrentUser` does.

## Business Rules (where they live)

| Rule | Location |
|------|----------|
| Who can see which reviews | `Modules/Reviews/Models/ReviewQueryExtensions.cs` (`VisibleTo`, `PublicOnly`) |
| Review validation per type, episode title format `Episode N: Name` | `ReviewService.SaveAsync` |
| Only owners can edit/delete reviews and review types | `ReviewService`, `ReviewTypeService` |
| Review type in use cannot be deleted | `ReviewTypeService.DeleteAsync` |
| Password hashing and legacy re-hash | `AccountService` |
| Account deletion (reviews → types → user, in one transaction) | `AccountService.DeleteAccountAsync` |

## Authentication Flow

Blazor Server components run over a SignalR circuit and cannot write cookies, so login is split in two:

```
Login.razor ──ValidateCredentialsAsync──► AccountService
     │ success
     ▼
LoginTicketStore.Issue(userId)   (random, single-use, 60 s)
     │
     ▼  NavigateTo(forceLoad)
GET /account/complete-login?ticket=… ──► SignInAsync(cookie) ──► /home?loggedIn=true
```

- **Logout:** the navbar posts to `POST /account/logout`.
- **After account deletion:** `GET /account/logout-after-delete` clears the cookie. It only signs out if the account in the cookie no longer exists.
- Components read the user through the built-in server `AuthenticationStateProvider`, wrapped by `ICurrentUser`.
- Protected pages use `@attribute [Authorize]`; anonymous visitors are redirected to `/login`.

## See Also

- [Configuration](configuration.md) — cookie, connection string and logging settings
- [Testing](testing.md) — how services are tested in isolation
- [Getting Started](getting-started.md) — set up and run the app
