using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

[Authorize(Roles = "Admin")]
public class KlinikYonetimController : Controller
{
    private readonly UygulamaDbContext _db;

    public KlinikYonetimController(UygulamaDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Duzenle()
    {
        var klinik = await _db.Klinikler.Include(k => k.CalismaSaatleri).FirstOrDefaultAsync();
        if (klinik == null)
            return NotFound();
        return View(Form(klinik));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(KlinikFormModel model)
    {
        var klinik = await _db.Klinikler.Include(k => k.CalismaSaatleri).FirstOrDefaultAsync(k => k.Id == model.Id);
        if (klinik == null)
            return NotFound();

        foreach (var gun in model.Gunler.Where(g => g.Calisiyor && g.Baslangic >= g.Bitis))
            ModelState.AddModelError(string.Empty, GunAdi.Yaz(gun.Gun) + " için başlangıç bitişten önce olmalı.");

        if (!ModelState.IsValid)
            return View(model);

        klinik.Ad = model.Ad.Trim();
        klinik.Adres = model.Adres.Trim();
        klinik.Telefon = model.Telefon.Trim();
        klinik.Eposta = model.Eposta?.Trim() ?? "";
        klinik.Aciklama = model.Aciklama.Trim();
        _db.KlinikCalismaSaatleri.RemoveRange(klinik.CalismaSaatleri);
        foreach (var gun in model.Gunler)
        {
            klinik.CalismaSaatleri.Add(new KlinikCalismaSaati
            {
                Gun = gun.Gun,
                Kapali = !gun.Calisiyor,
                Baslangic = gun.Baslangic,
                Bitis = gun.Bitis
            });
        }

        await _db.SaveChangesAsync();
        TempData["Basari"] = "Klinik bilgileri güncellendi.";
        return RedirectToAction(nameof(Duzenle));
    }

    private static KlinikFormModel Form(Klinik klinik) => new()
    {
        Id = klinik.Id,
        Ad = klinik.Ad,
        Adres = klinik.Adres,
        Telefon = klinik.Telefon,
        Eposta = klinik.Eposta,
        Aciklama = klinik.Aciklama,
        Gunler = GunAdi.Sirali.Select(gun =>
        {
            var satir = klinik.CalismaSaatleri.FirstOrDefault(s => s.Gun == gun);
            return new CalismaSatiri
            {
                Gun = gun,
                Calisiyor = satir != null && !satir.Kapali,
                Baslangic = satir?.Baslangic ?? new TimeOnly(9, 0),
                Bitis = satir?.Bitis ?? new TimeOnly(18, 0)
            };
        }).ToList()
    };
}
