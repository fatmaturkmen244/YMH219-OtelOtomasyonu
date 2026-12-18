using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;
using OtelOtomasyonu.Models;
using OtelOtomasyonu.Services;

namespace OtelOtomasyonu;

/// <summary>
/// DevExpress XtraForm, XtraTabControl, GridControl ve XtraEditors bileşenleri ile
/// tasarlanmış Otel Otomasyonu ana yönetim ekranı.
/// </summary>
public sealed class MainForm : XtraForm
{
    private readonly OtelYonetimServisi _otelServisi = new();
    private readonly YapayZekaOneriServisi _aiServisi = new();

    private readonly XtraTabControl _tabControl;
    private readonly LabelControl _lblOzetKartMusait;
    private readonly LabelControl _lblOzetKartDolu;
    private readonly LabelControl _lblOzetKartRezervasyon;
    private readonly LabelControl _lblOzetKartGelir;
    private readonly LabelControl _lblDurumCubugu;

    // Sekme 1: Odalar (DevExpress GridControl + CRUD)
    private readonly GridControl _gridOdalar;
    private readonly GridView _viewOdalar;
    private readonly TextEdit _txtOdaNo;
    private readonly SpinEdit _spnKat;
    private readonly ComboBoxEdit _cmbOdaTipi;
    private readonly ComboBoxEdit _cmbOdaDurumu;
    private readonly SpinEdit _spnKapasite;
    private readonly SpinEdit _spnFiyat;
    private readonly TextEdit _txtOzellikler;
    private int? _seciliOdaId;

    // Sekme 2: Müşteriler (DevExpress GridControl + CRUD)
    private readonly GridControl _gridMusteriler;
    private readonly GridView _viewMusteriler;
    private readonly TextEdit _txtMusteriAd;
    private readonly TextEdit _txtTcNo;
    private readonly TextEdit _txtTelefon;
    private readonly TextEdit _txtEmail;
    private readonly ComboBoxEdit _cmbSadakat;
    private int? _seciliMusteriId;

    // Sekme 3: Rezervasyon & Check-In/Out & Ödeme
    private readonly GridControl _gridRezervasyonlar;
    private readonly GridView _viewRezervasyonlar;
    private readonly ComboBoxEdit _cmbRezMusteri;
    private readonly ComboBoxEdit _cmbRezOda;
    private readonly DateEdit _dtGiris;
    private readonly DateEdit _dtCikis;
    private readonly SpinEdit _spnKisiSayisi;
    private readonly MemoEdit _txtRezNot;
    private readonly SpinEdit _spnOdemeTutari;
    private readonly ComboBoxEdit _cmbOdemeYontemi;

    // Sekme 4: Yapay Zeka (ML.NET) Akıllı Oda Öneri Asistanı
    private readonly SpinEdit _spnAiKisi;
    private readonly SpinEdit _spnAiGece;
    private readonly SpinEdit _spnAiButce;
    private readonly CheckEdit _chkAiHaftaSonu;
    private readonly CheckEdit _chkAiVip;
    private readonly LabelControl _lblAiOnerilenTip;
    private readonly LabelControl _lblAiGuven;
    private readonly ProgressBarControl _prgAiGuven;
    private readonly MemoEdit _txtAiAciklama;
    private readonly ComboBoxEdit _cmbTema;

    private List<Musteri> _musteriCache = [];
    private List<Oda> _odaCache = [];

