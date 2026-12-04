using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

[Authorize(Roles = "Admin")]
public class HizmetController : Controller
{
    private readonly UygulamaDbContext _db;

    public HizmetController(UygulamaDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var liste = await _db.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
        return View(liste);
    }

    public IActionResult Ekle() => View("Form", new HizmetFormModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(HizmetFormModel model)
    {
        if (!ModelState.IsValid)
            return View("Form", model);

        var klinikId = await _db.Klinikler.OrderBy(k => k.Id).Select(k => k.Id).FirstAsync();
        _db.Hizmetler.Add(new Hizmet
        {
            KlinikId = klinikId,
            Ad = model.Ad.Trim(),
            Aciklama = model.Aciklama?.Trim() ?? "",
            SureDakika = model.SureDakika,
            Ucret = model.Ucret,
            Aktif = model.Aktif
        });
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Hizmet eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Duzenle(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet == null)
            return NotFound();
        return View("Form", new HizmetFormModel
        {
            Id = hizmet.Id,
            Ad = hizmet.Ad,
            Aciklama = hizmet.Aciklama,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            Aktif = hizmet.Aktif
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, HizmetFormModel model)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet == null)
            return NotFound();
        if (!ModelState.IsValid)
            return View("Form", model);

        hizmet.Ad = model.Ad.Trim();
        hizmet.Aciklama = model.Aciklama?.Trim() ?? "";
        hizmet.SureDakika = model.SureDakika;
        hizmet.Ucret = model.Ucret;
        hizmet.Aktif = model.Aktif;
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Hizmet güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Sil(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet == null)
            return NotFound();
        ViewData["RandevuVar"] = await _db.Randevular.AnyAsync(r => r.HizmetId == id);
        return View(hizmet);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet == null)
            return NotFound();
        if (await _db.Randevular.AnyAsync(r => r.HizmetId == id))
        {
            TempData["Hata"] = "Randevusu olan hizmet silinemez. Pasif yapabilirsiniz.";
            return RedirectToAction(nameof(Index));
        }

        var baglar = _db.VeterinerHizmetler.Where(b => b.HizmetId == id);
        _db.VeterinerHizmetler.RemoveRange(baglar);
        _db.Hizmetler.Remove(hizmet);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Hizmet silindi.";
        return RedirectToAction(nameof(Index));
    }
}
