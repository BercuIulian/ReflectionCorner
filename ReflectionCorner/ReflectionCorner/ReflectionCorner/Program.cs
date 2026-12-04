using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using MudBlazor.Services;
using ReflectionCorner.Infrastructure.Auth;
using ReflectionCorner.Infrastructure.Data;
using ReflectionCorner.Modules.Accounts;
using ReflectionCorner.Modules.Reviews;
using ReflectionCorner.Modules.ReviewTypes;
using ReflectionCorner.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor();

// Connection string comes from User Secrets (Development) or environment variables
// (ConnectionStrings__DefaultConnection); appsettings.json only holds a placeholder.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString) || connectionString.TrimEnd(';').EndsWith("Password=", StringComparison.OrdinalIgnoreCase))
{
    throw new InvalidOperationException(
        "[Program] Missing ConnectionStrings:DefaultConnection. Set it with " +
        "'dotnet user-secrets set \"ConnectionStrings:DefaultConnection\" \"<connection string>\"' " +
        "or the ConnectionStrings__DefaultConnection environment variable.");
}

// Services create one short-lived context per operation through the factory, so a
// failed SaveChanges never leaks into the rest of the Blazor circuit.
builder.Services.AddDbContextFactory<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString));

// TRANSITIONAL: remove in Task 19 once no page injects ApplicationDbContext directly.
builder.Services.AddScoped(sp =>
    sp.GetRequiredService<IDbContextFactory<ApplicationDbContext>>().CreateDbContext());

// Authentication: a cookie set by /account/complete-login. Blazor's built-in server
// AuthenticationStateProvider exposes the cookie principal to components.
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.LogoutPath = AuthEndpoints.LogoutPath;
        options.SlidingExpiration = true;
        options.ExpireTimeSpan = TimeSpan.FromDays(14);
        options.Cookie.Name = "ReflectionCorner.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    });
builder.Services.AddAuthorization();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<LoginTicketStore>();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

// Feature modules
builder.Services.AddAccountsModule();
builder.Services.AddReviewTypesModule();
builder.Services.AddReviewsModule();

builder.Services.AddScoped<SearchService>();

builder.Services.AddMudServices();

var app = builder.Build();

app.Logger.LogInformation("[Program] Database provider configured {Provider}", "Npgsql");

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapAuthEndpoints();
app.MapBlazorHub();
app.MapFallbackToPage("/_Host");

app.Run();
