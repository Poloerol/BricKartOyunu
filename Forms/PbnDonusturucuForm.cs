using BricKartOyunu.Class;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace BricKartOyunu.Forms
{
    public class PbnDonusturucuForm : Form
    {
        private static readonly string[] AyAdlari = { "Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran", "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık" };

        private const string SiteKoku = "https://clubs.vugraph.com";
        private const string KulupListesiUrl = SiteKoku + "/?lang=tr";
        private const string VarsayilanKulup = "marmaris";
        private static readonly string KulupDosyasi = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PBNDonusturucu", "kulup.txt");
        private static readonly string KaynakDosyasi = Path.Combine(Path.GetDirectoryName(KulupDosyasi), "kaynak.txt");
        private static readonly string BsKulupDosyasi = Path.Combine(Path.GetDirectoryName(KulupDosyasi), "kulup-bs.txt");
        private static readonly string KlasorDosyasi = Path.Combine(Path.GetDirectoryName(KulupDosyasi), "klasor.txt");
        private ComboBox cmbKaynak;
        private bool Bs { get { return cmbKaynak.SelectedIndex == 1; } }

        private TextBox txtLink;
        private ComboBox cmbKulup, cmbAy;
        private NumericUpDown nudYil;
        private Button btnKulup, btnTakvim, btnLink, btnCiftler, btnKaydet;
        private ListBox lstTurnuva, lstCift;
        private CheckBox chkSaha;
        private Label lblDurum, lblTurnuvaBilgi;

        private HttpClient client;
        private TurnuvaBilgisi turnuva;

        public PbnDonusturucuForm()
        {
            // Site TLS 1.2 ister; eski varsayılanlara güvenme
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var handler = new HttpClientHandler { AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate };
            client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(30) };
            client.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64)");
            ArayuzuOlustur();
            FormClosed += (s, e) => client.Dispose();
            Shown += async (s, e) => await KuluplariGetir();
        }

        // ───────────────────────── Arayüz ─────────────────────────

        private void ArayuzuOlustur()
        {
            Text = "Briç Turnuvaları PBN Dönüştürücü";
            ClientSize = new Size(700, 640);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            Font = new Font("Segoe UI", 9.5f);

            var kalin = new Font("Segoe UI", 9.5f, FontStyle.Bold);

            var lblKulup = new Label { Text = "Kulüp:", Location = new Point(20, 22), AutoSize = true, Font = kalin };
            cmbKulup = new ComboBox
            {
                Location = new Point(75, 18), Width = 495, DropDownStyle = ComboBoxStyle.DropDown, DropDownHeight = 300,
                AutoCompleteMode = AutoCompleteMode.SuggestAppend, AutoCompleteSource = AutoCompleteSource.ListItems
            };
            cmbKulup.SelectionChangeCommitted += (s, e) => KulupDegisti();
            cmbKulup.Leave += (s, e) => KulupDegisti();
            btnKulup = new Button { Text = "Kulüpleri Yenile", Location = new Point(580, 16), Width = 100, Height = 28 };
            btnKulup.Click += async (s, e) => await KuluplariGetir();

            var lblTakvim = new Label { Text = "1) Turnuva takvimi:", Location = new Point(20, 58), AutoSize = true, Font = kalin };
            cmbAy = new ComboBox { Location = new Point(20, 84), Width = 120, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbAy.Items.AddRange(AyAdlari);
            cmbAy.SelectedIndex = DateTime.Now.Month - 1;
            nudYil = new NumericUpDown { Location = new Point(150, 84), Width = 70, Minimum = 2005, Maximum = 2100, Value = DateTime.Now.Year };
            btnTakvim = new Button { Text = "Takvimi Getir", Location = new Point(232, 82), Width = 120, Height = 28 };
            btnTakvim.Click += async (s, e) => await TakvimiGetir();

            lstTurnuva = new ListBox { Location = new Point(20, 118), Width = 660, Height = 120 };
            lstTurnuva.DoubleClick += async (s, e) => await CiftleriGetir(null);

            btnCiftler = new Button { Text = "2) Seçili Turnuvanın Çiftlerini Getir", Location = new Point(20, 246), Width = 320, Height = 30, Font = kalin };
            btnCiftler.Click += async (s, e) => await CiftleriGetir(null);

            txtLink = new TextBox { Location = new Point(350, 249), Width = 250 };
            btnLink = new Button { Text = "Linkten Aç", Location = new Point(606, 247), Width = 74, Height = 28 };
            btnLink.Click += async (s, e) => await LinktenAc();
            var ipucu = new Label { Text = "(isteğe bağlı: turnuva sonuç bağlantısını yapıştırın)", Location = new Point(350, 280), AutoSize = true, ForeColor = Color.DimGray, Font = new Font("Segoe UI", 8f) };

            lblTurnuvaBilgi = new Label { Text = "", Location = new Point(20, 300), AutoSize = true, ForeColor = Color.DarkBlue, Font = kalin };
            lstCift = new ListBox { Location = new Point(20, 326), Width = 660, Height = 190 };

            chkSaha = new CheckBox { Text = "Sahanın diğer sonuçlarını da açıklama satırı olarak ekle", Location = new Point(20, 524), AutoSize = true, Checked = true };

            btnKaydet = new Button
            {
                Text = "3) Seçili Çiftin Bordlarını .PBN Olarak Kaydet...",
                Location = new Point(20, 552), Width = 660, Height = 40, Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                BackColor = Color.FromArgb(0, 120, 215), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Enabled = false
            };
            btnKaydet.Click += async (s, e) => await Kaydet();

            lblDurum = new Label { Text = "Hazır. Ay ve yılı seçip 'Takvimi Getir'e basın.", Location = new Point(20, 614), AutoSize = true, ForeColor = Color.DimGray, Font = new Font("Segoe UI", 8.5f) };

            Controls.AddRange(new Control[] { lblKulup, cmbKulup, btnKulup, lblTakvim, cmbAy, nudYil, btnTakvim, lstTurnuva, btnCiftler, txtLink, btnLink, ipucu,
                                              lblTurnuvaBilgi, lstCift, chkSaha, btnKaydet, lblDurum });

            // En üste kaynak seçimi satırı: diğer her şey aşağı kayar
            const int kaydirma = 34;
            foreach (Control c in Controls) c.Top += kaydirma;
            ClientSize = new Size(ClientSize.Width, ClientSize.Height + kaydirma);
            var lblKaynak = new Label { Text = "Kaynak:", Location = new Point(20, 20), AutoSize = true, Font = kalin };
            cmbKaynak = new ComboBox { Location = new Point(75, 16), Width = 260, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbKaynak.Items.AddRange(new object[] { "Vugraph (clubs.vugraph.com)", "Bridge Solutions (bridgesoln.com)" });
            cmbKaynak.SelectedIndex = Oku(KaynakDosyasi, "1") == "0" ? 0 : 1;
            chkSaha.Enabled = !Bs;
            cmbKaynak.SelectionChangeCommitted += async (s, e) => await KaynakDegisti();
            Controls.AddRange(new Control[] { lblKaynak, cmbKaynak });
        }

        private void Mesgul(bool mesgul)
        {
            btnTakvim.Enabled = btnCiftler.Enabled = btnLink.Enabled = btnKulup.Enabled = cmbKulup.Enabled = cmbKaynak.Enabled = !mesgul;
            btnKaydet.Enabled = !mesgul && lstCift.Items.Count > 0;
            Cursor = mesgul ? Cursors.WaitCursor : Cursors.Default;
        }

        private KulupOge SeciliKulup { get { return cmbKulup.SelectedItem as KulupOge; } }
        private string KulupKodu { get { var k = SeciliKulup; return k != null ? k.Kod : VarsayilanKulup; } }

        private string Taban
        {
            get
            {
                var k = SeciliKulup;
                return SiteKoku + "/" + (k != null ? k.Kod : VarsayilanKulup);
            }
        }

        // ───────────────────────── 0) Kulüp seçimi ─────────────────────────

        private async Task KuluplariGetir()
        {
            Mesgul(true);
            try
            {
                lblDurum.Text = "Kayıtlı kulüpler okunuyor ...";
                string html = await Indir(Bs ? BridgeSolutions.SiteKoku + "/clubs" : KulupListesiUrl);
                var liste = Bs ? BridgeSolutions.KulupListesiAyristir(html) : Vugraph.KulupListesiAyristir(html);
                if (liste.Count == 0) throw new Exception("Kulüp listesi sayfada bulunamadı.");

                string istenen = SeciliKulup != null ? SeciliKulup.Kod : SonKulupKodu();
                cmbKulup.Items.Clear();
                foreach (var k in liste) cmbKulup.Items.Add(k);
                var sec = liste.Find(k => string.Equals(k.Kod, istenen, StringComparison.OrdinalIgnoreCase))
                          ?? liste.Find(k => string.Equals(k.Kod, VarsayilanKulup, StringComparison.OrdinalIgnoreCase))
                          ?? liste[0];
                cmbKulup.SelectedItem = sec;
                KulupDegisti();
                lblDurum.Text = liste.Count + " kulüp listelendi. Kulübü seçip 'Takvimi Getir'e basın.";
            }
            catch (Exception ex)
            {
                // Liste alınamazsa varsayılan kulüple devam edilebilsin
                if (cmbKulup.Items.Count == 0)
                {
                    var k = new KulupOge { Kod = VarsayilanKulup, Ad = "MARMARIS BRIÇ KULÜBÜ", Yer = "MARMARIS/MUGLA" };
                    cmbKulup.Items.Add(k); cmbKulup.SelectedItem = k;
                }
                Hata("Kulüp listesi okunamadı (varsayılan kulüp kullanılıyor)", ex);
            }
            finally { Mesgul(false); }
        }

        private static string Oku(string dosya, string yoksa)
        {
            try { if (File.Exists(dosya)) return File.ReadAllText(dosya).Trim(); } catch { }
            return yoksa;
        }

        private static void Yaz(string dosya, string deger)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(dosya));
                File.WriteAllText(dosya, deger);
            }
            catch { }
        }

        private string SonKulupKodu() { return Oku(Bs ? BsKulupDosyasi : KulupDosyasi, VarsayilanKulup); }

        private async Task KaynakDegisti()
        {
            Yaz(KaynakDosyasi, cmbKaynak.SelectedIndex.ToString());
            chkSaha.Enabled = !Bs;   // Bridge Solutions çift sayfasında diğer masaların sonucu yok
            cmbKulup.Items.Clear();
            cmbKulup.Text = "";
            oncekiKulup = "";
            Temizle();
            await KuluplariGetir();
        }

        private void Temizle()
        {
            lstTurnuva.Items.Clear();
            lstCift.Items.Clear();
            lblTurnuvaBilgi.Text = "";
            turnuva = null;
            btnKaydet.Enabled = false;
        }

        private string oncekiKulup = "";

        /// <summary>Kulüp değişince eski kulübün turnuva ve çift listelerini temizler; seçimi hatırlar.</summary>
        private void KulupDegisti()
        {
            var k = SeciliKulup;
            if (k == null)
            {
                // Metin yazılarak seçilmişse listede eşleşen kulübü bul
                string yazi = cmbKulup.Text.Trim();
                foreach (var o in cmbKulup.Items) if (o is KulupOge && string.Equals(o.ToString(), yazi, StringComparison.CurrentCultureIgnoreCase)) { cmbKulup.SelectedItem = o; k = (KulupOge)o; break; }
                if (k == null) return;
            }
            if (string.Equals(oncekiKulup, k.Kod, StringComparison.OrdinalIgnoreCase)) return;
            oncekiKulup = k.Kod;
            Temizle();
            lblDurum.Text = k.Ad + " seçildi. 'Takvimi Getir'e basın.";
            Yaz(Bs ? BsKulupDosyasi : KulupDosyasi, k.Kod);
        }

        private async Task<string> Indir(string url)
        {
            byte[] bytes = await client.GetByteArrayAsync(url);
            return Encoding.UTF8.GetString(bytes);
        }

        // ───────────────────────── 1) Takvim ─────────────────────────

        private async Task TakvimiGetir()
        {
            Mesgul(true);
            try
            {
                int ay = cmbAy.SelectedIndex + 1, yil = (int)nudYil.Value;
                lblDurum.Text = AyAdlari[ay - 1] + " " + yil + " takvimi okunuyor...";
                string html = await Indir(Bs ? BridgeSolutions.SiteKoku + "/club/" + KulupKodu
                                             : Taban + "/calendar/" + yil + "-" + ay.ToString("00"));
                var liste = Bs ? BridgeSolutions.TakvimAyristir(html).FindAll(t => t.Gun.Month == ay && t.Gun.Year == yil)
                               : Vugraph.TakvimAyristir(html, ay, yil);
                lstTurnuva.Items.Clear();
                foreach (var t in liste) lstTurnuva.Items.Add(t);
                if (liste.Count > 0)
                {
                    lstTurnuva.SelectedIndex = lstTurnuva.Items.Count - 1;
                    lblDurum.Text = liste.Count + " turnuva listelendi. Birini seçip çift tıklayın ya da 'Çiftlerini Getir'e basın.";
                }
                else lblDurum.Text = Bs ? "Bu ayda turnuva yok. Site yalnız son turnuvaları listeler; eskiler için bağlantı yapıştırın."
                                        : "Bu ayda turnuva bulunamadı.";
            }
            catch (Exception ex) { Hata("Takvim okunamadı", ex); }
            finally { Mesgul(false); }
        }

        // ───────────────────────── 2) Turnuva → çiftler ─────────────────────────

        private async Task LinktenAc()
        {
            if (txtLink.Text.IndexOf("bridgesoln.com", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                await BsLinktenAc();
                return;
            }
            if (Bs && txtLink.Text.IndexOf("vugraph", StringComparison.OrdinalIgnoreCase) >= 0) { cmbKaynak.SelectedIndex = 0; await KaynakDegisti(); }
            var m = Regex.Match(txtLink.Text, @"clubs\.vugraph\.com/([^/?#]+)/results/(\d{4}-\d{2}-\d{2}(?:-\d+)?)", RegexOptions.IgnoreCase);
            if (!m.Success)
            {
                MessageBox.Show(this, "Geçerli bir turnuva sonuç linki girin\n(https://clubs.vugraph.com/kulüp/results/tarih).", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            // Linkteki kulüp listede varsa seç, yoksa ekle
            string kod = m.Groups[1].Value;
            KulupOge bulunan = null;
            foreach (var o in cmbKulup.Items) { var k = o as KulupOge; if (k != null && string.Equals(k.Kod, kod, StringComparison.OrdinalIgnoreCase)) { bulunan = k; break; } }
            if (bulunan == null) { bulunan = new KulupOge { Kod = kod, Ad = kod }; cmbKulup.Items.Add(bulunan); }
            cmbKulup.SelectedItem = bulunan;
            KulupDegisti();
            await CiftleriGetir(m.Groups[2].Value);
        }

        private async Task BsLinktenAc()
        {
            var m = Regex.Match(txtLink.Text, @"bridgesoln\.com/club/[^/?#\s]+/tournament/\d+(?:/(?:imp)?pairsummary/(\d+))?", RegexOptions.IgnoreCase);
            if (!m.Success)
            {
                MessageBox.Show(this, "Geçerli bir turnuva ya da çift linki girin\n(https://bridgesoln.com/club/kulüp/tournament/numara).", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!Bs) { cmbKaynak.SelectedIndex = 1; await KaynakDegisti(); }
            string adres = "https://" + Regex.Replace(m.Value, @"/(?:imp)?pairsummary/\d+$", "", RegexOptions.IgnoreCase);
            await CiftleriGetir(adres);
            // Çift linki verildiyse o çifti seç
            foreach (CiftOge c in lstCift.Items)
                if (c.No.ToString() == m.Groups[1].Value) { lstCift.SelectedItem = c; break; }
        }

        private async Task CiftleriGetir(string eventId)
        {
            if (eventId == null)
            {
                var secili = lstTurnuva.SelectedItem as TurnuvaOge;
                if (secili == null)
                {
                    MessageBox.Show(this, "Önce takvimden bir turnuva seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                eventId = secili.EventId;
            }

            Mesgul(true);
            try
            {
                lblDurum.Text = "Turnuva sonuçları okunuyor...";
                if (Bs) { await BsTurnuvaAc(eventId); return; }
                string html = await Indir(Taban + "/results/" + eventId);
                turnuva = Vugraph.TurnuvaAyristir(html, eventId);
                turnuva.Kulup = SeciliKulup != null ? SeciliKulup.Ad : "";
                lstCift.Items.Clear();
                foreach (var c in turnuva.Ciftler) lstCift.Items.Add(c);
                if (turnuva.Ciftler.Count == 0)
                {
                    lblTurnuvaBilgi.Text = "";
                    lblDurum.Text = "Bu turnuvada çift listesi bulunamadı (takım turnuvası ya da henüz yayınlanmamış olabilir).";
                    return;
                }
                lstCift.SelectedIndex = 0;
                lblTurnuvaBilgi.Text = turnuva.Ad + (turnuva.Tarih.HasValue ? "  (" + turnuva.Tarih.Value.ToString("dd.MM.yyyy") + " " + turnuva.Saat + ")" : "")
                    + "  -  " + turnuva.Ciftler.Count + " çift";
                lblDurum.Text = "Bir çift seçip kaydet düğmesine basın.";
            }
            catch (Exception ex) { Hata("Turnuva okunamadı", ex); }
            finally { Mesgul(false); }
        }

        private async Task BsTurnuvaAc(string adres)
        {
            string html = await Indir(adres);
            var t = BridgeSolutions.TurnuvaAyristir(html, adres);
            var kulup = SeciliKulup;
            // Yapıştırılan link başka kulübe ait olabilir: adını listeden bul
            string kod = Regex.Match(adres, @"/club/([^/]+)/").Groups[1].Value;
            foreach (var o in cmbKulup.Items) { var k = o as KulupOge; if (k != null && string.Equals(k.Kod, kod, StringComparison.OrdinalIgnoreCase)) { kulup = k; break; } }
            t.Kulup = kulup != null ? kulup.Ad : kod;

            lstCift.Items.Clear();
            lblTurnuvaBilgi.Text = "";
            turnuva = null;
            if (t.Ciftler.Count == 0)
            {
                var seanslar = BridgeSolutions.SeanslariAyristir(html, adres, t.Tarih ?? DateTime.Today);
                if (seanslar.Count > 0)
                {
                    lstTurnuva.Items.Clear();
                    foreach (var s in seanslar) lstTurnuva.Items.Add(s);
                    lblDurum.Text = "Bu turnuvanın seansları listelendi; birini seçip çift tıklayın.";
                }
                else lblDurum.Text = "Bu turnuvada çift listesi yok (takım turnuvaları desteklenmiyor).";
                return;
            }
            turnuva = t;
            foreach (var c in t.Ciftler) lstCift.Items.Add(c);
            lstCift.SelectedIndex = 0;
            lblTurnuvaBilgi.Text = t.Ad + (t.Tarih.HasValue ? "  (" + t.Tarih.Value.ToString("dd.MM.yyyy") + ")" : "") + "  -  " + t.Ciftler.Count + " çift";
            lblDurum.Text = "Bir çift seçip kaydet düğmesine basın.";
        }

        // ───────────────────────── 3) Seçili çiftin bordlarını PBN'e kaydet ─────────────────────────

        private async Task Kaydet()
        {
            var cift = lstCift.SelectedItem as CiftOge;
            if (cift == null || turnuva == null) return;

            // Turnuvanın tüm verisi çiftlerle birlikte indi; burada yeniden indirme yok
            var atlananlar = new List<string>();
            var secilenTurnuva = turnuva;
            List<BordDetayi> bordlar;
            if (cift.Adres.Length == 0) bordlar = Vugraph.CiftinBordlari(secilenTurnuva, cift, atlananlar);
            else
            {
                // Bridge Solutions: bordlar çiftin kendi sayfasında
                Mesgul(true);
                try
                {
                    lblDurum.Text = "Çiftin bordları okunuyor...";
                    bordlar = BridgeSolutions.CiftinBordlari(await Indir(cift.Adres), cift, atlananlar);
                }
                catch (Exception ex) { Hata("Bordlar okunamadı", ex); return; }
                finally { Mesgul(false); }
            }
            if (bordlar.Count == 0)
            {
                string neden = atlananlar.Count > 0 ? "\n\n" + string.Join("\n", atlananlar) : "";
                MessageBox.Show(this, "Bu çift için kaydedilebilecek bord bulunamadı." + neden, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string tarihAd = secilenTurnuva.Tarih.HasValue ? secilenTurnuva.Tarih.Value.ToString("yyyy-MM-dd") + " " : "";
            string onerilen = Vugraph.DosyaAdi(tarihAd + Vugraph.Ascii(secilenTurnuva.Ad) + " - " + Vugraph.Ascii(cift.Ad)) + ".pbn";
            // Son kaydedilen klasör; yoksa ya da artık bulunamıyorsa masaüstü
            string klasor = Oku(KlasorDosyasi, "");
            if (!Directory.Exists(klasor)) klasor = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            string yol;
            using (var sfd = new SaveFileDialog
            {
                Filter = "PBN Dosyası (*.pbn)|*.pbn",
                Title = "PBN Dosyasını Kaydet",
                InitialDirectory = klasor,
                FileName = onerilen,
                OverwritePrompt = true
            })
            {
                if (sfd.ShowDialog(this) != DialogResult.OK) return;
                yol = sfd.FileName;
                Yaz(KlasorDosyasi, Path.GetDirectoryName(yol));
            }

            try
            {
                var pbn = new StringBuilder();
                pbn.Append(Vugraph.PbnBaslik(secilenTurnuva, cift, bordlar.Count));
                foreach (var bord in bordlar) pbn.Append(Vugraph.PbnBord(secilenTurnuva, cift, bord, chkSaha.Enabled && chkSaha.Checked));
                File.WriteAllText(yol, pbn.ToString().Replace("\r\n", "\n").Replace("\n", "\r\n"), new UTF8Encoding(false));
                lblDurum.Text = "Tamamlandı: " + bordlar.Count + " bord kaydedildi.";

                string mesaj = bordlar.Count + " bord kaydedildi:\n" + yol;
                if (atlananlar.Count > 0) mesaj += "\n\nKaydedilemeyen bordlar:\n" + string.Join("\n", atlananlar);
                MessageBox.Show(this, mesaj, "İşlem Tamam", MessageBoxButtons.OK, atlananlar.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
            }
            catch (Exception ex) { Hata("PBN dosyası oluşturulamadı", ex); }
        }

        private void Hata(string baslik, Exception ex)
        {
            lblDurum.Text = baslik + ".";
            MessageBox.Show(this, baslik + ":\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
