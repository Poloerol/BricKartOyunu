using BricKartOyunu.Class;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using BricKartOyunu.Class.Bidding;
using BricKartOyunu.Class.Bidding.Conventions;

namespace BricKartOyunu.Forms
{
    public partial class DeklarasyonForm : Form
    {
        private readonly BricOyna _bricOyna;

        private bool _kapanmayaIzinVerildi = false;

        // ═══════════════════════════════════════════════════════════════════
        // İHALE MOTORU — AI'ların teklif vermesi için
        // ═══════════════════════════════════════════════════════════════════

        /// <summary>
        /// Ortaklık anlaşması (konvansiyon ayarları).
        /// </summary>
        private OrtaklikAnlasmasi _anlasmaNS;
        private OrtaklikAnlasmasi _anlasmaEW;
        private IhaleMotoru _motorNS;
        private IhaleMotoru _motorEW;

        /// <summary>Sırası gelen oyuncunun tarafının ortaklık anlaşması (NS ve EW ayrı profil kullanır).</summary>
        private OrtaklikAnlasmasi _anlasma
        {
            get
            {
                ProfilleriTazele();
                return AnlasmaYonetici.TarafOf(OyuncuyaCevir(_aktifOyuncu)) == Taraf.NS ? _anlasmaNS : _anlasmaEW;
            }
        }

        private int _anlasmaSurum = -1;

        /// <summary>
        /// Ortaklık profili form açıkken değiştirildiyse (Ayarlar menüsü) iki tarafın anlaşmasını yeniden okur ve
        /// eski ihale motorlarını atar; yeni konvansiyonlar bir sonraki tekliften itibaren geçerli olur.
        /// </summary>
        private void ProfilleriTazele()
        {
            if (_anlasmaSurum == AnlasmaYonetici.Surum) return;
            _anlasmaSurum = AnlasmaYonetici.Surum;
            _anlasmaNS = AnlasmaYonetici.Mevcut(Taraf.NS);
            _anlasmaEW = AnlasmaYonetici.Mevcut(Taraf.EW);
            _motorNS = null;
            _motorEW = null;
        }

        /// <summary>
        /// AI hamlesini geciktirmek için timer (düşünme efekti).
        /// </summary>
        private System.Windows.Forms.Timer _aiTimer;

        /// <summary>
        /// AI oynayacak mı? (test için kapatılabilir)
        /// </summary>
        private bool _aiAktif = true;
        /// <summary>Sırası gelen oyuncunun tarafının ihale motoru (ilk kullanımda kurulur).</summary>
        private IhaleMotoru _ihaleMotoru
        {
            get
            {
                ProfilleriTazele();
                if (AnlasmaYonetici.TarafOf(OyuncuyaCevir(_aktifOyuncu)) == Taraf.NS)
                    return _motorNS ?? (_motorNS = new IhaleMotoru(_anlasmaNS));
                return _motorEW ?? (_motorEW = new IhaleMotoru(_anlasmaEW));
            }
            set { /* motor taraf başına _motorNS/_motorEW'de tutulur */ }
        }

        private int _sonTeklifIndex = -1;

        private string _aktifOyuncu;
        private static readonly string[] OyuncuSirasi = { "Bati", "Kuzey", "Dogu", "Guney" };

        private int _baslangicSutunu;
        private int _teklifSayisi = 0;

        // İhale Mantığı Değişkenleri
        private int _ustUstePasSayisi = 0;
        private string _sonKontratTeklifi = ""; // Örn: "4♠"
        private string _sonKontratVeren = "";   // Örn: "Guney"
        private string _kontratKozu = "";       // Örn: "♠" veya "NT"

        // DeklarasyonForm.cs sınıf seviyesine ekleyin:
        private readonly List<string> _bids = new List<string>();

        private readonly List<IhaleHamlesi> _ihaleHamleleri = new List<IhaleHamlesi>();

        // Yeni temiz deklarasyon motoru (Güney insan, diğerleri AI)
        private HumanVsAiBiddingSession _humanVsAiSession;
        private BiddingPresenter _biddingPresenter;

        // İleri alınan (redo) hamleleri tutar
        private readonly List<(string Oyuncu, string Teklif)> _ileriAlinanHamleler
            = new List<(string, string)>();

        // Her "Geri Al" tıklamasında kaç teklif silindi (İleri Al aynı bloğu geri getirir)
        private readonly Stack<int> _ileriAlinanBlokBoyutlari = new Stack<int>();

        // İleri Al sırasında tekliflerin yeniden eklenmesi "yeni hamle" sayılmaz
        private bool _ileriAliniyor = false;

        // Bir Geri Al tıklamasında silinen teklif sayısı
        private const int GeriAlAdim = 4;

        /// <summary>
        /// Geri alınacak hamle var mı?
        /// </summary>
        public bool GeriAlinabilirMi => _teklifSayisi > 0;

        /// <summary>
        /// İleri alınacak (redo) hamle var mı?
        /// </summary>
        public bool IleriAlinabilirMi => _ileriAlinanHamleler.Count > 0;

        // Grid Ölçüleri
        private const int SatirSayisi = 7;
        private const int SutunSayisi = 5;
        private const int NumW = 22;
        private const int HucreW = 26;
        private const int HucreH = 26;

        // Türkçe Briç Terimleri ve Simgeleri
        private static readonly string[] KozLabel = { "♣", "♦", "♥", "♠", "NT" };
        // ♣ yeşil, ♦ turuncu, ♥ kırmızı, ♠ siyah, NT siyah
        private static readonly Color SinekRengi = Color.FromArgb(0, 140, 0);
        private static readonly Color KaroRengi = Color.FromArgb(235, 120, 0);
        private static readonly Color KupaRengi = Color.FromArgb(220, 0, 0);
        private static readonly Color[] KozRenk = {
            SinekRengi,
            KaroRengi,
            KupaRengi,
            Color.Black,
            Color.Black
        };

        private static Color SembolRengi(char c)
        {
            switch (c)
            {
                case '♣': return SinekRengi;
                case '♦': return KaroRengi;
                case '♥': return KupaRengi;
                default: return Color.Black;
            }
        }

        public DeklarasyonForm(BricOyna bricOyna)
        {
            InitializeComponent();
            _bricOyna = bricOyna;
            StartPosition = FormStartPosition.Manual;

            if (_bricOyna != null) this.Owner = _bricOyna.SahipPencere;   // gömülü masada üst düzey pencere

            this.DoubleBuffered = true;
            this.SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer, true);
            this.UpdateStyles();

            EnableDoubleBuffer(panelGrid);
            EnableDoubleBuffer(lstIhale);

            this.FormClosing += DeklarasyonForm_FormClosing;
            this.FormClosed += DeklarasyonForm_FormClosed;

            // 🔹 Yeni ihale oturumunu hazırla
            _anlasmaNS = AnlasmaYonetici.Mevcut(Taraf.NS);
            _anlasmaEW = AnlasmaYonetici.Mevcut(Taraf.EW);
            _anlasmaSurum = AnlasmaYonetici.Surum;
            _humanVsAiSession = null;
            _biddingPresenter = null;

            System.Diagnostics.Debug.WriteLine("[DeklarasyonForm] Yeni ihale oturumu hazır.");
        }

        private static void EnableDoubleBuffer(Control c)
        {
            if (c == null) return;
            typeof(Control).InvokeMember("DoubleBuffered",
                System.Reflection.BindingFlags.SetProperty | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, c, new object[] { true });
        }

        public void IzinliKapat()
        {
            _kapanmayaIzinVerildi = true;
            this.Close();
        }

        private void DeklarasyonForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            // Uygulama tamamen kapanıyorsa engel koyma
            if (e.CloseReason == CloseReason.ApplicationExitCall ||
                e.CloseReason == CloseReason.WindowsShutDown ||
                e.CloseReason == CloseReason.TaskManagerClosing)
            {
                return;
            }

            // İzinli kapatma ise devam et
            if (_kapanmayaIzinVerildi)
            {
                return;
            }

