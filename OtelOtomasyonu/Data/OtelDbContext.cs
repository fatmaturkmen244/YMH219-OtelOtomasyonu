using Microsoft.EntityFrameworkCore;
using OtelOtomasyonu.Models;

namespace OtelOtomasyonu.Data;

/// <summary>
/// Entity Framework Core SQLite veritabanı bağlamı; ilişkisel tabloları ve başlangıç verilerini yönetir.
/// </summary>
public sealed class OtelDbContext : DbContext
{
    private readonly string _dbPath;

    public DbSet<Oda> Odalar => Set<Oda>();
    public DbSet<Musteri> Musteriler => Set<Musteri>();
    public DbSet<Personel> Personeller => Set<Personel>();
    public DbSet<Rezervasyon> Rezervasyonlar => Set<Rezervasyon>();
    public DbSet<Odeme> Odemeler => Set<Odeme>();

    public OtelDbContext(string? customDbPath = null)
    {
        _dbPath = customDbPath ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "otel_otomasyonu.db");
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSqlite($"Data Source={_dbPath}");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Oda>(entity =>
        {
            entity.HasKey(o => o.Id);
            entity.HasIndex(o => o.OdaNo).IsUnique();
            entity.Property(o => o.OdaNo).IsRequired().HasMaxLength(10);
            entity.Property(o => o.GecelikTabanFiyat).HasPrecision(10, 2);
        });

        modelBuilder.Entity<Musteri>(entity =>
        {
            entity.HasKey(m => m.Id);
            entity.HasIndex(m => m.TcKimlikNo).IsUnique();
            entity.Property(m => m.AdSoyad).IsRequired().HasMaxLength(120);
            entity.Property(m => m.TcKimlikNo).IsRequired().HasMaxLength(11);
        });

