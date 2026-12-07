using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels;

public class HayvanFormModel
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(80)]
    [Display(Name = "Ad")]
    public string Ad { get; set; } = "";

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(40)]
    [Display(Name = "Tür")]
    public string Tur { get; set; } = "";

    [Required(ErrorMessage = "Irk zorunludur.")]
    [StringLength(80)]
    [Display(Name = "Irk")]
    public string Irk { get; set; } = "";

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [Display(Name = "Doğum tarihi")]
    public DateOnly DogumTarihi { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddYears(-1));

    [Range(0.05, 200, ErrorMessage = "Kilo 0,05 ile 200 arasında olmalı.")]
    [Display(Name = "Kilo")]
    public decimal Kilo { get; set; }

    [StringLength(1000)]
    [Display(Name = "Not")]
    public string? Notlar { get; set; }

    [Display(Name = "Fotoğrafı kaldır")]
    public bool FotografiKaldir { get; set; }

    public string? MevcutFotograf { get; set; }
}

public class AsiFormModel
{
    public int? Id { get; set; }
    public int EvcilHayvanId { get; set; }
    public string HayvanAdi { get; set; } = "";

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(80)]
    [Display(Name = "Aşı adı")]
    public string AsiAdi { get; set; } = "";

    [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
    [Display(Name = "Yapıldığı tarih")]
    public DateOnly YapildigiTarih { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Display(Name = "Sonraki doz")]
    public DateOnly? SonrakiDozTarihi { get; set; }

    [StringLength(500)]
    [Display(Name = "Not")]
    public string? Not { get; set; }
}
