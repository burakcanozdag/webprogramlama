using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VetKlinik.Models;

namespace VetKlinik.Data;

public class UygulamaClaimleri : UserClaimsPrincipalFactory<UygulamaKullanicisi, IdentityRole>
{
    public UygulamaClaimleri(
        UserManager<UygulamaKullanicisi> userManager,
        RoleManager<IdentityRole> roleManager,
        IOptions<IdentityOptions> options)
        : base(userManager, roleManager, options)
    {
    }

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(UygulamaKullanicisi user)
    {
        var kimlik = await base.GenerateClaimsAsync(user);
        kimlik.AddClaim(new Claim("AdSoyad", user.AdSoyad));
        return kimlik;
    }
}
