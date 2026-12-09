using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Services;

// Randevu kuralları yalnızca bu sınıfta. MVC, REST API ve MCP araçları burayı çağırır.
public class RandevuServisi
{
    private readonly UygulamaDbContext _db;

    public RandevuServisi(UygulamaDbContext db)
    {
        _db = db;
    }

    public IQueryable<Randevu> Gorunen(ClaimsPrincipal kullanici)
    {
        var sorgu = _db.Randevular
            .Include(r => r.EvcilHayvan).ThenInclude(h => h.Sahip)
            .Include(r => r.Hizmet)
            .Include(r => r.VeterinerHekim);

        if (kullanici.IsInRole("Admin"))
            return sorgu;

        var uid = ErisimServisi.KullaniciId(kullanici);
        if (kullanici.IsInRole("Veteriner"))
            return sorgu.Where(r => r.VeterinerHekim.UserId == uid);

        return sorgu.Where(r => r.EvcilHayvan.SahipId == uid);
    }

    public async Task<Randevu?> GetirAsync(ClaimsPrincipal kullanici, int id)
        => await Gorunen(kullanici).FirstOrDefaultAsync(r => r.Id == id);

    public async Task<RandevuDto?> DtoAsync(int id)
    {
        var randevu = await _db.Randevular
            .Include(r => r.Hizmet)
            .Include(r => r.VeterinerHekim)
            .Include(r => r.EvcilHayvan).ThenInclude(h => h.Sahip)
            .FirstOrDefaultAsync(r => r.Id == id);
        return randevu == null ? null : Harita(randevu);
    }

    public static RandevuDto Harita(Randevu r) => new(
        r.Id,
        r.Hizmet.Ad,
        r.SureDakika,
        r.Ucret,
        r.VeterinerHekim.AdSoyad,
        r.EvcilHayvan.Ad,
        r.EvcilHayvan.Sahip.AdSoyad,
        r.Baslangic,
        r.Bitis,
        DurumGorunumu.Yazi(r.Durum),
        r.MuayeneNotu,
        r.RedNedeni);

    public async Task<(string? Hata, List<UygunHekimDto> Hekimler)> UygunHekimlerAsync(int hizmetId, DateOnly tarih)
    {
        var hizmet = await _db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId && h.Aktif);
        if (hizmet == null)
            return ("Hizmet bulunamadı.", []);

