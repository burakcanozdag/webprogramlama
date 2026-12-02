namespace VetKlinik.Models;

public class Klinik
{
    public int Id { get; set; }
    public string Ad { get; set; } = "";
    public string Adres { get; set; } = "";
    public string Telefon { get; set; } = "";
    public string Eposta { get; set; } = "";
    public string Aciklama { get; set; } = "";

    public ICollection<KlinikCalismaSaati> CalismaSaatleri { get; set; } = new List<KlinikCalismaSaati>();
    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
    public ICollection<VeterinerHekim> Hekimler { get; set; } = new List<VeterinerHekim>();
}

public class KlinikCalismaSaati
{
    public int Id { get; set; }
    public int KlinikId { get; set; }
    public Klinik Klinik { get; set; } = null!;
    public DayOfWeek Gun { get; set; }
    public bool Kapali { get; set; }
    public TimeOnly Baslangic { get; set; }
    public TimeOnly Bitis { get; set; }
}

public class Hizmet
{
    public int Id { get; set; }
    public int KlinikId { get; set; }
    public Klinik Klinik { get; set; } = null!;
    public string Ad { get; set; } = "";
    public string Aciklama { get; set; } = "";
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
    public bool Aktif { get; set; } = true;

    public ICollection<VeterinerHizmet> Hekimler { get; set; } = new List<VeterinerHizmet>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}

public class VeterinerHekim
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public UygulamaKullanicisi Kullanici { get; set; } = null!;
    public int KlinikId { get; set; }
    public Klinik Klinik { get; set; } = null!;
    public string AdSoyad { get; set; } = "";
    public string Telefon { get; set; } = "";
    public bool Aktif { get; set; } = true;

    public ICollection<VeterinerUzmanlik> Uzmanliklar { get; set; } = new List<VeterinerUzmanlik>();
    public ICollection<VeterinerHizmet> HizmetBaglari { get; set; } = new List<VeterinerHizmet>();
    public ICollection<VeterinerMusaitlik> Musaitlikler { get; set; } = new List<VeterinerMusaitlik>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}

public class VeterinerUzmanlik
{
    public int VeterinerHekimId { get; set; }
    public VeterinerHekim VeterinerHekim { get; set; } = null!;
    public UzmanlikAlani Uzmanlik { get; set; }
}

public class VeterinerHizmet
{
    public int VeterinerHekimId { get; set; }
    public VeterinerHekim VeterinerHekim { get; set; } = null!;
    public int HizmetId { get; set; }
    public Hizmet Hizmet { get; set; } = null!;
}

public class VeterinerMusaitlik
{
    public int Id { get; set; }
    public int VeterinerHekimId { get; set; }
    public VeterinerHekim VeterinerHekim { get; set; } = null!;
    public DayOfWeek Gun { get; set; }
    public bool Kapali { get; set; }
    public TimeOnly Baslangic { get; set; }
    public TimeOnly Bitis { get; set; }
}

public class EvcilHayvan
{
    public int Id { get; set; }
    public string SahipId { get; set; } = "";
    public UygulamaKullanicisi Sahip { get; set; } = null!;
    public string Ad { get; set; } = "";
    public string Tur { get; set; } = "";
    public string Irk { get; set; } = "";
    public DateOnly DogumTarihi { get; set; }
    public decimal Kilo { get; set; }
    public string? FotografYolu { get; set; }
    public string? Notlar { get; set; }

    public ICollection<AsiKaydi> Asilar { get; set; } = new List<AsiKaydi>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}

public class AsiKaydi
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan EvcilHayvan { get; set; } = null!;
    public string AsiAdi { get; set; } = "";
    public DateOnly YapildigiTarih { get; set; }
    public DateOnly? SonrakiDozTarihi { get; set; }
    public string? Not { get; set; }
}

public class Randevu
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan EvcilHayvan { get; set; } = null!;
    public int HizmetId { get; set; }
    public Hizmet Hizmet { get; set; } = null!;
    public int VeterinerHekimId { get; set; }
    public VeterinerHekim VeterinerHekim { get; set; } = null!;
    public DateTime Baslangic { get; set; }
    public DateTime Bitis { get; set; }
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;
    public string? RedNedeni { get; set; }
    public string? MuayeneNotu { get; set; }
    public DateTime Olusturma { get; set; }
}

public class McpAnahtari
{
    public int Id { get; set; }
    public string KullaniciId { get; set; } = "";
    public UygulamaKullanicisi Kullanici { get; set; } = null!;
    public string AnahtarHash { get; set; } = "";
    public string OnEk { get; set; } = "";
    public DateTime Olusturma { get; set; }
}
