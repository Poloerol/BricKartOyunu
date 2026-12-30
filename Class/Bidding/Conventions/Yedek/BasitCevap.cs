using System;
using System.Collections.Generic;
using System.Linq;
using BricKartOyunu.Class.Bidding;   // KozYardimcisi için

namespace BricKartOyunu.Class.Bidding.Conventions
{
    public class BasitCevap : IKonvansiyon
    {
        public string Ad => "Basit Cevap";
        public string Aciklama => "Basit açılış cevapları";
        public bool AktifMi { get; set; } = true;
        public int Oncelik => 100;

        public bool UygunMu(IhaleDurumu durum)
        {
            if (durum == null) return false;
            if (durum.AktifOyuncuEli == null) return false;
            if (durum.AktifOyuncuEli.Count != 13) return false;

            if (!durum.PartnerActiMi()) return false;
            if (durum.RakipActiMi()) return false;
            if (durum.KendiGercekTeklifSayisi > 0) return false;
            if (durum.SonGercekTeklifSahibi != durum.Partner) return false;

            string partnerSon = durum.PartnerTeklifleri.LastOrDefault();
            int partnerSeviye = KozYardimcisi.TekliftenSeviyeCikar(partnerSon ?? "");
            if (partnerSeviye != 1) return false;
            if (partnerSon == "1NT") return false;   // NT açılışına cevap TemelMantik/NT konvansiyonlarında (ortağın aralığına göre)

            return true;
        }