        var klinikSaati = await _db.KlinikCalismaSaatleri.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Gun == tarih.DayOfWeek);
        if (klinikSaati == null || klinikSaati.Kapali)
            return (null, []);

        var hekimler = await _db.VeterinerHekimler
            .AsNoTracking()
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Musaitlikler)
            .Where(v => v.Aktif && v.HizmetBaglari.Any(b => b.HizmetId == hizmetId))
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();

        var vetIdler = hekimler.Select(v => v.Id).ToList();
        var gunBas = tarih.ToDateTime(TimeOnly.MinValue);
        var gunBit = tarih.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var randevular = await _db.Randevular.AsNoTracking()
            .Where(r => vetIdler.Contains(r.VeterinerHekimId)
                && r.Baslangic < gunBit
                && r.Bitis > gunBas
                && r.Durum != RandevuDurumu.Reddedildi
                && r.Durum != RandevuDurumu.Iptal)
            .ToListAsync();

        var simdi = Zaman.Simdi();
        var sonuc = new List<UygunHekimDto>();
        foreach (var hekim in hekimler)
        {
            var musait = hekim.Musaitlikler.FirstOrDefault(m => m.Gun == tarih.DayOfWeek && !m.Kapali);
            if (musait == null)
                continue;

            var kesisim = SaatAraligi.Kesisim(klinikSaati.Baslangic, klinikSaati.Bitis, musait.Baslangic, musait.Bitis);
            if (kesisim == null)
                continue;

            var saatler = new List<string>();
            foreach (var slot in SaatAraligi.Slotlar(kesisim.Value.Bas, kesisim.Value.Bit, hizmet.SureDakika))
            {
                var bas = tarih.ToDateTime(slot);
                var bit = bas.AddMinutes(hizmet.SureDakika);
                if (bas <= simdi)
                    continue;
                var dolu = randevular.Any(r => r.VeterinerHekimId == hekim.Id && bas < r.Bitis && r.Baslangic < bit);
                if (!dolu)
                    saatler.Add(slot.ToString("HH:mm"));
            }

            if (saatler.Count == 0)
                continue;

            sonuc.Add(new UygunHekimDto(
                hekim.Id,
                hekim.AdSoyad,
                string.Join(", ", hekim.Uzmanliklar.Select(u => UzmanlikYazisi.Yaz(u.Uzmanlik))),
                saatler));
        }

        return (null, sonuc);
    }

    public async Task<string?> UygunsuzlukNedeniAsync(int hizmetId, int veterinerId, DateTime baslangic)
    {
        var hizmet = await _db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet == null || !hizmet.Aktif)
            return "Hizmet bulunamadı veya artık verilmiyor.";

        var hekim = await _db.VeterinerHekimler
            .AsNoTracking()
            .Include(v => v.Musaitlikler)
            .Include(v => v.HizmetBaglari)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (hekim == null || !hekim.Aktif)
            return "Hekim bulunamadı veya randevu kabul etmiyor.";
        if (hekim.HizmetBaglari.All(b => b.HizmetId != hizmetId))
            return "Bu hekim seçilen hizmeti vermiyor.";

        if (baslangic <= Zaman.Simdi())
            return "Geçmiş bir saate randevu alınamaz.";

        var tarih = DateOnly.FromDateTime(baslangic);

        var klinikSaati = await _db.KlinikCalismaSaatleri.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Gun == tarih.DayOfWeek);
        if (klinikSaati == null || klinikSaati.Kapali)
            return "Klinik bu gün kapalı.";

        var musait = hekim.Musaitlikler.FirstOrDefault(m => m.Gun == tarih.DayOfWeek && !m.Kapali);
        if (musait == null)
            return "Hekim bu gün çalışmıyor.";

        var kesisim = SaatAraligi.Kesisim(klinikSaati.Baslangic, klinikSaati.Bitis, musait.Baslangic, musait.Bitis);
        if (kesisim == null)
            return "Hekimin saati klinik çalışma saatiyle çakışmıyor.";

        var slotBas = TimeOnly.FromDateTime(baslangic);
        var slotBit = slotBas.AddMinutes(hizmet.SureDakika);
        if (slotBit <= slotBas || slotBas < kesisim.Value.Bas || slotBit > kesisim.Value.Bit)
            return "Seçilen saat, hizmet süresiyle birlikte hekimin çalışma aralığına sığmıyor.";

        var fark = (baslangic - tarih.ToDateTime(kesisim.Value.Bas)).TotalMinutes;
        if (fark < 0 || Math.Abs(fark % hizmet.SureDakika) > 0.001)
            return "Seçilen saat, hizmet süresine göre açılmış dilimlerden biri değil.";

        var bitis = baslangic.AddMinutes(hizmet.SureDakika);
        var dolu = await _db.Randevular.AnyAsync(r =>
            r.VeterinerHekimId == veterinerId
            && r.Durum != RandevuDurumu.Reddedildi
            && r.Durum != RandevuDurumu.Iptal
            && r.Baslangic < bitis
            && baslangic < r.Bitis);
        if (dolu)
            return "Bu saat, hizmet süresi kadar yer kaplayan başka bir randevu ile çakışıyor.";

        return null;
    }

    public async Task<IslemSonucu> OlusturAsync(
        ClaimsPrincipal kullanici,
        int hayvanId,
        int hizmetId,
        int veterinerId,
        DateTime baslangic)
    {
        if (!kullanici.IsInRole("Uye"))
            return IslemSonucu.Hata("Randevuyu yalnızca hayvan sahibi oluşturabilir.");

        var uid = ErisimServisi.KullaniciId(kullanici);
        var hayvan = await _db.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == hayvanId);
        if (hayvan == null || hayvan.SahipId != uid)
            return IslemSonucu.Hata("Hayvan bulunamadı.");

        await using var tx = await _db.Database.BeginTransactionAsync();
        var neden = await UygunsuzlukNedeniAsync(hizmetId, veterinerId, baslangic);
        if (neden != null)
            return IslemSonucu.Hata(neden);

        var hizmet = await _db.Hizmetler.FirstAsync(h => h.Id == hizmetId);
        var randevu = new Randevu
        {
            EvcilHayvanId = hayvanId,
            HizmetId = hizmetId,
            VeterinerHekimId = veterinerId,
            Baslangic = baslangic,
            Bitis = baslangic.AddMinutes(hizmet.SureDakika),
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor,
            Olusturma = Zaman.Simdi()
        };
        _db.Randevular.Add(randevu);
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return IslemSonucu.Tamam("Randevu oluşturuldu ve onay bekliyor.", randevu.Id);
    }

    public async Task<IslemSonucu> OnaylaAsync(ClaimsPrincipal kullanici, int id)
    {
        var (randevu, hata) = await YetkiliAsync(kullanici, id, veterinerIslemi: true);
        if (randevu == null)
            return IslemSonucu.Hata(hata!);
        if (randevu.Durum != RandevuDurumu.Bekliyor)
            return IslemSonucu.Hata("Yalnızca bekleyen randevu onaylanır.");

        randevu.Durum = RandevuDurumu.Onaylandi;
        randevu.RedNedeni = null;
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam("Randevu onaylandı.");
    }

    public async Task<IslemSonucu> ReddetAsync(ClaimsPrincipal kullanici, int id, string neden)
    {
        if (string.IsNullOrWhiteSpace(neden))
            return IslemSonucu.Hata("Red gerekçesi yazın.");

        var (randevu, hata) = await YetkiliAsync(kullanici, id, veterinerIslemi: true);
        if (randevu == null)
            return IslemSonucu.Hata(hata!);
        if (randevu.Durum is not (RandevuDurumu.Bekliyor or RandevuDurumu.Onaylandi))
            return IslemSonucu.Hata("Bu randevu reddedilemez.");

        randevu.Durum = RandevuDurumu.Reddedildi;
        randevu.RedNedeni = neden.Trim();
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam("Randevu reddedildi.");
    }

    public async Task<IslemSonucu> TamamlaAsync(ClaimsPrincipal kullanici, int id, string not)
    {
        if (string.IsNullOrWhiteSpace(not))
            return IslemSonucu.Hata("Muayene notu zorunludur.");

        var (randevu, hata) = await YetkiliAsync(kullanici, id, veterinerIslemi: true);
        if (randevu == null)
            return IslemSonucu.Hata(hata!);
        if (randevu.Durum is not (RandevuDurumu.Onaylandi or RandevuDurumu.Tamamlandi))
            return IslemSonucu.Hata("Muayene notu, onaylı veya tamamlanmış randevuya yazılır.");

        randevu.Durum = RandevuDurumu.Tamamlandi;
        randevu.MuayeneNotu = not.Trim();
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam("Muayene notu kaydedildi.");
    }

    public async Task<IslemSonucu> IptalAsync(ClaimsPrincipal kullanici, int id)
    {
        var (randevu, hata) = await YetkiliAsync(kullanici, id, veterinerIslemi: false);
        if (randevu == null)
            return IslemSonucu.Hata(hata!);
        if (randevu.Durum is not (RandevuDurumu.Bekliyor or RandevuDurumu.Onaylandi))
            return IslemSonucu.Hata("Bu randevu iptal edilemez.");
        if (randevu.Baslangic <= Zaman.Simdi())
            return IslemSonucu.Hata("Başlamış randevu iptal edilemez.");

        randevu.Durum = RandevuDurumu.Iptal;
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam("Randevu iptal edildi.");
    }

    public async Task<IslemSonucu> SilAsync(ClaimsPrincipal kullanici, int id)
    {
        if (!kullanici.IsInRole("Admin"))
            return IslemSonucu.Hata("Randevu bulunamadı.");

        var randevu = await _db.Randevular.FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null)
            return IslemSonucu.Hata("Randevu bulunamadı.");

        _db.Randevular.Remove(randevu);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam("Randevu silindi.");
    }

    public async Task<List<HizmetCiroDto>> HizmetCiroAsync(DateOnly? baslangic, DateOnly? bitis)
    {
        var sorgu = _db.Randevular.Where(r =>
            r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi);

        if (baslangic.HasValue)
        {
            var bas = baslangic.Value.ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.Baslangic >= bas);
        }

        if (bitis.HasValue)
        {
            var bit = bitis.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.Baslangic < bit);
        }

        return await (
            from r in sorgu
            join h in _db.Hizmetler on r.HizmetId equals h.Id
            group r by new { h.Id, h.Ad } into g
            orderby g.Sum(x => x.Ucret) descending
            select new HizmetCiroDto(g.Key.Id, g.Key.Ad, g.Count(), g.Sum(x => x.Ucret))
        ).ToListAsync();
    }

    private async Task<(Randevu? Randevu, string? Hata)> YetkiliAsync(
        ClaimsPrincipal kullanici,
        int id,
        bool veterinerIslemi)
    {
        var randevu = await _db.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.VeterinerHekim)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null)
            return (null, "Randevu bulunamadı.");

        if (kullanici.IsInRole("Admin"))
            return (randevu, null);

        var uid = ErisimServisi.KullaniciId(kullanici);
        if (veterinerIslemi && kullanici.IsInRole("Veteriner") && randevu.VeterinerHekim.UserId == uid)
            return (randevu, null);

        if (!veterinerIslemi && randevu.EvcilHayvan.SahipId == uid)
            return (randevu, null);

        return (null, "Randevu bulunamadı.");
    }
}
