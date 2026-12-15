using System.ComponentModel;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VetKlinik.Data;
using VetKlinik.Services;

namespace VetKlinik.Mcp;

[McpServerToolType]
public class KlinikAraclari
{
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly UygulamaDbContext _db;
    private readonly RandevuServisi _randevu;
    private readonly ErisimServisi _erisim;
    private readonly IHttpContextAccessor _http;

    public KlinikAraclari(
        UygulamaDbContext db,
        RandevuServisi randevu,
        ErisimServisi erisim,
        IHttpContextAccessor http)
    {
        _db = db;
        _randevu = randevu;
        _erisim = erisim;
        _http = http;
    }

    [McpServerTool(Name = "hizmetleri_listele", ReadOnly = true), Description("Kliniğin aktif hizmetlerini kimlik, süre ve ücretle listeler.")]
    public async Task<string> HizmetleriListele()
    {
        var hizmetler = await _db.Hizmetler
            .Where(h => h.Aktif)
            .OrderBy(h => h.Ad)
            .Select(h => new { id = h.Id, ad = h.Ad, sureDakika = h.SureDakika, ucret = h.Ucret })
            .ToListAsync();
        return Yaz(hizmetler);
    }

    [McpServerTool(Name = "uygun_saatler", ReadOnly = true), Description("Seçilen hizmet ve günde boş olan hekimleri ve saatleri listeler.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmet kimliği")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd")] string tarih)
    {
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
            return Yaz(new { basarili = false, mesaj = "tarih yyyy-MM-dd biçiminde olmalı." });

        var (hata, hekimler) = await _randevu.UygunHekimlerAsync(hizmetId, gun);
        if (hata != null)
            return Yaz(new { basarili = false, mesaj = hata });

        return Yaz(new { basarili = true, tarih = gun.ToString("yyyy-MM-dd"), hekimler });
    }

    [McpServerTool(Name = "asi_takvimi", ReadOnly = true), Description("Oturumdaki kullanıcının, adı verilen evcil hayvanının geçmiş ve yaklaşan aşılarını döner.")]
    public async Task<string> AsiTakvimi(
        [Description("Evcil hayvanın adı, örneğin Pamuk")] string hayvanAdi)
    {
        var kullanici = _http.HttpContext?.User;
        if (kullanici?.Identity?.IsAuthenticated != true)
            return Yaz(new { basarili = false, mesaj = "Yetkisiz." });
        if (string.IsNullOrWhiteSpace(hayvanAdi))
            return Yaz(new { basarili = false, mesaj = "Hayvan adı gerekli." });

        var liste = await _erisim.AsiTakvimiAdaGoreAsync(kullanici, hayvanAdi);
        if (liste.Count == 0)
            return Yaz(new { basarili = false, mesaj = "Bu hesapta bu isimde bir hayvan yok." });

        return Yaz(new { basarili = true, hesap = kullanici.FindFirst("AdSoyad")?.Value, hayvanlar = liste });
    }

    [McpServerTool(Name = "randevu_olustur", ReadOnly = false), Description("Hayvan sahibi için Bekliyor durumunda randevu oluşturur. Çakışma varsa nedenini yazar.")]
    public async Task<string> RandevuOlustur(
        [Description("Evcil hayvan kimliği")] int hayvanId,
        [Description("Hizmet kimliği")] int hizmetId,
        [Description("Veteriner hekim kimliği")] int veterinerId,
        [Description("Başlangıç, yyyy-MM-dd HH:mm")] string tarihSaat)
    {
        var kullanici = _http.HttpContext?.User;
        if (kullanici?.Identity?.IsAuthenticated != true)
            return Yaz(new { basarili = false, mesaj = "Yetkisiz." });

        if (!DateTime.TryParseExact(
                tarihSaat.Trim(),
                ["yyyy-MM-dd HH:mm", "yyyy-MM-ddTHH:mm"],
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var baslangic))
        {
            return Yaz(new { basarili = false, mesaj = "tarihSaat yyyy-MM-dd HH:mm biçiminde olmalı." });
        }

        var sonuc = await _randevu.OlusturAsync(kullanici, hayvanId, hizmetId, veterinerId, baslangic);
        if (!sonuc.Basarili)
            return Yaz(new { basarili = false, mesaj = sonuc.Mesaj });

        var dto = await _randevu.DtoAsync(sonuc.Id!.Value);
        return Yaz(new { basarili = true, mesaj = sonuc.Mesaj, randevu = dto });
    }

    private static string Yaz(object veri) => JsonSerializer.Serialize(veri, Json);
}
