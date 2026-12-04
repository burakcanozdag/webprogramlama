using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels;

public class CalismaSatiri
{
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Çalışıyor")]
    public bool Calisiyor { get; set; }

    [Display(Name = "Başlangıç")]
    public TimeOnly Baslangic { get; set; } = new(9, 0);

    [Display(Name = "Bitiş")]
    public TimeOnly Bitis { get; set; } = new(18, 0);
}

public class KlinikFormModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(120)]
    [Display(Name = "Ad")]
    public string Ad { get; set; } = "";

    [Required(ErrorMessage = "Adres zorunludur.")]
    [StringLength(250)]
    [Display(Name = "Adres")]
    public string Adres { get; set; } = "";

    [Required(ErrorMessage = "Telefon zorunludur.")]
    [StringLength(30)]
    [Display(Name = "Telefon")]
    public string Telefon { get; set; } = "";

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta yazın.")]
    [Display(Name = "E-posta")]
    public string? Eposta { get; set; }

    [Required(ErrorMessage = "Açıklama zorunludur.")]
    [StringLength(1000)]
    [Display(Name = "Açıklama")]
    public string Aciklama { get; set; } = "";

    public List<CalismaSatiri> Gunler { get; set; } = [];
}

public class HizmetFormModel
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad")]
    public string Ad { get; set; } = "";

    [StringLength(1000)]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Range(10, 240, ErrorMessage = "Süre 10 ile 240 dakika arasında olmalı.")]
    [Display(Name = "Süre (dakika)")]
    public int SureDakika { get; set; } = 30;

    [Range(0, 100000, ErrorMessage = "Ücret 0 ile 100000 arasında olmalı.")]
    [Display(Name = "Ücret")]
    public decimal Ucret { get; set; }

    [Display(Name = "Aktif")]
    public bool Aktif { get; set; } = true;
}
