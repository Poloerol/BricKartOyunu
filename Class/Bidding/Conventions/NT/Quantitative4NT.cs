using System;

namespace BricKartOyunu.Class.Bidding.Conventions
{
    /// <summary>
    /// Sayısal (quantitative) slam: ortağın NT açışına dengeli elle 6NT (toplam asgari 32) ya da 4NT daveti
    /// (toplam azami 32); as sorusu DEĞİLDİR. Açıcı asgarisinin en az 1 üstündeyse (5+ renkle asgaride de) 6NT der, aksi halde pas.
    /// Doğrudan (4'lü majörlü dengeli el de Stayman sormaz) ya da Stayman / Puppet'ta uyum bulunamadıktan sonra, rakip susarken geçerlidir.
    /// Eşikler anlaşmadaki 1NT / 2NT aralığına göre hesaplanır.
    /// 2♣–2♦ sonrası: açıcının 2NT / 3NT tekrarına dengeli elle 6NT, sıçramalı 3M tekrarına As ve 9+ HP ile 6.
    /// </summary>
    internal sealed class Quantitative4NT : YeniKonvTaban
    {
        public override string Ad { get { return "Quantitative 4NT"; } }
        public override string Aciklama { get { return "NT açışına dengeli güçlü elle 4NT daveti / 6NT (as sorusu değil)"; } }
        protected override string Karar(Dz z)
        {
            var h = z.Hepsi;
            if (h.Count < 1) return null;
            if (h.Count == 3 && h[0] == "O:2♣" && h[1] == "B:2♦") return IkiSinekSonrasi(z, h[2]);
            // 1m-1M-2NT (18-19): dengeli 13+ HP ile 6NT
            if (h.Count == 3 && (h[0] == "O:1♣" || h[0] == "O:1♦") && (h[1] == "B:1♥" || h[1] == "B:1♠") && h[2] == "O:2NT")
                return ElDegerlendirici.DengeliEl(z.El) && z.Hp >= 13 ? "6NT" : null;
            string acis = h[0].Substring(2);
            if (acis != "1NT" && acis != "2NT") return null;
            bool iki = acis == "2NT";
            int lo = iki ? NTA.Lo2(z.D.Anlasma) : NTA.Lo1(z.D.Anlasma);
            int hi = iki ? NTA.Hi2(z.D.Anlasma) : NTA.Hi1(z.D.Anlasma);
            string sor = iki ? "3♣" : "2♣";

            // Cevapçı
            if (h[0].StartsWith("O:"))
            {
                if (!ElDegerlendirici.DengeliEl(z.El)) return null;
                var an = z.D.Anlasma;
                // anlaşmada açık olan Gerber / Minör Stayman önceliklidir
                if (h.Count == 1 && an != null && ((an.Gerber && new Gerber().UygunMu(z.D)) || (an.MinorStayman && !an.MinorTransfer && !iki && z.Sinek >= 4 && z.Karo >= 4))) return null;
                if (h.Count != 1)   // doğrudan, ya da Stayman / Puppet cevabından sonra
                {
                    if (h.Count != 3 || h[1] != "B:" + sor || !h[2].StartsWith("O:")) return null;
                    string c = h[2].Substring(2);
                    bool uyumYok = iki
                        ? c == "3NT" || (c == "3♦" && z.Maca < 4 && z.Kupa < 4)
                        : c == "2♦";   // 2M/3M sonrası 4NT koz sorusuyla karışır
                    if (!uyumYok) return null;
                }
                if (z.Hp + lo >= 32) return "6NT";
                if (z.Hp + hi >= 32) return "4NT";
                return null;
            }

            // Açıcı
            if (h[0].StartsWith("B:") && h[h.Count - 1] == "O:4NT" && (h.Count == 2 || (h.Count == 4 && h[1] == "O:" + sor && (h[2] == "B:2♦" || h[2] == "B:3♦" || h[2] == "B:3NT"))))
            {
                int enUzun = Math.Max(Math.Max(z.Maca, z.Kupa), Math.Max(z.Karo, z.Sinek));
                int esik = lo + 1 - (enUzun >= 5 ? 1 : 0);
                return z.Hp >= esik ? "6NT" : "Pas";
            }
            return null;
        }

        // 2♣–2♦ sonrası cevapçı: açıcının gösterdiği güce göre slam
        private static string IkiSinekSonrasi(Dz z, string c)
        {
            if (c == "O:2NT" || c == "O:3NT")
            {
                if (!ElDegerlendirici.DengeliEl(z.El)) return null;
                int asgari = c == "O:3NT" ? 25 : NTA.Hi2(z.D.Anlasma) + 1;
                return z.Hp + asgari >= 32 ? "6NT" : null;
            }
            if (c != "O:3♥" && c != "O:3♠") return null;
            string koz = c == "O:3♥" ? "Kupa" : "Maça";
            if (z.Hp < 9 || !z.El.Exists(x => x.Value == 14)) return null;
            if (z.Uz(koz) >= 2) return c == "O:3♥" ? "6♥" : "6♠";
            return ElDegerlendirici.DengeliEl(z.El) ? "6NT" : null;
        }
    }
}
