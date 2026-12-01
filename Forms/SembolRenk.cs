using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace BricKartOyunu.Forms
{
    /// <summary>
    /// Suit sembollerini (♣ yeşil, ♦ turuncu, ♥ kırmızı, ♠ siyah) renkli çizen ortak yardımcılar:
    /// etiket, liste sütunu ve düz çizim.
    /// </summary>
    public static class SembolRenk
    {
        /// <summary>Simge değilse varsayılan renk. Koyu zeminde daha açık tonlar; ♠ koyu zeminde varsayılan (açık) renkte kalır.</summary>
        public static Color Renk(char c, Color varsayilan, bool koyuZemin = false)
        {
            switch (c)
            {
                case '♣': return koyuZemin ? Color.FromArgb(90, 210, 90) : Color.FromArgb(0, 140, 0);
                case '♦': return koyuZemin ? Color.FromArgb(255, 165, 50) : Color.FromArgb(235, 120, 0);
                case '♥': return koyuZemin ? Color.FromArgb(255, 95, 95) : Color.FromArgb(215, 0, 0);
                case '♠': return koyuZemin ? varsayilan : Color.Black;
                default: return varsayilan;
            }
        }

        public static bool Koyu(Color zemin)
        {
            return zemin.R * 0.299 + zemin.G * 0.587 + zemin.B * 0.114 < 128;
        }

        /// <summary>Metni, simgeleri renkli olacak biçimde çizer; çizilen genişliği döndürür.</summary>
        public static int Ciz(Graphics g, string metin, Font font, Rectangle alan, Color varsayilan, bool koyuZemin, bool ortaDikey)
        {
            TextFormatFlags f = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.Left
                | (ortaDikey ? TextFormatFlags.VerticalCenter : TextFormatFlags.Top);
            metin = metin ?? "";
            int x = alan.Left, bas = 0;
            for (int i = 1; i <= metin.Length; i++)
            {
                bool bitir = i == metin.Length
                    || Renk(metin[i], varsayilan, koyuZemin) != Renk(metin[bas], varsayilan, koyuZemin)
                    || Renk(metin[i], varsayilan, koyuZemin) != varsayilan;
                if (!bitir) continue;
                string parca = metin.Substring(bas, i - bas);
                Color renk = Renk(metin[bas], varsayilan, koyuZemin);
                var olcu = TextRenderer.MeasureText(g, parca, font, new Size(int.MaxValue, alan.Height), f);
                TextRenderer.DrawText(g, parca, font, new Rectangle(x, alan.Top, olcu.Width, alan.Height), renk, f);
                x += olcu.Width;
                bas = i;
            }
            return x - alan.Left;
        }

        /// <summary>Metindeki simgeleri renkli çizen etiket.</summary>
        public class Etiket : Label
        {
            public Etiket() { SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true); }

            protected override void OnPaint(PaintEventArgs e)
            {
                bool orta = TextAlign == ContentAlignment.MiddleLeft || TextAlign == ContentAlignment.MiddleCenter || TextAlign == ContentAlignment.MiddleRight;
                Ciz(e.Graphics, Text, Font, new Rectangle(0, 0, Width, Height), ForeColor, Koyu(BackColor), orta);
            }
        }

        /// <summary>Detay görünümlü ListView'da verilen sütunların simgelerini renkli çizer (diğer sütunlar varsayılan çizilir).</summary>
        public static void ListeyiRenklendir(ListView lv, params int[] sutunlar)
        {
            lv.OwnerDraw = true;
            lv.DrawColumnHeader += (s, e) => e.DrawDefault = true;
            lv.DrawItem += (s, e) => { if (lv.View != View.Details) e.DrawDefault = true; };
            lv.DrawSubItem += (s, e) =>
            {
                if (!sutunlar.Contains(e.ColumnIndex)) { e.DrawDefault = true; return; }
                bool sec = (e.ItemState & ListViewItemStates.Selected) != 0;
                Color zemin = sec ? SystemColors.Highlight : (e.Item.BackColor.IsEmpty ? lv.BackColor : e.Item.BackColor);
                Color yazi = sec ? SystemColors.HighlightText : e.Item.ForeColor;
                using (var fircasi = new SolidBrush(zemin)) e.Graphics.FillRectangle(fircasi, e.Bounds);
                var alan = new Rectangle(e.Bounds.Left + 6, e.Bounds.Top, Math.Max(0, e.Bounds.Width - 8), e.Bounds.Height);
                Ciz(e.Graphics, e.SubItem.Text, e.SubItem.Font ?? lv.Font, alan, yazi, Koyu(zemin), true);
            };
        }
    }
}
