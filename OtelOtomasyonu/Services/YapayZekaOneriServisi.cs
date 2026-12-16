using Microsoft.ML;
using Microsoft.ML.Data;
using OtelOtomasyonu.Models;

namespace OtelOtomasyonu.Services;

public sealed class KonaklamaTalepVerisi
{
    [LoadColumn(0)] public float KisiSayisi { get; set; }
    [LoadColumn(1)] public float GeceSayisi { get; set; }
    [LoadColumn(2)] public float HaftaSonuMu { get; set; }
    [LoadColumn(3)] public float VipMusteriMi { get; set; }
    [LoadColumn(4)] public float ButceBinTl { get; set; }
    [LoadColumn(5)] public string OnerilenTip { get; set; } = string.Empty;
}

public sealed class OdaOneriTahmini
{
    [ColumnName("PredictedLabel")]
    public string OnerilenTip { get; set; } = string.Empty;

    [ColumnName("Score")]
    public float[] Skorlar { get; set; } = [];
}

/// <summary>
/// ML.NET kullanarak müşteri profili, kişi sayısı, konaklama süresi ve bütçeye göre
/// en uygun oda tipini (Standart, Deluxe, Suit, KralDairesi) tahmin eden yapay zeka servisi.
/// </summary>
public sealed class YapayZekaOneriServisi : IDisposable
{
    private readonly MLContext _mlContext = new(seed: 219);
    private PredictionEngine<KonaklamaTalepVerisi, OdaOneriTahmini>? _engine;
    private string[] _sinifEtiketleri = [];

    public bool HazirMi => _engine != null;

    public void EgitVeHazirla()
    {
        List<KonaklamaTalepVerisi> egitimVerisi =
        [
            new() { KisiSayisi = 1, GeceSayisi = 1, HaftaSonuMu = 0, VipMusteriMi = 0, ButceBinTl = 2.0f, OnerilenTip = "Standart" },
            new() { KisiSayisi = 2, GeceSayisi = 2, HaftaSonuMu = 0, VipMusteriMi = 0, ButceBinTl = 3.5f, OnerilenTip = "Standart" },
            new() { KisiSayisi = 1, GeceSayisi = 3, HaftaSonuMu = 0, VipMusteriMi = 0, ButceBinTl = 4.5f, OnerilenTip = "Standart" },
            new() { KisiSayisi = 2, GeceSayisi = 1, HaftaSonuMu = 1, VipMusteriMi = 0, ButceBinTl = 2.5f, OnerilenTip = "Standart" },

            new() { KisiSayisi = 2, GeceSayisi = 3, HaftaSonuMu = 1, VipMusteriMi = 0, ButceBinTl = 8.0f, OnerilenTip = "Deluxe" },
            new() { KisiSayisi = 3, GeceSayisi = 2, HaftaSonuMu = 0, VipMusteriMi = 0, ButceBinTl = 7.0f, OnerilenTip = "Deluxe" },
            new() { KisiSayisi = 2, GeceSayisi = 4, HaftaSonuMu = 1, VipMusteriMi = 0, ButceBinTl = 11.0f, OnerilenTip = "Deluxe" },
            new() { KisiSayisi = 3, GeceSayisi = 3, HaftaSonuMu = 1, VipMusteriMi = 0, ButceBinTl = 10.5f, OnerilenTip = "Deluxe" },

            new() { KisiSayisi = 2, GeceSayisi = 3, HaftaSonuMu = 1, VipMusteriMi = 1, ButceBinTl = 16.0f, OnerilenTip = "Suit" },
            new() { KisiSayisi = 4, GeceSayisi = 3, HaftaSonuMu = 1, VipMusteriMi = 0, ButceBinTl = 18.0f, OnerilenTip = "Suit" },
            new() { KisiSayisi = 3, GeceSayisi = 5, HaftaSonuMu = 0, VipMusteriMi = 1, ButceBinTl = 22.0f, OnerilenTip = "Suit" },
            new() { KisiSayisi = 4, GeceSayisi = 2, HaftaSonuMu = 1, VipMusteriMi = 1, ButceBinTl = 15.0f, OnerilenTip = "Suit" },

            new() { KisiSayisi = 4, GeceSayisi = 4, HaftaSonuMu = 1, VipMusteriMi = 1, ButceBinTl = 40.0f, OnerilenTip = "KralDairesi" },
            new() { KisiSayisi = 5, GeceSayisi = 3, HaftaSonuMu = 1, VipMusteriMi = 1, ButceBinTl = 35.0f, OnerilenTip = "KralDairesi" },
            new() { KisiSayisi = 4, GeceSayisi = 5, HaftaSonuMu = 0, VipMusteriMi = 1, ButceBinTl = 48.0f, OnerilenTip = "KralDairesi" },
            new() { KisiSayisi = 5, GeceSayisi = 5, HaftaSonuMu = 1, VipMusteriMi = 1, ButceBinTl = 55.0f, OnerilenTip = "KralDairesi" }
        ];

        IDataView dataView = _mlContext.Data.LoadFromEnumerable(egitimVerisi);

        var pipeline = _mlContext.Transforms.Conversion.MapValueToKey("LabelKey", nameof(KonaklamaTalepVerisi.OnerilenTip))
            .Append(_mlContext.Transforms.Concatenate(
                "Features",
                nameof(KonaklamaTalepVerisi.KisiSayisi),
                nameof(KonaklamaTalepVerisi.GeceSayisi),
                nameof(KonaklamaTalepVerisi.HaftaSonuMu),
                nameof(KonaklamaTalepVerisi.VipMusteriMi),
                nameof(KonaklamaTalepVerisi.ButceBinTl)))
            .Append(_mlContext.Transforms.NormalizeMinMax("Features"))
            .Append(_mlContext.MulticlassClassification.Trainers.SdcaMaximumEntropy("LabelKey", "Features"))
            .Append(_mlContext.Transforms.Conversion.MapKeyToValue("PredictedLabel", "PredictedLabel"));

        ITransformer model = pipeline.Fit(dataView);
        _engine?.Dispose();
        _engine = _mlContext.Model.CreatePredictionEngine<KonaklamaTalepVerisi, OdaOneriTahmini>(model);

        VBuffer<ReadOnlyMemory<char>> slotNames = default;
        DataViewSchema.Column? scoreCol = _engine.OutputSchema.GetColumnOrNull("Score");
        if (scoreCol.HasValue && scoreCol.Value.HasSlotNames())
        {
            scoreCol.Value.GetSlotNames(ref slotNames);
            _sinifEtiketleri = slotNames.DenseValues().Select(v => v.ToString()).ToArray();
        }
    }

