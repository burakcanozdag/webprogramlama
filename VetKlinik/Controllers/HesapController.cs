using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

public class HesapController : Controller
{
    private readonly UserManager<UygulamaKullanicisi> _kullanicilar;
    private readonly SignInManager<UygulamaKullanicisi> _giris;
    private readonly McpAnahtarServisi _anahtarlar;

    public HesapController(
        UserManager<UygulamaKullanicisi> kullanicilar,
        SignInManager<UygulamaKullanicisi> giris,
        McpAnahtarServisi anahtarlar)
    {
        _kullanicilar = kullanicilar;
        _giris = giris;
        _anahtarlar = anahtarlar;
    }

    [HttpGet]
    public IActionResult Giris(string? donus)
    {
        ViewData["Donus"] = donus;
        return View(new GirisModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisModel model, string? donus)
    {
        ViewData["Donus"] = donus;
        if (!ModelState.IsValid)
            return View(model);

        var kullanici = await _kullanicilar.FindByEmailAsync(model.Eposta);
        if (kullanici == null || !await _kullanicilar.CheckPasswordAsync(kullanici, model.Sifre))
        {
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
            return View(model);
        }

        await _giris.SignInAsync(kullanici, model.BeniHatirla);
        if (!string.IsNullOrEmpty(donus) && Url.IsLocalUrl(donus))
            return Redirect(donus);
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Kayit() => View(new KayitModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var kullanici = new UygulamaKullanicisi
        {
            UserName = model.Eposta,
            Email = model.Eposta,
            AdSoyad = model.AdSoyad.Trim(),
            EmailConfirmed = true
        };
        var sonuc = await _kullanicilar.CreateAsync(kullanici, model.Sifre);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError(string.Empty, hata.Description);
            return View(model);
        }

        await _kullanicilar.AddToRoleAsync(kullanici, "Uye");
        await _giris.SignInAsync(kullanici, isPersistent: false);
        return RedirectToAction("Index", "Home");
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await _giris.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult ErisimYok() => View();

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> McpAnahtar()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var kayit = await _anahtarlar.KayitAsync(id);
        return View(new McpSayfaModel
        {
            OnEk = kayit?.OnEk,
            Olusturma = kayit?.Olusturma,
            YeniAnahtar = TempData["YeniAnahtar"] as string,
            UcunAdresi = $"{Request.Scheme}://{Request.Host}/mcp"
        });
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> McpAnahtarYenile()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        TempData["YeniAnahtar"] = await _anahtarlar.YenileAsync(id);
        TempData["Basari"] = "Yeni MCP anahtarı oluşturuldu. Bu ekrandan çıkınca bir daha gösterilmez.";
        return RedirectToAction(nameof(McpAnahtar));
    }
}
