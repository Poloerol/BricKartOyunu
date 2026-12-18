using BricKartOyunu.Class;
using BricKartOyunu.Forms;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using BricKartOyunu.Class.Bidding;
using BricKartOyunu.Class.Bidding.Conventions;


namespace BricKartOyunu
{
    // Menü ve düğme olayları
    public partial class BricOyna
    {
        // ── Görünüm > Kart Yüzleri ──────────────────────────────────────────────
        private void StandartToolStripMenuItem_Click(object sender, EventArgs e) { KartSetiDegistir("Classic"); }
        private void DeuToolStripMenuItem_Click(object sender, EventArgs e) { KartSetiDegistir("DEU"); }
        private void FraToolStripMenuItem_Click(object sender, EventArgs e) { KartSetiDegistir("FRA"); }
        private void SembolsToolStripMenuItem_Click(object sender, EventArgs e) { KartSetiDegistir("Sembols"); }
        private void KartYuzleriToolStripMenuItem_DropDownOpening(object sender, EventArgs e) { KartSetiMenuleriniGuncelle(); }

        private void KartSetiMenuleriniGuncelle()
        {
            string s = AnaSayfa.SeciliKartSeti;
            standartToolStripMenuItem.Checked = s == "Classic";
            deuToolStripMenuItem.Checked = s == "DEU";
            fraToolStripMenuItem.Checked = s == "FRA";
            sembolsToolStripMenuItem.Checked = s == "Sembols";
        }

        /// <summary>Kartın dosya adı (ör. "AS", "10H"): Value + renk harfi.</summary>
        private static string KartDosyaAdi(Card c)
        {
            string deger;
            switch (c.Value)
            {
                case 14: deger = "A"; break;
                case 13: deger = "K"; break;
                case 12: deger = "Q"; break;
                case 11: deger = "J"; break;
                default: deger = c.Value.ToString(); break;
            }
            string renk;
            switch (c.Suit)
            {
                case "Maça": renk = "S"; break;
                case "Kupa": renk = "H"; break;
                case "Sinek": renk = "C"; break;
                default: renk = "D"; break;
            }
            return deger + renk;
        }