    public MainForm()
    {
        UserLookAndFeel.Default.SetSkinStyle(SkinStyle.Office2019Colorful);

        Text = "YMH219 — Otel Otomasyonu ve Rezervasyon Sistemi (DevExpress + EF Core SQLite + ML.NET)";
        ClientSize = new Size(1160, 730);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;

        // 1. Üst KPI Özet Kartları Paneli
        PanelControl topDashboard = new()
        {
            Dock = DockStyle.Top,
            Height = 96,
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder
        };
        topDashboard.Appearance.BackColor = Color.FromArgb(23, 37, 84);
        topDashboard.Appearance.Options.UseBackColor = true;
        Controls.Add(topDashboard);

        LabelControl lblAppTitle = new()
        {
            Text = "🏨 OTEL OTOMASYONU",
            Location = new Point(18, 14),
            AutoSizeMode = LabelAutoSizeMode.None,
            Size = new Size(255, 32)
        };
        lblAppTitle.Appearance.Font = new Font("Segoe UI", 15f, FontStyle.Bold);
        lblAppTitle.Appearance.ForeColor = Color.White;
        topDashboard.Controls.Add(lblAppTitle);

        LabelControl lblAppSub = new()
        {
            Text = "DevExpress GridControl · SQLite EF Core · ML.NET AI",
            Location = new Point(20, 48),
            AutoSizeMode = LabelAutoSizeMode.None,
            Size = new Size(290, 22)
        };
        lblAppSub.Appearance.Font = new Font("Segoe UI", 8.8f);
        lblAppSub.Appearance.ForeColor = Color.FromArgb(191, 219, 254);
        topDashboard.Controls.Add(lblAppSub);

        _lblOzetKartMusait = CreateKpiCard(topDashboard, "MÜSAİT ODA", "0", 335, Color.FromArgb(16, 185, 129));
        _lblOzetKartDolu = CreateKpiCard(topDashboard, "DOLU ODA", "0", 540, Color.FromArgb(245, 158, 11));
        _lblOzetKartRezervasyon = CreateKpiCard(topDashboard, "REZERVASYON", "0", 745, Color.FromArgb(56, 189, 248));
        _lblOzetKartGelir = CreateKpiCard(topDashboard, "TOPLAM TAHSİLAT", "0 ₺", 950, Color.FromArgb(167, 139, 250));

        // DevExpress Canlı Tema (Skin) Seçici
        LabelControl lblTema = new() { Text = "Tema:", Location = new Point(20, 71), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(46, 20) };
        lblTema.Appearance.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        lblTema.Appearance.ForeColor = Color.FromArgb(203, 213, 225);
        topDashboard.Controls.Add(lblTema);

        _cmbTema = new ComboBoxEdit { Location = new Point(66, 68), Size = new Size(190, 22) };
        _cmbTema.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbTema.Properties.Items.AddRange(["Office 2019 Colorful", "WXI", "Office 2019 Dark Gray", "The Bezier"]);
        _cmbTema.SelectedIndex = 0;
        _cmbTema.SelectedIndexChanged += (_, _) =>
        {
            string secili = _cmbTema.Text;
            UserLookAndFeel.Default.SetSkinStyle(secili);
            if (_lblDurumCubugu != null)
                _lblDurumCubugu.Text = $"  DevExpress teması güncellendi: {secili}";
        };
        topDashboard.Controls.Add(_cmbTema);

        // 2. Alt Durum Çubuğu
        _lblDurumCubugu = new LabelControl
        {
            Dock = DockStyle.Bottom,
            AutoSizeMode = LabelAutoSizeMode.None,
            Height = 28,
            Text = "  Hazır: Veritabanı (SQLite) ve Yapay Zeka (ML.NET) motoru yüklendi."
        };
        _lblDurumCubugu.Appearance.BackColor = Color.FromArgb(30, 41, 59);
        _lblDurumCubugu.Appearance.ForeColor = Color.White;
        _lblDurumCubugu.Appearance.Options.UseBackColor = true;
        _lblDurumCubugu.Appearance.Options.UseForeColor = true;
        _lblDurumCubugu.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        Controls.Add(_lblDurumCubugu);

        // 3. DevExpress XtraTabControl
        _tabControl = new XtraTabControl
        {
            Dock = DockStyle.Fill
        };
        _tabControl.AppearancePage.Header.Font = new Font("Segoe UI Semibold", 10f, FontStyle.Bold);
        Controls.Add(_tabControl);
        _tabControl.BringToFront();

        // === SEKME 1: ODALAR ===
        XtraTabPage tabOdalar = new() { Text = "🛏 Odalar (GridControl)" };
        _tabControl.TabPages.Add(tabOdalar);

        _gridOdalar = new GridControl { Location = new Point(14, 14), Size = new Size(740, 540) };
        _viewOdalar = new GridView(_gridOdalar);
        _gridOdalar.MainView = _viewOdalar;
        ConfigureReadOnlyGridView(_viewOdalar);
        _viewOdalar.RowCellStyle += ViewOdalar_RowCellStyle;
        _viewOdalar.FocusedRowChanged += (_, _) => SeciliOdayiFormaYukle();
        tabOdalar.Controls.Add(_gridOdalar);

        GroupControl grpOdaForm = new() { Text = "Oda Bilgileri ve İşlemleri", Location = new Point(768, 14), Size = new Size(364, 540) };
        tabOdalar.Controls.Add(grpOdaForm);

        AddFieldLabel(grpOdaForm, "Oda Numarası:", 16, 34);
        _txtOdaNo = new TextEdit { Location = new Point(16, 56), Size = new Size(155, 26) };
        grpOdaForm.Controls.Add(_txtOdaNo);

        AddFieldLabel(grpOdaForm, "Kat:", 190, 34);
        _spnKat = new SpinEdit { Location = new Point(190, 56), Size = new Size(155, 26) };
        _spnKat.Properties.MinValue = 1;
        _spnKat.Properties.MaxValue = 20;
        _spnKat.Properties.IsFloatValue = false;
        _spnKat.Value = 1;
        grpOdaForm.Controls.Add(_spnKat);

        AddFieldLabel(grpOdaForm, "Oda Tipi:", 16, 92);
        _cmbOdaTipi = new ComboBoxEdit { Location = new Point(16, 114), Size = new Size(329, 26) };
        _cmbOdaTipi.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbOdaTipi.Properties.Items.AddRange(Enum.GetNames<OdaTipi>());
        _cmbOdaTipi.SelectedIndex = 0;
        grpOdaForm.Controls.Add(_cmbOdaTipi);

        AddFieldLabel(grpOdaForm, "Oda Durumu:", 16, 150);
        _cmbOdaDurumu = new ComboBoxEdit { Location = new Point(16, 172), Size = new Size(329, 26) };
        _cmbOdaDurumu.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbOdaDurumu.Properties.Items.AddRange(Enum.GetNames<OdaDurumu>());
        _cmbOdaDurumu.SelectedIndex = 0;
        grpOdaForm.Controls.Add(_cmbOdaDurumu);

        AddFieldLabel(grpOdaForm, "Kapasite (Kişi):", 16, 208);
        _spnKapasite = new SpinEdit { Location = new Point(16, 230), Size = new Size(155, 26) };
        _spnKapasite.Properties.MinValue = 1;
        _spnKapasite.Properties.MaxValue = 8;
        _spnKapasite.Properties.IsFloatValue = false;
        _spnKapasite.Value = 2;
        grpOdaForm.Controls.Add(_spnKapasite);

        AddFieldLabel(grpOdaForm, "Gecelik Taban Fiyat (₺):", 190, 208);
        _spnFiyat = new SpinEdit { Location = new Point(190, 230), Size = new Size(155, 26) };
        _spnFiyat.Properties.MinValue = 100;
        _spnFiyat.Properties.MaxValue = 50000;
        _spnFiyat.Value = 1800;
        grpOdaForm.Controls.Add(_spnFiyat);

        AddFieldLabel(grpOdaForm, "Oda Özellikleri:", 16, 266);
        _txtOzellikler = new TextEdit { Location = new Point(16, 288), Size = new Size(329, 26), Text = "Wi-Fi, Klima, TV" };
        grpOdaForm.Controls.Add(_txtOzellikler);

        SimpleButton btnOdaEkle = CreateDxButton("✚ Oda Ekle", 16, 336, 158, 36, Color.FromArgb(16, 185, 129));
        btnOdaEkle.Click += (_, _) => HandleOdaEkle();
        grpOdaForm.Controls.Add(btnOdaEkle);

        SimpleButton btnOdaGuncelle = CreateDxButton("✎ Güncelle", 187, 336, 158, 36, Color.FromArgb(37, 99, 235));
        btnOdaGuncelle.Click += (_, _) => HandleOdaGuncelle();
        grpOdaForm.Controls.Add(btnOdaGuncelle);

        SimpleButton btnOdaSil = CreateDxButton("🗑 Seçili Odayı Sil", 16, 384, 158, 36, Color.FromArgb(220, 38, 38));
        btnOdaSil.Click += (_, _) => HandleOdaSil();
        grpOdaForm.Controls.Add(btnOdaSil);

        SimpleButton btnOdaTemizle = CreateDxButton("↺ Formu Temizle", 187, 384, 158, 36, Color.FromArgb(100, 116, 139));
        btnOdaTemizle.Click += (_, _) => OdaFormTemizle();
        grpOdaForm.Controls.Add(btnOdaTemizle);

        SimpleButton btnOdaExcel = CreateDxButton("📊 Odaları Excel (.xlsx)", 16, 444, 158, 36, Color.FromArgb(21, 128, 61));
        btnOdaExcel.Click += (_, _) => GridDisaAktar(_gridOdalar, "OdalarListesi", "xlsx");
        grpOdaForm.Controls.Add(btnOdaExcel);

        SimpleButton btnOdaPdf = CreateDxButton("📑 Odaları PDF (.pdf)", 187, 444, 158, 36, Color.FromArgb(185, 28, 28));
        btnOdaPdf.Click += (_, _) => GridDisaAktar(_gridOdalar, "OdalarListesi", "pdf");
        grpOdaForm.Controls.Add(btnOdaPdf);

        // === SEKME 2: MÜŞTERİLER ===
        XtraTabPage tabMusteriler = new() { Text = "👥 Müşteriler" };
        _tabControl.TabPages.Add(tabMusteriler);

        _gridMusteriler = new GridControl { Location = new Point(14, 14), Size = new Size(740, 540) };
        _viewMusteriler = new GridView(_gridMusteriler);
        _gridMusteriler.MainView = _viewMusteriler;
        ConfigureReadOnlyGridView(_viewMusteriler);
        _viewMusteriler.FocusedRowChanged += (_, _) => SeciliMusteriyiFormaYukle();
        tabMusteriler.Controls.Add(_gridMusteriler);

        GroupControl grpMusteriForm = new() { Text = "Müşteri Kayıt İşlemleri", Location = new Point(768, 14), Size = new Size(364, 540) };
        tabMusteriler.Controls.Add(grpMusteriForm);

        AddFieldLabel(grpMusteriForm, "Ad Soyad:", 16, 34);
        _txtMusteriAd = new TextEdit { Location = new Point(16, 56), Size = new Size(329, 26) };
        grpMusteriForm.Controls.Add(_txtMusteriAd);

        AddFieldLabel(grpMusteriForm, "TC Kimlik No (11 Hane):", 16, 92);
        _txtTcNo = new TextEdit { Location = new Point(16, 114), Size = new Size(329, 26) };
        _txtTcNo.Properties.MaxLength = 11;
        grpMusteriForm.Controls.Add(_txtTcNo);

        AddFieldLabel(grpMusteriForm, "Telefon:", 16, 150);
        _txtTelefon = new TextEdit { Location = new Point(16, 172), Size = new Size(329, 26) };
        grpMusteriForm.Controls.Add(_txtTelefon);

        AddFieldLabel(grpMusteriForm, "E-Posta:", 16, 208);
        _txtEmail = new TextEdit { Location = new Point(16, 230), Size = new Size(329, 26) };
        grpMusteriForm.Controls.Add(_txtEmail);

        AddFieldLabel(grpMusteriForm, "Sadakat Seviyesi:", 16, 266);
        _cmbSadakat = new ComboBoxEdit { Location = new Point(16, 288), Size = new Size(329, 26) };
        _cmbSadakat.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbSadakat.Properties.Items.AddRange(["Standart", "VIP"]);
        _cmbSadakat.SelectedIndex = 0;
        grpMusteriForm.Controls.Add(_cmbSadakat);

        SimpleButton btnMusteriEkle = CreateDxButton("✚ Müşteri Ekle", 16, 336, 158, 36, Color.FromArgb(16, 185, 129));
        btnMusteriEkle.Click += (_, _) => HandleMusteriEkle();
        grpMusteriForm.Controls.Add(btnMusteriEkle);

        SimpleButton btnMusteriGuncelle = CreateDxButton("✎ Güncelle", 187, 336, 158, 36, Color.FromArgb(37, 99, 235));
        btnMusteriGuncelle.Click += (_, _) => HandleMusteriGuncelle();
        grpMusteriForm.Controls.Add(btnMusteriGuncelle);

        SimpleButton btnMusteriSil = CreateDxButton("🗑 Müşteriyi Sil", 16, 384, 158, 36, Color.FromArgb(220, 38, 38));
        btnMusteriSil.Click += (_, _) => HandleMusteriSil();
        grpMusteriForm.Controls.Add(btnMusteriSil);

        SimpleButton btnMusteriTemizle = CreateDxButton("↺ Temizle", 187, 384, 158, 36, Color.FromArgb(100, 116, 139));
        btnMusteriTemizle.Click += (_, _) => MusteriFormTemizle();
        grpMusteriForm.Controls.Add(btnMusteriTemizle);

        // === SEKME 3: REZERVASYON & ÖDEME ===
        XtraTabPage tabRezervasyon = new() { Text = "📅 Rezervasyon & Ödeme" };
        _tabControl.TabPages.Add(tabRezervasyon);

        _gridRezervasyonlar = new GridControl { Location = new Point(14, 14), Size = new Size(740, 486) };
        _viewRezervasyonlar = new GridView(_gridRezervasyonlar);
        _gridRezervasyonlar.MainView = _viewRezervasyonlar;
        ConfigureReadOnlyGridView(_viewRezervasyonlar);
        _viewRezervasyonlar.RowCellStyle += ViewRezervasyonlar_RowCellStyle;
        tabRezervasyon.Controls.Add(_gridRezervasyonlar);

        SimpleButton btnCheckIn = CreateDxButton("✔ Check-In", 14, 512, 126, 38, Color.FromArgb(16, 185, 129));
        btnCheckIn.Click += (_, _) => HandleCheckIn();
        tabRezervasyon.Controls.Add(btnCheckIn);

        SimpleButton btnCheckOut = CreateDxButton("🚪 Check-Out", 148, 512, 126, 38, Color.FromArgb(245, 158, 11));
        btnCheckOut.Click += (_, _) => HandleCheckOut();
        tabRezervasyon.Controls.Add(btnCheckOut);

        SimpleButton btnIptal = CreateDxButton("✖ İptal", 282, 512, 102, 38, Color.FromArgb(220, 38, 38));
        btnIptal.Click += (_, _) => HandleRezervasyonIptal();
        tabRezervasyon.Controls.Add(btnIptal);

        SimpleButton btnRezExcel = CreateDxButton("📊 Excel", 392, 512, 112, 38, Color.FromArgb(21, 128, 61));
        btnRezExcel.Click += (_, _) => GridDisaAktar(_gridRezervasyonlar, "Rezervasyonlar", "xlsx");
        tabRezervasyon.Controls.Add(btnRezExcel);

        SimpleButton btnRezPdf = CreateDxButton("📑 PDF", 512, 512, 108, 38, Color.FromArgb(185, 28, 28));
        btnRezPdf.Click += (_, _) => GridDisaAktar(_gridRezervasyonlar, "Rezervasyonlar", "pdf");
        tabRezervasyon.Controls.Add(btnRezPdf);

        SimpleButton btnRaporExport = CreateDxButton("📄 Özet .TXT", 628, 512, 126, 38, Color.FromArgb(14, 116, 144));
        btnRaporExport.Click += (_, _) => HandleRaporAktar();
        tabRezervasyon.Controls.Add(btnRaporExport);

        GroupControl grpRez = new() { Text = "Yeni Rezervasyon & Tahsilat", Location = new Point(768, 14), Size = new Size(364, 536) };
        tabRezervasyon.Controls.Add(grpRez);

        AddFieldLabel(grpRez, "Müşteri:", 16, 30);
        _cmbRezMusteri = new ComboBoxEdit { Location = new Point(16, 50), Size = new Size(329, 26) };
        _cmbRezMusteri.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        grpRez.Controls.Add(_cmbRezMusteri);

        AddFieldLabel(grpRez, "Oda:", 16, 84);
        _cmbRezOda = new ComboBoxEdit { Location = new Point(16, 104), Size = new Size(329, 26) };
        _cmbRezOda.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        grpRez.Controls.Add(_cmbRezOda);

        AddFieldLabel(grpRez, "Giriş Tarihi:", 16, 138);
        _dtGiris = new DateEdit { Location = new Point(16, 158), Size = new Size(156, 26), DateTime = DateTime.Today };
        grpRez.Controls.Add(_dtGiris);

        AddFieldLabel(grpRez, "Çıkış Tarihi:", 188, 138);
        _dtCikis = new DateEdit { Location = new Point(188, 158), Size = new Size(156, 26), DateTime = DateTime.Today.AddDays(3) };
        grpRez.Controls.Add(_dtCikis);

        AddFieldLabel(grpRez, "Kişi Sayısı:", 16, 192);
        _spnKisiSayisi = new SpinEdit { Location = new Point(16, 212), Size = new Size(156, 26), Value = 2 };
        _spnKisiSayisi.Properties.MinValue = 1;
        _spnKisiSayisi.Properties.MaxValue = 8;
        _spnKisiSayisi.Properties.IsFloatValue = false;
        grpRez.Controls.Add(_spnKisiSayisi);

        AddFieldLabel(grpRez, "Özel Notlar:", 16, 246);
        _txtRezNot = new MemoEdit { Location = new Point(16, 266), Size = new Size(329, 62) };
        grpRez.Controls.Add(_txtRezNot);

        SimpleButton btnRezOlustur = CreateDxButton("📅 Rezervasyon Oluştur", 16, 338, 329, 36, Color.FromArgb(37, 99, 235));
        btnRezOlustur.Click += (_, _) => HandleRezervasyonOlustur();
        grpRez.Controls.Add(btnRezOlustur);

        AddFieldLabel(grpRez, "Tahsilat Tutarı (₺):", 16, 392);
        _spnOdemeTutari = new SpinEdit { Location = new Point(16, 412), Size = new Size(156, 26), Value = 2500 };
        _spnOdemeTutari.Properties.MinValue = 1;
        _spnOdemeTutari.Properties.MaxValue = 500000;
        grpRez.Controls.Add(_spnOdemeTutari);

        AddFieldLabel(grpRez, "Ödeme Yöntemi:", 188, 392);
        _cmbOdemeYontemi = new ComboBoxEdit { Location = new Point(188, 412), Size = new Size(156, 26) };
        _cmbOdemeYontemi.Properties.Items.AddRange(["Kredi Kartı", "Nakit", "Havale / EFT"]);
        _cmbOdemeYontemi.SelectedIndex = 0;
        grpRez.Controls.Add(_cmbOdemeYontemi);

        SimpleButton btnOdemeAl = CreateDxButton("💳 Seçili Rezervasyona Ödeme Ekle", 16, 450, 329, 36, Color.FromArgb(16, 185, 129));
        btnOdemeAl.Click += (_, _) => HandleOdemeAl();
        grpRez.Controls.Add(btnOdemeAl);

        // === SEKME 4: YAPAY ZEKA (ML.NET) ODA ÖNERİ ASİSTANI ===
        XtraTabPage tabAi = new() { Text = "🤖 Yapay Zeka Asistanı (ML.NET)" };
        _tabControl.TabPages.Add(tabAi);

        GroupControl grpAiInput = new() { Text = "Konaklama Tercihleri (ML.NET Giriş Parametreleri)", Location = new Point(18, 18), Size = new Size(440, 530) };
        tabAi.Controls.Add(grpAiInput);

        AddFieldLabel(grpAiInput, "Kişi Sayısı:", 20, 40);
        _spnAiKisi = new SpinEdit { Location = new Point(20, 62), Size = new Size(180, 28), Value = 2 };
        _spnAiKisi.Properties.MinValue = 1;
        _spnAiKisi.Properties.MaxValue = 6;
        _spnAiKisi.Properties.IsFloatValue = false;
        grpAiInput.Controls.Add(_spnAiKisi);

        AddFieldLabel(grpAiInput, "Konaklama Süresi (Gece):", 225, 40);
        _spnAiGece = new SpinEdit { Location = new Point(225, 62), Size = new Size(190, 28), Value = 3 };
        _spnAiGece.Properties.MinValue = 1;
        _spnAiGece.Properties.MaxValue = 30;
        _spnAiGece.Properties.IsFloatValue = false;
        grpAiInput.Controls.Add(_spnAiGece);

        AddFieldLabel(grpAiInput, "Toplam Bütçe (₺):", 20, 108);
        _spnAiButce = new SpinEdit { Location = new Point(20, 130), Size = new Size(395, 28), Value = 16000 };
        _spnAiButce.Properties.MinValue = 1000;
        _spnAiButce.Properties.MaxValue = 200000;
        grpAiInput.Controls.Add(_spnAiButce);

        _chkAiHaftaSonu = new CheckEdit { Text = "Hafta Sonu Konaklaması (Cuma/Cumartesi)", Location = new Point(20, 178), Size = new Size(380, 24), Checked = true };
        grpAiInput.Controls.Add(_chkAiHaftaSonu);

        _chkAiVip = new CheckEdit { Text = "VIP Sadakat Üyesi", Location = new Point(20, 210), Size = new Size(380, 24), Checked = true };
        grpAiInput.Controls.Add(_chkAiVip);

        SimpleButton btnAiTahmin = CreateDxButton("🧠 ML.NET ile Oda Öner", 20, 260, 395, 44, Color.FromArgb(124, 58, 237));
        btnAiTahmin.Click += (_, _) => HandleAiOneri();
        grpAiInput.Controls.Add(btnAiTahmin);

        GroupControl grpAiOutput = new() { Text = "Yapay Zeka Tahmin Sonucu", Location = new Point(476, 18), Size = new Size(654, 530) };
        tabAi.Controls.Add(grpAiOutput);

        AddFieldLabel(grpAiOutput, "Önerilen Oda Kategorisi:", 24, 46);
        _lblAiOnerilenTip = new LabelControl { Text = "-", Location = new Point(24, 72), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(360, 42) };
        _lblAiOnerilenTip.Appearance.Font = new Font("Segoe UI", 22f, FontStyle.Bold);
        _lblAiOnerilenTip.Appearance.ForeColor = Color.FromArgb(5, 150, 105);
        grpAiOutput.Controls.Add(_lblAiOnerilenTip);

        _lblAiGuven = new LabelControl { Text = "Güven: -", Location = new Point(400, 80), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(220, 32) };
        _lblAiGuven.Appearance.Font = new Font("Consolas", 14f, FontStyle.Bold);
        _lblAiGuven.Appearance.ForeColor = Color.FromArgb(37, 99, 235);
        grpAiOutput.Controls.Add(_lblAiGuven);

        _prgAiGuven = new ProgressBarControl { Location = new Point(24, 118), Size = new Size(604, 22) };
        _prgAiGuven.Properties.Minimum = 0;
        _prgAiGuven.Properties.Maximum = 100;
        _prgAiGuven.Properties.ShowTitle = true;
        _prgAiGuven.Properties.PercentView = true;
        grpAiOutput.Controls.Add(_prgAiGuven);

        AddFieldLabel(grpAiOutput, "Müsait Oda Eşleştirmesi ve Fiyat Önerisi:", 24, 152);
        _txtAiAciklama = new MemoEdit
        {
            Location = new Point(24, 176),
            Size = new Size(604, 160),
            ReadOnly = true
        };
        _txtAiAciklama.Properties.Appearance.Font = new Font("Segoe UI", 11f);
        grpAiOutput.Controls.Add(_txtAiAciklama);

        _aiServisi.EgitVeHazirla();
        TumVerileriYenile();
        HandleAiOneri();

        FormClosing += (_, _) =>
        {
            _otelServisi.Dispose();
            _aiServisi.Dispose();
        };
    }

