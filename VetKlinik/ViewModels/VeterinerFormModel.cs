using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using VetKlinik.Models;

namespace VetKlinik.ViewModels;

public class VeterinerFormModel
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(120)]
    [Display(Name = "Ad soyad")]
    public string AdSoyad { get; set; } = "";

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta yazın.")]
    [Display(Name = "E-posta")]
    public string Eposta { get; set; } = "";

    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalı.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string? Sifre { get; set; }

    [StringLength(30)]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    [Display(Name = "Aktif")]
    public bool Aktif { get; set; } = true;

    public List<UzmanlikAlani> Uzmanliklar { get; set; } = [];
    public List<int> HizmetIdleri { get; set; } = [];
    public List<CalismaSatiri> Gunler { get; set; } = [];

    [BindNever]
    public List<Hizmet> HizmetSecenekleri { get; set; } = [];
}