    public (string OnerilenTip, float GuvenYuzdesi, string Aciklama) OnerideBulun(
        int kisiSayisi,
        int geceSayisi,
        bool haftaSonu,
        bool vipMi,
        decimal butceTl,
        IReadOnlyList<Oda> musaitOdalar)
    {
        if (_engine == null)
        {
            EgitVeHazirla();
        }

        KonaklamaTalepVerisi girdi = new()
        {
            KisiSayisi = kisiSayisi,
            GeceSayisi = geceSayisi,
            HaftaSonuMu = haftaSonu ? 1f : 0f,
            VipMusteriMi = vipMi ? 1f : 0f,
            ButceBinTl = (float)(butceTl / 1000m)
        };

        OdaOneriTahmini cikti = _engine!.Predict(girdi);
        float maxSkor = cikti.Skorlar.Length > 0 ? cikti.Skorlar.Max() * 100f : 85f;

        Oda? uygunOda = musaitOdalar.FirstOrDefault(o =>
            o.Durum == OdaDurumu.Musait &&
            o.Tip.ToString().Equals(cikti.OnerilenTip, StringComparison.OrdinalIgnoreCase) &&
            o.Kapasite >= kisiSayisi);

        string odaBilgisi = uygunOda != null
            ? $"Şu anda müsait olan en uygun oda: Oda {uygunOda.OdaNo} ({uygunOda.Ozellikler}) — Tahmini {geceSayisi} gece toplam: {uygunOda.TahminiToplamHesapla(geceSayisi, haftaSonu):N0} ₺."
            : $"Şu anda '{cikti.OnerilenTip}' kategorisinde müsait oda bulunmuyor; alternatif müsait odalar kontrol edilebilir.";

        return (cikti.OnerilenTip, (float)Math.Round(maxSkor, 1), odaBilgisi);
    }

    public void Dispose()
    {
        _engine?.Dispose();
    }
}
