using Microsoft.AspNetCore.Identity;
using ReflectionCorner.Modules.Accounts.Models;
using ReflectionCorner.Modules.Accounts.Services;

namespace ReflectionCorner.Modules.Accounts;

public static class AccountsModule
{
    public static IServiceCollection AddAccountsModule(this IServiceCollection services)
    {
        services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddScoped<IAccountService, AccountService>();
        return services;
    }
}
