using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Data;

public static class SeedData
{
    public const string AdminEmail = "g231210015@sakarya.edu.tr";
    public const string AdminSifre = "sau";

    public static async Task InitializeAsync(IServiceProvider services)
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<IdentityUser>>();

        // Bekleyen migration varsa uygular
        await context.Database.MigrateAsync();

        // 1) Roller
        foreach (var rol in new[] { Roller.Admin, Roller.Veteriner, Roller.Uye })
        {
            if (!await roleManager.RoleExistsAsync(rol))
                await roleManager.CreateAsync(new IdentityRole(rol));
        }

        // 2) Admin kullanıcısı
        await KullaniciOlusturAsync(userManager, AdminEmail, AdminSifre, Roller.Admin);

        // 3) Klinik
        if (!await context.Klinikler.AnyAsync())
        {
            context.Klinikler.Add(new Klinik
            {
                Ad = "Pati Veteriner Kliniği",
                Adres = "Serdivan / Sakarya",
                Telefon = "02640000000",
                AcilisSaati = new TimeOnly(9, 0),
                KapanisSaati = new TimeOnly(18, 0)
            });
        }

        // 4) Hizmetler
        if (!await context.Hizmetler.AnyAsync())
        {
            context.Hizmetler.AddRange(
                new Hizmet { Ad = "Genel Muayene", SureDakika = 30, Ucret = 500 },
                new Hizmet { Ad = "Aşı", SureDakika = 15, Ucret = 350 },
                new Hizmet { Ad = "Kısırlaştırma", SureDakika = 120, Ucret = 3500 },
                new Hizmet { Ad = "Diş Temizliği", SureDakika = 60, Ucret = 1500 },
                new Hizmet { Ad = "Tıraş ve Bakım", SureDakika = 45, Ucret = 600 }
            );
        }
        await context.SaveChangesAsync();

        // 5) Örnek veteriner (giriş yapabilen bir hesapla)
        if (!await context.Veterinerler.AnyAsync())
        {
            var vetKullanici = await KullaniciOlusturAsync(
                userManager, "veteriner@klinik.com", "sau", Roller.Veteriner);

            var veteriner = new Veteriner
            {
                AdSoyad = "Dr. Elif Yılmaz",
                UzmanlikAlani = "Küçük hayvan, Dermatoloji",
                KullaniciId = vetKullanici.Id,
                Hizmetler = await context.Hizmetler.ToListAsync()
            };

            // Pazartesi - Cuma 09:00 - 17:00
            for (var gun = DayOfWeek.Monday; gun <= DayOfWeek.Friday; gun++)
            {
                veteriner.MusaitlikSaatleri.Add(new MusaitlikSaati
                {
                    Gun = gun,
                    BaslangicSaati = new TimeOnly(9, 0),
                    BitisSaati = new TimeOnly(17, 0)
                });
            }

            context.Veterinerler.Add(veteriner);
            await context.SaveChangesAsync();
        }
    }

    private static async Task<IdentityUser> KullaniciOlusturAsync(
        UserManager<IdentityUser> userManager, string email, string sifre, string rol)
    {
        var kullanici = await userManager.FindByEmailAsync(email);
        if (kullanici == null)
        {
            kullanici = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
            var sonuc = await userManager.CreateAsync(kullanici, sifre);
            if (!sonuc.Succeeded)
                throw new Exception(string.Join(", ", sonuc.Errors.Select(e => e.Description)));
        }

        if (!await userManager.IsInRoleAsync(kullanici, rol))
            await userManager.AddToRoleAsync(kullanici, rol);

        return kullanici;
    }
}
