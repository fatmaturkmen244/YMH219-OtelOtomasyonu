using System.Text;
using Microsoft.EntityFrameworkCore;
using OtelOtomasyonu.Data;
using OtelOtomasyonu.Models;
using OtelOtomasyonu.Repositories;

namespace OtelOtomasyonu.Services;

/// <summary>
/// Oda, Müşteri, Rezervasyon ve Ödeme iş kurallarını yöneten katmanlı servis sınıfı.
/// </summary>
public sealed class OtelYonetimServisi : IDisposable
{
    private readonly OtelDbContext _context;
    private readonly IRepository<Oda> _odaRepo;
    private readonly IRepository<Musteri> _musteriRepo;
    private readonly IRepository<Odeme> _odemeRepo;

    public OtelYonetimServisi()
    {
        _context = new OtelDbContext();
        _context.SeedInitialDataIfEmpty();

        _odaRepo = new EfRepository<Oda>(_context);
        _musteriRepo = new EfRepository<Musteri>(_context);
        _odemeRepo = new EfRepository<Odeme>(_context);
    }

    public List<Oda> TumOdalariGetir() =>
        _context.Odalar.OrderBy(o => o.OdaNo).ToList();

    public List<Musteri> TumMusterileriGetir() =>
        _context.Musteriler.OrderBy(m => m.AdSoyad).ToList();

    public List<Rezervasyon> TumRezervasyonlariGetir() =>
        _context.Rezervasyonlar
            .Include(r => r.Musteri)
            .Include(r => r.Oda)
            .Include(r => r.Odemeler)
            .OrderByDescending(r => r.GirisTarihi)
            .ToList();

    public Dictionary<OdaDurumu, int> OdaDurumOzetiGetir()
    {
        Dictionary<OdaDurumu, int> ozet = [];
        foreach (OdaDurumu durum in Enum.GetValues<OdaDurumu>())
        {
            ozet[durum] = 0;
        }

        foreach (Oda oda in _context.Odalar)
        {
            ozet[oda.Durum]++;
        }
        return ozet;
    }

    public decimal ToplamTahsilatGetir() =>
        _context.Odemeler.AsEnumerable().Sum(p => p.Tutar);

    public void OdaEkle(Oda yeniOda)
    {
        if (_context.Odalar.Any(o => o.OdaNo == yeniOda.OdaNo))
        {
            throw new InvalidOperationException($"'{yeniOda.OdaNo}' numaralı oda zaten sistemde kayıtlı.");
        }
        _odaRepo.Ekle(yeniOda);
    }

    public void OdaGuncelle(Oda oda) => _odaRepo.Guncelle(oda);

    public void OdaSil(int odaId)
    {
        Oda? oda = _odaRepo.IdIleGetir(odaId)
            ?? throw new KeyNotFoundException("Silinecek oda bulunamadı.");

        if (_context.Rezervasyonlar.Any(r => r.OdaId == odaId && r.Durum != RezervasyonDurumu.IptalEdildi))
        {
            throw new InvalidOperationException("Aktif veya geçmiş rezervasyonu bulunan oda silinemez.");
        }

        _odaRepo.Sil(oda);
    }

    public void MusteriEkle(Musteri musteri)
    {
        if (_context.Musteriler.Any(m => m.TcKimlikNo == musteri.TcKimlikNo))
        {
            throw new InvalidOperationException($"'{musteri.TcKimlikNo}' TC numaralı müşteri zaten kayıtlı.");
        }
        _musteriRepo.Ekle(musteri);
    }

    public void MusteriGuncelle(Musteri musteri) => _musteriRepo.Guncelle(musteri);

    public void MusteriSil(int musteriId)
    {
        Musteri? musteri = _musteriRepo.IdIleGetir(musteriId)
            ?? throw new KeyNotFoundException("Silinecek müşteri bulunamadı.");

        if (_context.Rezervasyonlar.Any(r => r.MusteriId == musteriId))
        {
            throw new InvalidOperationException("Rezervasyon kaydı bulunan müşteri silinemez.");
        }

        _musteriRepo.Sil(musteri);
    }

