using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels;

public class ReddetModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Red gerekçesi yazın.")]
    [StringLength(500)]
    [Display(Name = "Gerekçe")]
    public string Neden { get; set; } = "";
}

public class MuayeneNotuModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Muayene notu zorunludur.")]
    [StringLength(2000)]
    [Display(Name = "Muayene notu")]
    public string Not { get; set; } = "";
}
