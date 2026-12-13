namespace VeterinerKlinigi.Web.Services;

// Hatanın türü: API tarafında doğru HTTP kodunu seçmek için kullanılır
public enum HataTuru
{
    Yok,
    Gecersiz,     // 400
    Bulunamadi,   // 404
    Cakisma       // 409
}

// Servis metotlarının ortak dönüş tipi: başarılı mı, değilse neden?
public class IslemSonucu
{
    public bool Basarili { get; init; }
    public string? Hata { get; init; }
    public HataTuru HataTuru { get; init; }

    public static IslemSonucu Tamam() => new() { Basarili = true };

    public static IslemSonucu Basarisiz(string hata, HataTuru tur = HataTuru.Gecersiz) =>
        new() { Basarili = false, Hata = hata, HataTuru = tur };
}

public class IslemSonucu<T> : IslemSonucu
{
    public T? Veri { get; init; }

    public static IslemSonucu<T> Tamam(T veri) => new() { Basarili = true, Veri = veri };

    public static new IslemSonucu<T> Basarisiz(string hata, HataTuru tur = HataTuru.Gecersiz) =>
        new() { Basarili = false, Hata = hata, HataTuru = tur };
}