        public string TeklifVer(IhaleDurumu durum)
        {
            var el = durum.AktifOyuncuEli;
            int hp = ElDegerlendirici.HCP(el);

            string partnerTeklifi = durum.PartnerTeklifleri.LastOrDefault();
            string partnerKozu = KozYardimcisi.TekliftenKozCikar(partnerTeklifi);
            int partnerSeviye = KozYardimcisi.TekliftenSeviyeCikar(partnerTeklifi);

            // ─── 0-5 HP → Pas ───
            if (hp < 6)
                return "Pas";

            // ─── 6-9 HP → Basit destek veya yeni renk ───
            if (hp < 10)
            {
                // Inverted Minors AÇIKSA 1m - 2m "10+ forcing" demektir; 6-9 HP ile
                // 3-4 kartlık minör desteği 2m ile gösterilmez (yanlış anlam verir ve
                // elde 4'lü yan renk varken onu atlar). Bu durumda doğrudan yeni renge bak.
                bool ikiBirGF = durum.Anlasma != null && durum.Anlasma.IkiBirOyunZorlama;
                bool inverted = durum.Anlasma != null && durum.Anlasma.InvertedMinors;
                bool partnerMinor = partnerKozu == "Sinek" || partnerKozu == "Karo";
                bool minorDestekAtla = inverted && partnerMinor;

                // 1) Partnerin rengine 3+ destek varsa → 2 seviyesinde basit destek
                //    (majörde her zaman; minörde yalnızca Inverted Minors kapalıysa)
                // 1♥ açılışına 6+ kartlı maça: 3 kartlık ♥ destekle 2♥ denmez, 1 seviyede maça söylenir (♠AQ10653 ♥1054, 8 HP → 1♠)
                if (partnerKozu == "Kupa" && partnerSeviye == 1 && ElDegerlendirici.RenkUzunlugu(el, "Maça") >= 6 && ElDegerlendirici.RenkUzunlugu(el, "Kupa") < 4)
                    return "1♠";

                bool digerMajor4 = partnerMinor &&(ElDegerlendirici.RenkUzunlugu(el, "Maça") >= 4 || ElDegerlendirici.RenkUzunlugu(el, "Kupa") >= 4);   // majör önce
                if (!minorDestekAtla && !digerMajor4 && !string.IsNullOrEmpty(partnerKozu) && partnerSeviye == 1)
                {
                    int destek = ElDegerlendirici.RenkUzunlugu(el, partnerKozu);
                    if (destek >= 3)
                    {
                        string kozSembol = KozYardimcisi.KozSembolu(partnerKozu);
                        return "2" + kozSembol;
                    }
                }

                // 1♥ açılışına 4+ maça: 1 seviyesinde söylenebilen majör, daha uzun ama 2 seviyede kalacak minörden önce gelir
                // (1♥–1♠, 5♠ 7♦ 9 HP; karo sonraki turda gösterilir). 6-9 HP'de 2 seviyesinde yeni renk oyun zorlayıcı sanılır.
                if (partnerKozu == "Kupa" && partnerSeviye == 1 && ElDegerlendirici.RenkUzunlugu(el, "Maça") >= 4)
                    return "1♠";

                // 2) Yeni renk (1 seviye) — 4+ kart, majör öncelikli
                string yeniRenk = YeniRenkBul(el, partnerKozu, 4, "1");
                if (!string.IsNullOrEmpty(yeniRenk))
                {
                    // 1 seviyede söylenemeyen (ortağın renginden düşük) renk: 2 seviyede ancak 8+ HP ile
                    string[] srm = { "♣", "♦", "♥", "♠" };
                    string[] srmKoz = { "Sinek", "Karo", "Kupa", "Maça" };
                    int pidx = Array.IndexOf(srmKoz, partnerKozu);
                    int yidx = Array.IndexOf(srm, yeniRenk.Substring(1));
                    if (pidx < 0 || yidx > pidx) return yeniRenk;
                    // 2 seviyede kalacak daha uzun minör yerine 1 seviyede söylenebilen 4+ majör (1♦–1♥, 5♣ 4♥ 9 HP)
                    if (partnerMinor)
                    {
                        int sp0 = ElDegerlendirici.RenkUzunlugu(el, "Maça"), he0 = ElDegerlendirici.RenkUzunlugu(el, "Kupa");
                        if (he0 >= 4 && (he0 > sp0 || (he0 == sp0 && he0 < 5))) return "1♥";
                        if (sp0 >= 4) return "1♠";
                    }
                    // 2/1 Game Force açıkken 2 seviyede yeni renk oyun zorlayıcıdır (12+ HP): 9 HP ile söylenmez (1NT'ye düşülür)
                    if (hp >= 8 && !ikiBirGF) return "2" + yeniRenk.Substring(1);
                    yeniRenk = null;
                }

                // 2b) Majör 1 seviyede söylenebilir (ortak minör açtı): 4+ kartlı majör NT'den ve düşük renkten önce gelir
                if (string.IsNullOrEmpty(yeniRenk) && partnerMinor)
                {
                    int sp = ElDegerlendirici.RenkUzunlugu(el, "Maça"), he = ElDegerlendirici.RenkUzunlugu(el, "Kupa");
                    if (sp >= 4 && (sp > he || (sp == he && sp >= 5))) return "1♠";
                    if (he >= 4) return "1♥";
                }

                // 3) Yeni renk yoksa → 1NT (dengeli)
                if (ElDegerlendirici.DengeliEl(el)) return "1NT";

                // 4) 8-9 HP ve 6+ kartlı, ortağın rengi olmayan renk: 2 seviyede de olsa göster (pas yerine)
                if (hp >= 8)
                {
                    string[] sira = { "Sinek", "Karo", "Kupa", "Maça" };
                    int pr = Array.IndexOf(sira, partnerKozu);
                    foreach (var r in new[] { "Maça", "Kupa", "Karo", "Sinek" })
                    {
                        if (r == partnerKozu || ElDegerlendirici.RenkUzunlugu(el, r) < 6) continue;
                        int sv = Array.IndexOf(sira, r) > pr ? 1 : 2;
                        return sv + KozYardimcisi.KozSembolu(r);
                    }
                }

                if (ikiBirGF && hp >= 8) return "1NT";   // 2/1 GF: zayıf (6-10) el, 2 seviye renk yok → 1NT
                return "Pas";
            }

            // ─── 10-15 HP → limit raise, yeni renk, sonra 2NT ───
            if (hp < 16)
            {
                // Majör açılışında 4+ destek ve limit raise gücü (10-12): önce destek göster
                if (hp <= 12 && partnerSeviye == 1 && (partnerKozu == "Maça" || partnerKozu == "Kupa")
                    && ElDegerlendirici.RenkUzunlugu(el, partnerKozu) >= 4)
                    return "3" + KozYardimcisi.KozSembolu(partnerKozu);
                // İki majör de 4+ ise: 4-4 önce ucuz (♥), 5-5 önce pahalı (♠), aksi halde uzun olan
                {
                    int spM = ElDegerlendirici.RenkUzunlugu(el, "Maça"), heM = ElDegerlendirici.RenkUzunlugu(el, "Kupa");
                    bool spOk = partnerKozu != "Maça" && spM >= 4, heOk = partnerKozu != "Kupa" && !(partnerKozu == "Maça" && heM >= 5 && hp >= 12) && heM >= 4;   // 1♠ üstüne 12+ HP ve 5'li ♥: geçersiz 1♥ değil, 2♥ (aşağıda)
                    if (spOk && heOk) return (spM > heM || (spM == heM && spM >= 5)) ? "1♠" : "1♥";
                    if (spOk) return "1♠";
                    if (heOk) return "1♥";
                }

                if (!string.IsNullOrEmpty(partnerKozu) && partnerSeviye == 1)
                {
                    int destek = ElDegerlendirici.RenkUzunlugu(el, partnerKozu);
                    if (destek >= 5)
                    {
                        string kozSembol = KozYardimcisi.KozSembolu(partnerKozu);
                        return "3" + kozSembol;
                    }
                }

                if (!string.IsNullOrEmpty(partnerKozu) &&
                    (partnerKozu == "Maça" || partnerKozu == "Kupa"))
                {
                    int destek = ElDegerlendirici.RenkUzunlugu(el, partnerKozu);
                    if (destek >= 4 && partnerSeviye == 1)
                    {
                        string kozSembol = KozYardimcisi.KozSembolu(partnerKozu);
                        return "3" + kozSembol;
                    }
                }

                if (partnerKozu != "Kupa" && ElDegerlendirici.RenkUzunlugu(el, "Kupa") >= 5)
                    return SicramaKontrolu("2♥", partnerKozu, partnerSeviye, hp);   // 1♦–2♥ sıçramalıdır: 18 HP altında 1 seviyeden
                if (partnerKozu != "Karo" && ElDegerlendirici.RenkUzunlugu(el, "Karo") >= 5)
                    return SicramaKontrolu("2♦", partnerKozu, partnerSeviye, hp);   // 1♣–2♦ sıçramalıdır: 18 HP altında 1♦
                if (partnerKozu != "Sinek" && ElDegerlendirici.RenkUzunlugu(el, "Sinek") >= 5)
                    return SicramaKontrolu("2♣", partnerKozu, partnerSeviye, hp);

                // Majör açılışına 3'lü destekle 2NT söylenmez: açıcı bunu Jacoby 2NT (4+ destek, GF) sanar.
                if (durum.Anlasma != null && durum.Anlasma.Jacoby2NT && partnerSeviye == 1 && (partnerKozu == "Maça" || partnerKozu == "Kupa")
                    && ElDegerlendirici.RenkUzunlugu(el, partnerKozu) == 3 && hp <= 12)
                    return "2" + KozYardimcisi.KozSembolu(partnerKozu);

                if (ElDegerlendirici.DengeliEl(el) && hp <= 12)
                    return "2NT";

                if (ElDegerlendirici.DengeliEl(el) && hp >= 13)
                    return "3NT";

                return "2NT";
            }

            // ─── 16+ HP → 2/1 Game Force ───
            string gfRenk = YeniRenkBul(el, partnerKozu, 5, "2");
            if (!string.IsNullOrEmpty(gfRenk)) return SicramaKontrolu(gfRenk, partnerKozu, partnerSeviye, hp);

            gfRenk = YeniRenkBul(el, partnerKozu, 4, "2");
            if (!string.IsNullOrEmpty(gfRenk)) return SicramaKontrolu(gfRenk, partnerKozu, partnerSeviye, hp);

            if (!string.IsNullOrEmpty(partnerKozu))
            {
                string kozSembol = KozYardimcisi.KozSembolu(partnerKozu);
                return "3" + kozSembol;
            }

            return "2NT";
        }

