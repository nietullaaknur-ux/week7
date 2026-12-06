using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Week5.Models;

namespace Week5.Data;

public static class DatabaseSetup
{
    public static async Task RunAsync(IServiceProvider provider, IConfiguration configuration, string[] args)
    {
    using var scope = provider.CreateScope();
    var services = scope.ServiceProvider;
    if (args.Contains("--migrate"))
    {
        var db = services.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { "Admin", "Student" })
            if (!await roles.RoleExistsAsync(role))
                Check(await roles.CreateAsync(new IdentityRole(role)));
        services.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseSetup").LogInformation("Migrations applied and roles initialized.");
    }
    if (args.Contains("--seed-admin"))
    {
        var email = configuration["Admin:Email"] ?? throw new InvalidOperationException("Configure Admin__Email.");
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.FindByEmailAsync(email);
        if (user is null)
        {
            var password = configuration["Admin:Password"] ?? throw new InvalidOperationException("Configure Admin__Password.");
            using var tx = await services.GetRequiredService<AppDbContext>().Database.BeginTransactionAsync();
            user = new ApplicationUser { UserName = email, Email = email, FirstName = "Admin", LastName = "Admin" };
            Check(await users.CreateAsync(user, password));
            Check(await users.AddToRoleAsync(user, "Admin"));
            await tx.CommitAsync();
        }
        else if (!await users.IsInRoleAsync(user, "Admin"))
            throw new InvalidOperationException("The selected account already exists without the Admin role.");
    }
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(", ", result.Errors.Select(error => error.Code)));
    }
}
