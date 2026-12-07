using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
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
}
