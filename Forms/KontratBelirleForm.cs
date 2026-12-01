using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using BricKartOyunu.Class;
using BricKartOyunu.Class.Bidding;

namespace BricKartOyunu.Forms
{
    /// <summary>Masada hangi ellerin açık olduğu.</summary>
    public enum ElGorunumu { Guney, Hepsi, DoguBati, KuzeyGuney }

    /// <summary>
    /// "Kontrat Belirle" (Bridge Baron "Specify Contract"): ihale yapmadan kontratı, deklaranı, kontr durumunu
    /// ve istenirse ilk atak kartını elle seçtirir. Gösterme düğmeleri seçim sırasında elleri açıp kapatır.
    /// </summary>
    public class KontratBelirleForm : Form
    {
        private static readonly Player[] FizikselKoltuklar = { Player.Kuzey, Player.Dogu, Player.Guney, Player.Bati };
        private static readonly string[] KozAd = { "Sinek", "Karo", "Kupa", "Maça", "Sanzatu" };
        private static readonly string[] KozSimge = { "♣", "♦", "♥", "♠", "NT" };
        private static readonly string[] KartRengi = { "Sinek", "Karo", "Kupa", "Maça" };
        private static readonly string[] KartAd = { "2", "3", "4", "5", "6", "7", "8", "9", "10", "Vale", "Kız", "Papaz", "As" };

        private readonly BricOyna _bricOyna;
        private readonly ComboBox _seviye, _koz, _deklaran, _kontr, _kart, _renk;
        private readonly CheckBox _atakBelirle;
        private readonly GroupBox _atakKutusu;

        /// <summary>Seçilen kontrat: "4♠", "3NT".</summary>
        public string Kontrat { get { return _seviye.Text + KozSimge[_koz.SelectedIndex]; } }
        /// <summary>Seçilen deklaran (iç koltuk).</summary>
        public Player Deklaran { get { return KoltukHaritasi.Ic(FizikselKoltuklar[_deklaran.SelectedIndex]); } }
        /// <summary>0 = yok, 1 = kontr, 2 = sürkontr.</summary>
        public int KontrCarpani { get { return _kontr.SelectedIndex; } }
        /// <summary>İlk atak belirlenmediyse null.</summary>
        public string AtakRengi { get { return _atakBelirle.Checked ? KartRengi[_renk.SelectedIndex] : null; } }
        /// <summary>İlk atak kartının değeri (2–14).</summary>
        public int AtakDegeri { get { return _kart.SelectedIndex + 2; } }

        // Motorun ihalesi ve ondan çıkan öneri (herkes pas geçtiyse ya da masa yoksa _oneri null)
        private List<string> _motorIhalesi;
        private string _oneri;

        /// <summary>Seçim motorun önerisiyle aynıysa motorun ihalesi, kullanıcı değiştirdiyse boş liste.</summary>
        public List<string> IhaleGecmisi
        {
            get { return _oneri != null && _oneri == SecimAnahtari() ? new List<string>(_motorIhalesi) : new List<string>(); }
        }

        private string SecimAnahtari() { return Kontrat + "|" + Deklaran + "|" + KontrCarpani; }

        /// <summary>Alanları motorun bu dağılımda ulaştığı kontratla doldurur.</summary>
        private void MotorOnerisiniUygula()
        {
            _motorIhalesi = _bricOyna.MotorIhalesi();
            Player deklaran;
            var sonuc = _bricOyna.MotorKontrati(_motorIhalesi, out deklaran);
            if (sonuc.Pas)
            {
                Controls.Add(new Label { Text = "Motor: herkes\npas geçiyor", AutoSize = true, Location = new Point(178, 170) });
                return;
            }
            _seviye.SelectedIndex = sonuc.Seviye - 1;
            _koz.SelectedIndex = sonuc.Koz == 4 ? 4 : 3 - sonuc.Koz;   // IhaleSonucu: 0=♠ .. 3=♣, 4=NT
            _deklaran.SelectedIndex = Array.IndexOf(FizikselKoltuklar, KoltukHaritasi.Fiz(deklaran));
            _kontr.SelectedIndex = (int)sonuc.Kontr;
            _oneri = SecimAnahtari();
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            // 
            // KontratBelirleForm
            // 
            this.ClientSize = new System.Drawing.Size(284, 261);
            this.Name = "KontratBelirleForm";
            this.Load += new System.EventHandler(this.KontratBelirleForm_Load);
            this.ResumeLayout(false);

        }

        private void KontratBelirleForm_Load(object sender, EventArgs e)
        {

        }

