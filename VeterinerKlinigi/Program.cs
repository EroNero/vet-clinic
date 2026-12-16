using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

// Ondalık sayılar ve tarihler bilgisayarın diline göre farklı yorumlanmasın diye
// (ör. "2,5" / "2.5", Türkçe büyük İ sorunu) sabit (invariant) kültür kullanıyoruz.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);

// Veritabanı: SQLite, bağlantı bilgisi appsettings.json içinde.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Kimlik (Identity): kullanıcılar + roller.
builder.Services.AddIdentity<Kullanici, IdentityRole>(options =>
    {
        // Ödevdeki admin şifresi "sau" olduğu için şifre kurallarını gevşetiyoruz.
        options.Password.RequiredLength = 3;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>();

// Giriş yapmamış kullanıcı korumalı sayfaya girerse nereye yönlensin?
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.AccessDeniedPath = "/Hesap/ErisimEngellendi";

    // API ve MCP isteklerinde giriş sayfasına yönlendirmek yerine doğru HTTP kodunu dön:
    // 401 = giriş yapılmamış, 403 = yetkisi yok
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments("/mcp"))
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments("/mcp"))
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

// Servis katmanı (iş kuralları). Scoped: her istek için bir tane oluşturulur.
builder.Services.AddScoped<AsiServisi>();
builder.Services.AddScoped<RandevuServisi>();

builder.Services.AddControllersWithViews();

// MCP sunucusu: yapay zekâ asistanlarının çağırabileceği araçlar (Mcp/KlinikAraclari.cs).
// Stateless: her istek bağımsızdır, sunucu oturum tutmaz.
builder.Services.AddHttpContextAccessor(); // araçların, isteği yapan kullanıcıyı bilmesi için
builder.Services.AddMcpServer()
    .WithHttpTransport(options => options.Stateless = true)
    .WithToolsFromAssembly();

var app = builder.Build();

// Uygulama açılırken veritabanını, rolleri ve admin hesabını hazırla.
using (var scope = app.Services.CreateScope())
{
    await BaslangicVerisi.OlusturAsync(scope.ServiceProvider);
}

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    // https yönlendirmesi sadece yayında. Geliştirmede uygulama http://localhost:5101 üzerinde
    // çalıştığı için yönlendirilecek https portu yoktur (aksi halde uyarı verir).
    app.UseHttpsRedirection();
}

app.UseRouting();

app.UseAuthentication(); // Kim olduğunu belirle (cookie'den)

// Cookie yoksa "Authorization: Bearer <anahtar>" başlığına bak (MCP ve API istemcileri için).
// Anahtar bir kullanıcıya aitse, istek o kullanıcı (ve rolleri) adına yapılmış sayılır.
app.Use(async (context, next) =>
{
    var baslik = context.Request.Headers.Authorization.ToString();
    if (context.User.Identity?.IsAuthenticated != true && baslik.StartsWith("Bearer "))
    {
        var anahtar = baslik.Substring("Bearer ".Length).Trim();
        if (anahtar.Length > 0)
        {
            var db = context.RequestServices.GetRequiredService<ApplicationDbContext>();
            var kullanici = await db.Users.FirstOrDefaultAsync(u => u.McpAnahtari == anahtar);
            if (kullanici != null)
            {
                var signInManager = context.RequestServices.GetRequiredService<SignInManager<Kullanici>>();
                context.User = await signInManager.CreateUserPrincipalAsync(kullanici);
            }
        }
    }
    await next();
});

app.UseAuthorization();  // Yetkisi var mı kontrol et

app.MapStaticAssets();

// MCP ucu: /mcp. RequireAuthorization: geçerli bir anahtar olmadan çağrılamaz (401).
app.MapMcp("/mcp").RequireAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
