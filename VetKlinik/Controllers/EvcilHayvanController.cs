using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

[Authorize(Roles = "Uye,Admin")]
public class EvcilHayvanController : Controller
{
    private readonly UygulamaDbContext _db;
    private readonly ErisimServisi _erisim;
    private readonly IWebHostEnvironment _env;

    public EvcilHayvanController(UygulamaDbContext db, ErisimServisi erisim, IWebHostEnvironment env)
    {
        _db = db;
        _erisim = erisim;
        _env = env;
    }

    public async Task<IActionResult> Index()
    {
        var liste = await _erisim.Hayvanlar(User)
            .OrderBy(h => h.Ad)
            .ToListAsync();
        return View(liste);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var izin = await _erisim.HayvanAsync(User, id, yazma: true);
        if (izin == null)
            return NotFound();

        var hayvan = await _db.EvcilHayvanlar
            .Include(h => h.Asilar)
            .Include(h => h.Randevular).ThenInclude(r => r.Hizmet)
            .Include(h => h.Randevular).ThenInclude(r => r.VeterinerHekim)
            .FirstAsync(h => h.Id == id);
        return View(hayvan);
    }

    public IActionResult Ekle() => View("Form", new HayvanFormModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(HayvanFormModel model, IFormFile? fotograf)
    {
        await DogrulaAsync(model);
        if (!ModelState.IsValid)
            return View("Form", model);

        var (yol, hata) = await FotografYardimcisi.KaydetAsync(fotograf, _env, null, false);
        if (hata != null)
        {
            ModelState.AddModelError(string.Empty, hata);
            return View("Form", model);
        }

        var hayvan = new EvcilHayvan
        {
            SahipId = SahipId(model),
            Ad = model.Ad.Trim(),
            Tur = model.Tur.Trim(),
            Irk = model.Irk.Trim(),
            DogumTarihi = model.DogumTarihi,
            Kilo = model.Kilo,
            Notlar = BosIseNull(model.Notlar),
            FotografYolu = yol
        };
        _db.EvcilHayvanlar.Add(hayvan);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Evcil hayvan kaydedildi.";
        return RedirectToAction(nameof(Detay), new { id = hayvan.Id });
    }

    public async Task<IActionResult> Duzenle(int id)
    {
        var hayvan = await YazilabilirAsync(id);
        if (hayvan == null)
            return NotFound();
        return View("Form", Form(hayvan));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, HayvanFormModel model, IFormFile? fotograf)
    {
        var hayvan = await YazilabilirAsync(id);
        if (hayvan == null)
            return NotFound();

        model.MevcutFotograf = hayvan.FotografYolu;
        await DogrulaAsync(model);
        if (!ModelState.IsValid)
            return View("Form", model);

        var (yol, hata) = await FotografYardimcisi.KaydetAsync(fotograf, _env, hayvan.FotografYolu, model.FotografiKaldir);
        if (hata != null)
        {
            ModelState.AddModelError(string.Empty, hata);
            return View("Form", model);
        }

        hayvan.Ad = model.Ad.Trim();
        hayvan.Tur = model.Tur.Trim();
        hayvan.Irk = model.Irk.Trim();
        hayvan.DogumTarihi = model.DogumTarihi;
        hayvan.Kilo = model.Kilo;
        hayvan.Notlar = BosIseNull(model.Notlar);
        hayvan.FotografYolu = yol;
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Kayıt güncellendi.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    public async Task<IActionResult> Sil(int id)
    {
        var hayvan = await YazilabilirAsync(id);
        if (hayvan == null)
            return NotFound();
        return View(hayvan);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var hayvan = await YazilabilirAsync(id);
        if (hayvan == null)
            return NotFound();

        var randevuVar = await _db.Randevular.AnyAsync(r => r.EvcilHayvanId == id);
        if (randevuVar)
        {
            TempData["Hata"] = "Randevusu olan hayvan silinemez. Önce randevular iptal edilmeli veya admin tarafından silinmeli.";
            return RedirectToAction(nameof(Detay), new { id });
        }

        FotografYardimcisi.Sil(_env, hayvan.FotografYolu);
        _db.EvcilHayvanlar.Remove(hayvan);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Evcil hayvan silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<EvcilHayvan?> YazilabilirAsync(int id)
        => await _erisim.HayvanAsync(User, id, yazma: true);

    private string SahipId(HayvanFormModel model)
    {
        if (User.IsInRole("Admin") && !string.IsNullOrEmpty(model.Id?.ToString()))
            return ErisimServisi.KullaniciId(User)!;
        return ErisimServisi.KullaniciId(User)!;
    }

    private void Dogrula(HayvanFormModel model)
    {
        if (model.DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
            ModelState.AddModelError(nameof(model.DogumTarihi), "Doğum tarihi bugünden ileri olamaz.");
        if (model.Kilo is < 0.05m or > 200m)
            ModelState.AddModelError(nameof(model.Kilo), "Kilo 0,05 ile 200 arasında olmalı.");
    }

    private Task DogrulaAsync(HayvanFormModel model)
    {
        Dogrula(model);
        return Task.CompletedTask;
    }

    private static HayvanFormModel Form(EvcilHayvan hayvan) => new()
    {
        Id = hayvan.Id,
        Ad = hayvan.Ad,
        Tur = hayvan.Tur,
        Irk = hayvan.Irk,
        DogumTarihi = hayvan.DogumTarihi,
        Kilo = hayvan.Kilo,
        Notlar = hayvan.Notlar,
        MevcutFotograf = hayvan.FotografYolu
    };

    private static string? BosIseNull(string? deger)
        => string.IsNullOrWhiteSpace(deger) ? null : deger.Trim();
}
