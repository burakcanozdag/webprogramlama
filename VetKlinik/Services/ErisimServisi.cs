using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Services;

public class ErisimServisi
{
    private readonly UygulamaDbContext _db;

    public ErisimServisi(UygulamaDbContext db)
    {
        _db = db;
    }

    public static string? KullaniciId(ClaimsPrincipal kullanici)
        => kullanici.FindFirstValue(ClaimTypes.NameIdentifier);

    public IQueryable<EvcilHayvan> Hayvanlar(ClaimsPrincipal kullanici)
    {
        if (kullanici.IsInRole("Admin"))
            return _db.EvcilHayvanlar.Include(h => h.Sahip);

        var id = KullaniciId(kullanici);
        if (kullanici.IsInRole("Uye"))
            return _db.EvcilHayvanlar.Include(h => h.Sahip).Where(h => h.SahipId == id);

        return _db.EvcilHayvanlar.Where(h => false);
    }

    public async Task<EvcilHayvan?> HayvanAsync(ClaimsPrincipal kullanici, int id, bool yazma)
    {
        var hayvan = await _db.EvcilHayvanlar
            .Include(h => h.Sahip)
            .Include(h => h.Asilar)
            .FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null)
            return null;

        if (kullanici.IsInRole("Admin"))
            return hayvan;

        if (hayvan.SahipId == KullaniciId(kullanici))
            return hayvan;

        return null;
    }

    public async Task<AsiTakvimDto?> AsiTakvimiAsync(ClaimsPrincipal kullanici, int hayvanId)
    {
        var hayvan = await HayvanAsync(kullanici, hayvanId, yazma: false);
        if (hayvan == null)
            return null;

        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var gecmis = hayvan.Asilar
            .OrderByDescending(a => a.YapildigiTarih)
            .Select(a => new AsiOzetDto(a.Id, a.AsiAdi, a.YapildigiTarih, a.SonrakiDozTarihi, a.Not))
            .ToList();
        var yaklasan = hayvan.Asilar
            .Where(a => a.SonrakiDozTarihi != null && a.SonrakiDozTarihi >= bugun)
            .OrderBy(a => a.SonrakiDozTarihi)
            .Select(a => new AsiOzetDto(a.Id, a.AsiAdi, a.YapildigiTarih, a.SonrakiDozTarihi, a.Not))
            .ToList();

        return new AsiTakvimDto(hayvan.Id, hayvan.Ad, hayvan.Tur, gecmis, yaklasan);
    }

    public async Task<List<AsiTakvimDto>> AsiTakvimiAdaGoreAsync(ClaimsPrincipal kullanici, string hayvanAdi)
    {
        var ad = hayvanAdi.Trim().ToLower();
        var hayvanlar = await Hayvanlar(kullanici)
            .Include(h => h.Asilar)
            .Where(h => h.Ad.ToLower() == ad)
            .ToListAsync();

        var sonuc = new List<AsiTakvimDto>();
        foreach (var hayvan in hayvanlar)
        {
            var takvim = await AsiTakvimiAsync(kullanici, hayvan.Id);
            if (takvim != null)
                sonuc.Add(takvim);
        }
        return sonuc;
    }
}
