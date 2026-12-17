using System.Globalization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Identity;
using VetKlinik.Models;
using VetKlinik.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<VetKlinikContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// Uygulama yeniden başlatıldığında eski oturum çerezi açık kalmasın diye geçici anahtar
builder.Services.AddDataProtection()
    .UseEphemeralDataProtectionProvider();

// Ödevde istenen "sau" admin şifresi için Identity şifre kurallarını esnettik
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequiredLength = 3;
    options.Password.RequireDigit = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<VetKlinikContext>()
.AddDefaultTokenProviders()
.AddErrorDescriber<TurkceIdentityHatalari>()
.AddClaimsPrincipalFactory<KullaniciClaimsFactory>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.LogoutPath = "/Hesap/Cikis";
    options.AccessDeniedPath = "/Hesap/ErisimEngellendi";
    options.ExpireTimeSpan = TimeSpan.FromMinutes(60);
    options.SlidingExpiration = true;
    // API ve MCP isteklerinde giriş sayfasına yönlendirmek yerine 401 ve 403 durum kodu dön
    options.Events.OnRedirectToLogin = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api") || ctx.Request.Path.StartsWithSegments("/mcp"))
        {
            ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }
        ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api") || ctx.Request.Path.StartsWithSegments("/mcp"))
        {
            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
        ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
});

builder.Services.AddHttpContextAccessor();

builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpBasicAuthenticationHandler>("Basic", null);

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("McpPolicy", policy =>
    {
        policy.AddAuthenticationSchemes("Basic", IdentityConstants.ApplicationScheme);
        policy.RequireAuthenticatedUser();
    })
    .AddPolicy("ApiPolicy", policy =>
    {
        policy.AddAuthenticationSchemes("Basic", IdentityConstants.ApplicationScheme);
        policy.RequireAuthenticatedUser();
    })
    .AddPolicy("AdminApiPolicy", policy =>
    {
        policy.AddAuthenticationSchemes("Basic", IdentityConstants.ApplicationScheme);
        policy.RequireRole(Roller.Admin);
    });

builder.Services.AddCors(options =>
{
    options.AddPolicy("McpCors", policy =>
    {
        policy.SetIsOriginAllowed(origin =>
            {
                if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri))
                    return false;
                return uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
                    || uri.Host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase);
            })
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()
            .WithExposedHeaders("Mcp-Session-Id");
    });
});

// MVC, REST API ve MCP araçları aynı servis katmanını kullanıyor
builder.Services.AddScoped<IHizmetService, HizmetService>();
builder.Services.AddScoped<IVeterinerService, VeterinerService>();
builder.Services.AddScoped<IEvcilHayvanService, EvcilHayvanService>();
builder.Services.AddScoped<IAsiService, AsiService>();
builder.Services.AddScoped<IRandevuService, RandevuService>();

builder.Services.AddMcpServer()
    .WithHttpTransport(options =>
    {
        options.Stateless = true;
    })
    .WithToolsFromAssembly();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await DbInitializer.SeedAsync(scope.ServiceProvider);
}

var trKultur = new CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(trKultur),
    SupportedCultures = [trKultur],
    SupportedUICultures = [trKultur]
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseWhen(
    ctx => !ctx.Request.Path.StartsWithSegments("/api") && !ctx.Request.Path.StartsWithSegments("/mcp"),
    alt => alt.UseStatusCodePagesWithReExecute("/Home/DurumKodu", "?kod={0}"));

app.UseRouting();
app.UseCors();

app.UseAuthentication();
app.UseAuthorization();

app.UseStaticFiles();
app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id:int?}")
    .WithStaticAssets();

// MCP sunucusunu yetki kontrolüyle /mcp adresinde yayına al
app.MapMcp("/mcp")
    .RequireAuthorization("McpPolicy")
    .RequireCors("McpCors");

app.Run();

public partial class Program { }