        modelBuilder.Entity<Rezervasyon>(entity =>
        {
            entity.HasKey(r => r.Id);
            entity.HasOne(r => r.Musteri)
                  .WithMany(m => m.Rezervasyonlar)
                  .HasForeignKey(r => r.MusteriId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.Oda)
                  .WithMany(o => o.Rezervasyonlar)
                  .HasForeignKey(r => r.OdaId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Odeme>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.HasOne(p => p.Rezervasyon)
                  .WithMany(r => r.Odemeler)
                  .HasForeignKey(p => p.RezervasyonId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }

    public void SeedInitialDataIfEmpty()
    {
        Database.EnsureCreated();

        if (Odalar.Any())
        {
            return;
        }

        List<Oda> odalar =
        [
            new Oda { OdaNo = "101", Kat = 1, Tip = OdaTipi.Standart, Durum = OdaDurumu.Musait, Kapasite = 2, GecelikTabanFiyat = 1800, Ozellikler = "Wi-Fi, TV, Şehir Manzarası" },
            new Oda { OdaNo = "102", Kat = 1, Tip = OdaTipi.Standart, Durum = OdaDurumu.Dolu, Kapasite = 2, GecelikTabanFiyat = 1800, Ozellikler = "Wi-Fi, TV, Balkon" },
            new Oda { OdaNo = "103", Kat = 1, Tip = OdaTipi.Standart, Durum = OdaDurumu.Temizlikte, Kapasite = 2, GecelikTabanFiyat = 1900, Ozellikler = "Wi-Fi, Klima, Çalışma Masası" },
            new Oda { OdaNo = "201", Kat = 2, Tip = OdaTipi.Deluxe, Durum = OdaDurumu.Musait, Kapasite = 3, GecelikTabanFiyat = 2400, Ozellikler = "Wi-Fi, Minibar, Havuz Manzarası" },
            new Oda { OdaNo = "202", Kat = 2, Tip = OdaTipi.Deluxe, Durum = OdaDurumu.Dolu, Kapasite = 3, GecelikTabanFiyat = 2400, Ozellikler = "Wi-Fi, Minibar, Geniş Balkon" },
            new Oda { OdaNo = "301", Kat = 3, Tip = OdaTipi.Suit, Durum = OdaDurumu.Musait, Kapasite = 4, GecelikTabanFiyat = 3200, Ozellikler = "Jakuzi, Oturma Grubu, Deniz Manzarası" },
            new Oda { OdaNo = "302", Kat = 3, Tip = OdaTipi.Suit, Durum = OdaDurumu.Musait, Kapasite = 4, GecelikTabanFiyat = 3200, Ozellikler = "Jakuzi, Teras, Kahve Makinesi" },
            new Oda { OdaNo = "401", Kat = 4, Tip = OdaTipi.KralDairesi, Durum = OdaDurumu.Musait, Kapasite = 5, GecelikTabanFiyat = 5500, Ozellikler = "Panoramik Teras, VIP Sauna, Özel Mutfak" }
        ];
        Odalar.AddRange(odalar);

        List<Musteri> musteriler =
        [
            new Musteri { AdSoyad = "Ahmet Yılmaz", TcKimlikNo = "12345678901", Telefon = "0532 111 22 33", Email = "ahmet.yilmaz@mail.com", SadakatSeviyesi = "VIP" },
            new Musteri { AdSoyad = "Zeynep Kaya", TcKimlikNo = "23456789012", Telefon = "0533 222 33 44", Email = "zeynep.kaya@mail.com", SadakatSeviyesi = "Standart" },
            new Musteri { AdSoyad = "Mehmet Demir", TcKimlikNo = "34567890123", Telefon = "0535 333 44 55", Email = "mehmet.demir@mail.com", SadakatSeviyesi = "VIP" },
            new Musteri { AdSoyad = "Elif Şahin", TcKimlikNo = "45678901234", Telefon = "0542 444 55 66", Email = "elif.sahin@mail.com", SadakatSeviyesi = "Standart" }
        ];
        Musteriler.AddRange(musteriler);

        Personeller.AddRange(
        [
            new Personel { AdSoyad = "Fatma Türkmen", Telefon = "0555 000 11 22", Departman = "Otel Yönetimi", Maas = 45000 },
            new Personel { AdSoyad = "Caner Arslan", Telefon = "0555 333 44 55", Departman = "Resepsiyon", Maas = 28000 }
        ]);

        SaveChanges();

        DateTime bugun = DateTime.Today;
        List<Rezervasyon> rezervasyonlar =
        [
            new Rezervasyon
            {
                MusteriId = musteriler[0].Id,
                OdaId = odalar[1].Id,
                GirisTarihi = bugun.AddDays(-1),
                CikisTarihi = bugun.AddDays(2),
                KisiSayisi = 2,
                ToplamTutar = odalar[1].TahminiToplamHesapla(3),
                Durum = RezervasyonDurumu.GirisYapildi,
                Notlar = "Erken giriş yapıldı, deniz/balkon tercihi."
            },
            new Rezervasyon
            {
                MusteriId = musteriler[2].Id,
                OdaId = odalar[4].Id,
                GirisTarihi = bugun,
                CikisTarihi = bugun.AddDays(4),
                KisiSayisi = 3,
                ToplamTutar = odalar[4].TahminiToplamHesapla(4),
                Durum = RezervasyonDurumu.GirisYapildi,
                Notlar = "VIP karşılama ve ekstra yastık talebi."
            },
            new Rezervasyon
            {
                MusteriId = musteriler[1].Id,
                OdaId = odalar[5].Id,
                GirisTarihi = bugun.AddDays(3),
                CikisTarihi = bugun.AddDays(6),
                KisiSayisi = 2,
                ToplamTutar = odalar[5].TahminiToplamHesapla(3, haftaSonuMu: true),
                Durum = RezervasyonDurumu.Onaylandi,
                Notlar = "Balayı konsepti talep edildi."
            }
        ];
        Rezervasyonlar.AddRange(rezervasyonlar);
        SaveChanges();

        Odemeler.AddRange(
        [
            new Odeme { RezervasyonId = rezervasyonlar[0].Id, Tutar = rezervasyonlar[0].ToplamTutar, OdemeYontemi = "Kredi Kartı", OdemeTarihi = bugun.AddDays(-1) },
            new Odeme { RezervasyonId = rezervasyonlar[1].Id, Tutar = 6000, OdemeYontemi = "Havale / EFT", OdemeTarihi = bugun }
        ]);
        SaveChanges();
    }
}
