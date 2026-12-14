namespace OtelOtomasyonu.Models;

public enum OdaTipi
{
    Standart = 0,
    Deluxe = 1,
    Suit = 2,
    KralDairesi = 3
}

public enum OdaDurumu
{
    Musait = 0,
    Dolu = 1,
    Temizlikte = 2,
    Bakimda = 3
}

/// <summary>
/// Oda tipine göre dinamik fiyat hesaplayan soyut strateji sınıfı (Soyutlama &amp; Çok Biçimlilik).
/// </summary>
public abstract class OdaFiyatStratejisi
{
    public abstract decimal Carpan { get; }
    public virtual decimal Hesapla(decimal tabanFiyat, int gunSayisi, bool haftaSonuMu)
    {
        decimal araToplam = tabanFiyat * Carpan * Math.Max(1, gunSayisi);
        return haftaSonuMu ? Math.Round(araToplam * 1.15m, 2) : Math.Round(araToplam, 2);
    }

    public static OdaFiyatStratejisi Olustur(OdaTipi tip) => tip switch
    {
        OdaTipi.Deluxe => new DeluxeFiyatStratejisi(),
        OdaTipi.Suit => new SuitFiyatStratejisi(),
        OdaTipi.KralDairesi => new KralDairesiFiyatStratejisi(),
        _ => new StandartFiyatStratejisi()
    };
}

public sealed class StandartFiyatStratejisi : OdaFiyatStratejisi { public override decimal Carpan => 1.00m; }
public sealed class DeluxeFiyatStratejisi : OdaFiyatStratejisi { public override decimal Carpan => 1.35m; }
public sealed class SuitFiyatStratejisi : OdaFiyatStratejisi { public override decimal Carpan => 1.85m; }
public sealed class KralDairesiFiyatStratejisi : OdaFiyatStratejisi { public override decimal Carpan => 2.75m; }

/// <summary>
/// Otel odası varlık sınıfı.
/// </summary>
public sealed class Oda
{
    private decimal _gecelikTabanFiyat;

    public int Id { get; set; }
    public string OdaNo { get; set; } = string.Empty;
    public int Kat { get; set; } = 1;
    public OdaTipi Tip { get; set; } = OdaTipi.Standart;
    public OdaDurumu Durum { get; set; } = OdaDurumu.Musait;
    public int Kapasite { get; set; } = 2;
    public string Ozellikler { get; set; } = "Wi-Fi, Klima, TV";

    public decimal GecelikTabanFiyat
    {
        get => _gecelikTabanFiyat;
        set
        {
            if (value <= 0)
                throw new ArgumentException("Gecelik fiyat sıfırdan büyük olmalıdır.");
            _gecelikTabanFiyat = value;
        }
    }

    public List<Rezervasyon> Rezervasyonlar { get; set; } = [];

    public decimal TahminiToplamHesapla(int gunSayisi, bool haftaSonuMu = false)
    {
        return OdaFiyatStratejisi.Olustur(Tip).Hesapla(GecelikTabanFiyat, gunSayisi, haftaSonuMu);
    }

    public override string ToString() => $"Oda {OdaNo} ({Tip}) - {GecelikTabanFiyat:N0} ₺/gece";
}
