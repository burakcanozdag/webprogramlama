using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

[Authorize]
public class RandevuController : Controller
{
    private readonly UygulamaDbContext _db;
    private readonly RandevuServisi _randevu;
    private readonly ErisimServisi _erisim;

    public RandevuController(UygulamaDbContext db, RandevuServisi randevu, ErisimServisi erisim)
    {
        _db = db;
        _randevu = randevu;
        _erisim = erisim;
    }

    public async Task<IActionResult> Index()
    {
        var liste = await _randevu.Gorunen(User).OrderByDescending(r => r.Baslangic).ToListAsync();
        return View(liste);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var randevu = await _randevu.GetirAsync(User, id);
        if (randevu == null)
            return NotFound();
        return View(randevu);
    }

    [Authorize(Roles = "Uye")]
    public async Task<IActionResult> Olustur(int? hayvanId, int? hizmetId, DateOnly? tarih)
    {
        var model = await FormAsync(new RandevuOlusturModel
        {
            HayvanId = hayvanId,
            HizmetId = hizmetId,
            Tarih = tarih
        });
        if (hizmetId != null && tarih != null)
        {
            var (hata, hekimler) = await _randevu.UygunHekimlerAsync(hizmetId.Value, tarih.Value);
            model.SaatHatasi = hata;
            model.Uygunlar = hekimler;
        }
        return View(model);
    }

    [Authorize(Roles = "Uye")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(RandevuOlusturModel model)
    {
        if (model.HayvanId == null || model.HizmetId == null || model.Tarih == null || string.IsNullOrWhiteSpace(model.Secim))
        {
            ModelState.AddModelError(string.Empty, "Hayvan, hizmet, tarih ve bir saat seçin.");
            return View(await HazirlaAsync(model));
        }

        var parca = model.Secim.Split('|');
        if (parca.Length != 2
            || !int.TryParse(parca[0], out var veterinerId)
            || !TimeOnly.TryParseExact(parca[1], "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var saat))
        {
            ModelState.AddModelError(string.Empty, "Seçilen saat okunamadı.");
            return View(await HazirlaAsync(model));
        }

        var sonuc = await _randevu.OlusturAsync(
            User,
            model.HayvanId.Value,
            model.HizmetId.Value,
            veterinerId,
            model.Tarih.Value.ToDateTime(saat));

        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
            return View(await HazirlaAsync(model));
        }

        TempData["Basari"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Detay), new { id = sonuc.Id });
    }

    [Authorize(Roles = "Uye")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Iptal(int id)
    {
        var sonuc = await _randevu.IptalAsync(User, id);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Detay), new { id });
    }

    private async Task<RandevuOlusturModel> FormAsync(RandevuOlusturModel model)
    {
        var uid = ErisimServisi.KullaniciId(User);
        model.Hayvanlar = await _erisim.Hayvanlar(User).Where(h => h.SahipId == uid).OrderBy(h => h.Ad).ToListAsync();
        model.Hizmetler = await _db.Hizmetler.AsNoTracking().Where(h => h.Aktif).OrderBy(h => h.Ad).ToListAsync();
        return model;
    }

    private async Task<RandevuOlusturModel> HazirlaAsync(RandevuOlusturModel model)
    {
        await FormAsync(model);
        if (model.HizmetId != null && model.Tarih != null)
        {
            var (hata, hekimler) = await _randevu.UygunHekimlerAsync(model.HizmetId.Value, model.Tarih.Value);
            model.SaatHatasi = hata;
            model.Uygunlar = hekimler;
        }
        return model;
    }
}
