using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace BricKartOyunu.Forms
{
    public partial class DekBasForm : Form
    {
        private readonly BricOyna _bricOyna;

        // 🔹 Programatik kapatma bayrağı: X ile kapatmayı buton kapatmasından ayırır
        private bool _programatikKapatma = false;
        public DekBasForm(BricOyna bricOyna)


        {
            InitializeComponent();
            _bricOyna = bricOyna;
            ElleriDondurDugmesiEkle();
            this.StartPosition = FormStartPosition.Manual;

            // 🔹 X'e basınca tüm formları kapat
            this.FormClosing += DekBasForm_FormClosing;


            // 🔹 Titreme önlemi: standart double-buffer kalıbı.
            this.DoubleBuffered = true;
            this.SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer, true);
            this.UpdateStyles();
        }

        private float _uygulananOlcek = 1f;

        /// <summary>Dağılım Deposu'ndan ihale düzenleme: ekranın ortasında açılır; Elleri Değiştir ve Sonraki Dağılım pasif.</summary>
        public bool DepoDuzenleModu { get; set; }

        private Button _btnElleriDondur;

        private void DekBasForm_Load(object sender, EventArgs e)
        {
            if (DepoDuzenleModu)
            {
                BtnElDegistir.Enabled = false;
                BtnSonrakiDagilim.Enabled = false;
                if (_btnElleriDondur != null) _btnElleriDondur.Enabled = false;
            }
            Hizala();
        }

        /// <summary>
        /// Formu BricOyna.playZonePanel merkezine tasir; ekran kucuk ise boyutunu da orantili kucultur.
        /// Pencere tasindiginda/boyutu degistiginde BricOyna tarafindan yeniden cagrilir.
        /// </summary>
        public void Hizala()
        {
            if (IsDisposed || _bricOyna == null || _bricOyna.playZonePanel == null || !_bricOyna.playZonePanel.IsHandleCreated) return;

            float s = Math.Max(0.75f, _bricOyna.DuzenOlcegi);
            if (Math.Abs(s - _uygulananOlcek) > 0.005f)
            {
                float f = s / _uygulananOlcek;
                _uygulananOlcek = s;
                foreach (Control c in Controls)
                    c.Bounds = new Rectangle((int)Math.Round(c.Left * f), (int)Math.Round(c.Top * f),
                                             (int)Math.Round(c.Width * f), (int)Math.Round(c.Height * f));
                ClientSize = new Size((int)Math.Round(ClientSize.Width * f), (int)Math.Round(ClientSize.Height * f));
            }

            if (DepoDuzenleModu)
            {
                Rectangle alan = Screen.FromControl(_bricOyna).WorkingArea;   // ekranın tam ortası
                Location = new Point(alan.Left + (alan.Width - Width) / 2, alan.Top + (alan.Height - Height) / 2);
                return;
            }

            Point ekran = _bricOyna.playZonePanel.PointToScreen(Point.Empty);
            Size boyut = _bricOyna.playZonePanel.Size;
            Location = new Point(
                ekran.X + (boyut.Width - Width) / 2,
                ekran.Y + (boyut.Height - Height) / 2);
        }

        /// <summary>
        /// DekBasForm'un X (kapatma) butonuna basıldığında tüm formları kapatır
        /// ve AnaSayfa'ya dönüşü tetikler.
        /// </summary>
        private void DekBasForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            // Uygulama tamamen kapanıyorsa engel koyma
            if (e.CloseReason == CloseReason.ApplicationExitCall ||
                e.CloseReason == CloseReason.WindowsShutDown ||
                e.CloseReason == CloseReason.TaskManagerClosing)
            {
                return;
            }

            // 🔹 Programatik kapatma (buton tıklaması) ise sadece bu formu kapat
            if (_programatikKapatma)
            {
                return;
            }

            // 🔹 Buraya geldiysek: Kullanıcı X'e bastı
            // Tüm ilgili formları kapat

            // 1) Açık DeklarasyonForm'ları kapat
            foreach (Form f in Application.OpenForms.Cast<Form>()
                        .Where(f => f is DeklarasyonForm)
                        .ToArray())
            {
                if (f is DeklarasyonForm dek)
                {
                    dek.IzinliKapat();
                }
                else
                {
                    f.Close();
                }
            }

            // 2) BricOyna'yı kapat
            _bricOyna?.Close();
        }

        private DeklarasyonForm _dekForm;

        private void BtnDeklarasyon_Click(object sender, EventArgs e)
        {
            if (_dekForm == null || _dekForm.IsDisposed)
                _dekForm = new DeklarasyonForm(_bricOyna);

            if (!_dekForm.Visible)
            {
                Point ekran = _bricOyna.playZonePanel.PointToScreen(Point.Empty);
                Size boyut = _bricOyna.playZonePanel.Size;
                _dekForm.Location = new Point(
                    ekran.X + (boyut.Width - _dekForm.Width) / 2,
                    ekran.Y + (boyut.Height - _dekForm.Height) / 2
                );

                _bricOyna.DeklarasyonAsamasindaButonlariAktifEt();
                _dekForm.Show(_bricOyna);
            }
            else
            {
                _dekForm.BringToFront();
            }

            // 🔹 Programatik kapatma: event bunu X ile karıştırmasın
            _programatikKapatma = true;
            this.Close();
        }

        // İhale yapmadan kontratı elle belirleyip oyuna geçer.
        private void BtnKontratAyar_Click(object sender, EventArgs e)
        {
            var onceki = _bricOyna.SeciliElGorunumu;
            using (var f = new KontratBelirleForm(_bricOyna))
            {
                Point ekran = _bricOyna.playZonePanel.PointToScreen(Point.Empty);
                Size boyut = _bricOyna.playZonePanel.Size;
                f.Location = new Point(
                    ekran.X + (boyut.Width - f.Width) / 2,
                    ekran.Y + (boyut.Height - f.Height) / 2);

                Hide();   // iki pencere üst üste durmasın, eller de görünsün
                if (f.ShowDialog(_bricOyna) != DialogResult.OK)
                {
                    _bricOyna.ElGorunumuDegistir(onceki);
                    Show(_bricOyna);
                    return;
                }

                var oyun = _bricOyna;
                ProgramatikKapat();
                oyun.KontratiElleBaslat(f.Kontrat, f.Deklaran, f.KontrCarpani, f.AtakRengi, f.AtakDegeri, f.IhaleGecmisi);
            }
        }

        private void BtnOyundanCik_Click(object sender, EventArgs e)
        {
            // 🔹 DÜZELTME: Burada AnaSayfa'yı AYRICA aramıyor/oluşturmuyoruz.
            // BricOyna.Close() zaten şu iki yoldan mevcut (var olan) AnaSayfa örneğini
            // gösteriyor:
            //   1) AnaSayfa.OrtaButon_Click içindeki ShowDialog() çağrısı dönünce
            //      çalışan kod (ResetToInitialState + Show).
            //   2) BricOyna_FormClosing içindeki güvenlik ağı.
            // Burada AYRICA "bulamazsam yeni oluştur" mantığı çalıştırmak, bu iki yolla
            // aynı anda/yarışarak çalışıp EKRANDA 2 TANE AnaSayfa PENCERESİ açılmasına
            // sebep oluyordu.

            var forms = Application.OpenForms.Cast<Form>().ToList();

            // BricOyna'yı kapat
            var bricFormu = forms.OfType<BricOyna>().FirstOrDefault();
            bricFormu?.Close();

            // 🔹 Programatik kapatma
            _programatikKapatma = true;

            // DekBasForm'u kapat (kendisi)
            this.Close();
        }

        private void BtnSonrakiDagilim_Click(object sender, EventArgs e)
        {
            // Açık olan BricOyna formunu bul
            BricOyna bricFormu = Application.OpenForms.OfType<BricOyna>().FirstOrDefault();

            if (bricFormu != null)
            {
                // 🔹 BricOyna.BtnNextHand_Click kaldırıldı; bunun yerine Ayarlar
                // menüsündeki "Sonraki el" ile aynı onaylı/sıfırdan-başlatan akış
                // kullanılıyor (bkz. BricOyna.SonrakiElIsteği).
                bricFormu.SonrakiElIsteği();
            }
            else
            {
                MessageBox.Show("BricOyna formu bulunamadı!", "Hata",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // 🔹 "Elleri Döndür": Elleri Değiştir'in altına eklenir; alttaki butonlar ve form aşağı kayar.
        private void ElleriDondurDugmesiEkle()
        {
            const int kayma = 31;
            var btn = new Button
            {
                Text = "Elleri Döndür",
                FlatStyle = BtnElDegistir.FlatStyle,
                Size = BtnElDegistir.Size,
                Location = new Point(BtnElDegistir.Left, BtnElDegistir.Bottom + 6),
                UseVisualStyleBackColor = true
            };
            _btnElleriDondur = btn;
            btn.Click += BtnElleriDondur_Click;
            BtnSonrakiDagilim.Top += kayma;
            BtnOyundanCik.Top += kayma;
            ClientSize = new Size(ClientSize.Width, ClientSize.Height + kayma);
            Controls.Add(btn);
        }

        // Elleri saat yönünde bir koltuk kaydırır (Güney → Batı → Kuzey → Doğu → Güney); menü açık kalır.
        private void BtnElleriDondur_Click(object sender, EventArgs e)
        {
            _bricOyna?.ElleriSaatYonundeDondur();
        }

        private void BtnElDegistir_Click(object sender, EventArgs e)
        {
            // ElleriDegistir formunu oluştur
            ElleriDegistir elDegistirForm = new ElleriDegistir();

            // playZonePanel'in ekran koordinatlarını al
            Point panelEkranKonumu = _bricOyna.playZonePanel.PointToScreen(Point.Empty);
            Size panelBoyutu = _bricOyna.playZonePanel.Size;

            // Formu manuel konumlandır
            elDegistirForm.StartPosition = FormStartPosition.Manual;

            // Panelin tam ortasına yerleştir
            elDegistirForm.Location = new Point(
                panelEkranKonumu.X + (panelBoyutu.Width - elDegistirForm.Width) / 2,
                panelEkranKonumu.Y + (panelBoyutu.Height - elDegistirForm.Height) / 2
            );

            // Formu göster (owner olarak BricOyna veriliyor; aksi halde ElleriDegistir
            // içindeki "this.Owner is BricOyna" kontrolü hep false dönüp BtnOK_Click'te
            // DeklarasyonForm'un hiç açılmamasına sebep oluyordu).
            elDegistirForm.Show(_bricOyna);

            // Bu formu kapat
            _programatikKapatma = true;
            this.Close();
        }
        public void ProgramatikKapat()
        {
            _programatikKapatma = true;
            this.Close();
        }
    }
}