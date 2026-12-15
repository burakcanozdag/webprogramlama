using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

public class McpAnahtarServisi
{
    private readonly UygulamaDbContext _db;

    public McpAnahtarServisi(UygulamaDbContext db)
    {
        _db = db;
    }

    public static string Hashle(string anahtar)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(anahtar));
        return Convert.ToHexString(bytes);
    }

    public async Task<McpAnahtari?> KayitAsync(string kullaniciId)
        => await _db.McpAnahtarlari.FirstOrDefaultAsync(a => a.KullaniciId == kullaniciId);

    public async Task<string> YenileAsync(string kullaniciId)
    {
        var anahtar = "vet_" + Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        var kayit = await _db.McpAnahtarlari.FirstOrDefaultAsync(a => a.KullaniciId == kullaniciId);
        if (kayit == null)
        {
            kayit = new McpAnahtari { KullaniciId = kullaniciId };
            _db.McpAnahtarlari.Add(kayit);
        }

        kayit.AnahtarHash = Hashle(anahtar);
        kayit.OnEk = anahtar[..8];
        kayit.Olusturma = Zaman.Simdi();
        await _db.SaveChangesAsync();
        return anahtar;
    }
}
