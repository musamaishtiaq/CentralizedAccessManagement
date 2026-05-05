using CentralizedAccessManagement.Web.Handlers;
using CentralizedAccessManagement.Web.Middlewares;
using CentralizedAccessManagement.Web.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Refit;
using CentralizedAccessManagement.Web;
using CentralizedAccessManagement.Web.Authorization;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();
builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITokenProvider, TokenProvider>();
builder.Services.AddTransient<JwtExpiryHandler>();
builder.Services.AddTransient<AuthHeaderHandler>();

var apiBaseUrl = builder.Configuration.GetValue<string>("CentralizedAccessManagementApiBaseUrl");
if (string.IsNullOrWhiteSpace(apiBaseUrl))
{
    throw new InvalidOperationException("CentralizedAccessManagementApiBaseUrl is required.");
}

builder.Services.AddRefitClient<ICentralizedAccessManagementApi>()
    .ConfigureHttpClient(opt =>
    {
        opt.BaseAddress = new Uri(apiBaseUrl);
        opt.Timeout = TimeSpan.FromSeconds(30);
    })
    .AddHttpMessageHandler<JwtExpiryHandler>()
    .AddHttpMessageHandler<AuthHeaderHandler>();

builder.Services.AddHttpClient("TokenRefresh", opt =>
{
    opt.BaseAddress = new Uri(apiBaseUrl);
    opt.Timeout = TimeSpan.FromSeconds(30);
});

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Identity/Auth/Login";
        options.LogoutPath = "/Identity/Auth/Logout";
        options.AccessDeniedPath = "/Error/403";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.Cookie.HttpOnly = true;
    });

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
builder.Services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<JwtExpiryMiddleware>();

app.MapStaticAssets().AllowAnonymous();
app.MapControllerRoute(
    name: "default",
    pattern: "{area=}/{controller=Home}/{action=Index}/{id?}"
);
app.MapRazorPages()
   .WithStaticAssets();

app.Run();
