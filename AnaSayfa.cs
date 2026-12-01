using BricKartOyunu.Class;
using BricKartOyunu.Class.Bidding;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace BricKartOyunu.Forms
{
    public partial class AnaSayfa : Form
    {
        // ====================================================================
        // FAÇADE PROPERTY'LER (Geçiş süreci)
        // --------------------------------------------------------------------
        // Bu iki property daha önce burada tanımlıydı. Şimdi asıl değerler
        // AppState sınıfında tutuluyor. Diğer formlar (BricOyna, KartDagitici
        // vb.) hâlâ AnaSayfa.SeciliKartSeti / AnaSayfa.MasaRengi şeklinde
        // eriştiği için burada facade olarak bırakıldı. Tüm formlar AppState'e
        // geçtiğinde bu property'ler güvenle silinebilir.
        // ====================================================================

        public static string SeciliKartSeti
        {
            get => AppState.SeciliKartSeti;
            set => AppState.SeciliKartSeti = value;
        }

        public static Color MasaRengi
        {
            get => AppState.MasaRengi;
            set => AppState.MasaRengi = value;
        }

        // ====================================================================
        // SABİTLER
        // ====================================================================

        private static readonly string KirmiziArkaYol = Path.Combine(
            Application.StartupPath, "Resources", "Cards", "Backs", "Back.png");

        private static readonly string MaviArkaYol = Path.Combine(
            Application.StartupPath, "Resources", "Cards", "Backs", AppState.ArkaYuzSiyah);

        private static readonly string AnaCoverYol = Path.Combine(
            Application.StartupPath, "Images", "Backgrounds", "AnaCover.png");

        // ====================================================================
        // ALANLAR
        // ====================================================================

        // Merkezi konteyner; içinde başlık paneli ve ButonPaneli olacak
        private Panel merkezPanel;

        // Proje başlığını gösterecek panel ve etiket
        private Panel projeBaslikPanel;
        private Label projeBaslikLabel;
        private Label projeBaslikShadow;

        // Dinamik orta butonlar
        private Button ortaButon;
        private Button ortaButon2;
        private Button ortaButon3;

        // Dinamik butonları merkezi olarak takip etmek için liste.
        // ResetToInitialState içinde sadece bu listedeki butonlar temizlenir;
        // merkezPanel içine sonradan eklenebilecek başka Buton'lara dokunulmaz.
        private readonly List<Button> dinamikButonlar = new List<Button>();

        private enum ActiveMain { None, Oyna, Ogrenme, Yarisma, Araclar }
        private ActiveMain activeMain = ActiveMain.None;
        private bool mainButtonsLocked = false;

        private string currentBackImage = KirmiziArkaYol;

        // ====================================================================
        // CONSTRUCTOR
        // ====================================================================

        public AnaSayfa()
        {
            InitializeComponent();

#if !DEBUG
            // Dağıtım (Release) sürümünde Test Formu görünmez; PBN Dönüştürücü onun yerine kayar
            BtnTestForm.Visible = false;
            BtnPBN.Location = BtnTestForm.Location;
#endif

            // Seçili kart setinin onay işareti (Görünüm > Kart Yüzleri)
            KartSetiMenuleriniGuncelle();

            // Çift tamponlama — dinamik yerleşimde titremeyi azaltır
            this.SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer,
                true);
            this.UpdateStyles();
            BricKartOyunu.Class.EkranYardimci.TumKontrollerdeCiftTampon(this);
            BricKartOyunu.Class.EkranYardimci.AcikFormlariTakipEt(this);

            oyunAyarlarıToolStripMenuItem.Click += OyunAyarlariToolStripMenuItem_Click;
            nSOrtaklıkAyarlarıToolStripMenuItem.Click += (s, e) => OrtaklikProfiliAc(Taraf.NS);
            eWOrtaklıkAyarlarıToolStripMenuItem.Click += (s, e) => OrtaklikProfiliAc(Taraf.EW);
            basitNSOrtaklıkAyarlarıToolStripMenuItem.Click += (s, e) => BasitAnlasmaUygula(Taraf.NS);
            basitEWOrtaklıkAyarlarıToolStripMenuItem.Click += (s, e) => BasitAnlasmaUygula(Taraf.EW);
            ayarlarıSıfırlaToolStripMenuItem.Click += (s, e) => AyarlariSifirla();
            kartDağıtıcıToolStripMenuItem.Click += (s, e) => ShowChildForm(new KartDagitici());
            briçMaçıToolStripMenuItem.Click += (s, e) => MacMenusunuAc();
            
            // Yardım menüsü: konu dosyaları (Yardim*.md); F1 kısayolu
            var yardimKonulari = new ToolStripMenuItem("Yardım Konuları") { ShortcutKeys = Keys.F1 };
            yardimKonulari.Click += (s, e) => { using (var f = new BricKartOyunu.Forms.YardimForm()) f.ShowDialog(this); };
            var hakkinda = new ToolStripMenuItem("Hakkında");
            hakkinda.Click += (s, e) => { using (var f = new BricKartOyunu.Forms.YardimForm("hakkinda")) f.ShowDialog(this); };
            yardımToolStripMenuItem.DropDownItems.AddRange(new ToolStripItem[] { yardimKonulari, hakkinda });

            // Açılış sayfasında masa/oyun gerektiren menüler pasif (bunlar Briç Oyna masasının kendi menüsünde çalışır).
            eylemlerToolStripMenuItem.Enabled = false;
            değerlendirmeToolStripMenuItem.Enabled = false;
            ellerToolStripMenuItem.Enabled = false;
            ipucuToolStripMenuItem.Enabled = false;
            sonHamleyiGösterToolStripMenuItem.Enabled = false;
        }

        // ====================================================================
        // MENÜ — ORTAKLIK ANLAŞMASI VE ÖĞRENME MODU
        // ====================================================================

        internal void OrtaklikProfiliAc(Taraf taraf)
        {
            AnlasmaForm.Goster(this, taraf);
        }

        /// <summary>
        /// Ayarlar > Ayarları Sıfırla: uyarı gösterilir; Tamam'a basılınca ortaklık profilleri, oyun planı,
        /// kart seti, masa rengi ve kart arka yüzü varsayılan değerlere döner (kalıcı depoya da yazılır).
        /// </summary>
        internal void AyarlariSifirla()
        {
            MessageBox.Show(this, "Seçenekleriniz varsayılan değerlere sıfırlandı!", "Briç Kart Oyunu",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);

            bool kaydedildi = AnlasmaYonetici.VarsayilanaDon();
            OyunPlani = new OyunPlaniSecenekleri();
            kaydedildi &= OyunPlani.Kaydet();

            AppState.SeciliKartSeti = "Classic";
            MasaRengi = Color.Green;
            BackColor = MasaRengi;
            ArkaYuzuUygula(AppState.ArkaYuzKirmizi);

            if (!kaydedildi)
                MessageBox.Show(this, "Ayarlar bu oturum için sıfırlandı ama dosyaya kaydedilemedi:\n" + AyarDeposu.KlasorYolu,
                    "Ayarlar kaydedilemedi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        internal void BasitAnlasmaUygula(Taraf taraf)
        {
            BasitAnlasmaForm.Goster(this, taraf);
        }

        // ====================================================================
        // MENÜ — OYUN AYARLARI
        // ====================================================================

        private static OyunPlaniSecenekleri _oyunPlani;

        /// <summary>
        /// Oyun planı ayarları. İlk erişimde kalıcı depodan (AppData) yüklenir;
        /// ayar ekranında Tamam'a basılınca yeniden kaydedilir.
        /// </summary>
        public static OyunPlaniSecenekleri OyunPlani
        {
            get
            {
                if (_oyunPlani == null) { _oyunPlani = OyunPlaniSecenekleri.Yukle(); MacDurumu.AyarliBordSayisi = _oyunPlani.BordSayisi; }
                return _oyunPlani;
            }
            set { _oyunPlani = value ?? new OyunPlaniSecenekleri(); MacDurumu.AyarliBordSayisi = _oyunPlani.BordSayisi; }
        }

        internal void OyunAyarlariToolStripMenuItem_Click(object sender, EventArgs e)
        {
            using (var form = new OyunPlaniAyarlari(OyunPlani))
            {
                form.StartPosition = FormStartPosition.CenterScreen;   // ekranın ortasında aç
                if (form.ShowDialog(this) == DialogResult.OK)
                {
                    OyunPlani = form.Secenekler;
                    if (!OyunPlani.Kaydet())
                        MessageBox.Show(
                            "Ayarlar bu oturum için uygulandı ama dosyaya kaydedilemedi:\n" +
                            AyarDeposu.DosyaYolu(OyunPlaniSecenekleri.DepoAdi),
                            "Ayarlar kaydedilemedi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        // Sayfa geçişlerinde ve dinamik yerleşimde titremeyi önlemek için tüm pencere
        // ağacı tek seferde (WS_EX_COMPOSITED) çizilir.
        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x02000000; // WS_EX_COMPOSITED
                return cp;
            }
        }

        // ====================================================================
        // MENÜ — KART SETİ SEÇİMİ
        // ====================================================================

        private void ClassicToolStripMenuItem_Click(object sender, EventArgs e) { KartSetiSec("Classic"); }
        private void DeuToolStripMenuItem_Click(object sender, EventArgs e) { KartSetiSec("DEU"); }
        private void FraToolStripMenuItem_Click(object sender, EventArgs e) { KartSetiSec("FRA"); }
        private void SembolsToolStripMenuItem_Click(object sender, EventArgs e) { KartSetiSec("Sembols"); }

        /// <summary>Menü açılırken onay işareti, geçerli kart setini (başka formdan da değişmiş olabilir) gösterir.</summary>
        private void KartYuzleriToolStripMenuItem_DropDownOpening(object sender, EventArgs e) { KartSetiMenuleriniGuncelle(); }

        private void KartSetiSec(string klasor)
        {
            SeciliKartSeti = klasor;
            KartSetiMenuleriniGuncelle();
        }

        private void KartSetiMenuleriniGuncelle()
        {
            string s = SeciliKartSeti;
            classicToolStripMenuItem.Checked = s == "Classic";
            deuToolStripMenuItem.Checked = s == "DEU";
            fraToolStripMenuItem.Checked = s == "FRA";
            sembolsToolStripMenuItem.Checked = s == "Sembols";
        }

        // ====================================================================
        // FORM YÜKLEME
        // ====================================================================

        /// <summary>Durum çubuğunda son oynanan elin bilgisini gösterir.</summary>
        private void SonElBilgisiniGoster(BricOyna f)
        {
            try
            {
                if (f == null) return;
                toolStripStatusLabel1.Text = "Son el no: " + f.Seed;
                toolStripStatusLabel2.Text = "Dağıtıcı: " + f.DealerAdi + "   Zon: " + f.ZonAdi;
            }
            catch { }
        }

        /// <summary>
        /// Araç çubuğunu Briç Oyna ile aynı düzene getirir: Kazanan El Rengi düğmesi eklenir, ardından ayırıcı gelir;
        /// ayırıcının sağındaki oyun düğmeleri (oto oynama, claim, geri/ileri al, ipucu, sonraki el, çıkış, el gösterme)
        /// ana sayfada oyun olmadığı için pasiftir. Simgeler Briç Oyna'nın kaynaklarından alınır.
        /// </summary>
        private void AraclarCubuguTamamla()
        {
            var kaynak = new System.ComponentModel.ComponentResourceManager(typeof(BricOyna));
            Func<string, string, bool, ToolStripButton> yap = delegate(string ad, string ipucu, bool etkin)
            {
                return new ToolStripButton
                {
                    Name = "BtnAna" + ad,
                    DisplayStyle = ToolStripItemDisplayStyle.Image,
                    Image = (Image)kaynak.GetObject("Btn" + ad + ".Image"),
                    ImageTransparentColor = Color.Magenta,
                    Text = ipucu,
                    ToolTipText = ipucu,
                    Enabled = etkin
                };
            };

            // Masa Arka Rengi'nden sonra Kazanan El Rengi; mevcut ayırıcı bunun hemen arkasında kalır
            toolStrip1.Items.Insert(toolStrip1.Items.IndexOf(toolStripSeparator3), yap("HighLight", "Kazanan El Rengi", true));

            toolStrip1.Items.Add(yap("OtoOyna", "Otomatik Oynama", false));
            toolStrip1.Items.Add(yap("Claim", "Claim", false));
            toolStrip1.Items.Add(yap("GeriAl", "Geri Al", false));
            toolStrip1.Items.Add(yap("ileriAl", "İleri Al", false));
            toolStrip1.Items.Add(yap("Ipucu", "İpucu", false));
            toolStrip1.Items.Add(yap("SonrakiEl", "Sonraki El", false));
            toolStrip1.Items.Add(yap("OyundanExit", "Oyundan Çık", false));
            toolStrip1.Items.Add(new ToolStripSeparator());
            toolStrip1.Items.Add(yap("Hepsi", "Hepsini Göster", false));
            toolStrip1.Items.Add(yap("EW", "E/W Göster", false));
            toolStrip1.Items.Add(yap("NS", "N/S Göster", false));
            toolStrip1.Items.Add(yap("Guney", "Aktif Oyuncu Elini Göster", false));
        }

        private void AnaSayfa_Load(object sender, EventArgs e)
        {
            InitializeDynamicControls();
            WireMainButtonEvents();
            AraclarCubuguTamamla();
            toolStripButton3.Click += MasaRengiToolStripMenuItem_Click;
            AppState.ArkaYuzuYukle();
            currentBackImage = AppState.ArkaYuzYolu();
            ArkaYuzMenusunuIsaretle();
            toolStripStatusLabel1.Text = "Hazır";
            toolStripStatusLabel2.Text = "";
            LoadBackgroundImage();

            // İlk konumlandırmayı yap
            CenterPanel();
        }

        private void InitializeDynamicControls()
        {
            // Merkezi konteyner
            if (merkezPanel == null)
            {
                merkezPanel = new Panel
                {
                    BackColor = Color.Transparent,
                    AutoSize = false
                };
                this.Controls.Add(merkezPanel);
                merkezPanel.BringToFront();
            }

            // Başlık paneli
            if (projeBaslikPanel == null)
            {
                projeBaslikPanel = new Panel
                {
                    Height = 80,
                    BackColor = Color.Transparent
                };
                this.Controls.Add(projeBaslikPanel);
                projeBaslikPanel.BringToFront();
            }

            // Başlık etiketleri (gölge + ana)
            if (projeBaslikLabel == null)
            {
                projeBaslikShadow = new Label
                {
                    AutoSize = true,
                    Font = new Font("Segoe UI", 42F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(160, 0, 0, 0),
                    BackColor = Color.Transparent
                };

                projeBaslikLabel = new Label
                {
                    AutoSize = true,
                    Font = new Font("Segoe UI", 42F, FontStyle.Bold),
                    ForeColor = Color.GreenYellow,
                    BackColor = Color.Transparent,
                    Text = "BRİÇ KART OYUNU"
                };

                projeBaslikShadow.Text = projeBaslikLabel.Text;

                projeBaslikPanel.Controls.Add(projeBaslikShadow);
                projeBaslikPanel.Controls.Add(projeBaslikLabel);
                projeBaslikLabel.BringToFront();
            }

            // ButonPaneli'ni merkezPanel içine taşı (sadece bir kez)
            if (ButonPaneli.Parent != merkezPanel)
            {
                merkezPanel.Controls.Add(ButonPaneli);
            }

            // ButonPaneli arka planını saydam yap
            try
            {
                ButonPaneli.BackColor = Color.Transparent;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[AnaSayfa] ButonPaneli.BackColor ayarlanamadı: {ex.Message}");
            }
        }

        private void WireMainButtonEvents()
        {
            // Tüm ana butonlar için ortak handler ata (tekrar bağlanmayı önle)
            BindClickOnce(BtnOyna, MainButton_Click);
            BindClickOnce(BtnOgrenme, MainButton_Click);
            BindClickOnce(BtnYarisma, MainButton_Click);
            BindClickOnce(BtnAraclar, MainButton_Click);
        }

        private static void BindClickOnce(Button btn, EventHandler handler)
        {
            if (btn == null) return;
            btn.Click -= handler;
            btn.Click += handler;
        }

        private void LoadBackgroundImage()
        {
            try
            {
                if (File.Exists(AnaCoverYol))
                {
                    using (var fs = File.OpenRead(AnaCoverYol))
                    using (var img = Image.FromStream(fs))
                    {
                        this.BackgroundImage = new Bitmap(img);
                    }
                    this.BackgroundImageLayout = ImageLayout.Stretch;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[AnaSayfa] Arka plan resmi yüklenemedi: {ex.Message}");
            }
        }

        // ====================================================================
        // FORM OLAYLARI
        // ====================================================================

        private void AnaSayfa_Resize(object sender, EventArgs e)
        {
            CenterPanel();
        }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // 🔹 AnaSayfa kapanırken (yani uygulama kapanırken) kart resim
            // önbelleğini temizle. Program.cs'deki finally bloğu da aynı işi
            // yapar; ancak Environment.Exit gibi yollarla erken kapanmalarda
            // finally atlanabilir. İki katmanlı güvence.
            try
            {
                BricOyna.CacheTemizle();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"[AnaSayfa] Cache temizlenirken hata: {ex.Message}");
            }

            base.OnFormClosing(e);
        }

        // ====================================================================
        // ANA BUTON KİLİTLEME
        // ====================================================================

        private void SetMainButtonsLocked(bool locked)
        {
            mainButtonsLocked = locked;

            Color lockedBack = Color.FromArgb(60, 60, 60);
            Color normalBack = Color.Black;
            Color fore = Color.Yellow;

            ApplyLockStyle(BtnOyna, locked, normalBack, lockedBack, fore);
            ApplyLockStyle(BtnOgrenme, locked, normalBack, lockedBack, fore);
            ApplyLockStyle(BtnYarisma, locked, normalBack, lockedBack, fore);
            ApplyLockStyle(BtnAraclar, locked, normalBack, lockedBack, fore);
        }

        private static void ApplyLockStyle(Button btn, bool locked,
            Color normalBack, Color lockedBack, Color fore)
        {
            if (btn == null) return;

            btn.UseVisualStyleBackColor = false;
            btn.FlatStyle = FlatStyle.Flat;
            btn.BackColor = locked ? lockedBack : normalBack;
            btn.ForeColor = fore;
        }

        // ====================================================================
        // MERKEZİ YERLEŞİM
        // ====================================================================

        private void CenterPanel()
        {
            if (merkezPanel == null) return;

            int spacing = 8;
            int btnSpacing = 12;
            int groupWidth = 0;

            if (ortaButon != null)
            {
                EnsureAdditionalOrtaButtons();
                groupWidth = ortaButon.Width * 3 + btnSpacing * 2;
            }

            int labelWidth = (projeBaslikLabel != null) ? projeBaslikLabel.Width + 12 : 0;
            int contentWidth = Math.Max(ButonPaneli.Width, Math.Max(groupWidth, labelWidth));
            merkezPanel.Width = contentWidth;

            // Sabit yükseklik: sadece ana butonları ve biraz üstünü kapsasın
            merkezPanel.Height = ButonPaneli.Height + 150;

            // merkezPanel'i form ortasına yerleştir
            merkezPanel.Location = new Point(
                (this.ClientSize.Width - merkezPanel.Width) / 2,
                (this.ClientSize.Height - merkezPanel.Height) / 2
            );

            LayoutTitlePanel();
            LayoutMainButtons();
            LayoutMiddleButtons(spacing, btnSpacing, groupWidth);
        }

        private void LayoutTitlePanel()
        {
            if (projeBaslikPanel == null) return;

            projeBaslikPanel.Width = merkezPanel.Width;

            int topReference = 0;
            if (toolStrip1 != null && toolStrip1.Visible)
                topReference = toolStrip1.Bottom;
            else if (menuStrip1 != null)
                topReference = menuStrip1.Bottom;

            int headerTop = topReference + 100;
            if (headerTop + projeBaslikPanel.Height > this.ClientSize.Height)
                headerTop = Math.Max(8, this.ClientSize.Height - projeBaslikPanel.Height - 8);

            int headerLeft = (this.ClientSize.Width - projeBaslikPanel.Width) / 2;
            projeBaslikPanel.Location = new Point(headerLeft, headerTop);

            if (projeBaslikLabel != null)
            {
                int lx = (projeBaslikPanel.ClientSize.Width - projeBaslikLabel.Width) / 2;
                int ly = (projeBaslikPanel.ClientSize.Height - projeBaslikLabel.Height) / 2;
                if (lx < 0) lx = 6;
                if (ly < 0) ly = 6;

                if (projeBaslikShadow != null)
                    projeBaslikShadow.Location = new Point(lx + 3, ly + 3);

                projeBaslikLabel.Location = new Point(lx, ly);
            }
        }

        private void LayoutMainButtons()
        {
            int butonY = merkezPanel.Height - ButonPaneli.Height;
            ButonPaneli.Location = new Point(
                (merkezPanel.Width - ButonPaneli.Width) / 2, butonY);
        }

        private void LayoutMiddleButtons(int spacing, int btnSpacing, int groupWidth)
        {
            if (ortaButon == null || ortaButon2 == null || ortaButon3 == null) return;

            int butonY = merkezPanel.Height - ButonPaneli.Height;
            int startX = (merkezPanel.Width - groupWidth) / 2;
            int ortaY = butonY - ortaButon.Height - spacing;

            ortaButon.Location = new Point(startX, ortaY);
            ortaButon2.Location = new Point(startX + ortaButon.Width + btnSpacing, ortaY);
            ortaButon3.Location = new Point(startX + (ortaButon.Width + btnSpacing) * 2, ortaY);
        }

        // ====================================================================
        // MENÜ OLAYLARI
        // ====================================================================

        private void ÇıkışToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void AraçÇubuğuToolStripMenuItem_Click(object sender, EventArgs e)
        {
            toolStrip1.Visible = araçÇubuğuToolStripMenuItem.Checked;
        }

        private void DurumÇubuğuToolStripMenuItem_Click(object sender, EventArgs e)
        {
            statusStrip1.Visible = durumÇubuğuToolStripMenuItem.Checked;
        }

        private void MasaRengiToolStripMenuItem_Click(object sender, EventArgs e)
        {
            using (ColorDialog cd = new ColorDialog())
            {
                if (cd.ShowDialog() == DialogResult.OK)
                {
                    MasaRengi = cd.Color;
                    this.BackColor = MasaRengi;
                }
            }
        }

        private void KırmızıToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ArkaYuzuUygula(AppState.ArkaYuzKirmizi);
        }

        /// <summary>"Siyah" menü öğesi (eski adı Mavi): BackBlack.png arka yüzü.</summary>
        private void MaviToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ArkaYuzuUygula(AppState.ArkaYuzSiyah);
        }

        /// <summary>Araç çubuğu düğmesi: iki arka yüz resminden birini seçtirir.</summary>
        private void BtnToolArkaYuz_Click(object sender, EventArgs e)
        {
            using (var f = new KartArkaYuzSecForm(AppState.ArkaYuzDosya))
            {
                if (f.ShowDialog(this) == DialogResult.OK)
                    ArkaYuzuUygula(f.Secilen);
            }
        }

        private void ArkaYuzuUygula(string dosya)
        {
            AppState.ArkaYuzDosya = dosya;
            AppState.ArkaYuzuKaydet();
            currentBackImage = AppState.ArkaYuzYolu();   // sonraki açılan oyun penceresine bu aktarılır
            ArkaYuzMenusunuIsaretle();
        }

        private void ArkaYuzMenusunuIsaretle()
        {
            bool siyah = AppState.ArkaYuzDosya == AppState.ArkaYuzSiyah;
            kırmızıToolStripMenuItem.Checked = !siyah;
            maviToolStripMenuItem.Checked = siyah;
        }

        // ====================================================================
        // ANA BUTONLAR
        // ====================================================================

        private void BtnOyna_Click(object sender, EventArgs e)
        {
            // Deprecated: artık ana butonlar MainButton_Click ile işleniyor
            MainButton_Click(sender, e);
        }

        private void MainButton_Click(object sender, EventArgs e)
        {
            // Butonlar kilitliyse işlem yapma
            if (mainButtonsLocked) return;

            // Hangi ana buton tıklandı?
            if (sender == BtnOyna)
                activeMain = ActiveMain.Oyna;
            else if (sender == BtnOgrenme)
                activeMain = ActiveMain.Ogrenme;
            else if (sender == BtnYarisma)
                activeMain = ActiveMain.Yarisma;
            else if (sender == BtnAraclar)
                activeMain = ActiveMain.Araclar;

            // Orta butonları oluştur (yoksa)
            if (ortaButon == null || ortaButon.IsDisposed)
            {
                ortaButon = new Button
                {
                    Size = new Size(140, 37),
                    BackColor = Color.Black,
                    ForeColor = Color.Yellow,
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                    UseVisualStyleBackColor = false
                };
                merkezPanel.Controls.Add(ortaButon);
                ortaButon.BringToFront();
                dinamikButonlar.Add(ortaButon);
            }

            EnsureAdditionalOrtaButtons();
            SetMiddleButtonTexts();

            // Event bağla (tekrar bağlanmayı önle)
            BindClickOnce(ortaButon, OrtaButon_Click);
            BindClickOnce(ortaButon2, OrtaButon2_Click);
            BindClickOnce(ortaButon3, OrtaButon3_Click);

            // Ana butonları kilitle
            SetMainButtonsLocked(true);

            CenterPanel();
        }

        private void SetMiddleButtonTexts()
        {
            switch (activeMain)
            {
                case ActiveMain.Oyna:
                    ortaButon.Text = "Briç Oyna";
                    ortaButon2.Text = "İnternette Briç";
                    ortaButon3.Text = "Geri";
                    break;
                case ActiveMain.Ogrenme:
                    ortaButon.Text = "Konvansiyonlar";
                    ortaButon2.Text = "Zor Eller";
                    ortaButon3.Text = "Geri";
                    break;
                case ActiveMain.Yarisma:
                    ortaButon.Text = "Briç Maçı";
                    ortaButon2.Text = "Turnuva";
                    ortaButon3.Text = "Geri";
                    break;
                case ActiveMain.Araclar:
                    ortaButon.Text = "Kart Dağıtıcı";
                    ortaButon2.Text = "Dağılım Deposu";
                    ortaButon3.Text = "Geri";
                    break;
            }
        }

        // ====================================================================
        // ORTA BUTONLAR
        // ====================================================================

        private void OrtaButon_Click(object sender, EventArgs e)
        {
            switch (activeMain)
            {
                case ActiveMain.Oyna:
                    MacDurumu.Bitir();   // normal oyun: maç durumu kapalı
                    BricOynaAc();
                    break;

                case ActiveMain.Ogrenme:
                    ShowChildForm(new Konvansiyon());
                    break;

                case ActiveMain.Yarisma:
                    MacMenusunuAc();
                    break;

                case ActiveMain.Araclar:
                    ShowChildForm(new KartDagitici());
                    break;
            }
        }

        /// <summary>
        /// Oyun masası (BricOyna) AnaSayfa'nın içine gömülür; kapanınca ana sayfa geri gelir ve durum sıfırlanır.
        /// Beklemez: bitince çalışacak kod itince ile verilir (ShowDialog dönüşü yok).
        /// </summary>
        private void BricOynaAc(Action bitince = null)
        {
            var oyun = new BricOyna { CurrentBackImage = currentBackImage };
            OyunuGomuluAc(oyun, () => SonElBilgisiniGoster(oyun), bitince);
        }

        // ====================================================================
        // TEK PENCERE: OYUN MASASI ANASAYFA'NIN İÇİNE GÖMÜLÜR
        // ====================================================================
        // Görev çubuğunda tek ve sabit düğme olsun diye oyun masası ayrı pencere açılmaz (Bridge Baron gibi):
        // AnaSayfa'nın görünen tüm öğeleri gizlenir, BricOyna bu pencerenin içine tam boy yerleşir (menü, araç çubuğu ve
        // durum çubuğu BricOyna'nınkiler görünür), başlık oyun başlığı olur. Oyun kapanınca her şey geri gelir.

        [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
        private static extern int GetWindowLongEx(IntPtr hWnd, int nIndex);
        [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
        private static extern int SetWindowLongEx(IntPtr hWnd, int nIndex, int dwNewLong);

        /// <summary>WS_EX_COMPOSITED'i çalışırken açıp kapatır (oyun masası onlarca kontrol içerir; bileşik çizim yavaşlatıyordu).</summary>
        private void BilesikCizimAyarla(bool ac)
        {
            try
            {
                if (!IsHandleCreated) return;
                int ex = GetWindowLongEx(this.Handle, -20 /* GWL_EXSTYLE */);
                ex = ac ? (ex | 0x02000000) : (ex & ~0x02000000);
                SetWindowLongEx(this.Handle, -20, ex);
            }
            catch { }
        }

        private BricOyna _gomuluOyun;                                                  // şu an gömülü açık oyun masası
        private readonly List<Form> _simgedeGizlenenler = new List<Form>();           // simge durumu için gizlenen pencereler

        /// <summary>
        /// Oyun açıkken AnaSayfa simge durumuna alınınca, oyun sırasında açılan pencereler (Öğrenme Notları, Deklarasyon,
        /// İhale yorumu vb.) masaüstünde açık kalmasın diye gizlenir; eski haline gelince geri gösterilir.
        /// (Sahip zinciri Notlar → Deklarasyon → AnaSayfa bunu kendiliğinden yapmıyor.)
        /// </summary>
        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (this.IsDisposed || _gomuluOyun == null) return;
            if (this.WindowState == FormWindowState.Minimized)
            {
                foreach (Form f in Application.OpenForms.Cast<Form>().ToArray())
                {
                    if (f == this || f == _gomuluOyun || f.IsDisposed || !f.Visible || f.Modal) continue;
                    _simgedeGizlenenler.Add(f);
                    f.Hide();
                }
            }
            else if (_simgedeGizlenenler.Count > 0)
            {
                foreach (var f in _simgedeGizlenenler.ToArray())
                    if (!f.IsDisposed) f.Show();
                _simgedeGizlenenler.Clear();
            }
        }
        private void OyunuGomuluAc(BricOyna oyun, Action kapaninca, Action bitince)
        {
            Image oncekiResim = this.BackgroundImage;
            Color oncekiRenk = this.BackColor;
            string oncekiBaslik = this.Text;
            var oncekiAcik = new HashSet<Form>(Application.OpenForms.Cast<Form>());
            var gizlenenSahipli = this.OwnedForms.Cast<Form>().Where(f => f.Visible).ToList();
            var gizlenenler = new List<Control>();

            // Geçiş boyunca çizimi dondur: yarım çizilmiş (yırtık) kareler görünmesin; bitince bir kerede çizilir
            EkranYardimci.CizimiDondur(this);
            try
            {
            this.SuspendLayout();
            foreach (var f in gizlenenSahipli) f.Hide();   // Konvansiyon/Briç Maçı menüsü gibi sahipli pencereler masanın üstünde kalmasın
            BilesikCizimAyarla(false);
            this.BackgroundImage = null;
            this.BackColor = MasaRengi;
            this.Text = oyun.Text;
            oyun.TextChanged += (s, e) => { if (!this.IsDisposed) this.Text = oyun.Text; };

            foreach (Control c in this.Controls)
                if (c.Visible) { c.Visible = false; gizlenenler.Add(c); }

            oyun.WindowState = FormWindowState.Normal;
            oyun.TopLevel = false;
            oyun.FormBorderStyle = FormBorderStyle.None;
            oyun.Dock = DockStyle.Fill;
            this.Controls.Add(oyun);
            oyun.BringToFront();
            _gomuluOyun = oyun;

            oyun.FormClosed += (s, e) =>
            {
                // Uygulama kapanıyorsa (AnaSayfa yok ediliyor) ona dokunma
                if (this.IsDisposed || this.Disposing) return;

                _gomuluOyun = null;
                _simgedeGizlenenler.Clear();
                EkranYardimci.CizimiDondur(this);
                try
                {
                this.SuspendLayout();
                this.Controls.Remove(oyun);
                // Oyun sırasında açılan (artık AnaSayfa'ya sahipli) Deklarasyon/İhale/Notlar gibi pencereleri kapat
                foreach (Form f in Application.OpenForms.Cast<Form>().Where(x => !oncekiAcik.Contains(x) && x != oyun).ToArray())
                {
                    if (f.IsDisposed) continue;
                    if (f is DeklarasyonForm dek) dek.IzinliKapat();
                    else if (f is DekBasForm dekBas) dekBas.ProgramatikKapat();
                    else f.Close();
                }
                this.BackgroundImage = oncekiResim;
                this.BackColor = oncekiRenk;
                this.Text = oncekiBaslik;
                foreach (var c in gizlenenler) if (!c.IsDisposed) c.Visible = true;
                foreach (var f in gizlenenSahipli) if (!f.IsDisposed) f.Show();
                BilesikCizimAyarla(true);
                this.ResumeLayout(true);

                kapaninca?.Invoke();
                this.Activate();
                ResetToInitialState();
                }
                finally { EkranYardimci.CizimiAc(this); }
                bitince?.Invoke();
            };

            oyun.Show();
            this.ResumeLayout(true);
            }
            finally { EkranYardimci.CizimiAc(this); }
        }

        // ====================================================================
        // BRİÇ MAÇI (Yarışma)
        // ====================================================================

        private bool _macMenusuAcik;
        private string _macOncekiBaslik;
        private Color _macOncekiRenk;
        private Image _macOncekiResim;
        private readonly List<Control> _macGizlenenler = new List<Control>();

        /// <summary>Maç Menüsü: arka plan oyun masasının rengi olur, ana butonlar gizlenir, menü sayfanın ortasında açılır.</summary>
        private void MacMenusunuAc()
        {
            if (_macMenusuAcik)
            {
                var acik = Application.OpenForms.OfType<BricMaci>().FirstOrDefault();
                if (acik != null) { acik.Show(); acik.Activate(); }
                return;
            }
            _macMenusuAcik = true;
            _macOncekiRenk = this.BackColor;
            _macOncekiResim = this.BackgroundImage;
            this.BackgroundImage = null;
            this.BackColor = MasaRengi;
            _macOncekiBaslik = this.Text;
            this.Text = "Briç Maçı";

            _macGizlenenler.Clear();
            foreach (Control c in this.Controls)
            {
                if (c is ToolStrip) continue;   // menü, araç ve durum çubukları kalır
                if (c.Visible) { c.Visible = false; _macGizlenenler.Add(c); }
            }

            var menu = new BricMaci();
            menu.FormClosed += (s, e) => MacMenusunuKapat();
            ShowChildForm(menu);
        }

        private void MacMenusunuKapat()
        {
            if (!_macMenusuAcik) return;
            _macMenusuAcik = false;
            if (this.IsDisposed) return;
            this.BackgroundImage = _macOncekiResim;
            this.BackColor = _macOncekiRenk;
            this.Text = _macOncekiBaslik;
            foreach (var c in _macGizlenenler) if (!c.IsDisposed) c.Visible = true;
            _macGizlenenler.Clear();
            CenterPanel();
            this.Refresh();
        }

        /// <summary>Maç Opsiyonları onaylanınca: oyun penceresi MacDurumu'ndaki ayarlarla açılır (maç bitene kadar bloklar).</summary>
        public void MacOyunuBaslat(Action bitince = null)
        {
            BricOynaAc(bitince);
        }

        private void OrtaButon2_Click(object sender, EventArgs e)
        {
            switch (activeMain)
            {
                case ActiveMain.Oyna:
                    MessageBox.Show("İnternette Briç özelliği henüz geliştirilmedi.", "Bilgi",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    break;
                case ActiveMain.Ogrenme:
                    ShowChildForm(new ZorEller());
                    break;
                case ActiveMain.Yarisma:
                    ShowChildForm(new Turnuva());
                    break;
                case ActiveMain.Araclar:
                    DagilimDeposuAc();
                    break;
            }
        }
        /// <summary>
        /// Alt formları görev çubuğunda göstermeden açar.
        /// AnaSayfa açık kalır, alt form onun önünde gösterilir.
        /// </summary>
        /// <summary>
        /// Konvansiyon pratiği: BricOyna'yı verilen dağıtımlarla açar (AnaSayfa gizlenir,
        /// BricOyna kapanınca geri gelir ve durum sıfırlanır).
        /// </summary>
        public void PratikOyunuAc(List<PratikDagitim> liste, bool duyur, Action bitince = null)
        {
            if (liste == null || liste.Count == 0) return;
            var oyun = new BricOyna
            {
                CurrentBackImage = currentBackImage,
                PratikDagitimlari = liste,
                PratikDuyur = duyur
            };
            oyun.Text = "Konvansiyon Pratiği";
            OyunuGomuluAc(oyun, () =>
            {
                // Pratiği başlatan Konvansiyon Pratiği formu açık kalmasın
                foreach (var kf in Application.OpenForms.Cast<Form>().Where(x => x is Konvansiyon).ToList())
                    kf.Close();
                SonElBilgisiniGoster(oyun);
            }, bitince);
        }
        /// <summary>
        /// Dağılım Deposu: oyun masası (BricOyna) kartsız ve "Dağılım Deposu" başlığıyla açılır,
        /// üzerinde Dağılım Deposu penceresi gelir. Masa kapanınca AnaSayfa geri gelir ve durum sıfırlanır.
        /// </summary>
        private void DagilimDeposuAc()
        {
            var oyun = new BricOyna
            {
                CurrentBackImage = currentBackImage,
                DepoModu = true
            };
            OyunuGomuluAc(oyun, null, null);
        }
        /// <summary>Alt formun açıldığı sayfanın pencere/görev çubuğu başlığı (null: başlığı değiştirme).</summary>
        private static string SayfaBasligi(Form f)
        {
            if (f is Konvansiyon) return "Konvansiyon Öğrenme";
            if (f is ZorEller) return "Zor Eller";
            if (f is Turnuva) return "Turnuva";
            if (f is KartDagitici) return "Kart Dağıtıcı";
            if (f is PbnDonusturucuForm) return "PBN Dönüştürücü";
            return null;   // Briç Maçı menüsü başlığını MacMenusunuAc yönetir
        }
        private void ShowChildForm(Form childForm)
        {
            if (childForm == null) return;

            // Aynı türde bir form zaten açıksa yenisini açma, mevcut olanı öne getir
            foreach (Form acik in Application.OpenForms)
            {
                if (acik != childForm && acik.GetType() == childForm.GetType() && !acik.IsDisposed)
                {
                    childForm.Dispose();
                    acik.Activate();
                    return;
                }
            }

            // Görev çubuğunda görünmesin
            childForm.ShowInTaskbar = false;

            // AnaSayfa'nın sahibi olarak ayarla → her zaman üstte kalır,
            // AnaSayfa kapanınca otomatik kapanır.
            childForm.Owner = this;

            // Görev çubuğu düğmesi ve pencere başlığı açık sayfanın adını göstersin (Bridge Baron'daki "Learn Conventions" gibi);
            // form kapanınca eski başlık geri gelir.
            string sayfaBasligi = SayfaBasligi(childForm);
            if (sayfaBasligi != null)
            {
                string oncekiBaslik = this.Text;
                this.Text = sayfaBasligi;
                childForm.FormClosed += (s, e) => { if (!this.IsDisposed && this.Text == sayfaBasligi) this.Text = oncekiBaslik; };
            }

            // AnaSayfa'yı kapatma, sadece alt formu aç
            childForm.Show();
        }

        private void BtnPBN_Click(object sender, EventArgs e)
        {
            ShowChildForm(new PbnDonusturucuForm());
        }

        private void OrtaButon3_Click(object sender, EventArgs e)
        {
            ResetToInitialState();
        }

        // ====================================================================
        // DURUM SIFIRLAMA
        // ====================================================================

        /// <summary>
        /// AnaSayfa'yı başlangıç durumuna döndürür: orta butonları temizler,
        /// ana butonların kilidini açar, arayüzü yeniden çizer.
        /// </summary>
        public void ResetToInitialState()
        {
            // 1) Aktif kategoriyi sıfırla
            activeMain = ActiveMain.None;

            // 2) Ana butonların kilidini aç
            SetMainButtonsLocked(false);
            foreach (Button btn in new[] { BtnOyna, BtnOgrenme, BtnYarisma, BtnAraclar })
            {
                if (btn == null) continue;
                btn.Visible = true;
                btn.Enabled = true;
            }

            // 3) Sadece bizim oluşturduğumuz dinamik butonları temizle
            foreach (var btn in dinamikButonlar)
            {
                if (btn == null) continue;
                merkezPanel?.Controls.Remove(btn);
                btn.Dispose();
            }
            dinamikButonlar.Clear();

            ortaButon = null;
            ortaButon2 = null;
            ortaButon3 = null;

            // 4) Arayüzü yeniden hesapla ve zorla çiz
            CenterPanel();
            if (merkezPanel != null)
            {
                merkezPanel.Invalidate();
                merkezPanel.Update();
            }
            this.Refresh();
        }

        // ====================================================================
        // YARDIMCI: ORTA BUTON OLUŞTURMA & STİL
        // ====================================================================

        private void EnsureAdditionalOrtaButtons()
        {
            if (merkezPanel == null) return;

            int btnWidth = (ortaButon != null) ? ortaButon.Width : 140;
            int btnHeight = (ortaButon != null) ? ortaButon.Height : 40;

            if (ortaButon2 == null)
            {
                ortaButon2 = new Button { Text = "Seçenek 2", Size = new Size(btnWidth, btnHeight) };
                merkezPanel.Controls.Add(ortaButon2);
                ortaButon2.BringToFront();
                dinamikButonlar.Add(ortaButon2);
            }
            if (ortaButon3 == null)
            {
                ortaButon3 = new Button { Text = "Geri", Size = new Size(btnWidth, btnHeight) };
                merkezPanel.Controls.Add(ortaButon3);
                ortaButon3.BringToFront();
                dinamikButonlar.Add(ortaButon3);
            }

            StyleAllButtons();
        }

        private void StyleAllButtons()
        {
            // Ana butonlar
            ApplyButtonStyle(BtnOyna, Color.Black, Color.Yellow, Color.DimGray);
            ApplyButtonStyle(BtnOgrenme, Color.Black, Color.Yellow, Color.DimGray);
            ApplyButtonStyle(BtnYarisma, Color.Black, Color.Yellow, Color.DimGray);
            ApplyButtonStyle(BtnAraclar, Color.Black, Color.Yellow, Color.DimGray);

            // Orta butonlar
            ApplyButtonStyle(ortaButon, Color.Black, Color.Yellow, Color.DimGray);
            ApplyButtonStyle(ortaButon2, Color.Black, Color.Yellow, Color.DimGray);
            ApplyButtonStyle(ortaButon3, Color.DarkRed, Color.Yellow, Color.Red);
        }

        /// <summary>
        /// Bir butona modern stil uygular. MouseEnter/MouseLeave handler'ları
        /// her çağrıda yeniden bağlanmaz — Tag üzerinden kontrol edilir.
        /// Böylece event handler birikmesi (memory leak) önlenir.
        /// </summary>
        private void ApplyButtonStyle(Button btn, Color normalBack, Color fore, Color hoverBack)
        {
            if (btn == null) return;

            btn.UseVisualStyleBackColor = false;
            btn.BackColor = normalBack;
            btn.ForeColor = fore;
            btn.FlatStyle = FlatStyle.Flat;

            // Daha önce stil uygulanmış mı?
            const string StyleTag = "__stilUygulandi";
            if (btn.Tag as string == StyleTag) return;

            btn.Tag = StyleTag;

            btn.MouseEnter += (s, e) =>
            {
                // Kilitli ana butonlar hover rengi almasın
                if (mainButtonsLocked && EsAnaButonMu(btn)) return;
                btn.BackColor = hoverBack;
                btn.ForeColor = fore;
            };
            btn.MouseLeave += (s, e) =>
            {
                // Kilitli ana butonlar gri kalsın (SetMainButtonsLocked rengi)
                if (mainButtonsLocked && EsAnaButonMu(btn)) return;
                btn.BackColor = normalBack;
                btn.ForeColor = fore;
            };
        }

        private bool EsAnaButonMu(Button btn)
        {
            return btn == BtnOyna || btn == BtnOgrenme || btn == BtnYarisma || btn == BtnAraclar;
        }

        private void BtnTestForm_Click(object sender, EventArgs e)
        {
            using (var testForm = new TestForm())
            {
                testForm.ShowDialog();
            }
        }

        private void BtnUnusual2NTRakip1Maca_Click(object sender, EventArgs e)
        {

        }

        private void BtnResponsiveDouble_Click(object sender, EventArgs e)
        {

        }

        private void BtnSupportDouble_Click(object sender, EventArgs e)
        {

        }

        private void BtnMichaelsNegatif_Click(object sender, EventArgs e)
        {

        }

        private void BtnTemelMantikRakipMudahele_Click(object sender, EventArgs e)
        {

        }

        private void BtnUnusual2NTRakip1Kupa_Click(object sender, EventArgs e)
        {

        }

        private void BtnUnusual2NTRakip1Karo_Click(object sender, EventArgs e)
        {

        }

        private void BtnMichaelsRakipKaroActi_Click(object sender, EventArgs e)
        {

        }

        private void BtnMichaelsRakipMacaActi_Click(object sender, EventArgs e)
        {

        }

        private void BtnTemelMantikYeniRenk_Click(object sender, EventArgs e)
        {

        }

        private void BtnUnusual2NTRakip1Sinek_Click(object sender, EventArgs e)
        {

        }

        private void ayarlarToolStripMenuItem_Click(object sender, EventArgs e)
        {

        }

        private void oyunAyarlarıToolStripMenuItem_Click(object sender, EventArgs e)
        {

        }
    }
}