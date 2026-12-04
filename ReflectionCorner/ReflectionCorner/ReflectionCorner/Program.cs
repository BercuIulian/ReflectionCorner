using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.EntityFrameworkCore;
using ReflectionCorner.Data;
using Microsoft.AspNetCore.Components.Authorization;
using ReflectionCorner.Areas.Identity;
using MudBlazor.Services;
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

// Add DbContext
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString));

// Add AuthenticationStateProvider
builder.Services.AddScoped<AuthenticationStateProvider, CustomAuthenticationStateProvider>();

builder.Services.AddScoped<SearchService>();

builder.Services.AddMudServices();

var app = builder.Build();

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