using System;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace BricKartOyunu.Forms
{
    /// <summary>
    /// Projedeki bütün butonlara klasik 3B görünüm verir: normalde kabarık,
    /// tıklanınca (ve seçili kalan butonlarda) koyu çerçeveli basık.
    /// Yazı, resim ve renkler butonun kendisine kalır; yalnız kenarlar çizilir.
    /// Sonradan açılan formlar ve kodla eklenen butonlar boşta kalınca yakalanır.
    /// </summary>
    public static class Buton3D
    {
        private sealed class Durum { public bool Basili, Kaymis; public Padding Ic; }

        private static readonly ConditionalWeakTable<Control, Durum> uygulanan = new ConditionalWeakTable<Control, Durum>();

        public static void Baslat()
        {
            ToolStripManager.Renderer = new Cizici();
            Application.Idle += (s, e) =>
            {
                for (int i = 0; i < Application.OpenForms.Count; i++) Tara(Application.OpenForms[i]);
            };
        }

        private static void Tara(Control kok)
        {
            foreach (Control c in kok.Controls)
            {
                var secenek = c as RadioButton;
                var kutu = c as CheckBox;
                if (c is Button || (secenek != null && secenek.Appearance == Appearance.Button)
                                || (kutu != null && kutu.Appearance == Appearance.Button))
                    Uygula((ButtonBase)c);
                else if (c.HasChildren) Tara(c);
            }
        }

        private static void Uygula(ButtonBase b)
        {
            Durum d;
            if (uygulanan.TryGetValue(b, out d)) return;
            d = new Durum();
            uygulanan.Add(b, d);

            // Windows temasıyla çizilen butonlar düz zemine alınır; 3B kenarı biz çizeriz
            if (b.UseVisualStyleBackColor || b.BackColor == SystemColors.Control)
            {
                b.BackColor = SystemColors.Control;
                if (b.ForeColor.GetBrightness() > 0.8f) b.ForeColor = SystemColors.ControlText;
            }
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;

            // Basılınca yazı ve resim 1 piksel sağa-aşağı kayar. Kendi boyunu ayarlayan butonda
            // toplam dolgu sabit tutulur ki basıldığında buton büyümesin.
            d.Ic = b.Padding;
            if (b.AutoSize) b.Padding = new Padding(d.Ic.Left + 1, d.Ic.Top + 1, d.Ic.Right + 1, d.Ic.Bottom + 1);
            var secenek = b as RadioButton;
            var kutu = b as CheckBox;
            if (secenek != null) secenek.CheckedChanged += (s, e) => Kaydir(b, d);
            if (kutu != null) kutu.CheckedChanged += (s, e) => Kaydir(b, d);
            Kaydir(b, d);

            b.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) Bas(b, d, true); };
            b.MouseUp += (s, e) => Bas(b, d, false);
            b.MouseMove += (s, e) => { if (e.Button == MouseButtons.Left) Bas(b, d, b.ClientRectangle.Contains(e.Location)); };
            b.KeyDown += (s, e) => { if (e.KeyCode == Keys.Space) Bas(b, d, true); };
            b.KeyUp += (s, e) => Bas(b, d, false);
            b.LostFocus += (s, e) => Bas(b, d, false);
            b.Paint += (s, e) =>
            {
                Ciz(e.Graphics, new Rectangle(Point.Empty, b.ClientSize), b.BackColor, Basik(b, d));
            };
            b.Invalidate();
        }

        private static bool Basik(ButtonBase b, Durum d)
        {
            var rb = b as RadioButton;
            var cb = b as CheckBox;
            return d.Basili || (rb != null && rb.Checked) || (cb != null && cb.Checked);
        }

        private static void Kaydir(ButtonBase b, Durum d)
        {
            bool basik = Basik(b, d);
            if (d.Kaymis == basik) return;
            d.Kaymis = basik;
            var p = d.Ic;
            int e = b.AutoSize ? 1 : 0;
            b.Padding = basik ? new Padding(p.Left + 2, p.Top + 2, p.Right, p.Bottom)
                              : new Padding(p.Left + e, p.Top + e, p.Right + e, p.Bottom + e);
        }

        private static void Bas(ButtonBase b, Durum d, bool basili)
        {
            if (d.Basili == basili) return;
            d.Basili = basili;
            Kaydir(b, d);
            b.Invalidate();
        }

        private static Color Karistir(Color a, Color b, float oran)
        {
            return Color.FromArgb((int)(a.R + (b.R - a.R) * oran), (int)(a.G + (b.G - a.G) * oran), (int)(a.B + (b.B - a.B) * oran));
        }

        /// <summary>2 piksellik 3B kenar. Renkler zemine göre türetilir (siyah ya da renkli butonlarda da seçilsin).</summary>
        internal static void Ciz(Graphics g, Rectangle r, Color zemin, bool basili)
        {
            if (r.Width < 6 || r.Height < 6) return;
            if (zemin.A == 0) zemin = SystemColors.Control;

            // Koyu zeminde gölge görünmez: kenarlar griye doğru açılır
            bool koyu = zemin.GetBrightness() < 0.25f;
            Color isik = Karistir(zemin, Color.White, koyu ? 0.65f : 0.95f);
            Color araIsik = Karistir(zemin, Color.White, koyu ? 0.35f : 0.45f);
            Color golge = koyu ? Karistir(zemin, Color.White, 0.25f) : Karistir(zemin, Color.Black, 0.35f);
            Color derin = koyu ? Karistir(zemin, Color.White, 0.12f) : Karistir(zemin, Color.Black, 0.58f);

            if (basili)
            {
                Color ust = koyu ? araIsik : derin;
                Kenar(g, r, ust, ust);
                Kenar(g, Rectangle.Inflate(r, -1, -1), golge, golge);
            }
            else
            {
                Kenar(g, r, isik, derin);
                Kenar(g, Rectangle.Inflate(r, -1, -1), araIsik, golge);
            }
        }

        private static void Kenar(Graphics g, Rectangle r, Color solUst, Color sagAlt)
        {
            using (var a = new Pen(solUst))
            using (var k = new Pen(sagAlt))
            {
                g.DrawLine(a, r.Left, r.Top, r.Right - 1, r.Top);
                g.DrawLine(a, r.Left, r.Top, r.Left, r.Bottom - 1);
                g.DrawLine(k, r.Left, r.Bottom - 1, r.Right - 1, r.Bottom - 1);
                g.DrawLine(k, r.Right - 1, r.Top, r.Right - 1, r.Bottom - 1);
            }
        }

        /// <summary>Araç çubuğu butonları için aynı görünüm.</summary>
        private sealed class Cizici : ToolStripProfessionalRenderer
        {
            private static bool Basik(ToolStripItem i)
            {
                var b = i as ToolStripButton;
                return b != null && (b.Pressed || b.Checked);
            }

            protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e)
            {
                if (Basik(e.Item))
                {
                    var r = e.ImageRectangle;
                    r.Offset(1, 1);
                    e = new ToolStripItemImageRenderEventArgs(e.Graphics, e.Item, e.Image, r);
                }
                base.OnRenderItemImage(e);
            }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                if (Basik(e.Item))
                {
                    var r = e.TextRectangle;
                    r.Offset(1, 1);
                    e.TextRectangle = r;
                }
                base.OnRenderItemText(e);
            }

            protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e)
            {
                var b = e.Item as ToolStripButton;
                if (b == null) { base.OnRenderButtonBackground(e); return; }
                var r = new Rectangle(Point.Empty, b.Size);
                bool basili = b.Pressed || b.Checked;
                Color zemin = basili ? Karistir(SystemColors.Control, Color.White, 0.5f) : SystemColors.Control;
                using (var f = new SolidBrush(zemin)) e.Graphics.FillRectangle(f, r);
                Ciz(e.Graphics, r, SystemColors.Control, basili);
            }
        }
    }
}
