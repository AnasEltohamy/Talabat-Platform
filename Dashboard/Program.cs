using Dashboard.Constants;
using DomainLayer.Contracts.ProductContracts;
using DomainLayer.Models.IdentityModuls;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.EntityFrameworkCore;
using Peresistence.IdentityStore;
using Peresistence.Store;
using Peresistence.Store.Data.Repositories;

var builder = WebApplication.CreateBuilder(args);

// Databases (same ones the API uses)
builder.Services.AddDbContext<StoreDbContext>(opt =>
    opt.UseSqlServer(builder.Configuration.GetConnectionString("StoreConnection")));

builder.Services.AddDbContext<IdentityStoreDbContext>(opt =>
    opt.UseSqlServer(builder.Configuration.GetConnectionString("IdentityStoreConnection")));

// Same UnitOfWork the API uses
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// AutoMapper (profiles of the Dashboard project)
builder.Services.AddAutoMapper(cfg => { }, typeof(Program).Assembly);

// Identity with cookie authentication (the API uses JWT; the dashboard uses cookies)
builder.Services
    .AddIdentity<AppUser, IdentityRole>(opt =>
    {
        opt.Password.RequireDigit = true;
        opt.Password.RequireLowercase = true;
        opt.Password.RequireUppercase = true;
        opt.Password.RequireNonAlphanumeric = true;
        opt.Password.RequiredLength = 6;
    })
    .AddEntityFrameworkStores<IdentityStoreDbContext>();

builder.Services.AddScoped<IUserClaimsPrincipalFactory<AppUser>, Dashboard.Services.SimpleClaimsPrincipalFactory>();
builder.Services.ConfigureApplicationCookie(opt =>
{
    opt.LoginPath = "/Account/Login";
    opt.AccessDeniedPath = "/Account/AccessDenied";
    opt.ExpireTimeSpan = TimeSpan.FromHours(8);
    opt.SlidingExpiration = true;
    opt.Cookie.Name = "Talabat.Dashboard";
    opt.Cookie.HttpOnly = true;
});

// Every page requires: signed in + role Admin (except actions marked [AllowAnonymous])
builder.Services.AddControllersWithViews(opt =>
{
    var policy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .RequireRole(AppRoles.Admin, AppRoles.SuperAdmin)
        .Build();
    opt.Filters.Add(new AuthorizeFilter(policy));
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();