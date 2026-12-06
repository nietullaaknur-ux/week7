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
    await DatabaseSetup.RunAsync(app.Services, app.Configuration, args);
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

