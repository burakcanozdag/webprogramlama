using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

public class RolTohumu
{
    public const string AdminEposta = "b241210097@sakarya.edu.tr";
    public const string AdminSifre = "sau";

    private readonly UygulamaDbContext _db;
    private readonly UserManager<UygulamaKullanicisi> _kullanicilar;
    private readonly RoleManager<IdentityRole> _roller;

    public RolTohumu(
        UygulamaDbContext db,
        UserManager<UygulamaKullanicisi> kullanicilar,
        RoleManager<IdentityRole> roller)
    {
        _db = db;
        _kullanicilar = kullanicilar;
        _roller = roller;
    }

    public async Task BaslatAsync()
    {
        foreach (var rol in new[] { "Admin", "Veteriner", "Uye" })
        {
            if (!await _roller.RoleExistsAsync(rol))
                await _roller.CreateAsync(new IdentityRole(rol));
        }

        if (await _kullanicilar.FindByEmailAsync(AdminEposta) == null)
        {
            var admin = new UygulamaKullanicisi
            {
                UserName = AdminEposta,
                Email = AdminEposta,
                EmailConfirmed = true,
                AdSoyad = "Burak Can Özdağ"
            };
            var sonuc = await _kullanicilar.CreateAsync(admin, AdminSifre);
            if (!sonuc.Succeeded)
                throw new InvalidOperationException(string.Join(" ", sonuc.Errors.Select(e => e.Description)));
            await _kullanicilar.AddToRoleAsync(admin, "Admin");
        }

        var mevcut = await _db.Klinikler.FirstOrDefaultAsync();
        if (mevcut != null)
        {
            if (mevcut.Ad.Contains("PatiPark"))
            {
                mevcut.Ad = "PetHeal Veteriner Kliniği";
                await _db.SaveChangesAsync();
            }
            return;
        }

        var klinik = new Klinik
        {
            Ad = "PetHeal Veteriner Kliniği",
            Adres = "Atatürk Bulvarı No: 10, Serdivan / Sakarya",
            Telefon = "0264 000 00 00",
            Eposta = "iletisim@patipark.local",
            Aciklama = "Kedi, köpek ve küçük hayvanlar için muayene ve bakım."
        };
        _db.Klinikler.Add(klinik);
        await _db.SaveChangesAsync();

        foreach (var gun in new[]
        {
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
            DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
        })
        {
            _db.KlinikCalismaSaatleri.Add(new KlinikCalismaSaati
            {
                KlinikId = klinik.Id,
                Gun = gun,
                Kapali = gun == DayOfWeek.Sunday,
                Baslangic = new TimeOnly(9, 0),
                Bitis = gun == DayOfWeek.Saturday ? new TimeOnly(14, 0) : new TimeOnly(18, 0)
            });
        }

        await _db.SaveChangesAsync();
    }
}
