using VetKlinik.Models;

namespace VetKlinik.Services;

public static class UzmanlikYazisi
{
    public static string Yaz(UzmanlikAlani alan) => alan switch
    {
        UzmanlikAlani.KucukHayvan => "Küçük hayvan",
        UzmanlikAlani.EgzotikHayvan => "Egzotik hayvan",
        UzmanlikAlani.Cerrahi => "Cerrahi",
        UzmanlikAlani.Dermatoloji => "Dermatoloji",
        _ => alan.ToString()
    };
}