            // Kullanıcı X'e bastı → tüm formları kapat, AnaSayfa'ya dön
            if (e.CloseReason == CloseReason.UserClosing)
            {
                _kapanmayaIzinVerildi = true;

                // Açık DekBasForm'ları kapat
                foreach (Form f in Application.OpenForms.Cast<Form>()
                            .Where(f => f is DekBasForm)
                            .ToArray())
                {
                    f.Close();
                }

                // BricOyna'yı kapat
                _bricOyna?.Close();
            }
        }

        private void DeklarasyonForm_FormClosed(object sender, FormClosedEventArgs e)
        {
            OgrenmeKapat();
            IpucuYanipSonmeyiDurdur();

            // Bekleyen AI zamanlayıcısı kapanmış forma teklif yazmaya çalışmasın
            _aiTimer?.Stop();
            _aiTimer?.Dispose();
            _aiTimer = null;

            _bricOyna?.SetGameControlsEnabled(true);
        }

        private void DeklarasyonForm_Load(object sender, EventArgs e)
        {
            if (_bricOyna?.playZonePanel != null)
            {
                Point ekran = _bricOyna.playZonePanel.PointToScreen(Point.Empty);
                Size boyut = _bricOyna.playZonePanel.Size;
                this.Location = new Point(
                    ekran.X + (boyut.Width - this.Width) / 2,
                    ekran.Y + (boyut.Height - this.Height) / 2
                );
            }

            TurkcelestirButonlar();
            _aktifOyuncu = _bricOyna?.ActivePlayer.ToString();
            _baslangicSutunu = Math.Max(0, OyuncuSutunIndex(_aktifOyuncu));
            IsaretleAktifOyuncu();

            if (btnDouble != null) btnDouble.Enabled = false;
            if (btnRedouble != null) btnRedouble.Enabled = false;
            if (btnPass != null) btnPass.Enabled = true;

            this.BackColor = Color.FromArgb(236, 233, 216);
            if (lstIhale != null) { lstIhale.BackColor = Color.White; lstIhale.Font = new Font(lstIhale.Font.FontFamily, 9.25F, lstIhale.Font.Style); }
            if (panelGrid != null) panelGrid.BackColor = Color.FromArgb(236, 233, 216);

            _bricOyna?.SetGameControlsEnabled(false);

            System.Diagnostics.Debug.WriteLine(
                $"[DeklarasyonForm_Load] Aktif oyuncu: {_aktifOyuncu}, " +
                $"BricOyna.ActivePlayer: {_bricOyna?.ActivePlayer}, " +
                $"baslangicSutunu: {_baslangicSutunu}");

            // 🔹 İLK AI TETİKLEMESİ
            // Form açıldığında sıra AI'deyse (Batı/Kuzey/Doğu) ihale hemen başlasın.
            // Önceden sadece SonrakiOyuncuyaGec içinde vardı; dealer AI olunca
            // ihale hiç başlamıyordu.
            AITetikle();
        }

        private void IsaretleAktifOyuncu()
        {
            // DeklarasyonForm üzerindeki etiketler
            if (lblWest != null) lblWest.Text = KoltukHaritasi.Ad(Player.Bati);
            if (lblNorth != null) lblNorth.Text = KoltukHaritasi.Ad(Player.Kuzey);
            if (lblEast != null) lblEast.Text = KoltukHaritasi.Ad(Player.Dogu);
            if (lblSouth != null) lblSouth.Text = KoltukHaritasi.Ad(Player.Guney);

            switch (_aktifOyuncu)
            {
                case "Bati": if (lblWest != null) lblWest.Text = KoltukHaritasi.Ad(Player.Bati) + "*"; break;
                case "Kuzey": if (lblNorth != null) lblNorth.Text = KoltukHaritasi.Ad(Player.Kuzey) + "*"; break;
                case "Dogu": if (lblEast != null) lblEast.Text = KoltukHaritasi.Ad(Player.Dogu) + "*"; break;
                case "Guney": if (lblSouth != null) lblSouth.Text = KoltukHaritasi.Ad(Player.Guney) + "*"; break;
            }

            // Ana oyun formundaki (BricOyna) kart altı isim etiketini SARI yap
            _bricOyna?.AktifOyuncuEtiketiniGuncelle(_aktifOyuncu);
        }

        private void SonrakiOyuncuyaGec()
        {
            System.Diagnostics.Debug.WriteLine(
        $"[SonrakiOyuncuyaGec] ÇAĞRILDI — aktif: {_aktifOyuncu}, " +
        $"çağıran: {new System.Diagnostics.StackTrace().GetFrame(1)?.GetMethod()?.Name}");

            if (string.IsNullOrEmpty(_aktifOyuncu)) return;

            int idx = Array.IndexOf(OyuncuSirasi, _aktifOyuncu);
            if (idx < 0) return;

            idx = (idx + 1) % OyuncuSirasi.Length;
            _aktifOyuncu = OyuncuSirasi[idx];

            IsaretleAktifOyuncu();
            KontrolluButonlariGuncelle();

            // 🔹 AI sırası mı? Tetikle
            AITetikle();
        }

        private void TurkcelestirButonlar()
        {
            if (BtnIhaleYorum != null) BtnIhaleYorum.Text = "İhale Yorumu";
            if (btnFlowcharts != null) btnFlowcharts.Text = "Akış Şeması";
            if (btnHint != null) btnHint.Text = "İpucu";
            if (btnPass != null) btnPass.Text = "Pas";
            if (btnDouble != null) btnDouble.Text = "Kontr";
            if (btnRedouble != null) btnRedouble.Text = "S.Kontr";
        }

        private static int LinearIndex(int r, int s) => r * SutunSayisi + s;

        private void PanelGrid_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            Color bgGri = Color.FromArgb(180, 180, 180);
            Color cizgiKoyu = Color.FromArgb(100, 100, 100);

            using (Font fontKoz = new Font("Arial", 16F, FontStyle.Bold))
            using (Font fontSA = new Font("Arial", 9.5F, FontStyle.Bold))
            using (Font fontNum = new Font("Arial", 10F, FontStyle.Regular))
            using (StringFormat sfCenter = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            })
            {
                for (int r = 0; r < SatirSayisi; r++)
                {
                    int seviye = r + 1;
                    int y = r * HucreH;

                    RectangleF numRect = new RectangleF(0, y, NumW, HucreH);
                    using (SolidBrush numBg = new SolidBrush(this.panelGrid.BackColor))
                        g.FillRectangle(numBg, numRect);

                    g.DrawString(seviye.ToString() + ".", fontNum, Brushes.Black, numRect, sfCenter);

                    for (int s = 0; s < SutunSayisi; s++)
                    {
                        int x = NumW + s * HucreW;
                        Rectangle rect = new Rectangle(x, y, HucreW, HucreH);

                        // Her hücrenin arka planını gri yap (ipucu hücresi yanıp sönerken altın sarısı)
                        bool ipucuHucresi = _ipucuAcik && r == _ipucuSatir && s == _ipucuSutun;
                        using (SolidBrush bgBr = new SolidBrush(ipucuHucresi ? Color.Gold : bgGri))
                            g.FillRectangle(bgBr, rect);

                        // Her hücrenin kenarlığını çiz
                        using (Pen p = new Pen(cizgiKoyu))
                            g.DrawRectangle(p, rect);

                        // Aktif hücreleri belirle
                        // Eğer hücre indeksi _sonTeklifIndex'ten büyükse VEYA
                        // _sonTeklifIndex -1 ise (henüz teklif yoksa), tüm hücreler aktif
                        bool aktif = (_sonTeklifIndex == -1) || (LinearIndex(r, s) > _sonTeklifIndex);

                        if (aktif)
                        {
                            Font kf = (s == 4) ? fontSA : fontKoz;

                            using (SolidBrush kozBr = new SolidBrush(KozRenk[s]))
                            {
                                RectangleF textRect = rect;
                                if (s < 4) textRect.Y -= 1;

                                g.DrawString(KozLabel[s], kf, kozBr, textRect, sfCenter);
                            }
                        }
                        // Aktif değilse içi boş gri kutu kalır
                    }
                }

                using (Pen outerPen = new Pen(cizgiKoyu, 1f))
                    g.DrawRectangle(outerPen, 0, 0, NumW + SutunSayisi * HucreW, SatirSayisi * HucreH);
            }
        }

        private static int OyuncuSutunIndex(string oyuncu)
        {
            switch (oyuncu)
            {
                case "Bati": return 0;
                case "Kuzey": return 1;
                case "Dogu": return 2;
                case "Guney": return 3;
                default: return -1;
            }
        }

        private void EkleIhaleGecmisi(string oyuncu, string deger)
        {
            IpucuYanipSonmeyiDurdur();   // teklif verildi: ipucu vurgusu biter
            int col = OyuncuSutunIndex(oyuncu);
            if (col < 0) return;

            int globalIndex = _baslangicSutunu + _teklifSayisi;
            int row = globalIndex / 4;

            while (lstIhale.Items.Count <= row)
                lstIhale.Items.Add(new ListViewItem(new string[] { "", "", "", "" }));

            ListViewItem satir = lstIhale.Items[row];
            while (satir.SubItems.Count < 4) satir.SubItems.Add("");

            // Yorum satırları kaldırıldı, değer hücreye yazılıyor:
            satir.SubItems[col].Text = deger;
            lstIhale.EnsureVisible(row);
            lstIhale.Refresh();

            // teklifleri kaydet
            _bids.Add(deger);

            // Yeni bir hamle yapıldıysa (İleri Al değilse) ileri alınacak bölüm geçersizdir
            if (!_ileriAliniyor)
            {
                _ileriAlinanHamleler.Clear();
                _ileriAlinanBlokBoyutlari.Clear();
            }

            _teklifSayisi++;

            // İhale geçmişi (menüdeki İhale Göster / açık IhaleGecmisiForm) güncel kalsın
            _bricOyna?.IhaleGecmisiniKaydet(_bids, OyuncuSirasi[_baslangicSutunu]);

            // 🔹 BricOyna'daki BtnGeriAl / BtnileriAl durumlarını güncelle
            _bricOyna?.GeriAlIleriAlButonlariniGuncelle();

            _ihaleHamleleri.Add(new IhaleHamlesi
            {
                Oyuncu = OyuncuyaCevir(oyuncu),
                Teklif = deger,
                Sira = _ihaleHamleleri.Count + 1,
                GecerliMi = true
            });
            // 🔹 Grid'i yenile
            panelGrid?.Invalidate();

        }

        private void LstIhale_DrawSubItem(object sender, DrawListViewSubItemEventArgs e)
        {
            // Arka planı çiz (seçili durum vs. için)
            e.DrawBackground();

            string text = e.SubItem.Text;
            if (string.IsNullOrEmpty(text)) return;

            Graphics g = e.Graphics;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            Font font = e.Header.ListView.Font;
            Rectangle rect = e.Bounds;
            char son = text[text.Length - 1];

            if (text.Length > 1 && (son == '♣' || son == '♦' || son == '♥' || son == '♠'))
            {
                // "1♦" → '1' siyah, '♦' kendi renginde (♣ yeşil, ♦ turuncu, ♥ kırmızı, ♠ siyah)
                string level = text.Substring(0, text.Length - 1);
                string suit = text.Substring(text.Length - 1);

                SizeF levelSize = g.MeasureString(level, font);
                using (SolidBrush blackBrush = new SolidBrush(Color.Black))
                    g.DrawString(level, font, blackBrush, rect.X + 2, rect.Y + 4);

                using (SolidBrush suitBrush = new SolidBrush(SembolRengi(son)))
                using (Font suitFont = new Font("Arial", font.Size + 1.5F, FontStyle.Bold))
                    g.DrawString(suit, suitFont, suitBrush, rect.X + 2 + (int)levelSize.Width - 3, rect.Y + 3);
            }
            else
            {
                // Pas, Dbl, RDbl, NT: siyah
                using (SolidBrush textBrush = new SolidBrush(Color.Black))
                    g.DrawString(text, font, textBrush, rect.X + 2, rect.Y + 4);
            }
        }

        // --- Buton Tıklama Olayları ---



        private void BtnPass_Click(object sender, EventArgs e)
        {
            if (!OgrenmeInsanTeklifiOnayla("Pas")) return;
            EkleIhaleGecmisi(_aktifOyuncu, "Pas");
            _ustUstePasSayisi++;

            // 🔹 YENİ: Pas yapıldı, geri alınabilir hale geldi
            _bricOyna?.GeriAlButonunuAktifEt();

            if (IhaleBittiMi())
            {
                IhaleyiSonlandir();
                return;
            }

            SyncHumanVsAiSession();
            SonrakiOyuncuyaGec();
        }


        private AkisSemasiForm _akisSemasiForm;

        private void BtnFlowcharts_Click(object sender, EventArgs e)
        {
            // Akış Şeması: modsuz pencere (ihale sürerken açık kalabilir); açıksa öne getirilir
            if (_akisSemasiForm != null && !_akisSemasiForm.IsDisposed)
            {
                if (_akisSemasiForm.WindowState == FormWindowState.Minimized) _akisSemasiForm.WindowState = FormWindowState.Normal;
                _akisSemasiForm.Activate();
                return;
            }
            var f = new AkisSemasiForm();
            f.DurumKaynagi = IhaleDurumuOlustur;      // "Elime göre yol": sıradaki oyuncunun eli ve ihale geçmişi
            if (!f.Hazirla()) { f.Dispose(); return; }
            _akisSemasiForm = f;
            f.FormClosed += (s, a) => { if (_akisSemasiForm == f) _akisSemasiForm = null; };
            f.Show(this);
        }

        /// <summary>
        /// Metindeki ♣ ♦ ♥ ♠ sembollerini kendi renginde (♣ yeşil, ♦ turuncu, ♥ kırmızı, ♠ siyah)
        /// gösteren küçük bilgi penceresi. MessageBox renk desteklemediği için kullanılır.
        /// </summary>
        public static void RenkliMesajGoster(IWin32Window sahip, string baslik, string metin)
        {
            using (var f = RenkliMesajFormuKur(baslik, metin))
            {
                if (sahip != null) f.ShowDialog(sahip); else f.ShowDialog();
            }
        }

        /// <summary>
        /// Aynı renkli mesaj, ama modal DEĞİL: açıkken diğer pencereler (ör. Oynanan Eller) kullanılabilir.
        /// Mesaj kapanınca <paramref name="kapandi"/> çağrılır.
        /// </summary>
        public static void RenkliMesajGosterModelsiz(Form sahip, string baslik, string metin, Action kapandi, Control ortala = null)
        {
            var f = RenkliMesajFormuKur(baslik, metin);
            f.FormClosed += (s, e) => { f.Dispose(); if (kapandi != null) kapandi(); };
            if (ortala != null)
            {
                f.StartPosition = FormStartPosition.Manual;
                // Boyut, kendi Shown olayında güncelleniyor; ondan sonra verilen kontrolün ortasına al
                f.Shown += (s, e) =>
                {
                    try
                    {
                        var merkez = ortala.PointToScreen(new Point(ortala.Width / 2, ortala.Height / 2));
                        f.Location = new Point(merkez.X - f.Width / 2, merkez.Y - f.Height / 2);
                    }
                    catch { }
                };
            }
            if (sahip != null) f.Show(sahip); else f.Show();
        }

        private static Form RenkliMesajFormuKur(string baslik, string metin)
        {
            {
                var f = new Form();
                f.Text = baslik;
                f.FormBorderStyle = FormBorderStyle.FixedDialog;
                f.StartPosition = FormStartPosition.CenterParent;
                f.MaximizeBox = false; f.MinimizeBox = false; f.ShowInTaskbar = false;
                f.ClientSize = new Size(400, 200);

                var rtb = new RichTextBox
                {
                    ReadOnly = true,
                    BorderStyle = BorderStyle.None,
                    BackColor = f.BackColor,
                    Font = new Font("Segoe UI", 10F),
                    ScrollBars = RichTextBoxScrollBars.None,
                    TabStop = false,
                    Location = new Point(16, 14),
                    Size = new Size(368, 140),
                    Cursor = Cursors.Default
                };
                rtb.Text = metin;
                for (int i = 0; i < rtb.TextLength; i++)
                {
                    char c = rtb.Text[i];
                    if (c == '♣' || c == '♦' || c == '♥' || c == '♠')
                    {
                        rtb.Select(i, 1);
                        rtb.SelectionColor = SembolRengi(c);
                        rtb.SelectionFont = new Font("Arial", 11.5F, FontStyle.Bold);
                    }
                }
                rtb.Select(0, 0);
                rtb.ContentsResized += (s, e) => { rtb.Height = e.NewRectangle.Height + 6; };
                f.Controls.Add(rtb);

                var tamam = new Button { Text = "Tamam", DialogResult = DialogResult.OK, Size = new Size(90, 28) };
                tamam.Click += (s, e) => f.Close();   // modal olmayan pencerede DialogResult tek başına kapatmaz
                f.Controls.Add(tamam);
                f.AcceptButton = tamam;
                f.CancelButton = tamam;

                f.Shown += (s, e) =>
                {
                    f.ClientSize = new Size(400, rtb.Bottom + 14 + tamam.Height + 14);
                    tamam.Location = new Point((f.ClientSize.Width - tamam.Width) / 2, rtb.Bottom + 14);
                };
                return f;
            }
        }

        /// <summary>
        /// Ortağın 1 seviye renk açılışına, rakipler hiç teklif vermemişken ve biz ilk kez konuşurken
        /// verilen 2 seviye yeni renk, ortağın renginden yüksek sıradaysa sıçramalı yeni renktir (1♦-2♥, 1♣-2♦...).
        /// </summary>
        private static bool SicramaliYeniRenkMi(IhaleDurumu durum, string teklif)
        {
            if (string.IsNullOrEmpty(teklif) || teklif.Length != 2 || teklif[0] != '2') return false;
            if (durum.RakipActiMi() || durum.KendiTeklifleri.Any(t => t != "Pas")) return false;
            var ortak = durum.PartnerTeklifleri.Where(t => t != "Pas").ToList();
            if (ortak.Count != 1 || ortak[0].Length != 2 || ortak[0][0] != '1') return false;
            const string sira = "♣♦♥♠";
            int ortakSira = sira.IndexOf(ortak[0][1]);
            int bizimSira = sira.IndexOf(teklif[1]);
            return ortakSira >= 0 && bizimSira > ortakSira;
        }

        /// <summary>BricOyna menüsünden / araç çubuğundan İpucu: İpucu düğmesiyle aynı işi yapar.</summary>
        public void IpucuGoster() { BtnHint_Click(this, EventArgs.Empty); }

        // ─── İpucu: önerilen teklifin düğmesi (Pas / Dbl / RDbl) ya da ızgara hücresi yanıp söner ───
        // Bir teklif verilince, yeni ipucu istenince ya da pencere kapanınca durur.
        private System.Windows.Forms.Timer _ipucuTimer;
        private bool _ipucuAcik;
        private Button _ipucuDugme;
        private Color _ipucuDugmeEskiRenk;
        private bool _ipucuDugmeEskiVisual;
        private int _ipucuSatir = -1, _ipucuSutun = -1;
        private const int IpucuYanipSonmeMs = 450;

        private void IpucuYanipSonmeBaslat(string teklif)
        {
            IpucuYanipSonmeyiDurdur();
            if (string.IsNullOrEmpty(teklif)) return;

            Button dugme = null;
            int satir = -1, sutun = -1;
            switch (teklif)
            {
                case "Pas": case "PAS": dugme = btnPass; break;
                case "Dbl": case "Kontr": case "X": dugme = btnDouble; break;
                case "RDbl": case "XX": dugme = btnRedouble; break;
                default:
                    if (teklif.Length >= 2 && teklif[0] >= '1' && teklif[0] <= '7')
                    {
                        int s = Array.IndexOf(KozLabel, teklif.Substring(1));
                        if (s >= 0) { satir = teklif[0] - '1'; sutun = s; }
                    }
                    break;
            }
            if (dugme == null && satir < 0) return;

            _ipucuDugme = dugme;
            _ipucuSatir = satir; _ipucuSutun = sutun;
            if (dugme != null) { _ipucuDugmeEskiRenk = dugme.BackColor; _ipucuDugmeEskiVisual = dugme.UseVisualStyleBackColor; }
            _ipucuAcik = true;
            IpucuYanipSonmeCiz();

            _ipucuTimer = new System.Windows.Forms.Timer { Interval = IpucuYanipSonmeMs };
            _ipucuTimer.Tick += (s, e) => { _ipucuAcik = !_ipucuAcik; IpucuYanipSonmeCiz(); };
            _ipucuTimer.Start();
        }

        private void IpucuYanipSonmeCiz()
        {
            if (_ipucuDugme != null && !_ipucuDugme.IsDisposed)
            {
                if (_ipucuAcik) { _ipucuDugme.UseVisualStyleBackColor = false; _ipucuDugme.BackColor = Color.Gold; }
                else { _ipucuDugme.BackColor = _ipucuDugmeEskiRenk; _ipucuDugme.UseVisualStyleBackColor = _ipucuDugmeEskiVisual; }
            }
            if (_ipucuSatir >= 0 && panelGrid != null && !panelGrid.IsDisposed)
                panelGrid.Invalidate(new Rectangle(NumW + _ipucuSutun * HucreW, _ipucuSatir * HucreH, HucreW + 1, HucreH + 1));
        }

        private void IpucuYanipSonmeyiDurdur()
        {
            if (_ipucuTimer != null) { _ipucuTimer.Stop(); _ipucuTimer.Dispose(); _ipucuTimer = null; }
            if (_ipucuDugme != null && !_ipucuDugme.IsDisposed)
            {
                _ipucuDugme.BackColor = _ipucuDugmeEskiRenk;
                _ipucuDugme.UseVisualStyleBackColor = _ipucuDugmeEskiVisual;
            }
            _ipucuDugme = null;
            bool hucreVardi = _ipucuSatir >= 0;
            _ipucuAcik = false;
            if (hucreVardi && panelGrid != null && !panelGrid.IsDisposed) panelGrid.Invalidate();
            _ipucuSatir = -1; _ipucuSutun = -1;
        }

        // F2 = İpucu (Briç Oyna penceresiyle aynı kısayol; ihale penceresi etkinken de çalışır)
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.F2)
            {
                IpucuGoster();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void BtnHint_Click(object sender, EventArgs e)
        {
            // İpucu: sırası gelen oyuncu için ihale motorunun önerdiği teklif
            try
            {
                var aktifP = OyuncuyaCevir(_aktifOyuncu);
                var el = _bricOyna?.GetOyuncuEli(aktifP) ?? new List<Card>();
                if (el.Count != 13)
                {
                    MessageBox.Show(this, "İpucu için el bulunamadı.", "İpucu", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                SyncHumanVsAiSession();
                var durum = IhaleDurumuOlustur();
                if (_ihaleMotoru == null)
                    _ihaleMotoru = new IhaleMotoru(_anlasma);

                string teklif = _ihaleMotoru.TeklifVer(durum);
                if (string.IsNullOrEmpty(teklif)) teklif = "Pas";

                // Yasallık kontrolü: yasadışıysa Pas önerilir
                try
                {
                    var aday = Bid.Parse(teklif);
                    if (_humanVsAiSession != null &&
                        !BidValidator.IsLegal(_humanVsAiSession.State, aktifP, aday))
                        teklif = "Pas";
                }
                catch { teklif = "Pas"; }

                string kural = _ihaleMotoru.SonKonvansiyonAdi;
                var sb = new System.Text.StringBuilder();
                sb.AppendLine("Önerilen teklif: " + teklif);
                if (!string.IsNullOrEmpty(kural))
                    sb.AppendLine("Kural: " + kural);
                if (SicramaliYeniRenkMi(durum, teklif))
                    sb.AppendLine("Sıçramalı yeni renk: oyun zorlaması");
                sb.AppendLine();
                sb.AppendLine("Elinizin değeri: " + ElDegerlendirici.HCP(el) + " HP");
                sb.AppendLine("Dağılım: ♠" + ElDegerlendirici.RenkUzunlugu(el, "Maça") +
                              " ♥" + ElDegerlendirici.RenkUzunlugu(el, "Kupa") +
                              " ♦" + ElDegerlendirici.RenkUzunlugu(el, "Karo") +
                              " ♣" + ElDegerlendirici.RenkUzunlugu(el, "Sinek"));
                IpucuYanipSonmeBaslat(teklif);
                if (AnaSayfa.OyunPlani.IpucuPenceresiniGoster)
                    RenkliMesajGoster(this, "İpucu", sb.ToString());
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("[İpucu] HATA: " + ex.Message);
                MessageBox.Show(this, "İpucu hesaplanamadı.", "İpucu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void BtnDouble_Click(object sender, EventArgs e)
        {
            if (!OgrenmeInsanTeklifiOnayla("Dbl")) return;
            EkleIhaleGecmisi(_aktifOyuncu, "Dbl");

            // 🔹 Kontr da bir tekliftir → pas sayacını sıfırla
            _ustUstePasSayisi = 0;

            // 🔹 Geri al butonunu aktif et
            _bricOyna?.GeriAlButonunuAktifEt();

            SyncHumanVsAiSession();
            SonrakiOyuncuyaGec();
        }

        private void BtnRedouble_Click(object sender, EventArgs e)
        {
            if (!OgrenmeInsanTeklifiOnayla("RDbl")) return;
            EkleIhaleGecmisi(_aktifOyuncu, "RDbl");

            // 🔹 S.Kontr da bir tekliftir → pas sayacını sıfırla
            _ustUstePasSayisi = 0;

            // 🔹 Geri al butonunu aktif et
            _bricOyna?.GeriAlButonunuAktifEt();

            SyncHumanVsAiSession();
            SonrakiOyuncuyaGec();
        }

        private bool IhaleBittiMi()
        {
            // Oturum (_humanVsAiSession) gecikmeli senkronize olduğu için
            // bitiş kararı doğrudan _bids listesinden verilir.
            int sonGercek = -1;
            for (int i = _bids.Count - 1; i >= 0; i--)
            {
                string b = _bids[i];
                if (b != "Pas" && b != "PAS" && b != "Dbl" && b != "RDbl")
                {
                    sonGercek = i;
                    break;
                }
            }

            // Sondaki ardışık Pas sayısı (araya girmiş Dbl/RDbl, bu sayıyı bozmaz:
            // "1♣ Dbl Pas Pas Pas" ve "1♣ Dbl RDbl Pas Pas Pas" ihaleyi bitirir).
            int sondakiPas = 0;
            for (int i = _bids.Count - 1; i >= 0; i--)
            {
                if (_bids[i] == "Pas" || _bids[i] == "PAS") sondakiPas++;
                else break;
            }

            // Hiç gerçek teklif yok: 4 pas; varsa son tekliften sonra 3 pas
            return sonGercek < 0 ? sondakiPas >= 4 : sondakiPas >= 3;
        }

        /// <summary>
        /// BricOyna'daki BtnGeriAl tarafından çağrılır: son 4 teklifi (daha azı varsa
        /// hepsini) geri alır. Liste, grid ve aktif oyuncu bu duruma göre yeniden kurulur.
        /// </summary>
        public void SonHamleyiGeriAl()
        {
            if (_bids.Count == 0) return;

            // Bekleyen AI hamlesi varsa iptal et
            _aiTimer?.Stop();
            _aiTimer?.Dispose();
            _aiTimer = null;

            int adet = Math.Min(GeriAlAdim, _bids.Count);
            for (int i = 0; i < adet; i++)
            {
                int son = _bids.Count - 1;
                string oyuncu = OyuncuSirasi[(_baslangicSutunu + son) % 4];

                // En son teklif önce eklenir → listenin sonunda EN ESKİ silinen kalır
                _ileriAlinanHamleler.Add((oyuncu, _bids[son]));

                _bids.RemoveAt(son);
                if (_ihaleHamleleri.Count > _bids.Count)
                    _ihaleHamleleri.RemoveAt(_ihaleHamleleri.Count - 1);
            }
            _ileriAlinanBlokBoyutlari.Push(adet);

            DurumuTekliflerdenYenidenKur();

            // Sıra AI'daysa ihale devam etsin (kısa gecikme: bu sürede İleri Al basılabilir)
            AITetikle();
        }

        /// <summary>
        /// Teklif listesi (_bids) değiştikten sonra tüm görünümü ve durumu yeniden kurar:
        /// ihale listesi, teklif tablosunda (grid) aktif hücreler, kontrat bilgileri,
        /// aktif oyuncu, Kontr / S.Kontr butonları ve BricOyna tarafındaki ihale geçmişi.
        /// </summary>
        private void DurumuTekliflerdenYenidenKur()
        {
            // 1. İhale listesini baştan doldur
            lstIhale.BeginUpdate();
            try
            {
                lstIhale.Items.Clear();
                for (int i = 0; i < _bids.Count; i++)
                {
                    int global = _baslangicSutunu + i;
                    int satir = global / 4;
                    int sutun = global % 4;

                    while (lstIhale.Items.Count <= satir)
                        lstIhale.Items.Add(new ListViewItem(new string[] { "", "", "", "" }));

                    lstIhale.Items[satir].SubItems[sutun].Text = _bids[i];
                }
            }
            finally
            {
                lstIhale.EndUpdate();
            }
            if (lstIhale.Items.Count > 0)
                lstIhale.EnsureVisible(lstIhale.Items.Count - 1);
            lstIhale.Refresh();

            _teklifSayisi = _bids.Count;

            // 2. Kontrat bilgileri ve teklif tablosu: son GERÇEK tekliften sonrası aktif
            _sonKontratTeklifi = "";
            _sonKontratVeren = "";
            _kontratKozu = "";
            _sonTeklifIndex = -1;
            _ustUstePasSayisi = 0;

            for (int i = 0; i < _bids.Count; i++)
            {
                string b = _bids[i];
                if (b == "Pas" || b == "PAS" || b == "Dbl" || b == "RDbl") continue;

                _sonKontratTeklifi = b;
                _sonKontratVeren = OyuncuSirasi[(_baslangicSutunu + i) % 4];
                _kontratKozu = b.Length > 1 ? b.Substring(1) : "";
                _sonTeklifIndex = TeklifGridIndexHesapla(b);
            }

            for (int i = _bids.Count - 1; i >= 0; i--)
            {
                if (_bids[i] == "Pas" || _bids[i] == "PAS") _ustUstePasSayisi++;
                else break;
            }

            // 3. Sıra kimde?
            _aktifOyuncu = OyuncuSirasi[(_baslangicSutunu + _bids.Count) % 4];
            IsaretleAktifOyuncu();

            // 4. Tablo + butonlar
            panelGrid?.Invalidate();
            UpdateBiddingButtonsState();

            // 5. BricOyna: ihale geçmişi + Geri Al / İleri Al butonları
            _bricOyna?.IhaleGecmisiniKaydet(_bids, OyuncuSirasi[_baslangicSutunu]);
            _bricOyna?.GeriAlIleriAlButonlariniGuncelle();
        }

        /// <summary>
        /// "2♣" gibi bir teklifi grid indeksine çevirir.
        /// Grid: Satır = seviye (1-7), Sütun = koz (♣=0, ♦=1, ♥=2, ♠=3, NT=4)
        /// </summary>
        private static int TeklifGridIndexHesapla(string teklif)
        {
            if (string.IsNullOrEmpty(teklif) || teklif.Length < 2) return -1;

            // Seviye her zaman ilk karakterdir (1-7); koz geri kalanıdır ("♣", "♦", "♥", "♠", "NT").
            // NOT: Eski kod seviyeyi "1N" gibi ayrıştırmaya çalışıp NT tekliflerinde -1 döndürüyordu;
            //      bu yüzden 1NT sonrası ızgarada hiçbir hücre gizlenmiyordu.
            int seviye = teklif[0] - '0';
            string koz = teklif.Substring(1).Trim();

            if (seviye < 1 || seviye > 7) return -1;

            int sutun = -1;
            switch (koz)
            {
                case "♣": sutun = 0; break;
                case "♦": sutun = 1; break;
                case "♥": sutun = 2; break;
                case "♠": sutun = 3; break;
                case "NT":
                case "N":
                case "T": sutun = 4; break;
                default: return -1;
            }

            int satir = seviye - 1;
            return satir * 5 + sutun;
        }

        /// <summary>
        /// BricOyna'daki BtnileriAl tarafından çağrılır: en son geri alınan bölümü
        /// (en fazla 4 teklif) aynı sırayla tekrar uygular.
        /// </summary>
        public void SonHamleyiIleriAl()
        {
            if (_ileriAlinanHamleler.Count == 0) return;

            _aiTimer?.Stop();
            _aiTimer?.Dispose();
            _aiTimer = null;

            int adet = _ileriAlinanBlokBoyutlari.Count > 0
                ? _ileriAlinanBlokBoyutlari.Pop()
                : Math.Min(GeriAlAdim, _ileriAlinanHamleler.Count);
            adet = Math.Min(adet, _ileriAlinanHamleler.Count);

            _ileriAliniyor = true;
            try
            {
                for (int i = 0; i < adet; i++)
                {
                    var hamle = _ileriAlinanHamleler[_ileriAlinanHamleler.Count - 1];
                    _ileriAlinanHamleler.RemoveAt(_ileriAlinanHamleler.Count - 1);
                    EkleIhaleGecmisi(hamle.Oyuncu, hamle.Teklif);
                }
            }
            finally
            {
                _ileriAliniyor = false;
            }

            DurumuTekliflerdenYenidenKur();

            if (IhaleBittiMi())
            {
                IhaleyiSonlandir();
                return;
            }

            AITetikle();
        }

        // ═══════════════════════════════════════════════════════════════════
        // 🔹 İHALE SONLANDIRMA — GÜNCELLENDİ
        // ═══════════════════════════════════════════════════════════════════
        // Deklaran Kuzey ise: bilgi mesajı göster → Tamam → N↔S ve E↔W
        // el değişimi uygula. Böylece insan (Güney) deklaran olur, Kuzey
        // dummy olur, Batı açılış kartını oynar.
        // ═══════════════════════════════════════════════════════════════════
        private void IhaleyiSonlandir()
        {
            if (_humanVsAiSession != null)
            {
                RefreshContractFieldsFromSession();
            }

            if (string.IsNullOrEmpty(_sonKontratTeklifi))
            {
                MessageBox.Show("Tüm oyuncular Pas geçti. El oynanmadan kapatılıyor.",
                    "İhale Bitti", MessageBoxButtons.OK, MessageBoxIcon.Information);
                _bricOyna?.DortPasSonrasiYeniEliBaslat();
                IzinliKapat();
                return;
            }

            string deklaran = DeklaraniBul(_sonKontratVeren, _kontratKozu);
            bool elDegisimiYapildi = false;

            // 🔹 İhale bitti bilgi mesajı: kontrat, deklaran, atak, dağıtıcı, zon
            string kontrEk = KontrDurumunuBul() == 2 ? " XX" : KontrDurumunuBul() == 1 ? " X" : "";
            string bilgiDeklaran = KoltukHaritasi.Ad(OyuncuyaCevir(deklaran));
            string bilgiAtak = KoltukHaritasi.Ad(OyuncuyaCevir(SolRakipBul(deklaran)));
            string bilgiDagitici = _bricOyna != null ? _bricOyna.DealerAdi : null;
            string bilgiZon = _bricOyna != null ? _bricOyna.ZonAdi : null;
            string bilgiElNo = _bricOyna != null ? _bricOyna.Seed.ToString() : null;
            if (deklaran != "Kuzey")
                IhaleBilgiForm.Goster(this, "İhale Bitti", _sonKontratTeklifi, kontrEk, bilgiDeklaran, bilgiAtak, bilgiDagitici, bilgiZon, bilgiElNo);

            // ═══════════════════════════════════════════════════════════════
            // 🔹 SADECE Deklaran Kuzey ise: bilgi mesajı → Tamam → takas
            // ═══════════════════════════════════════════════════════════════
            if (deklaran == "Kuzey")
            {
                IhaleBilgiForm.Goster(this, "El Değişimi", _sonKontratTeklifi, kontrEk, bilgiDeklaran, bilgiAtak, bilgiDagitici, bilgiZon, bilgiElNo,
                    "Kontrat " + KoltukHaritasi.Ad(Player.Kuzey) + " oyuncusunda kaldı.\n\n" +
                    "El değişimi yapılacak:\n" +
                    "•  Kuzey ile Güney elleri yer değiştirecek\n" +
                    "•  Doğu ile Batı elleri yer değiştirecek\n\n" +
                    "Böylece siz deklaran olacak, " + KoltukHaritasi.Ad(Player.Kuzey) + " dummy olacak\n" +
                    "ve Batı ilk kartını oynayacaktır.");

                _bricOyna?.DeklarasyonElDegisiminiUygula();
                elDegisimiYapildi = true;

                System.Diagnostics.Debug.WriteLine(
                    "[IhaleyiSonlandir] Deklaran Kuzey → el değişimi uygulandı.");
            }

            // Takas sonrası gerçek deklaran ve sol rakip (açılış yapacak oyuncu)
            string gercekDeklaran = elDegisimiYapildi ? "Guney" : deklaran;
            string solRakip = SolRakipBul(gercekDeklaran);

            // İhale geçmişini ve başlayan oyuncuyu BricOyna'ya kaydet
            _bricOyna?.IhaleGecmisiniKaydet(_bids, OyuncuSirasi[_baslangicSutunu]);

            // 🔹 KRİTİK EKLEME: Oyun başlamadan önce açık DekBasForm'ları kapat!
            // Aksi halde DeklarasyonForm kapanınca arkada kalan DekBasForm öne çıkar.
            foreach (Form f in Application.OpenForms.Cast<Form>()
                         .Where(f => f is DekBasForm)
                         .ToArray())
            {
                if (f is DekBasForm dekBas)
                    dekBas.ProgramatikKapat();
                else
                    f.Close();
            }

            // Oynatma ekranına bilgileri aktar
            _bricOyna?.IhaleTamamlandiBaslat(_sonKontratTeklifi, gercekDeklaran, solRakip, KontrDurumunuBul());

            IzinliKapat();
        }

        /// <summary>
        /// Son gerçek tekliften sonra Dbl/RDbl var mı? (0 = yok, 1 = kontr, 2 = sürkontr)
        /// </summary>
        private int KontrDurumunuBul()
        {
            int sonGercek = -1;
            for (int i = _bids.Count - 1; i >= 0; i--)
            {
                string b = _bids[i];
                if (b != "Pas" && b != "PAS" && b != "Dbl" && b != "RDbl") { sonGercek = i; break; }
            }
            if (sonGercek < 0) return 0;

            int durum = 0;
            for (int i = sonGercek + 1; i < _bids.Count; i++)
            {
                if (_bids[i] == "Dbl") durum = 1;
                else if (_bids[i] == "RDbl") durum = 2;
            }
            return durum;
        }

        // Son teklifi veren tarafın (kendisinin veya ortağının) bu kozu İLK kimin söylediğini bulur
        private string DeklaraniBul(string sonTeklifVeren, string koz)
        {
            string ortak = OrtakBul(sonTeklifVeren);

            // İhale geçmişini (ListView) baştan sona tarayıp bu kozu ilk söyleyen taraf üyesini bulıyoruz
            foreach (ListViewItem row in lstIhale.Items)
            {
                for (int col = 0; col < 4; col++)
                {
                    string teklif = row.SubItems[col].Text;
                    if (!string.IsNullOrEmpty(teklif) && teklif.Contains(koz))
                    {
                        string teklifYapan = OyuncuSirasi[col];
                        if (teklifYapan == sonTeklifVeren || teklifYapan == ortak)
                        {
                            return teklifYapan; // Kozu ilk deklare eden ortak Deklaran olur!
                        }
                    }
                }
            }

            return sonTeklifVeren;
        }

        private string OrtakBul(string oyuncu)
        {
            switch (oyuncu)
            {
                case "Kuzey": return "Guney";
                case "Guney": return "Kuzey";
                case "Bati": return "Dogu";
                case "Dogu": return "Bati";
                default: return "";
            }
        }

        private string SolRakipBul(string oyuncu)
        {
            int idx = Array.IndexOf(OyuncuSirasi, oyuncu);
            return OyuncuSirasi[(idx + 1) % 4];
        }

        private string OyuncuIsmiTurkce(string oyuncu)
        {
            switch (oyuncu)
            {
                case "Bati": return KoltukHaritasi.Ad(Player.Bati);
                case "Kuzey": return KoltukHaritasi.Ad(Player.Kuzey);
                case "Dogu": return KoltukHaritasi.Ad(Player.Dogu);
                case "Guney": return KoltukHaritasi.Ad(Player.Guney);
                default: return oyuncu;
            }
        }

        private void PanelGrid_MouseClick(object sender, MouseEventArgs e)
        {
            int lx = e.X - NumW;
            int ly = e.Y;
            if (lx < 0 || ly < 0) return;

            int s = lx / HucreW;
            int r = ly / HucreH;
            if (s >= SutunSayisi || r >= SatirSayisi) return;

            int idx = LinearIndex(r, s);
            if (idx <= _sonTeklifIndex) return;

            if (!OgrenmeInsanTeklifiOnayla((r + 1).ToString() + KozLabel[s])) return;

            _sonTeklifIndex = idx;
            _ustUstePasSayisi = 0;

            int seviye = r + 1;
            string koz = KozLabel[s];
            string deger = seviye.ToString() + koz;

            _sonKontratTeklifi = deger;
            _sonKontratVeren = _aktifOyuncu;
            _kontratKozu = koz;

            EkleIhaleGecmisi(_aktifOyuncu, deger);
            SyncHumanVsAiSession();
            SonrakiOyuncuyaGec();
            panelGrid.Invalidate();

            // 🔹 YENİ: İlk teklif yapıldı, geri alınabilir hale geldi
            _bricOyna?.GeriAlButonunuAktifEt();
        }

        /// <summary>
        /// Deklarasyon butonlarının aktiflik/pasiflik durumlarını kontrol eder.
        /// </summary>
        private void KontrolluButonlariGuncelle()
        {
            UpdateBiddingButtonsState();
        }

        private void UpdateBiddingButtonsState()
        {
            if (_bids == null || btnDouble == null || btnRedouble == null) return;

            // "Pas", "Dbl", "RDbl" dışındaki gerçek renk/sanzatu tekliflerini al
            var realBids = _bids
                .Where(b => b != "Pas" && b != "Dbl" && b != "RDbl" && b != "PAS")
                .ToList();

            // Varsayılan: her ikisi de pasif
            btnDouble.Enabled = false;
            btnRedouble.Enabled = false;

            if (realBids.Count == 0) return;

            // Son gerçek teklifi ve indeksini bul
            string lastRealBid = realBids.Last();
            int lastRealBidIndex = _bids.LastIndexOf(lastRealBid);

            // Bu tekliften sonra atılan hamleler
            var sonrakiHamleler = _bids.Skip(lastRealBidIndex + 1).ToList();

            // Bu teklife Kontr atılmış mı?
            bool isAlreadyDoubled = sonrakiHamleler.Any(b => b == "Dbl");

            // Bu teklife S.Kontr atılmış mı?
            bool isAlreadyRedoubled = sonrakiHamleler.Any(b => b == "RDbl");

            // Son teklifi yapan sütun
            int teklifGlobalIndex = _baslangicSutunu + lastRealBidIndex;
            int teklifSutunCol = teklifGlobalIndex % 4; // 0:Bati, 1:Kuzey, 2:Dogu, 3:Guney

            // Aktif oyuncunun sütunu
            int aktifSutunCol = OyuncuSutunIndex(_aktifOyuncu);

            // Aynı takımda mı? (0 ve 2 bir takım, 1 ve 3 diğer takım)
            bool ayniTakim = (teklifSutunCol % 2) == (aktifSutunCol % 2);
            bool rakipTakim = !ayniTakim;

            // ── KONTR (Dbl) KURALI ──
            // Rakip takım, son teklife kontr atabilir (henüz atılmamışsa)
            btnDouble.Enabled = rakipTakim && !isAlreadyDoubled;

            // ── S.KONTR (RDbl) KURALI ──
            // Kontr atılmış ve henüz s.kontr atılmamışsa,
            // kontr atan tarafın RAKİBİ (yani teklifi yapan takım) s.kontr atabilir
            if (isAlreadyDoubled && !isAlreadyRedoubled)
            {
                // Kontr'u atan oyuncuyu bul
                int kontrIndex = _bids.LastIndexOf("Dbl");
                int kontrGlobalIndex = _baslangicSutunu + kontrIndex;
                int kontrSutunCol = kontrGlobalIndex % 4;

                // Kontr atan takımın rakibi (yani teklif sahibi takım) s.kontr atabilir
                bool kontrAtanRakip = (kontrSutunCol % 2) != (aktifSutunCol % 2);
                btnRedouble.Enabled = kontrAtanRakip;
            }
        }

        private void BtnElDegerlendirme_Click(object sender, EventArgs e)
        {
            // Ana formu bul
            BricOyna bricOyna = Application.OpenForms.OfType<BricOyna>().FirstOrDefault();

            // Güney'in 13 kartını al (BricOyna üzerindeki listenizden çekiyoruz)
            List<Card> guneyKartlari = bricOyna != null ? bricOyna.GetGuneyElinKartlari() : new List<Card>();

            // Kartları form yapıcısına aktar ve nesne başlatıcıyı doğru şekilde bağla
            ElDegerForm frm = new ElDegerForm(guneyKartlari)
            {
                ShowInTaskbar = false
            };

            if (bricOyna != null && bricOyna.playZonePanel != null)
            {
                Point panelCenterOnScreen = bricOyna.playZonePanel.PointToScreen(
                    new Point(bricOyna.playZonePanel.Width / 2, bricOyna.playZonePanel.Height / 2)
                );

                frm.StartPosition = FormStartPosition.Manual;
                frm.Location = new Point(
                    panelCenterOnScreen.X - (frm.Width / 2),
                    panelCenterOnScreen.Y - (frm.Height / 2)
                );

                frm.Show(this);
            }
            else
            {
                frm.StartPosition = FormStartPosition.CenterScreen;
                frm.Show(this);
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // AI İHALE
        // ═══════════════════════════════════════════════════════════════════

        /// <summary>
        /// Aktif oyuncu AI ise, kısa bir gecikmeyle motoru çalıştırır.
        /// Şimdilik SADECE Batı AI. Diğerleri insan.
        /// </summary>
        private void AITetikle()
        {
            System.Diagnostics.Debug.WriteLine(
        $"[AITetikle] ÇAĞRILDI — aktif: {_aktifOyuncu}, " +
        $"çağıran: {new System.Diagnostics.StackTrace().GetFrame(1)?.GetMethod()?.Name}");

            // AI aktif mi?
            if (!_aiAktif) return;

            // Aktif oyuncu AI mi? (Şimdilik SADECE Batı/Kuzey/Doğu)
            if (!AIMi(_aktifOyuncu))
            {
                System.Diagnostics.Debug.WriteLine(
                    $"[AI] {_aktifOyuncu} insan, AI tetiklenmiyor.");
                return;
            }

            SyncHumanVsAiSession();

            System.Diagnostics.Debug.WriteLine(
                $"[AI] {_aktifOyuncu} AI sırası — motor çalışacak.");

            // Önceki timer'ı temizle
            _aiTimer?.Stop();
            _aiTimer?.Dispose();

            // Oyun Planı'ndaki yapay zekâ gecikmesi kadar bekleyip AI oynasın
            _aiTimer = new System.Windows.Forms.Timer { Interval = (AnaSayfa.OyunPlani ?? new OyunPlaniSecenekleri()).AiGecikmesiMs() };
            _aiTimer.Tick += (s, e) =>
            {
                _aiTimer.Stop();
                _aiTimer.Dispose();
                _aiTimer = null;

                AIHamlesiYap();
            };
            _aiTimer.Start();
        }

        /// <summary>
        /// Belirtilen oyuncu AI mı?
        /// Şimdilik SADECE Batı AI. Diğerleri insan.
        /// </summary>
        /// <summary>
        /// Dağılım Deposu "Evet" akışı: doluysa ihale bu teklif sırasıyla (dağıtıcıdan başlayarak, her koltuk için) otomatik
        /// uygulanır; liste bitince normal ihale kuralları geçerli olur. Form gösterilmeden önce atanmalıdır.
        /// </summary>
        public Queue<string> SenaryoIhalesi { get; set; }

        private bool SenaryoVar { get { return SenaryoIhalesi != null && SenaryoIhalesi.Count > 0; } }

        private bool AIMi(string oyuncu)
        {
            if (SenaryoVar) return true;   // senaryoda Güney'in teklifi de otomatik verilir
            // Batı, Kuzey, Doğu → AI
            // Güney → insan
            return oyuncu != "Guney";
        }

        private void SyncHumanVsAiSession()
        {
            if (_bricOyna == null)
            {
                _humanVsAiSession = null;
                _biddingPresenter = null;
                return;
            }

            var hands = new Dictionary<Player, List<Card>>();
            foreach (Player p in Enum.GetValues(typeof(Player)).Cast<Player>())
            {
                hands[p] = _bricOyna.GetOyuncuEli(p) ?? new List<Card>();
            }

            _biddingPresenter = new BiddingPresenter(Player.Guney, hands, Player.Guney);
            _humanVsAiSession = _biddingPresenter.Session;

            foreach (var h in _ihaleHamleleri)
            {
                _humanVsAiSession.State.ApplyBid(h.Oyuncu, Bid.Parse(h.Teklif));
            }

            _humanVsAiSession.State.CurrentPlayer = OyuncuyaCevir(_aktifOyuncu);
            RefreshContractFieldsFromSession();
        }

        private void RefreshContractFieldsFromSession()
        {
            var state = _biddingPresenter?.State ?? _humanVsAiSession?.State;
            if (state == null)
                return;

            var lastContract = state.LastRealBid();
            if (lastContract != null && lastContract.IsContract)
            {
                _sonKontratTeklifi = lastContract.ToDisplayString();
                _kontratKozu = Bid.SuitToSymbol(lastContract.Suit);
                _sonKontratVeren = state.LastContractMaker.HasValue
                    ? state.LastContractMaker.Value.ToString()
                    : _aktifOyuncu;
            }
            else
            {
                _sonKontratTeklifi = string.Empty;
                _sonKontratVeren = string.Empty;
                _kontratKozu = string.Empty;
            }

            _ustUstePasSayisi = state.PassCount;
        }

        /// <summary>
        /// AI'ın hamlesini yapar: motoru çağırır, teklifi uygular.
        /// </summary>
        private void AIHamlesiYap()
        {
            if (SenaryoVar)
            {
                AIHamlesiniUygula(SenaryoIhalesi.Dequeue());
                return;
            }
            try
            {
                SyncHumanVsAiSession();

                var aktifP = OyuncuyaCevir(_aktifOyuncu);
                var el = _bricOyna?.GetOyuncuEli(aktifP) ?? new List<Card>();
                var durum = IhaleDurumuOlustur();

                // Karar IhaleMotoru'ndan (48 konvansiyon) gelir.
                // BasicBidAiStrategy (PerformAiTurn) artık kullanılmıyor.
                if (_ihaleMotoru == null)
                    _ihaleMotoru = new IhaleMotoru(_anlasma);

                string teklif = _ihaleMotoru.TeklifVer(durum);
                if (string.IsNullOrEmpty(teklif)) teklif = "Pas";

                // Yasallık kontrolü (Dbl/RDbl dahil) — yasadışıysa Pas
                try
                {
                    var aday = Bid.Parse(teklif);
                    if (_humanVsAiSession != null &&
                        !BidValidator.IsLegal(_humanVsAiSession.State, aktifP, aday))
                    {
                        System.Diagnostics.Debug.WriteLine(
                            $"[AI] Motor teklifi yasadışı: {teklif} → Pas");
                        teklif = "Pas";
                    }
                }
                catch
                {
                    teklif = "Pas";
                }

                System.Diagnostics.Debug.WriteLine("════════════════════════════════════════");
                System.Diagnostics.Debug.WriteLine($"[AI DEBUG] AktifOyuncu: {durum.AktifOyuncu}");
                System.Diagnostics.Debug.WriteLine($"[AI DEBUG] AktifOyuncuEli: {el.Count} kart");
                System.Diagnostics.Debug.WriteLine($"[AI DEBUG] HCP: {ElDegerlendirici.HCP(el)}");
                System.Diagnostics.Debug.WriteLine($"[AI DEBUG] Gecmis.Count: {durum.Gecmis.Count}");
                System.Diagnostics.Debug.WriteLine($"[AI DEBUG] Son AI karar: {teklif}");
                System.Diagnostics.Debug.WriteLine("────────────────────────────────────────");

                System.Diagnostics.Debug.WriteLine(
                    $"[AI] {_aktifOyuncu} motor teklifi: {teklif}");
                System.Diagnostics.Debug.WriteLine("════════════════════════════════════════");

                OgrenmeAIKaydet(teklif, _ihaleMotoru.SonKonvansiyonAdi);

                // 3. Teklifi uygula
                AIHamlesiniUygula(teklif);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"[AI] HATA: {ex.Message}\n{ex.StackTrace}");

                // Güvenli fallback: Pas
                AIHamlesiniUygula("Pas");
            }
        }

        /// <summary>
        /// AI teklifini uygular (Pas, teklif, kontr, vs.).
        /// KozYardimcisi kullanarak parse eder (1NT dahil).
        /// </summary>
        private void AIHamlesiniUygula(string teklif)
        {
            if (string.IsNullOrEmpty(teklif)) teklif = "Pas";

            System.Diagnostics.Debug.WriteLine(
                $"[AI] Uygulanıyor: {_aktifOyuncu} → {teklif}");

            // Pas mı?
            if (teklif == "Pas" || teklif == "PAS")
            {
                EkleIhaleGecmisi(_aktifOyuncu, "Pas");
                _ustUstePasSayisi++;

                if (IhaleBittiMi())
                {
                    IhaleyiSonlandir();
                    return;
                }

                SonrakiOyuncuyaGec();
                return;
            }

            // Dbl / RDbl
            if (teklif == "Dbl" || teklif == "Kontr")
            {
                EkleIhaleGecmisi(_aktifOyuncu, "Dbl");
                _ustUstePasSayisi = 0;
                SonrakiOyuncuyaGec();
                return;
            }

            if (teklif == "RDbl" || teklif == "S.Kontr")
            {
                EkleIhaleGecmisi(_aktifOyuncu, "RDbl");
                _ustUstePasSayisi = 0;
                SonrakiOyuncuyaGec();
                return;
            }

            // ─── GERÇEK TEKLİF ───────────────────────────────────────────────
            // KozYardimcisi kullanarak parse et (1NT dahil)
            int seviye = KozYardimcisi.TekliftenSeviyeCikar(teklif);
            string koz = KozYardimcisi.TekliftenKozCikar(teklif);

            if (seviye == 0 || string.IsNullOrEmpty(koz))
            {
                // Parse edilemedi — Pas yap
                System.Diagnostics.Debug.WriteLine(
                    $"[AI] HATA: '{teklif}' parse edilemedi, Pas yapılıyor.");
                EkleIhaleGecmisi(_aktifOyuncu, "Pas");
                _ustUstePasSayisi++;
                if (IhaleBittiMi()) { IhaleyiSonlandir(); return; }
                SonrakiOyuncuyaGec();
                return;
            }

            // Kontrat bilgilerini güncelle
            _sonKontratTeklifi = teklif;
            _sonKontratVeren = _aktifOyuncu;
            _kontratKozu = KozYardimcisi.KozSembolu(koz);

            // Grid indeksini hesapla
            _sonTeklifIndex = TeklifGridIndexHesapla(teklif);

            // ListView'a ekle
            EkleIhaleGecmisi(_aktifOyuncu, teklif);

            // Pas sayacını sıfırla
            _ustUstePasSayisi = 0;

            // Grid'i yenile
            panelGrid?.Invalidate();

            // Sonraki oyuncuya geçmeden önce grid'i kesin olarak güncelle
            _sonTeklifIndex = TeklifGridIndexHesapla(teklif);


            // Sonraki oyuncuya geç
            SonrakiOyuncuyaGec();
        }

        /// <summary>
        /// Mevcut ihale durumunu motor için oluşturur.
        /// </summary>
        private IhaleDurumu IhaleDurumuOlustur()
        {
            bool zonNs = false, zonEw = false;
            if (_bricOyna != null) _bricOyna.IhaleZonu(out zonNs, out zonEw);
            var durum = new IhaleDurumu
            {
                AktifOyuncu = OyuncuyaCevir(_aktifOyuncu),
                Anlasma = _anlasma,
                TurNo = 1,
                ZonNS = zonNs,
                ZonEW = zonEw,
                AktifOyuncuEli = _bricOyna?.GetOyuncuEli(OyuncuyaCevir(_aktifOyuncu))
            };

            durum.Gecmis = new List<IhaleHamlesi>(_ihaleHamleleri);
            return durum;
        }

        /// <summary>
        /// Bir Player enum'unu string'e çevirir (mevcut sistem uyumu için).
        /// </summary>
        private static Player OyuncuyaCevir(string oyuncu)
        {
            switch (oyuncu)
            {
                case "Kuzey": return Player.Kuzey;
                case "Dogu": return Player.Dogu;
                case "Bati": return Player.Bati;
                default: return Player.Guney;
            }
        }

        private void BtnIhaleYorum_Click(object sender, EventArgs e)
        {
            foreach (Form f in Application.OpenForms)
            {
                if (f is IhaleYorumuForm)
                {
                    f.BringToFront();
                    return;
                }
            }

            var form = new IhaleYorumuForm(
                new List<string>(_bids),
                OyuncuSirasi[_baslangicSutunu]);

            form.ShowInTaskbar = false;
            form.Show(this);
        }
    }
}