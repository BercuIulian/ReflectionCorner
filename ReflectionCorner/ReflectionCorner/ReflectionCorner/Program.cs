using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.EntityFrameworkCore;
using ReflectionCorner.Infrastructure.Data;
using Microsoft.AspNetCore.Components.Authorization;
using ReflectionCorner.Areas.Identity;
using MudBlazor.Services;
using ReflectionCorner.Services;
using ReflectionCorner.Infrastructure.Auth;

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

// Add AuthenticationStateProvider
builder.Services.AddScoped<AuthenticationStateProvider, CustomAuthenticationStateProvider>();

builder.Services.AddScoped<ICurrentUser, CurrentUser>();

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

app.MapBlazorHub();
app.MapFallbackToPage("/_Host");

app.Run();