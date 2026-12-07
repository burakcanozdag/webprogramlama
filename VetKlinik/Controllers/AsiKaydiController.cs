using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

[Authorize(Roles = "Uye,Admin")]
public class AsiKaydiController : Controller
{
    private readonly UygulamaDbContext _db;
    private readonly ErisimServisi _erisim;

    public AsiKaydiController(UygulamaDbContext db, ErisimServisi erisim)
    {
        _db = db;
        _erisim = erisim;
    }

    public async Task<IActionResult> Ekle(int hayvanId)
    {
        var hayvan = await _erisim.HayvanAsync(User, hayvanId, yazma: true);
        if (hayvan == null)
            return NotFound();
        return View("Form", new AsiFormModel { EvcilHayvanId = hayvan.Id, HayvanAdi = hayvan.Ad });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(AsiFormModel model)
    {
        var hayvan = await _erisim.HayvanAsync(User, model.EvcilHayvanId, yazma: true);
        if (hayvan == null)
            return NotFound();
        model.HayvanAdi = hayvan.Ad;
        Dogrula(model);
        if (!ModelState.IsValid)
            return View("Form", model);

        _db.AsiKayitlari.Add(new AsiKaydi
        {
            EvcilHayvanId = hayvan.Id,
            AsiAdi = model.AsiAdi.Trim(),
            YapildigiTarih = model.YapildigiTarih,
            SonrakiDozTarihi = model.SonrakiDozTarihi,
            Not = Bos(model.Not)
        });
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Aşı kaydı eklendi.";
        return RedirectToAction("Detay", "EvcilHayvan", new { id = hayvan.Id });
    }

    public async Task<IActionResult> Duzenle(int id)
    {
        var asi = await KayitAsync(id);
        if (asi == null)
            return NotFound();
        return View("Form", Form(asi));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, AsiFormModel model)
    {
        var asi = await KayitAsync(id);
        if (asi == null)
            return NotFound();

        model.EvcilHayvanId = asi.EvcilHayvanId;
        model.HayvanAdi = asi.EvcilHayvan.Ad;
        Dogrula(model);
        if (!ModelState.IsValid)
            return View("Form", model);

        asi.AsiAdi = model.AsiAdi.Trim();
        asi.YapildigiTarih = model.YapildigiTarih;
        asi.SonrakiDozTarihi = model.SonrakiDozTarihi;
        asi.Not = Bos(model.Not);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Aşı kaydı güncellendi.";
        return RedirectToAction("Detay", "EvcilHayvan", new { id = asi.EvcilHayvanId });
    }

    public async Task<IActionResult> Sil(int id)
    {
        var asi = await KayitAsync(id);
        if (asi == null)
            return NotFound();
        return View(asi);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var asi = await KayitAsync(id);
        if (asi == null)
            return NotFound();
        var hayvanId = asi.EvcilHayvanId;
        _db.AsiKayitlari.Remove(asi);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Aşı kaydı silindi.";
        return RedirectToAction("Detay", "EvcilHayvan", new { id = hayvanId });
    }

    private async Task<AsiKaydi?> KayitAsync(int id)
    {
        var asi = await _db.AsiKayitlari.Include(a => a.EvcilHayvan).FirstOrDefaultAsync(a => a.Id == id);
        if (asi == null)
            return null;
        var hayvan = await _erisim.HayvanAsync(User, asi.EvcilHayvanId, yazma: true);
        return hayvan == null ? null : asi;
    }

    private void Dogrula(AsiFormModel model)
    {
        if (model.YapildigiTarih > DateOnly.FromDateTime(DateTime.Today))
            ModelState.AddModelError(nameof(model.YapildigiTarih), "Aşı tarihi bugünden ileri olamaz.");
        if (model.SonrakiDozTarihi.HasValue && model.SonrakiDozTarihi < model.YapildigiTarih)
            ModelState.AddModelError(nameof(model.SonrakiDozTarihi), "Sonraki doz, yapıldığı tarihten önce olamaz.");
    }

    private static AsiFormModel Form(AsiKaydi asi) => new()
    {
        Id = asi.Id,
        EvcilHayvanId = asi.EvcilHayvanId,
        HayvanAdi = asi.EvcilHayvan.Ad,
        AsiAdi = asi.AsiAdi,
        YapildigiTarih = asi.YapildigiTarih,
        SonrakiDozTarihi = asi.SonrakiDozTarihi,
        Not = asi.Not
    };

    private static string? Bos(string? deger) => string.IsNullOrWhiteSpace(deger) ? null : deger.Trim();
}
