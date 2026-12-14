namespace OtelOtomasyonu.Models;

/// <summary>
/// Oteldeki tüm kişi türleri (Müşteri, Personel) için ortak soyut temel sınıf (Kalıtım &amp; Kapsülleme).
/// </summary>
public abstract class Kisi
{
    private string _adSoyad = string.Empty;
    private string _telefon = string.Empty;

    public int Id { get; set; }

    public string AdSoyad
    {
        get => _adSoyad;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Ad Soyad alanı boş bırakılamaz.");
            _adSoyad = value.Trim();
        }
    }

    public string Telefon
    {
        get => _telefon;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Telefon numarası boş bırakılamaz.");
            _telefon = value.Trim();
        }
    }

    public string Email { get; set; } = string.Empty;

    public abstract string RolAdi { get; }

    public virtual string BilgiOzeti() => $"{AdSoyad} ({RolAdi}) - Tel: {Telefon}";
}

/// <summary>
/// Otel müşterisi sınıfı (Kisi'den türer, çok biçimlilik ile BilgiOzeti metodunu ezer).
/// </summary>
public sealed class Musteri : Kisi
{
    private string _tcKimlikNo = string.Empty;

    public string TcKimlikNo
    {
        get => _tcKimlikNo;
        set
        {
            string temiz = (value ?? string.Empty).Trim();
            if (temiz.Length != 11 || !temiz.All(char.IsDigit))
                throw new ArgumentException("TC Kimlik No 11 haneli rakamlardan oluşmalıdır.");
            _tcKimlikNo = temiz;
        }
    }

    public string SadakatSeviyesi { get; set; } = "Standart";
    public List<Rezervasyon> Rezervasyonlar { get; set; } = [];

    public override string RolAdi => SadakatSeviyesi == "VIP" ? "VIP Müşteri" : "Müşteri";

    public override string BilgiOzeti() => $"{AdSoyad} [{TcKimlikNo}] - {RolAdi}";

    public override string ToString() => $"{AdSoyad} ({TcKimlikNo})";
}

/// <summary>
/// Otel resepsiyon/yönetim personeli sınıfı.
/// </summary>
public sealed class Personel : Kisi
{
    public string Departman { get; set; } = "Resepsiyon";
    public decimal Maas { get; set; }

    public override string RolAdi => $"Personel ({Departman})";

    public override string BilgiOzeti() => $"{AdSoyad} - {Departman} Görevlisi";
}
