using VetKlinik.Models;

namespace VetKlinik.Services;

public static class DurumGorunumu
{
    public static string Yazi(RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Bekliyor => "Bekliyor",
        RandevuDurumu.Onaylandi => "Onaylandı",
        RandevuDurumu.Reddedildi => "Reddedildi",
        RandevuDurumu.Tamamlandi => "Tamamlandı",
        RandevuDurumu.Iptal => "İptal",
        _ => durum.ToString()
    };

    public static string Sinif(RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Bekliyor => "text-bg-warning",
        RandevuDurumu.Onaylandi => "text-bg-primary",
        RandevuDurumu.Reddedildi => "text-bg-danger",
        RandevuDurumu.Tamamlandi => "text-bg-success",
        RandevuDurumu.Iptal => "text-bg-secondary",
        _ => "text-bg-light"
    };
}