    private static LabelControl CreateKpiCard(Control parent, string title, string initialVal, int x, Color accent)
    {
        PanelControl card = new()
        {
            Location = new Point(x, 14),
            Size = new Size(192, 68),
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple
        };
        card.Appearance.BackColor = Color.FromArgb(30, 41, 59);
        card.Appearance.Options.UseBackColor = true;
        parent.Controls.Add(card);

        LabelControl lblTitle = new() { Text = title, Location = new Point(12, 8), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(168, 18) };
        lblTitle.Appearance.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
        lblTitle.Appearance.ForeColor = Color.FromArgb(148, 163, 184);
        card.Controls.Add(lblTitle);

        LabelControl lblVal = new() { Text = initialVal, Location = new Point(12, 28), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(168, 32) };
        lblVal.Appearance.Font = new Font("Segoe UI", 15f, FontStyle.Bold);
        lblVal.Appearance.ForeColor = accent;
        card.Controls.Add(lblVal);

        return lblVal;
    }

    private static void AddFieldLabel(Control parent, string text, int x, int y)
    {
        LabelControl lbl = new() { Text = text, Location = new Point(x, y) };
        lbl.Appearance.Font = new Font("Segoe UI Semibold", 9f, FontStyle.Bold);
        parent.Controls.Add(lbl);
    }

