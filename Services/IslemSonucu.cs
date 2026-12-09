namespace VetKlinik.Services;

public class IslemSonucu
{
    public bool Basarili { get; init; }
    public bool Yetkisiz { get; init; }
    public bool Bulunamadi { get; init; }
    public string? HataMesaji { get; init; }

    public static IslemSonucu Tamam() => new() { Basarili = true };
    public static IslemSonucu Hata(string mesaj) => new() { Basarili = false, HataMesaji = mesaj };
    public static IslemSonucu YetkiHatasi() => new() { Basarili = false, Yetkisiz = true, HataMesaji = "Bu işlem için yetkiniz yok." };
    public static IslemSonucu BulunamadiHatasi(string mesaj = "Kayıt bulunamadı.") => new() { Basarili = false, Bulunamadi = true, HataMesaji = mesaj };
}
