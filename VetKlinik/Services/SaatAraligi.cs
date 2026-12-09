namespace VetKlinik.Services;

public class IslemSonucu
{
    public bool Basarili { get; init; }
    public string Mesaj { get; init; } = "";
    public int? Id { get; init; }

    public static IslemSonucu Tamam(string mesaj, int? id = null) => new() { Basarili = true, Mesaj = mesaj, Id = id };
    public static IslemSonucu Hata(string mesaj) => new() { Basarili = false, Mesaj = mesaj };
}

public static class Zaman
{
    public static DateTime Simdi()
    {
        var n = DateTime.Now;
        return new DateTime(n.Year, n.Month, n.Day, n.Hour, n.Minute, n.Second);
    }
}

public static class SaatAraligi
{
    public static (TimeOnly Bas, TimeOnly Bit)? Kesisim(TimeOnly a1, TimeOnly a2, TimeOnly b1, TimeOnly b2)
    {
        var bas = a1 > b1 ? a1 : b1;
        var bit = a2 < b2 ? a2 : b2;
        if (bas >= bit)
            return null;
        return (bas, bit);
    }

    public static List<TimeOnly> Slotlar(TimeOnly bas, TimeOnly bit, int sureDakika)
    {
        var liste = new List<TimeOnly>();
        var t = bas;
        while (true)
        {
            var bitis = t.AddMinutes(sureDakika);
            if (bitis <= t || bitis > bit)
                break;
            liste.Add(t);
            t = bitis;
        }
        return liste;
    }
}
