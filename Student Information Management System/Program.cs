using SIMS.Application;
using SIMS.Infrastructure;
using SIMS.Persistence.Identity;
using System.Globalization;
using Microsoft.AspNetCore.Localization;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromHours(2);
    options.SlidingExpiration = true;
});
var app = builder.Build();

var englishCulture = new CultureInfo("en-US");
englishCulture.DateTimeFormat.ShortDatePattern = "MM/dd/yyyy";
englishCulture.DateTimeFormat.LongDatePattern = "MM/dd/yyyy HH:mm";
englishCulture.DateTimeFormat.FullDateTimePattern = "MM/dd/yyyy HH:mm";
englishCulture.DateTimeFormat.ShortTimePattern = "HH:mm";
CultureInfo.DefaultThreadCurrentCulture = englishCulture;
CultureInfo.DefaultThreadCurrentUICulture = englishCulture;

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(englishCulture),
    SupportedCultures = new[] { englishCulture },
    SupportedUICultures = new[] { englishCulture }
});

app.UseAuthentication();
app.Use(async (context, next) =>
{
    var requiresPasswordChange = context.User.HasClaim(
        ApplicationUserClaimsPrincipalFactory.MustChangePasswordClaim, "True");
    var allowedPath = context.Request.Path.StartsWithSegments("/Account/ChangePassword") ||
                      context.Request.Path.StartsWithSegments("/Account/Logout");

    if (context.User.Identity?.IsAuthenticated == true && requiresPasswordChange && !allowedPath)
    {
        context.Response.Redirect("/Account/ChangePassword");
        return;
    }

    await next();
});
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