    private static SimpleButton CreateDxButton(string text, int x, int y, int w, int h, Color backColor)
    {
        SimpleButton btn = new()
        {
            Text = text,
            Location = new Point(x, y),
            Size = new Size(w, h)
        };
        btn.Appearance.BackColor = backColor;
        btn.Appearance.ForeColor = Color.White;
        btn.Appearance.Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold);
        btn.Appearance.Options.UseBackColor = true;
        btn.Appearance.Options.UseForeColor = true;
        btn.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.Flat;
        return btn;
    }

    private static void ConfigureReadOnlyGridView(GridView view)
    {
        view.OptionsBehavior.Editable = false;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsView.ShowAutoFilterRow = true;
        view.OptionsView.EnableAppearanceEvenRow = true;
        view.OptionsFind.AlwaysVisible = true;
        view.OptionsFind.FindNullPrompt = "Tabloda hızlı arama yapın...";
        view.Appearance.HeaderPanel.Font = new Font("Segoe UI", 9.2f, FontStyle.Bold);
        view.Appearance.Row.Font = new Font("Segoe UI", 9.2f);
    }

    private static void ViewOdalar_RowCellStyle(object? sender, RowCellStyleEventArgs e)
    {
        if (e.Column.FieldName != "Durum") return;
        string? val = e.CellValue?.ToString();
        if (val == nameof(OdaDurumu.Musait))
        {
            e.Appearance.BackColor = Color.FromArgb(220, 252, 231);
            e.Appearance.ForeColor = Color.FromArgb(22, 101, 52);
            e.Appearance.Font = new Font("Segoe UI", 9.2f, FontStyle.Bold);
        }
        else if (val == nameof(OdaDurumu.Dolu))
        {
            e.Appearance.BackColor = Color.FromArgb(254, 243, 199);
            e.Appearance.ForeColor = Color.FromArgb(146, 64, 14);
            e.Appearance.Font = new Font("Segoe UI", 9.2f, FontStyle.Bold);
        }
        else if (val is nameof(OdaDurumu.Temizlikte) or nameof(OdaDurumu.Bakimda))
        {
            e.Appearance.BackColor = Color.FromArgb(254, 226, 226);
            e.Appearance.ForeColor = Color.FromArgb(153, 27, 27);
            e.Appearance.Font = new Font("Segoe UI", 9.2f, FontStyle.Bold);
        }
    }

    private static void ViewRezervasyonlar_RowCellStyle(object? sender, RowCellStyleEventArgs e)
    {
        if (e.Column.FieldName != "Durum") return;
        string? val = e.CellValue?.ToString();
        if (val == nameof(RezervasyonDurumu.GirisYapildi))
        {
            e.Appearance.BackColor = Color.FromArgb(220, 252, 231);
            e.Appearance.ForeColor = Color.FromArgb(22, 101, 52);
            e.Appearance.Font = new Font("Segoe UI", 9.2f, FontStyle.Bold);
        }
        else if (val == nameof(RezervasyonDurumu.Onaylandi))
        {
            e.Appearance.BackColor = Color.FromArgb(219, 234, 254);
            e.Appearance.ForeColor = Color.FromArgb(30, 64, 175);
            e.Appearance.Font = new Font("Segoe UI", 9.2f, FontStyle.Bold);
        }
        else if (val == nameof(RezervasyonDurumu.IptalEdildi))
        {
            e.Appearance.BackColor = Color.FromArgb(254, 226, 226);
            e.Appearance.ForeColor = Color.FromArgb(153, 27, 27);
            e.Appearance.Font = new Font("Segoe UI", 9.2f, FontStyle.Bold);
        }
    }

    private void GridDisaAktar(GridControl grid, string varsayilanAd, string format)
    {
        using SaveFileDialog sfd = new()
        {
            Filter = format == "xlsx" ? "Excel Dosyası (*.xlsx)|*.xlsx" : "PDF Dosyası (*.pdf)|*.pdf",
            FileName = $"{varsayilanAd}_{DateTime.Now:yyyyMMdd}.{format}"
        };
        if (sfd.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            if (format == "xlsx")
                grid.ExportToXlsx(sfd.FileName);
            else
                grid.ExportToPdf(sfd.FileName);

            _lblDurumCubugu.Text = $"  DevExpress dışa aktarma tamamlandı: {Path.GetFileName(sfd.FileName)}";
            XtraMessageBox.Show($"Dosya başarıyla kaydedildi:\n{sfd.FileName}", "DevExpress Dışa Aktarma", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show($"Dışa aktarma hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void TumVerileriYenile()
    {
        _odaCache = _otelServisi.TumOdalariGetir();
        _musteriCache = _otelServisi.TumMusterileriGetir();
        List<Rezervasyon> rezList = _otelServisi.TumRezervasyonlariGetir();

        _gridOdalar.DataSource = _odaCache.Select(o => new
        {
            o.Id,
            o.OdaNo,
            o.Kat,
            Tip = o.Tip.ToString(),
            Durum = o.Durum.ToString(),
            o.Kapasite,
            Fiyat = $"{o.GecelikTabanFiyat:N0} ₺",
            o.Ozellikler
        }).ToList();
        _viewOdalar.BestFitColumns();

        _gridMusteriler.DataSource = _musteriCache.Select(m => new
        {
            m.Id,
            m.AdSoyad,
            m.TcKimlikNo,
            m.Telefon,
            m.Email,
            m.SadakatSeviyesi
        }).ToList();
        _viewMusteriler.BestFitColumns();

        _gridRezervasyonlar.DataSource = rezList.Select(r => new
        {
            r.Id,
            OdaNo = r.Oda?.OdaNo ?? "-",
            Musteri = r.Musteri?.AdSoyad ?? "-",
            Giris = r.GirisTarihi.ToString("dd.MM.yyyy"),
            Cikis = r.CikisTarihi.ToString("dd.MM.yyyy"),
            r.GeceSayisi,
            ToplamTutar = $"{r.ToplamTutar:N0} ₺",
            Odenen = $"{r.Odemeler.Sum(p => p.Tutar):N0} ₺",
            Durum = r.Durum.ToString()
        }).ToList();
        _viewRezervasyonlar.BestFitColumns();

        _cmbRezMusteri.Properties.Items.Clear();
        foreach (Musteri m in _musteriCache) _cmbRezMusteri.Properties.Items.Add(m);
        if (_cmbRezMusteri.Properties.Items.Count > 0) _cmbRezMusteri.SelectedIndex = 0;

        _cmbRezOda.Properties.Items.Clear();
        foreach (Oda o in _odaCache) _cmbRezOda.Properties.Items.Add(o);
        if (_cmbRezOda.Properties.Items.Count > 0) _cmbRezOda.SelectedIndex = 0;

        Dictionary<OdaDurumu, int> ozet = _otelServisi.OdaDurumOzetiGetir();
        _lblOzetKartMusait.Text = ozet[OdaDurumu.Musait].ToString();
        _lblOzetKartDolu.Text = ozet[OdaDurumu.Dolu].ToString();
        _lblOzetKartRezervasyon.Text = rezList.Count.ToString();
        _lblOzetKartGelir.Text = $"{_otelServisi.ToplamTahsilatGetir():N0} ₺";
    }

    private void SeciliOdayiFormaYukle()
    {
        if (_viewOdalar.GetFocusedRowCellValue("Id") is not int id) return;
        Oda? oda = _odaCache.FirstOrDefault(o => o.Id == id);
        if (oda == null) return;

        _seciliOdaId = oda.Id;
        _txtOdaNo.Text = oda.OdaNo;
        _spnKat.Value = oda.Kat;
        _cmbOdaTipi.SelectedItem = oda.Tip.ToString();
        _cmbOdaDurumu.SelectedItem = oda.Durum.ToString();
        _spnKapasite.Value = oda.Kapasite;
        _spnFiyat.Value = oda.GecelikTabanFiyat;
        _txtOzellikler.Text = oda.Ozellikler;
    }

    private void OdaFormTemizle()
    {
        _seciliOdaId = null;
        _txtOdaNo.Text = string.Empty;
        _spnKat.Value = 1;
        _cmbOdaTipi.SelectedIndex = 0;
        _cmbOdaDurumu.SelectedIndex = 0;
        _spnKapasite.Value = 2;
        _spnFiyat.Value = 1800;
        _txtOzellikler.Text = "Wi-Fi, Klima, TV";
    }

    private void HandleOdaEkle()
    {
        try
        {
            Oda yeni = new()
            {
                OdaNo = _txtOdaNo.Text.Trim(),
                Kat = (int)_spnKat.Value,
                Tip = Enum.Parse<OdaTipi>(_cmbOdaTipi.Text),
                Durum = Enum.Parse<OdaDurumu>(_cmbOdaDurumu.Text),
                Kapasite = (int)_spnKapasite.Value,
                GecelikTabanFiyat = _spnFiyat.Value,
                Ozellikler = _txtOzellikler.Text.Trim()
            };
            _otelServisi.OdaEkle(yeni);
            TumVerileriYenile();
            OdaFormTemizle();
            _lblDurumCubugu.Text = $"  Yeni oda eklendi: Oda {yeni.OdaNo}";
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Oda Ekleme Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void HandleOdaGuncelle()
    {
        if (!_seciliOdaId.HasValue)
        {
            XtraMessageBox.Show("Lütfen listeden güncellenecek odayı seçin.", "Seçim Yok", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            Oda? oda = _odaCache.FirstOrDefault(o => o.Id == _seciliOdaId.Value);
            if (oda == null) return;

            oda.OdaNo = _txtOdaNo.Text.Trim();
            oda.Kat = (int)_spnKat.Value;
            oda.Tip = Enum.Parse<OdaTipi>(_cmbOdaTipi.Text);
            oda.Durum = Enum.Parse<OdaDurumu>(_cmbOdaDurumu.Text);
            oda.Kapasite = (int)_spnKapasite.Value;
            oda.GecelikTabanFiyat = _spnFiyat.Value;
            oda.Ozellikler = _txtOzellikler.Text.Trim();

            _otelServisi.OdaGuncelle(oda);
            TumVerileriYenile();
            _lblDurumCubugu.Text = $"  Oda {oda.OdaNo} güncellendi.";
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Oda Güncelleme Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void HandleOdaSil()
    {
        if (!_seciliOdaId.HasValue) return;
        try
        {
            _otelServisi.OdaSil(_seciliOdaId.Value);
            TumVerileriYenile();
            OdaFormTemizle();
            _lblDurumCubugu.Text = "  Seçili oda silindi.";
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Silme Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void SeciliMusteriyiFormaYukle()
    {
        if (_viewMusteriler.GetFocusedRowCellValue("Id") is not int id) return;
        Musteri? m = _musteriCache.FirstOrDefault(x => x.Id == id);
        if (m == null) return;

        _seciliMusteriId = m.Id;
        _txtMusteriAd.Text = m.AdSoyad;
        _txtTcNo.Text = m.TcKimlikNo;
        _txtTelefon.Text = m.Telefon;
        _txtEmail.Text = m.Email;
        _cmbSadakat.SelectedItem = m.SadakatSeviyesi;
    }

    private void MusteriFormTemizle()
    {
        _seciliMusteriId = null;
        _txtMusteriAd.Text = string.Empty;
        _txtTcNo.Text = string.Empty;
        _txtTelefon.Text = string.Empty;
        _txtEmail.Text = string.Empty;
        _cmbSadakat.SelectedIndex = 0;
    }

    private void HandleMusteriEkle()
    {
        try
        {
            Musteri yeni = new()
            {
                AdSoyad = _txtMusteriAd.Text,
                TcKimlikNo = _txtTcNo.Text,
                Telefon = _txtTelefon.Text,
                Email = _txtEmail.Text.Trim(),
                SadakatSeviyesi = _cmbSadakat.Text
            };
            _otelServisi.MusteriEkle(yeni);
            TumVerileriYenile();
            MusteriFormTemizle();
            _lblDurumCubugu.Text = $"  Yeni müşteri eklendi: {yeni.AdSoyad}";
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Müşteri Kayıt Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void HandleMusteriGuncelle()
    {
        if (!_seciliMusteriId.HasValue) return;
        try
        {
            Musteri? m = _musteriCache.FirstOrDefault(x => x.Id == _seciliMusteriId.Value);
            if (m == null) return;

            m.AdSoyad = _txtMusteriAd.Text;
            m.TcKimlikNo = _txtTcNo.Text;
            m.Telefon = _txtTelefon.Text;
            m.Email = _txtEmail.Text.Trim();
            m.SadakatSeviyesi = _cmbSadakat.Text;

            _otelServisi.MusteriGuncelle(m);
            TumVerileriYenile();
            _lblDurumCubugu.Text = $"  Müşteri güncellendi: {m.AdSoyad}";
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Güncelleme Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void HandleMusteriSil()
    {
        if (!_seciliMusteriId.HasValue) return;
        try
        {
            _otelServisi.MusteriSil(_seciliMusteriId.Value);
            TumVerileriYenile();
            MusteriFormTemizle();
            _lblDurumCubugu.Text = "  Müşteri kaydı silindi.";
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Silme Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void HandleRezervasyonOlustur()
    {
        if (_cmbRezMusteri.SelectedItem is not Musteri musteri || _cmbRezOda.SelectedItem is not Oda oda)
        {
            XtraMessageBox.Show("Lütfen müşteri ve oda seçin.", "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            Rezervasyon rez = _otelServisi.RezervasyonOlustur(
                musteri.Id,
                oda.Id,
                _dtGiris.DateTime,
                _dtCikis.DateTime,
                (int)_spnKisiSayisi.Value,
                _txtRezNot.Text);

            TumVerileriYenile();
            _lblDurumCubugu.Text = $"  Rezervasyon #{rez.Id} oluşturuldu (Toplam: {rez.ToplamTutar:N0} ₺).";
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Rezervasyon Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void HandleCheckIn()
    {
        if (_viewRezervasyonlar.GetFocusedRowCellValue("Id") is not int id) return;
        _otelServisi.CheckInYap(id);
        TumVerileriYenile();
        _lblDurumCubugu.Text = $"  Rezervasyon #{id} için Check-In tamamlandı.";
    }

    private void HandleCheckOut()
    {
        if (_viewRezervasyonlar.GetFocusedRowCellValue("Id") is not int id) return;
        _otelServisi.CheckOutYap(id);
        TumVerileriYenile();
        _lblDurumCubugu.Text = $"  Rezervasyon #{id} için Check-Out tamamlandı.";
    }

    private void HandleRezervasyonIptal()
    {
        if (_viewRezervasyonlar.GetFocusedRowCellValue("Id") is not int id) return;
        _otelServisi.RezervasyonIptalEt(id);
        TumVerileriYenile();
        _lblDurumCubugu.Text = $"  Rezervasyon #{id} iptal edildi.";
    }

    private void HandleOdemeAl()
    {
        if (_viewRezervasyonlar.GetFocusedRowCellValue("Id") is not int id) return;
        try
        {
            _otelServisi.OdemeEkle(id, _spnOdemeTutari.Value, _cmbOdemeYontemi.Text);
            TumVerileriYenile();
            _lblDurumCubugu.Text = $"  Rezervasyon #{id} için {_spnOdemeTutari.Value:N0} ₺ ödeme tahsil edildi.";
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Ödeme Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void HandleRaporAktar()
    {
        using SaveFileDialog sfd = new()
        {
            Title = "Rezervasyon Raporunu Kaydet",
            Filter = "Metin Dosyası (*.txt)|*.txt",
            FileName = $"OtelRaporu_{DateTime.Now:yyyyMMdd}.txt"
        };
        if (sfd.ShowDialog(this) != DialogResult.OK) return;
        _otelServisi.RaporDisaAktar(sfd.FileName);
        _lblDurumCubugu.Text = $"  Rapor dışa aktarıldı: {Path.GetFileName(sfd.FileName)}";
    }

    private void HandleAiOneri()
    {
        var (tip, guven, aciklama) = _aiServisi.OnerideBulun(
            (int)_spnAiKisi.Value,
            (int)_spnAiGece.Value,
            _chkAiHaftaSonu.Checked,
            _chkAiVip.Checked,
            _spnAiButce.Value,
            _odaCache);

        _lblAiOnerilenTip.Text = tip;
        _lblAiGuven.Text = $"Güven: %{guven:0.0}";
        _prgAiGuven.Position = Math.Clamp((int)Math.Round(guven), 0, 100);
        _txtAiAciklama.Text = aciklama;
        _lblDurumCubugu.Text = $"  Yapay Zeka (ML.NET) önerisi hazır: {tip} (%{guven:0.0})";
    }

    public void CaptureScreenshots(string outputDir)
    {
        Directory.CreateDirectory(outputDir);
        Show();
        Application.DoEvents();

        // 1. Ekran Görüntüsü: Odalar (DevExpress GridControl + KPI Kartları)
        _tabControl.SelectedTabPageIndex = 0;
        Refresh();
        Application.DoEvents();
        using (Bitmap bmp1 = new(Width, Height))
        {
            DrawToBitmap(bmp1, new Rectangle(0, 0, Width, Height));
            bmp1.Save(Path.Combine(outputDir, "otel_odalar_grid.png"), System.Drawing.Imaging.ImageFormat.Png);
        }

        // 2. Ekran Görüntüsü: Rezervasyon & Ödeme Sekmesi
        _tabControl.SelectedTabPageIndex = 2;
        Refresh();
        Application.DoEvents();
        using (Bitmap bmp2 = new(Width, Height))
        {
            DrawToBitmap(bmp2, new Rectangle(0, 0, Width, Height));
            bmp2.Save(Path.Combine(outputDir, "otel_rezervasyon_odeme.png"), System.Drawing.Imaging.ImageFormat.Png);
        }

        // 3. Ekran Görüntüsü: Yapay Zeka (ML.NET) Oda Öneri Asistanı Sekmesi
        _tabControl.SelectedTabPageIndex = 3;
        HandleAiOneri();
        Refresh();
        Application.DoEvents();
        using (Bitmap bmp3 = new(Width, Height))
        {
            DrawToBitmap(bmp3, new Rectangle(0, 0, Width, Height));
            bmp3.Save(Path.Combine(outputDir, "otel_ai_oneri.png"), System.Drawing.Imaging.ImageFormat.Png);
        }

        Close();
    }
}
