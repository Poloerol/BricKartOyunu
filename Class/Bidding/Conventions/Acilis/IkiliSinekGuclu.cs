using System.Collections.Generic;
using System.Linq;
using BricKartOyunu.Class.Bidding;   // KozYardimcisi için

namespace BricKartOyunu.Class.Bidding.Conventions
{
    /// <summary>
    /// 2♣ Yapay Güçlü Açılış Konvansiyonu.
    /// 
    /// Kural:
    /// - 2NT aralığının üstü (20-21 → 22+, 20-22 → 23+) VEYA
    /// - 18-21 HP + 6+ kartlık sağlam majör (A/K/Q'dan ikisi) + en çok 4 kayıp
    /// 
    /// Amaç: Çok güçlü elleri tek seferde göstermek.
    /// 
    /// Öncelik: 5
    /// </summary>
    public class IkiliSinekGuclu : IKonvansiyon
    {
        public string Ad => "2♣ Güçlü";
        public string Aciklama => "Güçlü yapay 2♣ açılışı";
        public bool AktifMi { get; set; } = true;
        public int Oncelik => 5;

        // ═══════════════════════════════════════════════════════════════════
        // UYGUNLUK KONTROLÜ
        // ═══════════════════════════════════════════════════════════════════

        public bool UygunMu(IhaleDurumu durum)
        {
            if (durum == null) return false;
            if (durum.AktifOyuncuEli == null) return false;
            if (durum.AktifOyuncuEli.Count != 13) return false;

            // Sadece ilk teklifte geçerli
            if (!durum.IlkTeklifMi()) return false;

            var el = durum.AktifOyuncuEli;

            // 2NT aralığının üstü (20-21 → 22+, 20-22 → 23+) → 2♣
            int hp = ElDegerlendirici.HCP(el);
            if (NTA.Acilis2NT(el, durum.Anlasma)) return false;   // 2NT aralığındaki dengeli el 2NT açar
            if (hp >= NTA.Hi2(durum.Anlasma) + 1) return true;

            // 18-21 HP + 6+ kartlık sağlam majör + en çok 4 kayıp → 2♣
            return GucluMajorIstisnasi(el, hp);
        }

        /// <summary>18-21 HP ile 2♣: A/K/Q'dan en az ikisini taşıyan 6+ kartlık majör ve en çok 4 kayıp.</summary>
        private static bool GucluMajorIstisnasi(List<Card> el, int hp)
        {
            if (hp < 18) return false;
            // 19-21 HP, 7+ kartlık majör ve üç büyük onör (A/K/Q/J) doğrudan 4M açar (BesliMajor); o kural korunur
            if (hp >= 19 && hp <= 21 && new[] { "Kupa", "Maça" }.Any(r =>
                ElDegerlendirici.RenkUzunlugu(el, r) >= 7 && el.Count(c => c.Suit == r && c.Value >= 11) >= 3)) return false;
            bool saglam = new[] { "Kupa", "Maça" }.Any(r =>
                ElDegerlendirici.RenkUzunlugu(el, r) >= 6 &&
                el.Count(c => c.Suit == r && c.Value >= 12) >= 2 &&     // A/K/Q'dan ikisi
                el.Count(c => c.Suit == r && c.Value >= 10) >= 3);      // A/K/Q/J/10'dan üçü
            return saglam && ElDegerlendirici.KayipSayisi(el) <= 4;
        }

        // ═══════════════════════════════════════════════════════════════════
        // TEKLİF VERME
        // ═══════════════════════════════════════════════════════════════════

        public string TeklifVer(IhaleDurumu durum)
        {
            return "2♣";
        }
    }
}