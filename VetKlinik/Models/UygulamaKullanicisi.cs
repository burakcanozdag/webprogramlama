using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Models;

public class UygulamaKullanicisi : IdentityUser
{
    public string AdSoyad { get; set; } = "";
}