        /// <summary>
        /// 2. seviyede söylenecek yeni renk, ortağın açış renginden YÜKSEK sıradaysa (1♣–2♦, 1♦–2♥, 1♥–2♠ ...)
        /// 2/1 değil sıçramalı yeni renktir (jump shift): güçlü el (18+ HP) gerektirir. 16-17 HP'de renk
        /// 1. seviyeden söylenir (1♣–1♦); ortağın renginden düşük sıradaki renkler gerçek 2/1'dir (1♠–2♦).
        /// </summary>
        private static string SicramaKontrolu(string cagri, string partnerKozu, int partnerSeviye, int hp)
        {
            if (string.IsNullOrEmpty(cagri) || cagri.Length != 2 || cagri[0] != '2' || partnerSeviye != 1) return cagri;
            string[] sira = { "Sinek", "Karo", "Kupa", "Maça" };
            int pr = Array.IndexOf(sira, partnerKozu);
            if (pr < 0) return cagri;
            string sembol = cagri.Substring(1);
            string renk = sembol == "♣" ? "Sinek" : sembol == "♦" ? "Karo" : sembol == "♥" ? "Kupa" : "Maça";
            bool sicrama = Array.IndexOf(sira, renk) > pr;
            if (sicrama && hp < 18) return "1" + sembol;
            return cagri;
        }

