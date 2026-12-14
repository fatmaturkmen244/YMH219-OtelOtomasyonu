namespace OtelOtomasyonu.Models;

public enum RezervasyonDurumu
{
    Onaylandi = 0,
    GirisYapildi = 1,
    CikisYapildi = 2,
    IptalEdildi = 3
}

/// <summary>
/// Aynı oda için çakışan tarih aralığında rezervasyon yapılmaya çalışıldığında fırlatılan özel istisna.
/// </summary>
public sealed class RezervasyonCakismaHatasi : Exception
{
    public RezervasyonCakismaHatasi(string mesaj) : base(mesaj) { }
}

/// <summary>
/// Müşteri ile Oda arasındaki rezervasyon ve konaklama kaydı.
/// </summary>
public sealed class Rezervasyon
{
    public int Id { get; set; }
    public int MusteriId { get; set; }
    public Musteri? Musteri { get; set; }

    public int OdaId { get; set; }
    public Oda? Oda { get; set; }

    public DateTime GirisTarihi { get; set; }
    public DateTime CikisTarihi { get; set; }
    public int KisiSayisi { get; set; } = 1;
    public decimal ToplamTutar { get; set; }
    public RezervasyonDurumu Durum { get; set; } = RezervasyonDurumu.Onaylandi;
    public string Notlar { get; set; } = string.Empty;
    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

    public List<Odeme> Odemeler { get; set; } = [];

    public int GeceSayisi => Math.Max(1, (CikisTarihi.Date - GirisTarihi.Date).Days);

    public void TarihleriDogrula()
    {
        if (CikisTarihi.Date <= GirisTarihi.Date)
        {
            throw new ArgumentException("Çıkış tarihi giriş tarihinden en az 1 gün sonra olmalıdır.");
        }
    }
}

/// <summary>
/// Rezervasyonlara bağlı ödeme/tahsilat hareketi.
/// </summary>
public sealed class Odeme
{
    private decimal _tutar;

    public int Id { get; set; }
    public int RezervasyonId { get; set; }
    public Rezervasyon? Rezervasyon { get; set; }

    public decimal Tutar
    {
        get => _tutar;
        set
        {
            if (value <= 0)
                throw new ArgumentException("Ödeme tutarı sıfırdan büyük olmalıdır.");
            _tutar = value;
        }
    }

    public string OdemeYontemi { get; set; } = "Kredi Kartı";
    public DateTime OdemeTarihi { get; set; } = DateTime.Now;
}
