using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Mcp;

public class McpAnahtarAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly UygulamaDbContext _db;
    private readonly UserManager<UygulamaKullanicisi> _users;

    public McpAnahtarAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        UygulamaDbContext db,
        UserManager<UygulamaKullanicisi> users)
        : base(options, logger, encoder)
    {
        _db = db;
        _users = users;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var headerValues))
            return AuthenticateResult.Fail("MCP anahtarı gerekli.");

        var header = headerValues.ToString();
        const string onek = "Bearer ";
        if (!header.StartsWith(onek, StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.Fail("Authorization: Bearer <anahtar> bekleniyor.");

        var anahtar = header[onek.Length..].Trim();
        if (anahtar.Length == 0)
            return AuthenticateResult.Fail("Anahtar boş.");

        var hash = McpAnahtarServisi.Hashle(anahtar);
        var kayit = await _db.McpAnahtarlari
            .Include(a => a.Kullanici)
            .FirstOrDefaultAsync(a => a.AnahtarHash == hash);
        if (kayit == null)
            return AuthenticateResult.Fail("Anahtar geçersiz.");

        var roller = await _users.GetRolesAsync(kayit.Kullanici);
        var talepler = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, kayit.KullaniciId),
            new(ClaimTypes.Name, kayit.Kullanici.UserName ?? kayit.Kullanici.Email ?? ""),
            new(ClaimTypes.Email, kayit.Kullanici.Email ?? ""),
            new("AdSoyad", kayit.Kullanici.AdSoyad)
        };
        talepler.AddRange(roller.Select(rol => new Claim(ClaimTypes.Role, rol)));

        var kimlik = new ClaimsIdentity(talepler, Scheme.Name);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(kimlik), Scheme.Name));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = "Bearer";
        return Task.CompletedTask;
    }
}
