using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Week5.Data;
using Week5.Models;

var builder = WebApplication.CreateBuilder(args.Where(a => a != "--migrate" && a != "--seed-admin").ToArray());
builder.Services.AddControllersWithViews();
var connection = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Configure ConnectionStrings__Default before startup.");
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(connection));
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequiredLength = 8;
    options.User.RequireUniqueEmail = true;
}).AddEntityFrameworkStores<AppDbContext>().AddDefaultTokenProviders();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});

var app = builder.Build();
if (args.Contains("--migrate") || args.Contains("--seed-admin"))
{
    using var scope = app.Services.CreateScope();
    var services = scope.ServiceProvider;
    if (args.Contains("--migrate"))
    {
        var db = services.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { "Admin", "Student" })
            if (!await roles.RoleExistsAsync(role))
                Check(await roles.CreateAsync(new IdentityRole(role)));
        app.Logger.LogInformation("Migrations applied and roles initialized.");
    }
    if (args.Contains("--seed-admin"))
    {
        var email = app.Configuration["Admin:Email"] ?? throw new InvalidOperationException("Configure Admin__Email.");
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.FindByEmailAsync(email);
        if (user is null)
        {
            var password = app.Configuration["Admin:Password"] ?? throw new InvalidOperationException("Configure Admin__Password.");
            using var tx = await services.GetRequiredService<AppDbContext>().Database.BeginTransactionAsync();
            user = new ApplicationUser { UserName = email, Email = email, FirstName = "Admin", LastName = "Admin" };
            Check(await users.CreateAsync(user, password));
            Check(await users.AddToRoleAsync(user, "Admin"));
            await tx.CommitAsync();
        }
        else if (!await users.IsInRoleAsync(user, "Admin"))
            throw new InvalidOperationException("The selected account already exists without the Admin role.");
    }
    return;
}

if (app.Environment.IsDevelopment())
    app.UseDeveloperExceptionPage();
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute("default", "{controller=Students}/{action=Index}/{id?}");
app.Run();

static void Check(IdentityResult result)
{
    if (!result.Succeeded)
        throw new InvalidOperationException(string.Join(", ", result.Errors.Select(error => error.Code)));
}
