namespace VetKlinik.Services;

public static class YasHesabi
{
    public static string Yaz(DateOnly dogum)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var yil = bugun.Year - dogum.Year;
        if (dogum > bugun.AddYears(-yil))
            yil--;
        if (yil > 0)
            return yil + " yaş";

        var ay = (bugun.Year - dogum.Year) * 12 + bugun.Month - dogum.Month;
        if (bugun.Day < dogum.Day)
            ay--;
        return Math.Max(ay, 0) + " aylık";
    }
}

public static class FotografYardimcisi
{
    private static readonly HashSet<string> Uzantilar = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    public static async Task<(string? Yol, string? Hata)> KaydetAsync(
        IFormFile? dosya,
        IWebHostEnvironment env,
        string? eskiYol,
        bool kaldir)
    {
        if (dosya == null || dosya.Length == 0)
        {
            if (kaldir)
            {
                Sil(env, eskiYol);
                return (null, null);
            }
            return (eskiYol, null);
        }

        if (dosya.Length > 2 * 1024 * 1024)
            return (null, "Fotoğraf en fazla 2 MB olabilir.");

        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        if (!Uzantilar.Contains(uzanti))
            return (null, "Fotoğraf jpg, png veya webp olmalı.");

        var klasor = Path.Combine(env.WebRootPath, "uploads", "hayvanlar");
        Directory.CreateDirectory(klasor);
        var ad = Guid.NewGuid().ToString("N") + uzanti;
        var fiziksel = Path.Combine(klasor, ad);
        await using (var stream = File.Create(fiziksel))
        {
            await dosya.CopyToAsync(stream);
        }

        Sil(env, eskiYol);
        return ("/uploads/hayvanlar/" + ad, null);
    }

    public static void Sil(IWebHostEnvironment env, string? yol)
    {
        if (string.IsNullOrEmpty(yol) || !yol.StartsWith("/uploads/hayvanlar/", StringComparison.Ordinal))
            return;

        var goreli = yol.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var fiziksel = Path.GetFullPath(Path.Combine(env.WebRootPath, goreli));
        var kok = Path.GetFullPath(Path.Combine(env.WebRootPath, "uploads", "hayvanlar"));
        if (!fiziksel.StartsWith(kok, StringComparison.OrdinalIgnoreCase))
            return;
        if (File.Exists(fiziksel))
            File.Delete(fiziksel);
    }
}
