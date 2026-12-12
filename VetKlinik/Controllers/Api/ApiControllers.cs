using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[ApiController]
[Route("api/veterinerler")]
public class VeterinerlerApiController : ControllerBase
{
    private readonly UygulamaDbContext _db;

    public VeterinerlerApiController(UygulamaDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<List<VeterinerListeDto>>> Liste()
    {
        var hekimler = await _db.VeterinerHekimler
            .AsNoTracking()
            .Include(v => v.Uzmanliklar)
            .Include(v => v.HizmetBaglari).ThenInclude(b => b.Hizmet)
            .Include(v => v.Musaitlikler)
            .Where(v => v.Aktif)
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();

        var dto = hekimler.Select(v => new VeterinerListeDto(
            v.Id,
            v.AdSoyad,
            v.Telefon,
            v.Uzmanliklar.Select(u => UzmanlikYazisi.Yaz(u.Uzmanlik)).OrderBy(x => x).ToList(),
            v.HizmetBaglari.Where(b => b.Hizmet.Aktif).Select(b => b.Hizmet.Ad).OrderBy(x => x).ToList(),
            v.Musaitlikler
                .Where(m => !m.Kapali)
                .OrderBy(m => m.Gun)
                .Select(m => $"{GunAdi.Yaz(m.Gun)} {m.Baslangic:HH:mm}-{m.Bitis:HH:mm}")
                .ToList()
        )).ToList();

        return Ok(dto);
    }
}

[ApiController]
[Route("api/randevular")]
[Authorize]
public class RandevularApiController : ControllerBase
{
    private readonly RandevuServisi _randevu;

    public RandevularApiController(RandevuServisi randevu)
    {
        _randevu = randevu;
    }

    [HttpGet("uygun-hekimler")]
    public async Task<IActionResult> UygunHekimler(int hizmetId, string? tarih)
    {
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
            return BadRequest(new { mesaj = "tarih yyyy-MM-dd biçiminde olmalı." });

        var (hata, hekimler) = await _randevu.UygunHekimlerAsync(hizmetId, gun);
        if (hata != null)
            return NotFound(new { mesaj = hata });
        return Ok(hekimler);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Getir(int id)
    {
        var randevu = await _randevu.GetirAsync(User, id);
        if (randevu == null)
            return NotFound(new { mesaj = "Randevu bulunamadı." });
        return Ok(RandevuServisi.Harita(randevu));
    }

    [HttpPost]
    [Authorize(Roles = "Uye")]
    public async Task<IActionResult> Olustur([FromBody] RandevuOlusturIstek istek)
    {
        if (istek.HayvanId <= 0 || istek.HizmetId <= 0 || istek.VeterinerId <= 0 || istek.Baslangic == default)
            return BadRequest(new { mesaj = "hayvanId, hizmetId, veterinerId ve baslangic zorunludur." });

        var sonuc = await _randevu.OlusturAsync(User, istek.HayvanId, istek.HizmetId, istek.VeterinerId, istek.Baslangic);
        if (!sonuc.Basarili)
        {
            if (sonuc.Mesaj == "Hayvan bulunamadı.")
                return NotFound(new { mesaj = sonuc.Mesaj });
            return BadRequest(new { mesaj = sonuc.Mesaj });
        }

        var dto = await _randevu.DtoAsync(sonuc.Id!.Value);
        return Created($"/api/randevular/{sonuc.Id}", dto);
    }
}

[ApiController]
[Route("api/evcil-hayvanlar")]
[Authorize]
public class EvcilHayvanlarApiController : ControllerBase
{
    private readonly ErisimServisi _erisim;

    public EvcilHayvanlarApiController(ErisimServisi erisim)
    {
        _erisim = erisim;
    }

    [HttpGet("{id:int}/asilar")]
    public async Task<IActionResult> Asilar(int id)
    {
        var takvim = await _erisim.AsiTakvimiAsync(User, id);
        if (takvim == null)
            return NotFound(new { mesaj = "Hayvan bulunamadı." });
        return Ok(takvim);
    }
}

[ApiController]
[Route("api/raporlar")]
[Authorize(Roles = "Admin")]
public class RaporlarApiController : ControllerBase
{
    private readonly RandevuServisi _randevu;

    public RaporlarApiController(RandevuServisi randevu)
    {
        _randevu = randevu;
    }

    [HttpGet("hizmet-ciro")]
    public async Task<IActionResult> HizmetCiro(string? baslangic, string? bitis)
    {
        DateOnly? bas = null;
        DateOnly? son = null;
        if (!string.IsNullOrWhiteSpace(baslangic))
        {
            if (!DateOnly.TryParseExact(baslangic, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
                return BadRequest(new { mesaj = "baslangic yyyy-MM-dd biçiminde olmalı." });
            bas = gun;
        }
        if (!string.IsNullOrWhiteSpace(bitis))
        {
            if (!DateOnly.TryParseExact(bitis, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
                return BadRequest(new { mesaj = "bitis yyyy-MM-dd biçiminde olmalı." });
            son = gun;
        }
        if (bas.HasValue && son.HasValue && son < bas)
            return BadRequest(new { mesaj = "Bitiş tarihi başlangıçtan önce olamaz." });

        var rapor = await _randevu.HizmetCiroAsync(bas, son);
        return Ok(rapor);
    }
}
