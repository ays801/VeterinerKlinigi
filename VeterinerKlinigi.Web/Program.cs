using System.Globalization;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<IdentityUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;   // e-posta onayı kapalı
    options.Password.RequiredLength = 3;              // "sau" şifresi için
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
})
    .AddRoles<IdentityRole>()                              // rol desteği
    .AddErrorDescriber<TurkceIdentityHatalari>()          // Türkçe Identity hataları
    .AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.AddControllersWithViews(options =>
{
    // Türkçe doğrulama mesajları
    options.ModelMetadataDetailsProviders.Add(new TurkceDogrulamaMesajlari());
    options.ModelBindingMessageProvider.SetValueMustNotBeNullAccessor(_ => "Bu alan zorunludur.");
    options.ModelBindingMessageProvider.SetValueMustBeANumberAccessor(alan => $"{alan} bir sayı olmalıdır.");
    options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor((deger, alan) => $"'{deger}' değeri {alan} için geçerli değil.");
    options.ModelBindingMessageProvider.SetMissingBindRequiredValueAccessor(alan => $"{alan} alanı zorunludur.");
})
    // API'de enum'lar sayı yerine yazı olarak gelip gitsin: "Onaylandi"
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// API isteklerinde giriş sayfasına yönlendirme yerine 401/403 dönülsün
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

// İş kuralları servisleri (MVC, REST API ve MCP ortak kullanır)
builder.Services.AddScoped<IRandevuService, RandevuService>();
builder.Services.AddScoped<IAsiService, AsiService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await SeedData.InitializeAsync(scope.ServiceProvider);
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

// Türkçe kültür (tarih: gg.aa.yyyy). Ondalık ayırıcı nokta olsun ki
// tarayıcının sayı kutularından gelen "450.50" doğru okunsun.
var turkce = (CultureInfo)CultureInfo.GetCultureInfo("tr-TR").Clone();
turkce.NumberFormat.NumberDecimalSeparator = ".";
turkce.NumberFormat.NumberGroupSeparator = "";
turkce.NumberFormat.CurrencyDecimalSeparator = ".";
turkce.NumberFormat.CurrencyGroupSeparator = "";
CultureInfo.DefaultThreadCurrentCulture = turkce;
CultureInfo.DefaultThreadCurrentUICulture = turkce;
var yerellestirme = new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(turkce),
    SupportedCultures = [turkce],
    SupportedUICultures = [turkce]
};
yerellestirme.RequestCultureProviders.Clear();   // tarayıcı dili ne olursa olsun bu kültür kullanılsın
app.UseRequestLocalization(yerellestirme);
app.UseStaticFiles();   // çalışırken yüklenen fotoğraflar (wwwroot/uploads) için
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.Run();
