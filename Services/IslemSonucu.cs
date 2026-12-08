namespace VetKlinik.Services;

public class IslemSonucu
{
    public bool Basarili { get; init; }
    public string? HataMesaji { get; init; }

    public static IslemSonucu Tamam() => new() { Basarili = true };
    public static IslemSonucu Hata(string mesaj) => new() { Basarili = false, HataMesaji = mesaj };
}
