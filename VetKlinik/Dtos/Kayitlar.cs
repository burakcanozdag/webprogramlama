namespace VetKlinik.Dtos;

public record VeterinerListeDto(
    int Id,
    string AdSoyad,
    string Telefon,
    List<string> Uzmanliklar,
    List<string> Hizmetler,
    List<string> Musaitlik);

public record UygunHekimDto(
    int VeterinerId,
    string AdSoyad,
    string Uzmanliklar,
    List<string> Saatler);

public record AsiOzetDto(
    int Id,
    string AsiAdi,
    DateOnly YapildigiTarih,
    DateOnly? SonrakiDozTarihi,
    string? Not);

public record AsiTakvimDto(
    int HayvanId,
    string HayvanAdi,
    string Tur,
    List<AsiOzetDto> Gecmis,
    List<AsiOzetDto> Yaklasan);

public record HizmetCiroDto(
    int HizmetId,
    string HizmetAdi,
    int RandevuSayisi,
    decimal Ciro);

public record RandevuDto(
    int Id,
    string Hizmet,
    int SureDakika,
    decimal Ucret,
    string Veteriner,
    string EvcilHayvan,
    string HayvanSahibi,
    DateTime Baslangic,
    DateTime Bitis,
    string Durum,
    string? MuayeneNotu,
    string? RedNedeni);

public class RandevuOlusturIstek
{
    public int HayvanId { get; set; }
    public int HizmetId { get; set; }
    public int VeterinerId { get; set; }
    public DateTime Baslangic { get; set; }
}