    public Rezervasyon RezervasyonOlustur(
        int musteriId,
        int odaId,
        DateTime giris,
        DateTime cikis,
        int kisiSayisi,
        string notlar)
    {
        Oda oda = _odaRepo.IdIleGetir(odaId)
            ?? throw new KeyNotFoundException("Seçilen oda bulunamadı.");
        Musteri musteri = _musteriRepo.IdIleGetir(musteriId)
            ?? throw new KeyNotFoundException("Seçilen müşteri bulunamadı.");

        if (kisiSayisi <= 0 || kisiSayisi > oda.Kapasite)
        {
            throw new ArgumentException($"Kişi sayısı 1 ile {oda.Kapasite} (Oda {oda.OdaNo} kapasitesi) arasında olmalıdır.");
        }

        Rezervasyon yeniRez = new()
        {
            MusteriId = musteri.Id,
            OdaId = oda.Id,
            GirisTarihi = giris.Date,
            CikisTarihi = cikis.Date,
            KisiSayisi = kisiSayisi,
            Notlar = notlar.Trim(),
            Durum = RezervasyonDurumu.Onaylandi
        };
        yeniRez.TarihleriDogrula();

        // Tarih çakışması kontrolü
        bool cakismaVar = _context.Rezervasyonlar.Any(r =>
            r.OdaId == odaId &&
            r.Durum != RezervasyonDurumu.IptalEdildi &&
            r.Durum != RezervasyonDurumu.CikisYapildi &&
            yeniRez.GirisTarihi < r.CikisTarihi &&
            yeniRez.CikisTarihi > r.GirisTarihi);

        if (cakismaVar)
        {
            throw new RezervasyonCakismaHatasi(
                $"Oda {oda.OdaNo} için {yeniRez.GirisTarihi:dd.MM.yyyy} - {yeniRez.CikisTarihi:dd.MM.yyyy} tarihleri arasında çakışan bir rezervasyon mevcut!");
        }

        bool haftaSonu = yeniRez.GirisTarihi.DayOfWeek is DayOfWeek.Friday or DayOfWeek.Saturday;
        yeniRez.ToplamTutar = oda.TahminiToplamHesapla(yeniRez.GeceSayisi, haftaSonu);

        _context.Rezervasyonlar.Add(yeniRez);
        _context.SaveChanges();
        return yeniRez;
    }

    public void CheckInYap(int rezervasyonId)
    {
        Rezervasyon rez = _context.Rezervasyonlar.Include(r => r.Oda).FirstOrDefault(r => r.Id == rezervasyonId)
            ?? throw new KeyNotFoundException("Rezervasyon bulunamadı.");

        rez.Durum = RezervasyonDurumu.GirisYapildi;
        if (rez.Oda != null)
        {
            rez.Oda.Durum = OdaDurumu.Dolu;
        }
        _context.SaveChanges();
    }

    public void CheckOutYap(int rezervasyonId)
    {
        Rezervasyon rez = _context.Rezervasyonlar.Include(r => r.Oda).FirstOrDefault(r => r.Id == rezervasyonId)
            ?? throw new KeyNotFoundException("Rezervasyon bulunamadı.");

        rez.Durum = RezervasyonDurumu.CikisYapildi;
        if (rez.Oda != null)
        {
            rez.Oda.Durum = OdaDurumu.Temizlikte;
        }
        _context.SaveChanges();
    }

    public void RezervasyonIptalEt(int rezervasyonId)
    {
        Rezervasyon rez = _context.Rezervasyonlar.Include(r => r.Oda).FirstOrDefault(r => r.Id == rezervasyonId)
            ?? throw new KeyNotFoundException("Rezervasyon bulunamadı.");

        rez.Durum = RezervasyonDurumu.IptalEdildi;
        if (rez.Oda != null && rez.Oda.Durum == OdaDurumu.Dolu)
        {
            rez.Oda.Durum = OdaDurumu.Musait;
        }
        _context.SaveChanges();
    }

    public void OdemeEkle(int rezervasyonId, decimal tutar, string yontem)
    {
        Odeme odeme = new()
        {
            RezervasyonId = rezervasyonId,
            Tutar = tutar,
            OdemeYontemi = yontem,
            OdemeTarihi = DateTime.Now
        };
        _odemeRepo.Ekle(odeme);
    }

    public void RaporDisaAktar(string dosyaYolu)
    {
        List<Rezervasyon> liste = TumRezervasyonlariGetir();
        using StreamWriter writer = new(dosyaYolu, false, Encoding.UTF8);
        writer.WriteLine("====================================================================================");
        writer.WriteLine(" YMH 219 — OTEL OTOMASYONU REZERVASYON VE GELİR RAPORU");
        writer.WriteLine($" Rapor Tarihi: {DateTime.Now:dd.MM.yyyy HH:mm:ss}");
        writer.WriteLine($" Toplam Tahsilat: {ToplamTahsilatGetir():N2} ₺");
        writer.WriteLine("====================================================================================");
        writer.WriteLine();
        foreach (Rezervasyon r in liste)
        {
            writer.WriteLine($"#{r.Id,-3} | Oda {r.Oda?.OdaNo,-4} | {r.Musteri?.AdSoyad,-18} | {r.GirisTarihi:dd.MM.yyyy} - {r.CikisTarihi:dd.MM.yyyy} | {r.ToplamTutar,10:N2} ₺ | {r.Durum}");
        }
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}
