[← Getting Started](getting-started.md) · [Back to README](../README.md) · [Configuration →](configuration.md)

# Architecture

ReflectionCorner follows **Structured Modules**: each feature area owns its pages, services and models. Shared UI and cross-cutting infrastructure live outside the modules.

## Folder Structure

```
src/ReflectionCorner/   (web project)
├── Program.cs                    # composition root: auth, DbContext factory, Add*Module()
├── _Imports.razor                # Razor usings shared by every folder
├── Components/App.razor          # router (AuthorizeRouteView → RedirectToLogin)
├── Pages/_Host.cshtml            # Blazor Server host page (ServerPrerendered)
├── Modules/
│   ├── Accounts/                 # sign-up, login, profile, account deletion, AuthEndpoints (cookie sign-in/out)
│   ├── ReviewTypes/              # user-defined review categories
│   ├── Reviews/                  # Home (/home), create/edit/delete reviews, My Reviews, Latest feed
│   └── Search/                   # search across visible reviews
├── Shared/
│   ├── Layout/                   # AppLayout (signed-in navbar), PublicLayout (landing), AuthLayout (login/sign-up), AppProviders
│   ├── Theme/                    # AppTheme (MudTheme palettes + fonts), ThemeState (light/dark per circuit)
│   ├── Components/               # PageHeader, EmptyState, ReviewCard, ReviewDialog, TypeBadge, RatingStars, RatingInput,
│   │                             # ConfirmDialog (+ DialogServiceExtensions.ConfirmAsync), BrandLogo, RedirectToLogin
│   └── Pages/                    # LandingPage (/)
├── wwwroot/
│   ├── css/app.css               # global tokens (.rc-light / .rc-dark), helpers (rc-surface, rc-grid-3, rc-overline)
│   └── js/theme.js               # writes the rc-theme cookie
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
- ❌ `Shared/` never references `Modules/*`. Shared components take module-agnostic models (for example `ReviewCardModel`); each module maps its own DTOs to them (`ReviewCardMapper`, `SearchResultCardMapper`).

## UI Conventions

The UI follows a "journal" look: warm paper background, ink text and a gold accent, in light and dark.

| Topic | Convention |
|-------|------------|
| Components | MudBlazor 8 only. No Bootstrap, no Font Awesome, no `<style>` blocks in `.razor` files |
| Styling | Page and component styles in scoped `.razor.css`; use `::deep` from a wrapper element the page owns to style Mud components |
| Colors | MudBlazor palette variables (`--mud-palette-*`) from `Shared/Theme/AppTheme.cs`; extra tokens (`--rc-accent-soft`, `--rc-border-strong`, `--rc-sunken`, `--rc-danger-soft`, `--rc-success-soft`…) are defined per theme in `wwwroot/css/app.css` |
| Fonts | Fraunces for titles (`--rc-font-serif`), DM Sans for text (`--rc-font-sans`), Pinyon Script only in the logo |
| Light / dark | `ThemeState` holds the mode for the circuit. The choice is saved in the `rc-theme` cookie, which `_Host.cshtml` reads so the first render already uses the right palette |
| Layouts | `AppLayout` is the default (signed-in pages). `LandingPage` and the 404 page use `PublicLayout`; Login and Sign-up use `AuthLayout`. All wrap their content in `AppProviders` |

Reuse these shared pieces instead of building new ones:

| Need | Use |
|------|-----|
| Page title, overline, description, action buttons | `PageHeader` |
| "Nothing here yet" state | `EmptyState` |
| A review as a card / read it in a dialog | `ReviewCard` (variants Feed, Mine, Search) / `ReviewDialog` |
| Confirm a destructive action | `IDialogService.ConfirmAsync(title, body, confirmText)` |
| Show or pick a rating | `RatingStars` / `RatingInput` |
| A bordered surface or a 3-column card grid | `rc-surface` / `rc-grid-3` classes |

## Business Rules (where they live)

| Rule | Location |
|------|----------|
| Who can see which reviews (review public **and** author's journal shared) | `Modules/Reviews/Models/ReviewQueryExtensions.cs` (`VisibleTo`, `PublicOnly`) |
| Rename a review type (owner only, unique name per user) | `ReviewTypeService.UpdateAsync` |
| Search ignores case and diacritics; the type filter also accepts small typos (matched in memory over visible reviews) | `Modules/Search/Services/SearchText.cs`, `SearchService` |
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
