using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

[Authorize(Roles = "Admin")]
public class VeterinerYonetimController : Controller
{
    private readonly UygulamaDbContext _db;
    private readonly UserManager<UygulamaKullanicisi> _users;

    public VeterinerYonetimController(UygulamaDbContext db, UserManager<UygulamaKullanicisi> users)
    {
        _db = db;
        _users = users;
    }

    public async Task<IActionResult> Index()
    {
        var liste = await _db.VeterinerHekimler
            .Include(v => v.Kullanici)
            .Include(v => v.Uzmanliklar)
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();
        return View(liste);
    }

    public async Task<IActionResult> Ekle()
    {
        var model = new VeterinerFormModel { Gunler = BosGunler() };
        await SecenekleriDoldur(model);
        return View("Form", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(VeterinerFormModel model)
    {
        await SecenekleriDoldur(model);
        if (string.IsNullOrWhiteSpace(model.Sifre))
            ModelState.AddModelError(nameof(model.Sifre), "Şifre zorunludur.");
        Dogrula(model);
        if (!ModelState.IsValid)
            return View("Form", model);

        await using var tx = await _db.Database.BeginTransactionAsync();
        var kullanici = new UygulamaKullanicisi
        {
            UserName = model.Eposta.Trim(),
            Email = model.Eposta.Trim(),
            EmailConfirmed = true,
            AdSoyad = model.AdSoyad.Trim()
        };
        var sonuc = await _users.CreateAsync(kullanici, model.Sifre!);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError(string.Empty, hata.Description);
            return View("Form", model);
        }

        await _users.AddToRoleAsync(kullanici, "Veteriner");
        var hekim = new VeterinerHekim
        {
            UserId = kullanici.Id,
            KlinikId = await _db.Klinikler.OrderBy(k => k.Id).Select(k => k.Id).FirstAsync(),
            AdSoyad = model.AdSoyad.Trim(),
            Telefon = model.Telefon?.Trim() ?? "",
            Aktif = model.Aktif
        };
        Bagla(hekim, model);
        _db.VeterinerHekimler.Add(hekim);
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        TempData["Basari"] = "Hekim eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Duzenle(int id)
    {
        var hekim = await DetayliAsync(id);
        if (hekim == null)
            return NotFound();
        var model = new VeterinerFormModel
        {
            Id = hekim.Id,
            AdSoyad = hekim.AdSoyad,
            Eposta = hekim.Kullanici.Email ?? "",
            Telefon = hekim.Telefon,
            Aktif = hekim.Aktif,
            Uzmanliklar = hekim.Uzmanliklar.Select(u => u.Uzmanlik).ToList(),
            HizmetIdleri = hekim.HizmetBaglari.Select(b => b.HizmetId).ToList(),
            Gunler = GunAdi.Sirali.Select(gun =>
            {
                var satir = hekim.Musaitlikler.FirstOrDefault(m => m.Gun == gun);
                return new CalismaSatiri
                {
                    Gun = gun,
                    Calisiyor = satir != null && !satir.Kapali,
                    Baslangic = satir?.Baslangic ?? new TimeOnly(9, 0),
                    Bitis = satir?.Bitis ?? new TimeOnly(17, 0)
                };
            }).ToList()
        };
        await SecenekleriDoldur(model);
        return View("Form", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, VeterinerFormModel model)
    {
        var hekim = await DetayliAsync(id);
        if (hekim == null)
            return NotFound();
        await SecenekleriDoldur(model);
        Dogrula(model);
        if (!ModelState.IsValid)
            return View("Form", model);

        var eposta = model.Eposta.Trim();
        if (!string.Equals(hekim.Kullanici.Email, eposta, StringComparison.OrdinalIgnoreCase))
        {
            var mail = await _users.SetEmailAsync(hekim.Kullanici, eposta);
            var ad = await _users.SetUserNameAsync(hekim.Kullanici, eposta);
            if (!mail.Succeeded || !ad.Succeeded)
            {
                foreach (var hata in mail.Errors.Concat(ad.Errors))
                    ModelState.AddModelError(string.Empty, hata.Description);
                return View("Form", model);
            }
        }

        if (!string.IsNullOrWhiteSpace(model.Sifre))
        {
            var token = await _users.GeneratePasswordResetTokenAsync(hekim.Kullanici);
            var sifre = await _users.ResetPasswordAsync(hekim.Kullanici, token, model.Sifre);
            if (!sifre.Succeeded)
            {
                foreach (var hata in sifre.Errors)
                    ModelState.AddModelError(nameof(model.Sifre), hata.Description);
                return View("Form", model);
            }
        }

        hekim.AdSoyad = model.AdSoyad.Trim();
        hekim.Kullanici.AdSoyad = hekim.AdSoyad;
        hekim.Telefon = model.Telefon?.Trim() ?? "";
        hekim.Aktif = model.Aktif;
        hekim.Uzmanliklar.Clear();
        hekim.HizmetBaglari.Clear();
        hekim.Musaitlikler.Clear();
        Bagla(hekim, model);
        await _db.SaveChangesAsync();
        TempData["Basari"] = "Hekim güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Sil(int id)
    {
        var hekim = await _db.VeterinerHekimler.FirstOrDefaultAsync(v => v.Id == id);
        if (hekim == null)
            return NotFound();
        ViewData["RandevuVar"] = await _db.Randevular.AnyAsync(r => r.VeterinerHekimId == id);
        return View(hekim);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var hekim = await _db.VeterinerHekimler.Include(v => v.Kullanici).FirstOrDefaultAsync(v => v.Id == id);
        if (hekim == null)
            return NotFound();
        if (await _db.Randevular.AnyAsync(r => r.VeterinerHekimId == id))
        {
            TempData["Hata"] = "Randevusu olan hekim silinemez. Hesabı pasif yapabilirsiniz.";
            return RedirectToAction(nameof(Index));
        }

        var kullanici = hekim.Kullanici;
        _db.VeterinerHekimler.Remove(hekim);
        await _db.SaveChangesAsync();
        await _users.DeleteAsync(kullanici);
        TempData["Basari"] = "Hekim silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<VeterinerHekim?> DetayliAsync(int id)
        => await _db.VeterinerHekimler
            .Include(v => v.Kullanici)
            .Include(v => v.Uzmanliklar)
            .Include(v => v.HizmetBaglari)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == id);

    private async Task SecenekleriDoldur(VeterinerFormModel model)
    {
        model.HizmetSecenekleri = await _db.Hizmetler.AsNoTracking().Where(h => h.Aktif).OrderBy(h => h.Ad).ToListAsync();
        if (model.Gunler.Count == 0)
            model.Gunler = BosGunler();
    }

    private void Dogrula(VeterinerFormModel model)
    {
        if (model.Uzmanliklar.Count == 0)
            ModelState.AddModelError(nameof(model.Uzmanliklar), "En az bir uzmanlık seçin.");
        if (model.HizmetIdleri.Count == 0)
            ModelState.AddModelError(nameof(model.HizmetIdleri), "En az bir hizmet seçin.");
        if (!model.Gunler.Any(g => g.Calisiyor))
            ModelState.AddModelError(string.Empty, "En az bir gün için müsaitlik tanımlayın.");
        foreach (var gun in model.Gunler.Where(g => g.Calisiyor))
        {
            if (gun.Baslangic >= gun.Bitis)
                ModelState.AddModelError(string.Empty, GunAdi.Yaz(gun.Gun) + " için başlangıç bitişten önce olmalı.");
        }
    }

    private static void Bagla(VeterinerHekim hekim, VeterinerFormModel model)
    {
        foreach (var uzmanlik in model.Uzmanliklar.Distinct())
            hekim.Uzmanliklar.Add(new VeterinerUzmanlik { Uzmanlik = uzmanlik });
        foreach (var hizmetId in model.HizmetIdleri.Distinct())
            hekim.HizmetBaglari.Add(new VeterinerHizmet { HizmetId = hizmetId });
        foreach (var gun in model.Gunler)
        {
            hekim.Musaitlikler.Add(new VeterinerMusaitlik
            {
                Gun = gun.Gun,
                Kapali = !gun.Calisiyor,
                Baslangic = gun.Baslangic,
                Bitis = gun.Bitis
            });
        }
    }

    private static List<CalismaSatiri> BosGunler()
        => GunAdi.Sirali.Select(gun => new CalismaSatiri
        {
            Gun = gun,
            Calisiyor = gun is >= DayOfWeek.Monday and <= DayOfWeek.Friday,
            Baslangic = new TimeOnly(9, 0),
            Bitis = new TimeOnly(17, 0)
        }).ToList();
}