        /// <summary>
        /// Kart setini değiştirir. Seçim bundan sonraki dağıtımlarda geçerlidir; ekranda açık duran
        /// kartlar da hemen yeni setle değiştirilir (kapalı kartlar ve oynanmış kartlar olduğu gibi kalır).
        /// </summary>
        private void KartSetiDegistir(string klasor)
        {
            string dizin = Path.Combine(Application.StartupPath, "Resources", "Cards", klasor);
            if (!Directory.Exists(dizin))
            {
                MessageBox.Show(this, "Kart seti klasörü bulunamadı:" + Environment.NewLine + dizin,
                    "Briç Kart Oyunu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                KartSetiMenuleriniGuncelle();
                return;
            }
            AnaSayfa.SeciliKartSeti = klasor;

            var eskiResimler = new Dictionary<Card, Image>();
            foreach (var el in new[] { kuzeyEl, guneyEl, batiEl, doguEl })
                foreach (var kart in el)
                {
                    Image yeni = GetCachedImage(Path.Combine(dizin, KartDosyaAdi(kart) + ".png"));
                    if (yeni == null) continue;          // dosya eksikse kart eski resminde kalır
                    eskiResimler[kart] = kart.Image;
                    kart.Image = yeni;
                }

            foreach (var dizi in new[] { kuzeyKartlar, batiKartlar, doguKartlar, guneyKartlar })
                foreach (var pb in dizi)
                {
                    var kart = pb == null ? null : pb.Tag as Card;
                    Image eski;
                    if (kart != null && eskiResimler.TryGetValue(kart, out eski) && ReferenceEquals(pb.Image, eski))
                        pb.Image = kart.Image;           // yalnızca açık (yüzü görünen) kartlar
                }
            this.Invalidate(true);
            KartSetiMenuleriniGuncelle();
        }

        private void ÇıkışToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        // ====================================================================
        // AYARLAR MENÜSÜ (AnaSayfa'daki ayar ekranlarını masadan açar)
        // ====================================================================
        private AnaSayfa AnaSayfaBul()
        {
            return (Owner as AnaSayfa) ?? Application.OpenForms.OfType<AnaSayfa>().FirstOrDefault();
        }

        private void AyarlarMenusunuKur()
        {
            // Bridge Baron düzeni: masa açıkken Oyun Ayarları, Ayarları Sıfırla ve Kaydetme/Yükleme Seçenekleri pasif;
            // ortaklık ayarları ve "Ayarları Çıkışta Kaydet" aktif.
            Action<string, Action, bool> ekle = (ad, islem, aktif) =>
            {
                var oge = new ToolStripMenuItem(ad) { Enabled = aktif };
                oge.Click += (s, e) =>
                {
                    var ana = AnaSayfaBul();
                    if (ana != null) islem();
                };
                ayarlarToolStripMenuItem.DropDownItems.Insert(ayarlarToolStripMenuItem.DropDownItems.Count, oge);
            };

            ekle("Oyun Ayarları", () => AnaSayfaBul().OyunAyarlariToolStripMenuItem_Click(this, EventArgs.Empty), false);
            ekle("N/S Ortaklık Ayarları", () => AnaSayfaBul().OrtaklikProfiliAc(Taraf.NS), true);
            ekle("E/W Ortaklık Ayarları", () => AnaSayfaBul().OrtaklikProfiliAc(Taraf.EW), true);
            ekle("Basit N/S Ortaklık Ayarları", () => AnaSayfaBul().BasitAnlasmaUygula(Taraf.NS), true);
            ekle("Basit E/W Ortaklık Ayarları", () => AnaSayfaBul().BasitAnlasmaUygula(Taraf.EW), true);
            ayarlarToolStripMenuItem.DropDownItems.Insert(ayarlarToolStripMenuItem.DropDownItems.Count, new ToolStripSeparator());
            ekle("Ayarları Sıfırla", () =>
            {
                AnaSayfaBul().AyarlariSifirla();
                this.BackColor = AnaSayfa.MasaRengi;
                DurumCubuguRenginiSabitle();
                PlayZoneRenginiGuncelle();
            }, false);
            var cikistaKaydet = new ToolStripMenuItem("Ayarları Çıkışta Kaydet") { CheckOnClick = true, Checked = true };
            ayarlarToolStripMenuItem.DropDownItems.Insert(ayarlarToolStripMenuItem.DropDownItems.Count, cikistaKaydet);
            var dusunmeSuresi = new ToolStripMenuItem("Düşünme Süresini Göster") { CheckOnClick = true, Checked = AnaSayfa.OyunPlani.DusunmeSuresiniGoster };
            dusunmeSuresi.Click += (s, e) =>
            {
                AnaSayfa.OyunPlani.DusunmeSuresiniGoster = dusunmeSuresi.Checked;
                if (!dusunmeSuresi.Checked) DusunmeSayaciniKapat();
            };
            ayarlarToolStripMenuItem.DropDownOpening += (s, e) => dusunmeSuresi.Checked = AnaSayfa.OyunPlani.DusunmeSuresiniGoster;
            ayarlarToolStripMenuItem.DropDownItems.Insert(ayarlarToolStripMenuItem.DropDownItems.Count, dusunmeSuresi);
            var ipucuFormu = new ToolStripMenuItem("İpucu Penceresini Göster") { CheckOnClick = true, Checked = AnaSayfa.OyunPlani.IpucuPenceresiniGoster };
            ipucuFormu.Click += (s, e) => AnaSayfa.OyunPlani.IpucuPenceresiniGoster = ipucuFormu.Checked;
            ayarlarToolStripMenuItem.DropDownOpening += (s, e) => ipucuFormu.Checked = AnaSayfa.OyunPlani.IpucuPenceresiniGoster;
            ayarlarToolStripMenuItem.DropDownItems.Insert(ayarlarToolStripMenuItem.DropDownItems.Count, ipucuFormu);
            ayarlarToolStripMenuItem.DropDownItems.Insert(ayarlarToolStripMenuItem.DropDownItems.Count, new ToolStripSeparator());
            ekle("Kaydetme Seçenekleri", () =>
            {
                bool tamam = AnaSayfa.OyunPlani.Kaydet();
                MessageBox.Show(this, tamam ? "Oyun ayarları kaydedildi." : "Ayarlar dosyaya kaydedilemedi.", "Ayarlar",
                    MessageBoxButtons.OK, tamam ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            }, false);
            ekle("Yükleme Seçenekleri", () =>
            {
                AnaSayfa.OyunPlani = OyunPlaniSecenekleri.Yukle();
                MessageBox.Show(this, "Oyun ayarları kayıtlı dosyadan yüklendi.", "Ayarlar", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }, false);
            ayarlarToolStripMenuItem.DropDownItems.Insert(ayarlarToolStripMenuItem.DropDownItems.Count, new ToolStripSeparator());
        }
        private void MasaRengiToolStripMenuItem_Click(object sender, EventArgs e)
        {
            using (ColorDialog cd = new ColorDialog())
            {
                if (cd.ShowDialog() == DialogResult.OK)
                {
                    AnaSayfa.MasaRengi = cd.Color;
                    this.BackColor = AnaSayfa.MasaRengi;
            DurumCubuguRenginiSabitle();
            PlayZoneRenginiGuncelle();
                }
            }
        }

        // 🔹 "Sonraki el" akışı: onay mesajı sorar, Evet ise BricOyna üzerindeki tüm
        // formları kapatıp senaryoyu sıfırdan başlatır. Hem Ayarlar menüsündeki
        // sonrakiElToolStripMenuItem hem de DekBasForm'daki BtnSonrakiDagilim butonu
        // bu tek metodu çağırıyor; böylece iki tetikleyici de aynı davranışa sahip.
        public void SonrakiElIsteği()
        {

            // 🔹 Masadaki kartları temizle
            MasadakiKartlariTemizle();

            foreach (Form f in Application.OpenForms.Cast<Form>()
                         .Where(f => f != this && !(f is AnaSayfa))
                         .ToArray())
            {
                if (f is DeklarasyonForm dek)
                    dek.IzinliKapat();
                else if (f is DekBasForm dekBas)
                    dekBas.ProgramatikKapat();
                else
                    f.Close();
            }

            DortPasSonrasiYeniEliBaslat();
        }

        private void SonrakiElToolStripMenuItem_Click(object sender, EventArgs e)
        {
            SonrakiElIsteği();
        }

        private void HepsiniGösterToolStripMenuItem_Click(object sender, EventArgs e) { BtnHepsi_Click(sender, e); }
        private void NSGösterToolStripMenuItem_Click(object sender, EventArgs e) { BtnNS_Click(sender, e); }
        private void EWGösterToolStripMenuItem_Click(object sender, EventArgs e) { BtnEW_Click(sender, e); }
        private void OynayanOyuncuToolStripMenuItem_Click(object sender, EventArgs e) { BtnGuney_Click(sender, e); }

        // 🔹 Toolstrip "Oyundan Çık": tüm yan formları (deklarasyon, dekbaş vb.) kapatır,
        // ardından BricOyna'yı kapatır. AnaSayfa, BricOyna'yı ShowDialog ile açtığı için
        // dönüşte kendini gösterip ResetToInitialState() ile baştan başlar.
        private void BtnOyundanExit_Click(object sender, EventArgs e)
        {
            foreach (Form f in Application.OpenForms.Cast<Form>()
                         .Where(f => f != this && !(f is AnaSayfa))
                         .ToArray())
            {
                if (f is DeklarasyonForm dek)
                    dek.IzinliKapat();
                else if (f is DekBasForm dekBas)
                    dekBas.ProgramatikKapat();
                else
                    f.Close();
            }

            this.Close();
        }

        private void BtnGeri_Click(object sender, EventArgs e)
        {
            // 🔹 AnaSayfa'yı burada Show() ETMİYORUZ.
            // Bu formu açan AnaSayfa.OrtaButon_Click zaten ShowDialog() dönüşünde
            // AnaSayfa'yı gösterip yeniden düzenliyor (ResetToInitialState). Burada da
            // Show() çağırmak aynı işlemi iki kez tetikleyip fazladan titremeye yol açıyordu.
            this.Close();
        }

        /// <summary>Masa kapanmaya başladı (X, Ana Menü vb.): bu aşamada kontrollerin Enabled/Image'ine dokunulmaz (çizimde GDI+ hatası verir).</summary>
        internal bool Kapaniyor { get; private set; }

        private void BricOyna_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!e.Cancel) Kapaniyor = true;
            // Timer'ları temizle (kapanışta hata vermemesi için)
            _aiTimer?.Stop();
            _aiTimer?.Dispose();
            _aiTimer = null;

            if (e.CloseReason == CloseReason.ApplicationExitCall ||
                e.CloseReason == CloseReason.WindowsShutDown)
                return;

            // Güvenlik ağı: Form, BtnGeri dışında bir yoldan (ör. pencere X butonu)
            // kapatılırsa AnaSayfa'nın ekranda görünür olduğundan emin ol.
            //
            // NOT: Eskiden Application.OpenForms["AnaSayfa"] şeklinde string ile arama
            // yapılıyordu; bu, Designer'da form adı değiştiğinde sessizce bozuluyordu.
            // Artık tipe göre arıyoruz — daha güvenli ve refactor dostu.
            var anaSayfa = Application.OpenForms.OfType<AnaSayfa>().FirstOrDefault();

            if (anaSayfa != null && !anaSayfa.Visible)
            {
                anaSayfa.ShowInTaskbar = true;
                anaSayfa.Show();
            }
        }

        private void BtnHepsi_Click(object sender, EventArgs e)
        {
            hepsiniGösterToolStripMenuItem.Checked = !hepsiniGösterToolStripMenuItem.Checked;
            BtnHepsi.Checked = hepsiniGösterToolStripMenuItem.Checked;
            BtnEW.Checked = false;
            BtnNS.Checked = false;
            BtnGuney.Checked = false;
            eWGösterToolStripMenuItem.Checked = false;
            nSGösterToolStripMenuItem.Checked = false;

            this.SuspendLayout(); EkranYardimci.CizimiDondur(this);
            try
            {
                if (hepsiniGösterToolStripMenuItem.Checked)
                    HepsiniGoster();
                else
                    SadeceGuneyiGoster();
            }
            finally
            {
                this.ResumeLayout(true); EkranYardimci.CizimiAc(this);
            }
        }

        private void BtnEW_Click(object sender, EventArgs e)
        {
            BtnEW.Checked = !BtnEW.Checked;
            if (BtnEW.Checked)
            {
                BtnGuney.Checked = false; BtnHepsi.Checked = false; BtnNS.Checked = false;
                hepsiniGösterToolStripMenuItem.Checked = false; nSGösterToolStripMenuItem.Checked = false; eWGösterToolStripMenuItem.Checked = true;
                this.SuspendLayout(); EkranYardimci.CizimiDondur(this);
                try
                {
                    KartYerlesimiHazirla();
                    Image backImg = GetBackImage();
                    if (backImg != null)
                        for (int j = 0; j < kuzeyKartlar.Length; j++) if (kuzeyKartlar[j] != null) kuzeyKartlar[j].Image = backImg;
                    BricStandartlarinaGoreDizYatay(guneyKartlar, guneyEl, 250, _guneyY, false, true);
                    int doguXPos = doguKartlar[0] != null ? doguKartlar[0].Left : 930;
                    int ewStartingY = GetCenteredEWStartingY();
                    BricStandartlarinaGoreDiz(doguKartlar, doguEl, doguXPos, ewStartingY);
                    BricStandartlarinaGoreDiz(batiKartlar, batiEl, 40, ewStartingY);
                    SetupPlayerBadges();
                }
                finally { this.ResumeLayout(true); EkranYardimci.CizimiAc(this); }
            }
            else
            {
                eWGösterToolStripMenuItem.Checked = false;
                BtnGuney.Checked = false;

                this.SuspendLayout(); EkranYardimci.CizimiDondur(this);
                try
                {
                    SadeceGuneyiGoster();
                }
                finally
                {
                    this.ResumeLayout(true); EkranYardimci.CizimiAc(this);
                }
            }
        }


        private void BtnNS_Click(object sender, EventArgs e)
        {
            BtnNS.Checked = !BtnNS.Checked;
            if (BtnNS.Checked)
            {
                BtnGuney.Checked = false; BtnHepsi.Checked = false; BtnEW.Checked = false;
                hepsiniGösterToolStripMenuItem.Checked = false; eWGösterToolStripMenuItem.Checked = false; nSGösterToolStripMenuItem.Checked = true;
                this.SuspendLayout(); EkranYardimci.CizimiDondur(this);
                try
                {
                    KartYerlesimiHazirla();
                    Image backImg = GetBackImage();
                    if (backImg != null)
                    {
                        for (int j = 0; j < batiKartlar.Length; j++) if (batiKartlar[j] != null) batiKartlar[j].Image = backImg;
                        for (int j = 0; j < doguKartlar.Length; j++) if (doguKartlar[j] != null) doguKartlar[j].Image = backImg;
                    }
                    BricStandartlarinaGoreDizYatay(kuzeyKartlar, kuzeyEl, 250, _kuzeyY, false, true);
                    BricStandartlarinaGoreDizYatay(guneyKartlar, guneyEl, 250, _guneyY, false, true);
                    SetupPlayerBadges();
                }
                finally { this.ResumeLayout(true); EkranYardimci.CizimiAc(this); }
            }
            else
            {
                nSGösterToolStripMenuItem.Checked = false;
                BtnGuney.Checked = false;

                this.SuspendLayout(); EkranYardimci.CizimiDondur(this);
                try
                {
                    SadeceGuneyiGoster();
                }
                finally
                {
                    this.ResumeLayout(true); EkranYardimci.CizimiAc(this);
                }
            }

        }
        /// <summary>Şu anki el görünümü (yalnız Güney / hepsi / D-B / K-G).</summary>
        public ElGorunumu SeciliElGorunumu
        {
            get
            {
                if (hepsiniGösterToolStripMenuItem.Checked) return ElGorunumu.Hepsi;
                if (BtnEW.Checked) return ElGorunumu.DoguBati;
                if (BtnNS.Checked) return ElGorunumu.KuzeyGuney;
                return ElGorunumu.Guney;
            }
        }

        /// <summary>Gösterme düğmesi gibi davranır: seçili görünüm yeniden istenirse yalnız Güney'e döner.</summary>
        public void ElGorunumuDegistir(ElGorunumu gorunum)
        {
            switch (gorunum)
            {
                case ElGorunumu.Hepsi: BtnHepsi_Click(this, EventArgs.Empty); break;
                case ElGorunumu.DoguBati: BtnEW_Click(this, EventArgs.Empty); break;
                case ElGorunumu.KuzeyGuney: BtnNS_Click(this, EventArgs.Empty); break;
                default:   // yalnız Güney: açık olan görünümü kapat
                    var acik = SeciliElGorunumu;
                    if (acik != ElGorunumu.Guney) ElGorunumuDegistir(acik);
                    break;
            }
        }

        private void BtnGuney_Click(object sender, EventArgs e)
        {
            // Aktif oyuncu insan oyuncu ise bu buton zaten inaktif olmalı, işlem yapma
            if (activePlayer == _humanPlayer) return;

            BtnGuney.Checked = !BtnGuney.Checked;
            BtnHepsi.Checked = false;
            BtnEW.Checked = false;
            BtnNS.Checked = false;
            hepsiniGösterToolStripMenuItem.Checked = false;
            eWGösterToolStripMenuItem.Checked = false;
            nSGösterToolStripMenuItem.Checked = false;

            this.SuspendLayout(); EkranYardimci.CizimiDondur(this);
            try
            {
                if (BtnGuney.Checked)
                {
                    // İnsan oyuncu (Güney) + aktif oyuncunun eli açık
                    KartYerlesimiHazirla();

                    Image backImg = GetBackImage();
                    if (backImg != null)
                    {
                        for (int i = 0; i < 13; i++)
                        {
                            if (kuzeyKartlar[i] != null) kuzeyKartlar[i].Image = backImg;
                            if (batiKartlar[i] != null) batiKartlar[i].Image = backImg;
                            if (doguKartlar[i] != null) doguKartlar[i].Image = backImg;
                        }
                    }

                    BricStandartlarinaGoreDizYatay(guneyKartlar, guneyEl, 250, _guneyY, false, true);

                    switch (activePlayer)
                    {
                        case Player.Kuzey:
                            BricStandartlarinaGoreDizYatay(kuzeyKartlar, kuzeyEl, 250, _kuzeyY, false, true);
                            break;
                        case Player.Bati:
                            BricStandartlarinaGoreDiz(batiKartlar, batiEl, 40, GetCenteredEWStartingY());
                            break;
                        case Player.Dogu:
                            BricStandartlarinaGoreDiz(doguKartlar, doguEl, doguKartlar[0]?.Left ?? 930, GetCenteredEWStartingY());
                            break;
                    }

                    SetupPlayerBadges();
                }
                else
                {
                    SadeceGuneyiGoster();
                }
            }
            finally
            {
                this.ResumeLayout(true); EkranYardimci.CizimiAc(this);
            }
        }


        private void IhaleGösterToolStripMenuItem_Click(object sender, EventArgs e)
        {
            IhaleGecmisiniGoster();
        }



        public List<Card> GetGuneyElinKartlari()
        {
            // Lütfen buradaki 'guneyElinKartlari' veya 'guneyOyuncu.Kartlar' 
            // değişken adını BricOyna formunuzda Güney'in kartlarını tuttuğunuz listenin adıyla değiştirin.
            return guneyEl;
        }



        private void oynananElleriGösterToolStripMenuItem_Click(object sender, EventArgs e)
        {
            OynananElleriGoster();
        }

        private void BricOyna_Load_1(object sender, EventArgs e)
        {

        }

        // ═════════════════════════════════════════════════════════════
        // İPUCU: oynanması gereken kartı sarı işaretle
        // ═════════════════════════════════════════════════════════════
        private PictureBox _ipucuKarti;

        // Kullanıcı oyun esnasında ihale geçmişini görmek istediğinde çağrılacak metot
        public void IhaleGecmisiniGoster()
        {
            if (_sonIhaleGecmisi == null || _sonIhaleGecmisi.Count == 0)
            {
                MessageBox.Show("Henüz tamamlanmış bir ihale bulunmuyor.", "İhale Geçmişi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // Modal değil: açıkken Oynanan Eller / menüler ve Deal Complete kullanılabilir.
            var acik = Application.OpenForms.OfType<IhaleGecmisiForm>().FirstOrDefault();
            if (acik != null)
            {
                acik.Guncelle(_sonIhaleGecmisi, _ihaleBaslangicOyuncusu);
                acik.Show(); acik.BringToFront(); acik.Activate();
                return;
            }
            new IhaleGecmisiForm(_sonIhaleGecmisi, _ihaleBaslangicOyuncusu).Show(this);
        }

        private void IhaleYorumuToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // Form zaten açıksa öne getir ve güncel ihaleyle yenile
            foreach (Form f in Application.OpenForms)
            {
                var acik = f as IhaleYorumuForm;
                if (acik != null)
                {
                    acik.Guncelle(_sonIhaleGecmisi, _ihaleBaslangicOyuncusu);
                    acik.BringToFront();
                    return;
                }
            }

            var form = new IhaleYorumuForm(new List<string>(_sonIhaleGecmisi), _ihaleBaslangicOyuncusu);
            form.StartPosition = FormStartPosition.Manual;
            var sol = this.PointToScreen(Point.Empty);   // gömülü masada Left/Top ekran koordinatı değildir
            form.Location = new Point(Math.Max(0, sol.X + this.Width - form.Width - 20), sol.Y + 80);   // sığmazsa form kendini ekrana toplar
            form.Show(this);
        }

        /// <summary>
        /// Oynanan tüm elleri bir formda gösterir.
        /// Deal Complete formundaki "Oyunu Göster" butonu da bunu çağırır.
        /// </summary>
        public void OynananElleriGoster()
        {
            if ((_oynananTumEller == null || _oynananTumEller.Count == 0) &&
                (_oncekiBordEller == null || _oncekiBordEller.Count == 0))
            {
                MessageBox.Show(
                    "Henüz oynanmış bir el bulunmuyor.",
                    "Oynanan Eller",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            // Modal değil: sonuç mesajı / DealCompleteForm açıkken de kullanılabilir.
            var liste = _oynananTumEller;
            string baslik = null;
            if (liste.Count == 0 && _oncekiBordEller != null && _oncekiBordEller.Count > 0)
            {
                liste = _oncekiBordEller; baslik = _oncekiBordBaslik;
            }

            var acik = Application.OpenForms.OfType<OynananElleriGosterForm>().FirstOrDefault();
            if (acik != null)
            {
                acik.Guncelle(liste, baslik);
                acik.Show(); acik.BringToFront(); acik.Activate();
                return;
            }

            var form = new OynananElleriGosterForm(liste, baslik);
            form.StartPosition = FormStartPosition.Manual;
            try
            {
                var pz = playZonePanel.PointToScreen(new Point(10, 10));
                var wa = Screen.FromControl(this).WorkingArea;
                int x = Math.Max(wa.Left, Math.Min(pz.X, wa.Right - form.Width));
                int y = Math.Max(wa.Top, Math.Min(pz.Y, wa.Bottom - form.Height));
                form.Location = new Point(x, y);
            }
            catch { form.StartPosition = FormStartPosition.CenterParent; }
            form.Show(this);
        }
    }
}
