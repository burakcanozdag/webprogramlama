using Microsoft.AspNetCore.Identity;
using VetKlinik.Models;

namespace VetKlinik.Data;

public class RolTohumu
{
    public const string AdminEposta = "b241210097@sakarya.edu.tr";
    public const string AdminSifre = "sau";

    private readonly UserManager<UygulamaKullanicisi> _kullanicilar;
    private readonly RoleManager<IdentityRole> _roller;

    public RolTohumu(UserManager<UygulamaKullanicisi> kullanicilar, RoleManager<IdentityRole> roller)
    {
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

        if (await _kullanicilar.FindByEmailAsync(AdminEposta) != null)
            return;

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
}
