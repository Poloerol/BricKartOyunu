using System;
using System.Collections.Generic;
using System.Linq;

namespace BricKartOyunu.Class.Bidding.Conventions
{
    /// <summary>
    /// Partnerin Zayıf İki açılışına cevap.
    ///   Uyum (3+) ve 14+ HP  : majörde 4M, minörde 3NT (15+) / 3♦
    ///   Majörde 5+ uyum      : 4M (preemptif / feda)
    ///   Uyum (3+) ve 6+ HP   : 3 seviyesine kaldır
    ///   Diğer her durum      : Pas  (yeni renk 3 seviyesinde ZORLAYICI olduğu için verilmez)
    ///   Uyum 0-2, 6'lı yan renk ve 5'li yan majör yok, en çok 14 HP : bağlayıcı Pas (yedek mantık yeni renk söylemesin)
    ///
    /// Kapsam dışı (ileride): 2NT (Ogust) ve açıcının 2NT cevabı, yeni renk zorlaması.
    /// </summary>
    public class ZayifIkiCevap : IKonvansiyon, IBilincliPas
    {
        public string Ad => "Zayıf İki Cevap";
        public string Aciklama => "Zayıf iki açılışına cevaplar";
        public bool AktifMi { get; set; } = true;
        public int Oncelik => 9;

        /// <summary>Multi 2♦ açıksa 2♦ burada ele alınmaz.</summary>
        public bool Multi2DAcik { get; set; } = false;

        public bool UygunMu(IhaleDurumu durum)
        {
            string t = Hesapla(durum);
            // Bu sınıfın Pas'ı bağlayıcıdır (IBilincliPas): yalnız uyumsuz zayıf / orta elde "uygun" sayılır;
            // diğer Pas durumlarında karar sonraki kurallara bırakılır.
            return t != null && (t != "Pas" || UyumsuzPas(durum));
        }

        private static bool UyumsuzPas(IhaleDurumu durum)
        {
            bool partnerMi, rakipMi;
            int pasSayisi;
            string acilis = ZayifIkiYardimci.ZayifIkiAcilisi(durum, out partnerMi, out rakipMi, out pasSayisi);
            if (acilis == null) return false;
            if (acilis == "2♦" && durum.Anlasma != null && durum.Anlasma.BenjaminTwoBids) return false;   // güçlü 2♦
            var el = durum.AktifOyuncuEli;
            string renk = ZayifIkiYardimci.RenkAdi(acilis[1]);
            return Deney.Al("BK_ZIP", 1) > 0
                && ElDegerlendirici.HCP(el) <= 14
                && ElDegerlendirici.RenkUzunlugu(el, renk) <= 2
                // 6'lı yan renk ya da 5'li yan majör yeni renk söylemeye değebilir; 5'li minör değmez
                && new[] { "Maça", "Kupa", "Karo", "Sinek" }.All(r => r == renk
                       || ElDegerlendirici.RenkUzunlugu(el, r) < (r == "Maça" || r == "Kupa" ? 5 : 6));
        }

        public string TeklifVer(IhaleDurumu durum)
        {
            return Hesapla(durum) ?? "Pas";
        }

        private static bool DigerRenklerDurduruluyor(System.Collections.Generic.List<BricKartOyunu.Class.Card> el, string koz)
        {
            return new[] { "Maça", "Kupa", "Karo", "Sinek" }
                .Where(r => r != koz)
                .All(r => ElDegerlendirici.StopperVar(el, r));
        }

        // null → konvansiyon uygulanmaz
        private string Hesapla(IhaleDurumu durum)
        {
            if (durum == null || durum.AktifOyuncuEli == null) return null;
            if (durum.AktifOyuncuEli.Count != 13) return null;
            if (durum.IhaleBittiMi()) return null;

            bool partnerMi, rakipMi;
            int pasSayisi;
            string acilis = ZayifIkiYardimci.ZayifIkiAcilisi(durum, out partnerMi, out rakipMi, out pasSayisi);
            if (acilis == null || !partnerMi) return null;
            if (acilis == "2♦" && Multi2DAcik) return null;

            // Açıcının hemen ardından rakip Pas demiş olmalı (tam 1 Pas)
            if (pasSayisi != 1) return null;

            char sembol = acilis[1];
            string renk = ZayifIkiYardimci.RenkAdi(sembol);
            bool majorMu = sembol == '♠' || sembol == '♥';

            var el = durum.AktifOyuncuEli;
            int hp = ElDegerlendirici.HCP(el);
            int uyum = ElDegerlendirici.RenkUzunlugu(el, renk);

            if (uyum >= 3 && hp >= 14)
            {
                if (majorMu) return "4" + sembol;
                return hp >= 15 ? "3NT" : "3" + sembol;
            }

            // Açıcı 6 kart vaat eder: majörde 2 kartlık (doubleton) destek bile 8'li fit yapar.
            // 15+ HP ile oyun: ortak en fazla 10 HP → toplam ~25, 8'li majör fiti.
            if (majorMu && uyum == 2 && hp >= 15)
                return "4" + sembol;

            if (majorMu && uyum >= 5)
                return "4" + sembol;

            if (uyum >= 3 && hp >= 6)
                return "3" + sembol;

            // Uyum yok ama çok güçlü el: ortak en fazla ~10 HP → 17+ ile toplam 24-27.
            // Diğer üç renkte de durdurucu varsa 3NT (ortağın 6'lı rengi koşar).
            if (uyum <= 2 && hp >= 17 && DigerRenklerDurduruluyor(el, renk))
                return "3NT";

            return "Pas";
        }
    }
}