        public KontratBelirleForm(BricOyna bricOyna)
        {
            _bricOyna = bricOyna;
            Text = "Kontrat Belirle";
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            AutoScaleMode = AutoScaleMode.None;
            Font = new Font("Microsoft Sans Serif", 8.25F);
            Size = new Size(290, 260);

            Etiket(Controls, "Seviye", 11, 11);
            _seviye = Liste(Controls, 11, 28, 74, new[] { "1", "2", "3", "4", "5", "6", "7" }, 3);
            Etiket(Controls, "Koz", 96, 11);
            _koz = Liste(Controls, 96, 28, 74, KozAd, 3);

            Etiket(Controls, "Deklaran", 11, 60);
            var koltukAdlari = new string[4];
            for (int i = 0; i < 4; i++) koltukAdlari[i] = BricOyna.PlayerIsmiTurkce(KoltukHaritasi.Ic(FizikselKoltuklar[i]));
            _deklaran = Liste(Controls, 11, 77, 74, koltukAdlari, 2);
            Etiket(Controls, "Kontr", 96, 60);
            _kontr = Liste(Controls, 96, 77, 74, new[] { "Yok", "Kontr", "Sürkontr" }, 0);

            _atakBelirle = new CheckBox { Text = "İlk atağı belirle", AutoSize = true, Location = new Point(29, 114) };
            Controls.Add(_atakBelirle);

            _atakKutusu = new GroupBox { Text = "İlk Atak", Location = new Point(29, 139), Size = new Size(136, 76), Enabled = false };
            Etiket(_atakKutusu.Controls, "Kart", 9, 23);
            _kart = Liste(_atakKutusu.Controls, 48, 19, 76, KartAd, 0);
            Etiket(_atakKutusu.Controls, "Renk", 9, 50);
            _renk = Liste(_atakKutusu.Controls, 48, 46, 76, KartRengi, 0);
            Controls.Add(_atakKutusu);
            _atakBelirle.CheckedChanged += (s, e) => _atakKutusu.Enabled = _atakBelirle.Checked;

            var tamam = Dugme("Tamam", 10);
            var iptal = Dugme("İptal", 38);
            iptal.DialogResult = DialogResult.Cancel;
            var hepsi = Dugme("Tümünü Göster", 75);
            var dogubati = Dugme("D/B Göster", 103);
            var kuzeyguney = Dugme("K/G Göster", 131);

            tamam.Click += Tamam_Click;
            hepsi.Click += (s, e) => _bricOyna.ElGorunumuDegistir(ElGorunumu.Hepsi);
            // Düğme adı ekrandaki (fiziksel) koltuklara göredir; insan Doğu/Batı'da oturuyorsa iç çiftler terstir
            dogubati.Click += (s, e) => _bricOyna.ElGorunumuDegistir(KoltukHaritasi.CiftlerTers ? ElGorunumu.KuzeyGuney : ElGorunumu.DoguBati);
            kuzeyguney.Click += (s, e) => _bricOyna.ElGorunumuDegistir(KoltukHaritasi.CiftlerTers ? ElGorunumu.DoguBati : ElGorunumu.KuzeyGuney);

            AcceptButton = tamam;
            CancelButton = iptal;

            if (_bricOyna != null) MotorOnerisiniUygula();
        }

        private void Tamam_Click(object sender, EventArgs e)
        {
            // Belirlenen atak kartı, atağı yapacak oyuncunun (deklaranın solu) elinde olmalı
            if (AtakRengi != null && !_bricOyna.AtakKartiElde(Deklaran, AtakRengi, AtakDegeri))
            {
                MessageBox.Show(this, "Seçilen kart atağı yapacak oyuncunun elinde yok.", Text,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            DialogResult = DialogResult.OK;
        }

        private static void Etiket(Control.ControlCollection hedef, string metin, int x, int y)
        {
            hedef.Add(new Label { Text = metin, AutoSize = true, Location = new Point(x, y) });
        }

        private static ComboBox Liste(Control.ControlCollection hedef, int x, int y, int genislik, string[] ogeler, int secili)
        {
            var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(x, y), Width = genislik };
            c.Items.AddRange(ogeler);
            c.SelectedIndex = secili;
            hedef.Add(c);
            return c;
        }

        private Button Dugme(string metin, int y)
        {
            var b = new Button { Text = metin, Location = new Point(178, y), Size = new Size(91, 23), UseVisualStyleBackColor = true };
            Controls.Add(b);
            return b;
        }
    }
}