        private string YeniRenkBul(List<Card> el, string partnerKozu, int minUzunluk, string seviye)
        {
            int maca = ElDegerlendirici.RenkUzunlugu(el, "Maça");
            int kupa = ElDegerlendirici.RenkUzunlugu(el, "Kupa");
            int karo = ElDegerlendirici.RenkUzunlugu(el, "Karo");
            int sinek = ElDegerlendirici.RenkUzunlugu(el, "Sinek");

            if (maca >= 5 && kupa >= 4 && maca > kupa && partnerKozu != "Maça" && minUzunluk <= maca)
                return seviye + "♠";
            if (kupa >= 5 && maca >= 4 && kupa > maca && partnerKozu != "Kupa" && minUzunluk <= kupa)
                return seviye + "♥";

            if (karo >= 5 && sinek >= 4 && karo > sinek && partnerKozu != "Karo" && minUzunluk <= karo && karo > Math.Max(maca, kupa))
                return seviye + "♦";
            if (sinek >= 5 && karo >= 4 && sinek > karo && partnerKozu != "Sinek" && minUzunluk <= sinek && sinek > Math.Max(maca, kupa))
                return seviye + "♣";

            if (maca >= 5 && kupa >= 5 && maca == kupa)
            {
                if (partnerKozu != "Maça") return seviye + "♠";
                if (partnerKozu != "Kupa") return seviye + "♥";
            }
            if (karo >= 5 && sinek >= 5 && karo == sinek && karo > Math.Max(maca, kupa))
            {
                if (partnerKozu != "Karo") return seviye + "♦";
                if (partnerKozu != "Sinek") return seviye + "♣";
            }

            if (maca >= 4 && kupa >= 4 && maca == kupa)
            {
                if (partnerKozu != "Kupa") return seviye + "♥";
                if (partnerKozu != "Maça") return seviye + "♠";
            }
            if (karo >= 4 && sinek >= 4 && karo == sinek && karo > Math.Max(maca, kupa))
            {
                if (partnerKozu != "Sinek") return seviye + "♣";
                if (partnerKozu != "Karo") return seviye + "♦";
            }

            var renkler = new (string Renk, string Sembol, int Uzunluk)[]
            {
                ("Maça", "♠", maca),
                ("Kupa", "♥", kupa),
                ("Karo", "♦", karo),
                ("Sinek", "♣", sinek),
            };

            var sirali = renkler
                .Where(r => r.Renk != partnerKozu && r.Uzunluk >= minUzunluk)
                .OrderByDescending(r => r.Uzunluk)
                .ThenBy(r => Array.IndexOf(new[] { "Maça", "Kupa", "Karo", "Sinek" }, r.Renk))
                .ToList();

            if (sirali.Count > 0)
                return seviye + sirali[0].Sembol;

            return null;
        }
    }
}