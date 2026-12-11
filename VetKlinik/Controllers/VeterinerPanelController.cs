using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

[Authorize(Roles = "Veteriner,Admin")]
public class VeterinerPanelController : Controller
{
    private readonly RandevuServisi _randevu;

    public VeterinerPanelController(RandevuServisi randevu)
    {
        _randevu = randevu;
    }

    public async Task<IActionResult> Index(RandevuDurumu? durum)
    {
        var sorgu = _randevu.Gorunen(User);
        if (!User.IsInRole("Admin"))
            sorgu = sorgu.Where(r => r.VeterinerHekim.UserId == ErisimServisi.KullaniciId(User));
        if (durum.HasValue)
            sorgu = sorgu.Where(r => r.Durum == durum);

        ViewData["Durum"] = durum;
        var liste = await sorgu.OrderBy(r => r.Baslangic).ToListAsync();
        return View(liste);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id)
    {
        var sonuc = await _randevu.OnaylaAsync(User, id);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction("Detay", "Randevu", new { id });
    }

    public async Task<IActionResult> Reddet(int id)
    {
        var randevu = await _randevu.GetirAsync(User, id);
        if (randevu == null || (User.IsInRole("Veteriner") && !User.IsInRole("Admin") && randevu.VeterinerHekim.UserId != ErisimServisi.KullaniciId(User)))
            return NotFound();
        return View(new ReddetModel { Id = id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(ReddetModel model)
    {
        if (!ModelState.IsValid)
            return View(model);
        var sonuc = await _randevu.ReddetAsync(User, model.Id, model.Neden);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction("Detay", "Randevu", new { id = model.Id });
    }

    public async Task<IActionResult> Tamamla(int id)
    {
        var randevu = await _randevu.GetirAsync(User, id);
        if (randevu == null)
            return NotFound();
        return View(new MuayeneNotuModel { Id = id, Not = randevu.MuayeneNotu ?? "" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Tamamla(MuayeneNotuModel model)
    {
        if (!ModelState.IsValid)
            return View(model);
        var sonuc = await _randevu.TamamlaAsync(User, model.Id, model.Not);
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction("Detay", "Randevu", new { id = model.Id });
    }
}
