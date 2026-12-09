using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.ViewModels;

public class RandevuOlusturModel
{
    [Required(ErrorMessage = "Evcil hayvan seçin.")]
    [Display(Name = "Evcil hayvan")]
    public int? HayvanId { get; set; }

    [Required(ErrorMessage = "Hizmet seçin.")]
    [Display(Name = "Hizmet")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "Tarih seçin.")]
    [Display(Name = "Tarih")]
    public DateOnly? Tarih { get; set; }

    public string? Secim { get; set; }

    [BindNever]
    public List<EvcilHayvan> Hayvanlar { get; set; } = [];

    [BindNever]
    public List<Hizmet> Hizmetler { get; set; } = [];

    [BindNever]
    public List<UygunHekimDto> Uygunlar { get; set; } = [];

    [BindNever]
    public string? SaatHatasi { get; set; }
}
