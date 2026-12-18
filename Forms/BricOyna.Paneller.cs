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
    // Bilgi panelleri, rozetler, seed paneli, durum çubuğu
    public partial class BricOyna
    {
        private int _infoBoardBoyut = 50;
        private void SetupInfoBoard()
        {
            // Infoboard boyutunu büyütüyoruz
            int size = 50;
            int panelX = 20;
            int panelY = _kuzeyY;   // ← Kuzey elinin Y koordinatı

            if (infoBoardPanel == null)
            {
                infoBoardPanel = new Panel { Location = new Point(panelX, panelY), Size = new Size(size * 3, size * 3), BackColor = Color.Transparent };
                EnableDoubleBuffer(infoBoardPanel);

                lblTour = new Label { Text = _currentTour.ToString(), Size = new Size(size, size), Location = new Point(size, size), BackColor = Color.LightGray, TextAlign = ContentAlignment.MiddleCenter, BorderStyle = BorderStyle.FixedSingle, Font = new Font("Arial", 14F, FontStyle.Bold) };
                lblNorth = CreateInfoBox(size, size, 0);
                lblEast = CreateInfoBox(size, size * 2, size);
                lblSouth = CreateInfoBox(size, size, size * 2);
                lblWest = CreateInfoBox(size, 0, size);

                infoBoardPanel.Controls.Add(lblTour);
                infoBoardPanel.Controls.Add(lblNorth);
                infoBoardPanel.Controls.Add(lblEast);
                infoBoardPanel.Controls.Add(lblSouth);
                infoBoardPanel.Controls.Add(lblWest);
                this.Controls.Add(infoBoardPanel);
            }
            // Kucuk ekranlarda kartlar kuculurken ortadaki yon/tur kutusu da orantili kuculsun
            // (yoksa Bati elinin ustune biner). 1080p'de hedef = 50: gorunum degismez.
            int hedef = Math.Max(32, Ol(50));
            if (hedef != _infoBoardBoyut)
            {
                _infoBoardBoyut = hedef;
                infoBoardPanel.Size = new Size(hedef * 3, hedef * 3);
                Action<Label, int, int, float> yerles = (l, x, y, pt) =>
                {
                    l.Size = new Size(hedef, hedef);
                    l.Location = new Point(x, y);
                    Font eski = l.Font;
                    l.Font = new Font("Arial", Math.Max(8f, pt * hedef / 50f), FontStyle.Bold);
                    if (eski != null) eski.Dispose();
                };
                yerles(lblTour, hedef, hedef, 14F);
                yerles(lblNorth, hedef, 0, 12F);
                yerles(lblEast, hedef * 2, hedef, 12F);
                yerles(lblSouth, hedef, hedef * 2, 12F);
                yerles(lblWest, 0, hedef, 12F);
            }
            infoBoardPanel.Location = new Point(panelX, panelY);
            infoBoardPanel.BringToFront();
        }

        /// <summary>
        /// Sağ üst köşede oyun bilgi panelini (Dealer, Zon, Kontrat, Deklaran,
        /// Kazanılan El) oluşturur. Panel her zaman görünür.
        /// </summary>
        private void SetupOyunBilgiPanel()
        {
            if (oyunBilgiPanel != null) return;

            oyunBilgiPanel = new Panel
            {
                // Başlangıç boyutu, dinamik olarak güncellenecek
                Size = new Size(BilgiPanelGenislik, 300),
                BackColor = Color.FromArgb(245, 245, 220),
                BorderStyle = BorderStyle.FixedSingle
            };
            EnableDoubleBuffer(oyunBilgiPanel);

            // ─── Başlık ───
            var lblBaslik = new Label
            {
                Dock = DockStyle.Top,
                Height = 24,
                Text = "OYUN BİLGİSİ",
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(60, 60, 90)
            };
            oyunBilgiPanel.Controls.Add(lblBaslik);

            // ─── İçerik paneli ───
            var icerik = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(8, 6, 8, 6),
                BackColor = Color.Transparent
            };
            oyunBilgiPanel.Controls.Add(icerik);
            icerik.BringToFront();

            // ─── Bilgi satırları ───
            int y = 0;
            const int satirYuksekligi = 22;

            lblBilgiTur = BilgiSatiriOlustur(icerik, "Tur:", y); y += satirYuksekligi;
            lblBilgiDealer = BilgiSatiriOlustur(icerik, "Dealer:", y); y += satirYuksekligi;
            lblBilgiZon = BilgiSatiriOlustur(icerik, "Zon:", y); y += satirYuksekligi;
            lblBilgiKontrat = BilgiSatiriOlustur(icerik, "Kontrat:", y, true); y += satirYuksekligi;
            lblBilgiDeklaran = BilgiSatiriOlustur(icerik, "Deklaran:", y); y += satirYuksekligi + 4;
            lblBilgiSeed = BilgiSatiriOlustur(icerik, "Seed:", y); y += satirYuksekligi;

            // ─── Kazanılan El başlığı ───
            var lblKazanilanBaslik = new Label
            {
                Location = new Point(8, y),
                Size = new Size(icerik.Width - 16, 20),
                Text = "Kazanılan El",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(80, 80, 80),
                TextAlign = ContentAlignment.MiddleLeft
            };
            icerik.Controls.Add(lblKazanilanBaslik);
            y += 22;

            lblBilgiKazanilanEl = new Label
            {
                Location = new Point(8, y),
                Size = new Size(icerik.Width - 16, 22),
                Text = "NS: 0   •   EW: 0",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.DarkRed,
                TextAlign = ContentAlignment.MiddleCenter
            };
            icerik.Controls.Add(lblBilgiKazanilanEl);
            y += lblBilgiKazanilanEl.Height; // 🔹 En alt elemanın yüksekliğini de ekle

            // ═══════════════════════════════════════════════════════════════
            // DÜZELTME: Paneli içeriğin gerçek yüksekliğine göre boyutlandır
            // ═══════════════════════════════════════════════════════════════
            int icerikGercekYuksekligi = y + icerik.Padding.Top + icerik.Padding.Bottom;
            int yeniPanelYuksekligi = lblBaslik.Height + icerikGercekYuksekligi + 4; // +4 kenarlık payı

            oyunBilgiPanel.Height = yeniPanelYuksekligi;

            this.Controls.Add(oyunBilgiPanel);
            oyunBilgiPanel.BringToFront();

            // 🔹 SEED KISMI BURADAN TAMAMEN SİLİNDİ. 
            // SetupSeedPanel() zaten kendi panelini oluşturuyor.
        }

        /// <summary>
        /// Oyun bilgi panelinin hemen altına Seed Yönetimi panelini koyar.
        /// </summary>
        private void SetupSeedPanel()
        {
            if (seedPanel != null) return;

            seedPanel = new Panel
            {
                Size = new Size(BilgiPanelGenislik, 90),
                BackColor = Color.FromArgb(245, 245, 220),
                BorderStyle = BorderStyle.FixedSingle
            };
            EnableDoubleBuffer(seedPanel);

            // ─── Başlık ───
            var lblBaslik = new Label
            {
                Dock = DockStyle.Top,
                Height = 22,
                Text = "SEED YÖNETİMİ",
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(60, 60, 90)
            };
            seedPanel.Controls.Add(lblBaslik);

            // ─── İçerik paneli ───
            var icerik = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(6, 4, 6, 4),
                BackColor = Color.Transparent
            };
            seedPanel.Controls.Add(icerik);
            icerik.BringToFront();

            // ─── ComboBox ───
            int y = 4;
            var lblSeed = new Label
            {
                Location = new Point(6, y),
                Size = new Size(42, 22),
                Text = "Seed:",
                Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                ForeColor = Color.FromArgb(80, 80, 80),
                TextAlign = ContentAlignment.MiddleLeft
            };
            icerik.Controls.Add(lblSeed);

            cmbSeed = new ComboBox
            {
                Location = new Point(50, y),
                Size = new Size(155, 22),
                DropDownStyle = ComboBoxStyle.DropDown,
                Font = new Font("Segoe UI", 9F, FontStyle.Regular)
            };
            icerik.Controls.Add(cmbSeed);

            // ─── Butonlar (ComboBox altında) ───
            y += 30;

            btnSeedSil = new Button
            {
                Location = new Point(6, y),
                Size = new Size(70, 26),
                Text = "Sil",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                UseVisualStyleBackColor = true
            };
            btnSeedSil.Click += BtnSeedSil_Click;
            icerik.Controls.Add(btnSeedSil);

            btnSeedDagit = new Button
            {
                Location = new Point(82, y),
                Size = new Size(90, 26),
                Text = "Dağıt",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                UseVisualStyleBackColor = true
            };
            btnSeedDagit.Click += BtnSeedDagit_Click;
            icerik.Controls.Add(btnSeedDagit);

            this.Controls.Add(seedPanel);
            seedPanel.BringToFront();
            SeedPaneliDurumunuGuncelle();

            System.Diagnostics.Debug.WriteLine(
                "[SetupSeedPanel] Seed paneli oluşturuldu.");
        }

        // ─── Düşünme süresi sayacı: Seed panelinin altında, yapay zekâ ~1 sn'den uzun düşününce görünür ───
        // Görünüm Seed Yönetimi paneliyle aynı: koyu başlık ("Düşünüyor...") + krem gövde; gövdedeki Seed kutusu satırında
        // soldan sağa dolan ilerleme çubuğu. Süre sınırı (Düzey Ayarları) aşılırsa çubuk kayan bloğa döner.
        private Panel _dusunmePanel;
        private string _dusunmeOyuncu = "";
        private long _dusunmeMs;
        private int _dusunmeLimitMs;

        private void DusunmeSayaciniGuncelle(string oyuncuAdi, long ms, int limitMs)
        {
            if (ms < 500 || seedPanel == null || seedPanel.IsDisposed) return;
            if (!AnaSayfa.OyunPlani.DusunmeSuresiniGoster) return;
            if (_dusunmePanel == null || _dusunmePanel.IsDisposed)
            {
                _dusunmePanel = new Panel
                {
                    Size = new Size(seedPanel.Width, 58),
                    BackColor = Color.FromArgb(245, 245, 220),
                    BorderStyle = BorderStyle.FixedSingle,
                    Visible = false
                };
                EnableDoubleBuffer(_dusunmePanel);
                // Form düşünürken kilitlenebildiği (Enabled=false) için her şeyi kendimiz çizeriz: devre dışı renge dönmesin
                _dusunmePanel.Paint += DusunmePaneliCiz;
                Controls.Add(_dusunmePanel);
            }
            _dusunmePanel.Location = new Point(seedPanel.Left, seedPanel.Bottom + 10);
            _dusunmeOyuncu = oyuncuAdi;
            _dusunmeMs = ms;
            _dusunmeLimitMs = limitMs;
            _dusunmePanel.Visible = true;
            _dusunmePanel.BringToFront();
            _dusunmePanel.Invalidate();
            _dusunmePanel.Update();
        }

        private void DusunmePaneliCiz(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            int w = _dusunmePanel.ClientSize.Width;

            // Başlık (Seed Yönetimi ile aynı)
            var baslik = new Rectangle(0, 0, w, 22);
            using (var br = new SolidBrush(Color.FromArgb(60, 60, 90))) g.FillRectangle(br, baslik);
            using (var f = new Font("Segoe UI", 8.5F, FontStyle.Bold))
                TextRenderer.DrawText(g, "Düşünüyor...", f, baslik, Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            // Sol etiket: düşünen oyuncu (Seed: etiketinin yerinde)
            using (var f = new Font("Segoe UI", 9F, FontStyle.Regular))
                TextRenderer.DrawText(g, _dusunmeOyuncu, f, new Rectangle(6, 30, 46, 22), Color.FromArgb(80, 80, 80),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);

            // İlerleme çubuğu (Seed kutusunun yerinde)
            var cubuk = new Rectangle(54, 30, Math.Max(40, w - 54 - 10), 22);
            g.FillRectangle(Brushes.White, cubuk);
            var ic = Rectangle.Inflate(cubuk, -2, -2);
            Rectangle dolu;
            if (_dusunmeLimitMs > 0 && _dusunmeMs <= _dusunmeLimitMs)
            {
                dolu = new Rectangle(ic.X, ic.Y, (int)(ic.Width * (double)_dusunmeMs / _dusunmeLimitMs), ic.Height);
            }
            else
            {
                // Süre sınırı yok ya da aşıldı: kayan blok
                int blok = ic.Width / 3;
                int konum = (int)((_dusunmeMs / 6) % (ic.Width + blok)) - blok;
                int x0 = Math.Max(ic.X, ic.X + konum), x1 = Math.Min(ic.Right, ic.X + konum + blok);
                dolu = new Rectangle(x0, ic.Y, Math.Max(0, x1 - x0), ic.Height);
            }
            if (dolu.Width > 0)
            {
                using (var br = new System.Drawing.Drawing2D.LinearGradientBrush(dolu, Color.FromArgb(150, 195, 245), Color.FromArgb(95, 150, 225), 90f))
                    g.FillRectangle(br, dolu);
            }
            using (var pen = new Pen(Color.FromArgb(150, 150, 150))) g.DrawRectangle(pen, cubuk);
            using (var f = new Font("Segoe UI", 8.5F, FontStyle.Bold))
                TextRenderer.DrawText(g, (_dusunmeMs / 1000.0).ToString("0.0") + " sn", f, cubuk, Color.FromArgb(40, 40, 70),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        private void DusunmeSayaciniKapat()
        {
            if (_dusunmePanel != null && !_dusunmePanel.IsDisposed) _dusunmePanel.Visible = false;
        }

        /// <summary>
        /// Seed Yönetimi (ComboBox + Sil / Dağıt): rastgele dağıtım kaynaklarının hepsinde aktif (ihale sırasında da); PBN / Depo / Kullanıcı Girişi / Pratik / Maç modlarında pasif.
        /// </summary>
        private void SeedPaneliDurumunuGuncelle()
        {
            if (seedPanel == null || seedPanel.IsDisposed) return;
            var plan = AnaSayfa.OyunPlani;
            // Seed her rastgele dağıtım kaynağında girilebilir (Rastgele, Part Skor, Oyun, Şlem, Kozsuz, Numaralı Rastgele);
            // seed'in anlamı olmayan modlarda (PBN dosyası, Dağılım Deposu, Kullanıcı Girişi, Pratik, Maç) pasif kalır.
            bool seedUygun = plan != null && !PratikModu && !DepoModu && !MacDurumu.Aktif && !ManuelGirisModu() &&
                             plan.DagitimKaynagi != DagitimKaynagi.Uretilmis && plan.DagitimKaynagi != DagitimKaynagi.KullaniciGirisi;
            if (seedPanel.Enabled != seedUygun) seedPanel.Enabled = seedUygun;
        }

        /// <summary>
        /// ComboBox'ı günceller (son seed'ler).
        /// </summary>
        private void ComboBoxGuncelle()
        {
            if (cmbSeed == null) return;

            cmbSeed.Items.Clear();
            foreach (var seed in _seedHafizasi)
            {
                cmbSeed.Items.Add(seed);
            }

            if (cmbSeed.Items.Count > 0)
                cmbSeed.SelectedIndex = cmbSeed.Items.Count - 1;
        }



        /// <summary>
        /// Dosyadan seed geçmişini okur.
        /// </summary>
        private void SeedHafizasiniYukle()
        {
            if (!File.Exists(SeedDosyaYolu)) return;

            try
            {
                foreach (var satir in File.ReadAllLines(SeedDosyaYolu))
                {
                    if (int.TryParse(satir.Trim(), out int seed))
                    {
                        if (!_seedHafizasi.Contains(seed))
                        {
                            if (_seedHafizasi.Count >= MaxSeedHafiza)
                                _seedHafizasi.Dequeue();
                            _seedHafizasi.Enqueue(seed);
                        }
                    }
                }
                ComboBoxGuncelle();
                System.Diagnostics.Debug.WriteLine($"[SeedYukle] {_seedHafizasi.Count} seed dosyadan yüklendi.");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[SeedYukle] Hata: {ex.Message}");
            }
        }




        /// <summary>
        /// Bellekteki seed geçmişini dosyaya yazar.
        /// </summary>
        private void SeedHafizasiniKaydet()
        {
            try
            {
                File.WriteAllLines(SeedDosyaYolu, _seedHafizasi.Select(s => s.ToString()));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[SeedKaydet] Hata: {ex.Message}");
            }
        }

        /// <summary>
        /// Seed'i hafızaya ekler (FIFO, max 10).
        /// </summary>
        private void SeedHafizayaEkle(int seed)
        {
            if (_seedHafizasi.Contains(seed)) return;

            if (_seedHafizasi.Count >= MaxSeedHafiza)
                _seedHafizasi.Dequeue();

            _seedHafizasi.Enqueue(seed);
            ComboBoxGuncelle();

            // 🔹 EKLE: Her yeni seed eklendiğinde dosyaya kaydet
            SeedHafizasiniKaydet();

            System.Diagnostics.Debug.WriteLine(
                $"[SeedHafizasi] Eklendi: {seed} (toplam: {_seedHafizasi.Count})");
        }

        /// <summary>
        /// "Sil" butonu: seçili seed'i siler.
        /// </summary>
        private void BtnSeedSil_Click(object sender, EventArgs e)
        {
            if (cmbSeed == null || string.IsNullOrWhiteSpace(cmbSeed.Text)) return;

            if (!int.TryParse(cmbSeed.Text.Trim(), out int seciliSeed)) return;

            var gecici = _seedHafizasi.Where(s => s != seciliSeed).ToList();
            _seedHafizasi.Clear();
            foreach (var s in gecici)
                _seedHafizasi.Enqueue(s);

            ComboBoxGuncelle();
            SeedHafizasiniKaydet();

            System.Diagnostics.Debug.WriteLine(
                $"[SeedSil] Silindi: {seciliSeed} (kalan: {_seedHafizasi.Count})");
        }

        /// <summary>
        /// "Dağıt" butonu: seçili seed ile el dağıtır.
        /// </summary>
        private void BtnSeedDagit_Click(object sender, EventArgs e)
        {
            if (cmbSeed == null || string.IsNullOrWhiteSpace(cmbSeed.Text))
            {
                MessageBox.Show("Lütfen bir seed değeri girin veya seçin.", "Seed Dağıt",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // 🔹 Değişiklik: Sadece seçili elemanı değil, kutudaki metni oku (manuel giriş için)
            if (!int.TryParse(cmbSeed.Text.Trim(), out int seciliSeed))
            {
                MessageBox.Show("Geçersiz seed formatı! Lütfen sadece sayı girin.", "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var cevap = MessageBox.Show(
                $"Seed: {seciliSeed}\n\n" +
                "Mevcut el kaybolacak ve seçili seed ile yeni el dağıtılacak.\n" +
                "Devam etmek istiyor musunuz?",
                "Seed ile Dağıt",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (cevap != DialogResult.Yes) return;

            // Dağılım Numarası penceresi açıksa sessizce kapat (bu düğme zaten yeni dağıtım + DekBasForm akışını başlatır)
            ElNumarasiPenceresiniKapat();
            BordDurumunuSifirla();   // masadaki oynanmış kartlar, löve/skor sayaçları ve oyun geçmişi temizlenir (önceki bordun kartı masada kalıyordu)

            KartlariDagitSeedIle(AnaSayfa.SeciliKartSeti, seciliSeed);

            _oyunAsamasi = OyunAsamasi.Baslangic;
            _currentTour++;
            DagiticiyiAyarla();
            activePlayer = _dealer;
            _declarer = _dealer;
            _atakYapacakOyuncu = _dealer;
            _kontrat = null;
            _kontratDeklaran = _dealer;

            ButonlariInaktifYap();
            UpdateInfoBoard(_dealer);
            OyunBilgiPaneliniGuncelle();
            YeniDekBasFormAc();

            System.Diagnostics.Debug.WriteLine(
                $"[SeedDagit] Manuel giriş/Seçim ile dağıtıldı: {seciliSeed}");
        }

        /// <summary>
        /// OYUN BİLGİSİ panelinin 10px altında yer alan el numarası panelini oluşturur.
        /// </summary>
        /// <summary>
        /// Etiket + değer satırı oluşturur (örn. "Dealer: Kuzey").
        /// </summary>
        private Label BilgiSatiriOlustur(Panel parent, string baslik, int y, bool sembolRenkli = false)
        {
            var lblBaslik = new Label
            {
                Location = new Point(8, y),
                Size = new Size(70, 20),
                Text = baslik,
                Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                ForeColor = Color.FromArgb(80, 80, 80),
                TextAlign = ContentAlignment.MiddleLeft
            };
            parent.Controls.Add(lblBaslik);

            var lblDeger = sembolRenkli ? new SembolRenkliEtiket() : new Label();
            lblDeger.Location = new Point(80, y);
            lblDeger.Size = new Size(parent.Width - 88, 20);
            lblDeger.Text = "—";
            lblDeger.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            lblDeger.ForeColor = Color.DarkBlue;
            lblDeger.TextAlign = ContentAlignment.MiddleLeft;
            parent.Controls.Add(lblDeger);

            return lblDeger;
        }

        /// <summary>Metindeki ♣ ♦ ♥ ♠ simgelerini renkli çizen etiket (♣ yeşil, ♦ turuncu, ♥ kırmızı, ♠ siyah).</summary>
        private class SembolRenkliEtiket : Label
        {
            public SembolRenkliEtiket() { SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true); }

            public static Color SembolRengi(char c, Color varsayilan) { return SembolRenk.Renk(c, varsayilan); }

            protected override void OnPaint(PaintEventArgs e)
            {
                const TextFormatFlags f = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine
                    | TextFormatFlags.Left | TextFormatFlags.VerticalCenter;
                string metin = Text ?? "";
                int x = 0, bas = 0;
                for (int i = 1; i <= metin.Length; i++)
                {
                    bool bitir = i == metin.Length
                        || SembolRengi(metin[i], ForeColor) != SembolRengi(metin[bas], ForeColor)
                        || SembolRengi(metin[i], ForeColor) != ForeColor;
                    if (!bitir) continue;
                    string parca = metin.Substring(bas, i - bas);
                    Color renk = SembolRengi(metin[bas], ForeColor);
                    var olcu = TextRenderer.MeasureText(e.Graphics, parca, Font, new Size(int.MaxValue, Height), f);
                    TextRenderer.DrawText(e.Graphics, parca, Font, new Rectangle(x, 0, olcu.Width, Height), renk, f);
                    x += olcu.Width;
                    bas = i;
                }
            }
        }

        /// <summary>
        /// Oyun bilgi panelini günceller.
        /// </summary>
        /// <summary>Durum çubuğu masa rengini almasın: üstteki menü çubuğuyla aynı görünüm/renk.</summary>
        /// <summary>Durum çubuğunu masa renginden bağımsız, sabit açık gri çizer.</summary>
        private class SabitDurumCubuguRenderer : ToolStripProfessionalRenderer
        {
            protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
            {
                using (var br = new SolidBrush(SystemColors.Control))
                    e.Graphics.FillRectangle(br, e.AffectedBounds);
            }
            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
            {
                e.Graphics.DrawLine(SystemPens.ControlDark, 0, 0, e.ToolStrip.Width, 0);
            }
            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                e.TextColor = Color.Black;
                base.OnRenderItemText(e);
            }
        }

        /// <summary>Oyun alanı (playZonePanel) masa renginin biraz koyusu olur; masa rengi değişince birlikte değişir.</summary>
        private void PlayZoneRenginiGuncelle()
        {
            if (playZonePanel == null) return;
            Color m = AnaSayfa.MasaRengi;
            const double k = 0.78;   // varsayılan masa (0,128,0) → panel (0,100,0) oranı
            playZonePanel.BackColor = Color.FromArgb((int)(m.R * k), (int)(m.G * k), (int)(m.B * k));
        }

        private void DurumCubuguRenginiSabitle()
        {
            if (statusStrip1 == null) return;
            // menuStrip1.BackColor formdan (masa rengi) devralındığı için ondan okunmaz;
            // menünün sistem görünümüyle aynı sabit renkler kullanılır.
            statusStrip1.Dock = DockStyle.Bottom;
            statusStrip1.Renderer = new SabitDurumCubuguRenderer();
            statusStrip1.BackColor = SystemColors.Control;
            statusStrip1.ForeColor = Color.Black;
            statusStrip1.BringToFront();
            foreach (ToolStripItem it in statusStrip1.Items)
            {
                it.BackColor = SystemColors.Control;
                it.ForeColor = Color.Black;
            }
        }

        /// <summary>Durum çubuğu etiketi: metindeki ♣ ♦ ♥ ♠ simgeleri renkli çizilir.</summary>
        private class SembolRenkliDurumEtiketi : ToolStripStatusLabel
        {
            protected override void OnPaint(PaintEventArgs e)
            {
                const TextFormatFlags f = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine
                    | TextFormatFlags.Left | TextFormatFlags.VerticalCenter;
                if (BorderSides.HasFlag(ToolStripStatusLabelBorderSides.Left))
                    using (var kalem = new Pen(SystemColors.ControlDark))
                        e.Graphics.DrawLine(kalem, 0, 2, 0, Height - 3);
                string metin = Text ?? "";
                Rectangle alan = ContentRectangle;
                int x = alan.Left, bas = 0;
                for (int i = 1; i <= metin.Length; i++)
                {
                    bool bitir = i == metin.Length
                        || SembolRenkliEtiket.SembolRengi(metin[i], ForeColor) != SembolRenkliEtiket.SembolRengi(metin[bas], ForeColor)
                        || SembolRenkliEtiket.SembolRengi(metin[i], ForeColor) != ForeColor;
                    if (!bitir) continue;
                    string parca = metin.Substring(bas, i - bas);
                    Color renk = SembolRenkliEtiket.SembolRengi(metin[bas], ForeColor);
                    var olcu = TextRenderer.MeasureText(e.Graphics, parca, Font, new Size(int.MaxValue, alan.Height), f);
                    TextRenderer.DrawText(e.Graphics, parca, Font, new Rectangle(x, alan.Top, olcu.Width, alan.Height), renk, f);
                    x += olcu.Width;
                    bas = i;
                }
            }
        }

        private ToolStripStatusLabel _sbSira, _sbEl, _sbDealer, _sbZon, _sbKontrat, _sbNS, _sbEW;

        private void DurumCubuguGuncelle()
        {
            if (statusStrip1 == null) return;
            if (_sbSira == null)
            {
                Func<ToolStripStatusLabel> kutu = () => new ToolStripStatusLabel { BorderSides = ToolStripStatusLabelBorderSides.Left };
                _sbSira = new ToolStripStatusLabel { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
                _sbEl = kutu(); _sbDealer = kutu(); _sbZon = kutu();
                _sbKontrat = new SembolRenkliDurumEtiketi { BorderSides = ToolStripStatusLabelBorderSides.Left }; _sbNS = kutu(); _sbEW = kutu();
                statusStrip1.Items.AddRange(new ToolStripItem[] { _sbSira, _sbEl, _sbDealer, _sbZon, _sbKontrat, _sbNS, _sbEW });
                DurumCubuguRenginiSabitle();
            }

            string oyuncu = PlayerIsmiTurkce(_activePlayer);
            if (_oyunAsamasi == OyunAsamasi.Oyun)
            {
                bool atak = _kazanilanElNS + _kazanilanElEW == 0 && _activePlayer == _atakYapacakOyuncu;
                _sbSira.Text = atak ? oyuncu + " atakta" : "Sıra: " + oyuncu;
            }
            else if (_oyunAsamasi == OyunAsamasi.Deklarasyon)
                _sbSira.Text = "Teklif sırası: " + oyuncu;
            else
                _sbSira.Text = "";

            _sbEl.Text = "El no: " + _seed;
            _sbDealer.Text = "Dağıtıcı: " + PlayerIsmiTurkce(_dealer);
            _sbZon.Text = "Zon: " + ZonDurumuMetni();
            _sbKontrat.Text = string.IsNullOrEmpty(_kontrat)
                ? "Kontrat: —"
                : _kontrat + KontrEki() + " – " + PlayerIsmiTurkce(_kontratDeklaran);
            _sbNS.Text = "Alınan K/G: " + _kazanilanElNS;
            _sbEW.Text = "Alınan D/B: " + _kazanilanElEW;
        }

        private void OyunBilgiPaneliniGuncelle()
        {
            DurumCubuguGuncelle();
            if (oyunBilgiPanel == null) return;

            // 🔹 Tur
            if (lblBilgiTur != null)
                lblBilgiTur.Text = _currentTour.ToString();

            // Dealer
            if (lblBilgiDealer != null)
                lblBilgiDealer.Text = PlayerIsmiTurkce(_dealer);

            // Zon
            if (lblBilgiZon != null)
                lblBilgiZon.Text = ZonDurumuMetni();

            // Kontrat
            if (lblBilgiKontrat != null)
                lblBilgiKontrat.Text = string.IsNullOrEmpty(_kontrat) ? "—" : _kontrat + KontrEki();

            // Deklaran
            if (lblBilgiDeklaran != null)
                lblBilgiDeklaran.Text = string.IsNullOrEmpty(_kontrat)
                    ? "—"
                    : PlayerIsmiTurkce(_kontratDeklaran);

            // 🔹 Seed
            if (lblBilgiSeed != null)
                lblBilgiSeed.Text = _seed.ToString();

            // Kazanılan El
            if (lblBilgiKazanilanEl != null)
                lblBilgiKazanilanEl.Text = $"NS: {_kazanilanElNS}   •   EW: {_kazanilanElEW}";

            oyunBilgiPanel.BringToFront();
        }

        private Label CreateInfoBox(int size, int x, int y)
        {
            return new Label { Size = new Size(size, size), Location = new Point(x, y), TextAlign = ContentAlignment.MiddleCenter, BorderStyle = BorderStyle.FixedSingle, Font = new Font("Arial", 12F, FontStyle.Bold) };
        }

        public void UpdateInfoBoard(Player deklaran)
        {
            _declarer = deklaran;
            if (lblTour == null || lblNorth == null || lblEast == null ||
                lblSouth == null || lblWest == null) return;

            lblTour.Text = _currentTour.ToString();

            // 16 Bordluk Standart Briç Zon Döngüsü Hesaplaması:
            // _currentTour değerinin 1-16 arası modunu alıyoruz.
            int boardMod = ((_currentTour - 1) % 16) + 1;

            // Standard Briç Zon Tanımları (16'lı Bord Döngüsü):
            // Zonsuz (Nobody): 1, 8, 11, 14
            // N-S Zonda: 2, 5, 12, 15
            // E-W Zonda: 3, 6, 9, 13
            // Herkes Zonda (Both): 4, 7, 10, 16
            bool nsZonda, ewZonda;
            FizikselZon(out nsZonda, out ewZonda);   // kullanıcı zonu seçtiyse o, yoksa bord döngüsü

            // "D" harfi HER ZAMAN dağıtıcıyı (dealer) gösterir
            // Kutular fiziksel pusulayı gösterir (zon bord numarasından, dağıtıcı eşlemeden)
            Player fizDagitici = KoltukHaritasi.Fiz(_dealer);
            UpdateBox(lblNorth, nsZonda, fizDagitici == Player.Kuzey);
            UpdateBox(lblSouth, nsZonda, fizDagitici == Player.Guney);
            UpdateBox(lblEast, ewZonda, fizDagitici == Player.Dogu);
            UpdateBox(lblWest, ewZonda, fizDagitici == Player.Bati);

            // 🔹 YENİ: Oyun bilgi panelindeki Zon ve Dealer'ı da güncelle
            OyunBilgiPaneliniGuncelle();
        }

        private void UpdateBox(Label lbl, bool isZonActive, bool dagiticiMi = false)
        {
            // Dağıtıcının kutusunda "D" harfi gösterilir
            lbl.Text = dagiticiMi ? "D" : string.Empty;

            // Zonda ise Kırmızı, zonsuz ise Beyaz yapıyoruz
            lbl.BackColor = isZonActive ? Color.Red : Color.White;
            lbl.ForeColor = isZonActive ? Color.White : Color.Black;
        }

        private void SetupPlayerBadges()
        {
            // 🔹 İlk çağrıda Label'ları oluştur (SADECE BİR KEZ)
            // Sonraki çağrılarda yeniden yaratma, sadece konumlarını güncelle.
            // Bu, her Resize'da 8 Label × (handle + GDI) sızıntısını önler.
            if (lblN_Dir == null)
            {
                CreateBadge(out lblN_Dir, out lblN_Name, "N", "Oyuncu 3", 0, 0);
                CreateBadge(out lblS_Dir, out lblS_Name, "G", "Siz", 0, 0);
                CreateBadge(out lblW_Dir, out lblW_Name, "B", "Oyuncu 2", 0, 0);
                CreateBadge(out lblE_Dir, out lblE_Name, "D", "Oyuncu 4", 0, 0);
            }

            int bosluk = 1;

            // ─── KUZEY ───
            int kuzeyY_Alt = _kuzeyY + _kartYukseklik + bosluk;
            int kuzeyX_Baslangic = 250;
            lblN_Dir.Location = new Point(kuzeyX_Baslangic, kuzeyY_Alt);
            lblN_Name.Location = new Point(kuzeyX_Baslangic + 22, kuzeyY_Alt);

            // ─── GÜNEY ───
            int guneyY_Alt = _guneyY + _kartYukseklik + bosluk;
            int guneyX_Baslangic = 250;
            lblS_Dir.Location = new Point(guneyX_Baslangic, guneyY_Alt);
            lblS_Name.Location = new Point(guneyX_Baslangic + 22, guneyY_Alt);

            // ─── BATI ve DOĞU ortak Y ───
            int ewStartingY = GetCenteredEWStartingY();
            int suitBoslugu = 2;
            int maxEWToplamYukseklik = (4 * _kartYukseklik) + (3 * suitBoslugu);
            int gercekEwY_Alt = ewStartingY + maxEWToplamYukseklik + bosluk;

            // ─── BATI ───
            int batiX = 40;
            lblW_Dir.Location = new Point(batiX, gercekEwY_Alt);
            lblW_Name.Location = new Point(batiX + 22, gercekEwY_Alt);

            // ─── DOĞU ───
            int doguX = doguKartlar[0] != null ? doguKartlar[0].Left : 930;
            lblE_Dir.Location = new Point(doguX, gercekEwY_Alt);
            lblE_Name.Location = new Point(doguX + 22, gercekEwY_Alt);

            RozetHarfleriniGuncelle();

            // Aktif oyuncunun rengini güncelle
            UpdatePlayerBadges();
        }

        /// <summary>Ekrandaki yön harflerini insanın fiziksel koltuğuna göre yazar.</summary>
        private void RozetHarfleriniGuncelle()
        {
            if (lblN_Dir == null) return;
            lblN_Dir.Text = KoltukHaritasi.Harf(KoltukHaritasi.Fiz(Player.Kuzey));
            lblS_Dir.Text = KoltukHaritasi.Harf(KoltukHaritasi.Fiz(Player.Guney));
            lblW_Dir.Text = KoltukHaritasi.Harf(KoltukHaritasi.Fiz(Player.Bati));
            lblE_Dir.Text = KoltukHaritasi.Harf(KoltukHaritasi.Fiz(Player.Dogu));
        }

        private string[] _rozetVarsayilanAdlari;   // Kuzey, Doğu, Güney, Batı rozetlerinin PBN dışındaki adları

        /// <summary>
        /// PBN bordundaki [North]/[East]/[South]/[West] adlarını ellerin altındaki ad rozetlerine yazar.
        /// Bord null ya da ad yoksa rozet varsayılan adına döner. Rozet adı sığacak kadar genişler.
        /// </summary>
        private void PbnAdlariniUygula(PbnBord bord)
        {
            Label[] rozetler = { lblN_Name, lblE_Name, lblS_Name, lblW_Name };
            if (rozetler.Any(r => r == null)) return;
            if (_rozetVarsayilanAdlari == null) _rozetVarsayilanAdlari = rozetler.Select(r => r.Text).ToArray();
            Player[] oyuncular = { Player.Kuzey, Player.Dogu, Player.Guney, Player.Bati };
            for (int i = 0; i < 4; i++)
            {
                int fizIdx = Array.IndexOf(oyuncular, KoltukHaritasi.Fiz(oyuncular[i]));
                string ad = bord != null && bord.Oyuncu != null && fizIdx >= 0 ? bord.Oyuncu[fizIdx] : "";
                string yazi = string.IsNullOrWhiteSpace(ad) ? _rozetVarsayilanAdlari[i] : ad;
                rozetler[i].Text = yazi;
                int genislik = TextRenderer.MeasureText(yazi, rozetler[i].Font).Width + 10;
                rozetler[i].Width = Math.Max(80, genislik);
            }
        }

        /// <summary>Oyun Planı'ndaki insan koltuğunu uygular (yeni bord başında / açılışta).</summary>
        private void OyunPlaniniUygula()
        {
            KoltukHaritasi.Uygula(AnaSayfa.OyunPlani == null ? null : AnaSayfa.OyunPlani.InsanMi);
            RozetHarfleriniGuncelle();
        }

        private void CreateBadge(out Label dirLbl, out Label nameLbl, string dir, string name, int x, int y)
        {
            dirLbl = new Label
            {
                Text = dir,
                Size = new Size(20, 20),
                Location = new Point(x, y),
                BackColor = Color.Gray,
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleCenter,
                BorderStyle = BorderStyle.FixedSingle,
                Font = _badgeDirFont  // 🔹 Static font
            };

            nameLbl = new Label
            {
                Text = name,
                Size = new Size(80, 20),
                Location = new Point(x + 22, y),
                BackColor = Color.Gray,
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleLeft,
                BorderStyle = BorderStyle.FixedSingle,
                Font = _badgeNameFont  // 🔹 Static font
            };

            this.Controls.Add(dirLbl);
            this.Controls.Add(nameLbl);
            dirLbl.BringToFront();
            nameLbl.BringToFront();
        }

        private void UpdatePlayerBadges()
        {
            Label[] names = { lblN_Name, lblE_Name, lblS_Name, lblW_Name };
            Label[] dirs = { lblN_Dir, lblE_Dir, lblS_Dir, lblW_Dir };
            Player[] players = { Player.Kuzey, Player.Dogu, Player.Guney, Player.Bati };

            for (int i = 0; i < 4; i++)
            {
                if (names[i] == null || dirs[i] == null) continue;
                bool isActive = (activePlayer == players[i]);
                names[i].BackColor = isActive ? Color.Yellow : Color.Gray;
                names[i].ForeColor = isActive ? Color.Black : Color.White;
                dirs[i].BackColor = isActive ? Color.Yellow : Color.Gray;
                dirs[i].ForeColor = isActive ? Color.Black : Color.White;
            }
        }

        private void SetupPlayZone()
        {
            if (playZonePanel == null)
            {
                playZonePanel = new Panel
                {
                    BackColor = Color.FromArgb(0, 100, 0),
                    BorderStyle = BorderStyle.FixedSingle,
                    Size = new Size(Ol(500), Ol(500)),
                    Cursor = Cursors.Hand   // 🔹 Tıklanabilir hissi
                };
                EnableDoubleBuffer(playZonePanel);
                this.Controls.Add(playZonePanel);
                PlayZoneRenginiGuncelle();

                // 🔹 YENİ: Panel tıklaması — el bittiğinde yeni el başlatır
                playZonePanel.Click += PlayZonePanel_Click;
            }

            playZonePanel.Left = ((this.ClientSize.Width - playZonePanel.Width) / 6) + 30;
            playZonePanel.Top = (_kuzeyY + _guneyY) / 2 - (playZonePanel.Height / 3);
            playZonePanel.BringToFront();
        }

    }
}
