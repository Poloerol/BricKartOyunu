using System;
using System.Collections.Generic;
using System.Linq;

namespace BricKartOyunu.Class.Bidding.Conventions
{
    /// <summary>
    /// Puppet Stayman Konvansiyonu (Doğal versiyon).
    /// 
    /// 2NT açılışına 5-3 veya 4-4 majör fit bulmak için 3♣ kullanılır.
    /// 
    /// AŞAMA 1: 2NT - 3♣ - ?
    ///   3♦  = 5'li majör yok, 4'lü majör var
    ///   3♥  = 5'li ♥ var
    ///   3♠  = 5'li ♠ var
    ///   3NT = hiç majör yok
    /// 
    /// AŞAMA 2: 2NT - 3♣ - 3♦ - ?
    ///   3♥   = "4'lü ♠ var mı?"
    ///   3♠   = "4'lü ♥ var mı?"
    ///   3NT  = sign-off
    ///   4♣   = 4-4 majör, slam ilgisi
    ///   4♦   = 4-4 majör, slam ilgisi yok
    /// 
    /// NOT: Aşama 3, 4, Key-Card sonra eklenecek.
    /// 
    /// Öncelik: 27
    /// </summary>
    public class PuppetStayman : IKonvansiyon, IBilincliPas
    {
        public string Ad => "Puppet Stayman";
        public string Aciklama => "2NT açışına Puppet Stayman";
        public bool AktifMi { get; set; } = true;
        public int Oncelik => 13;

        public bool UygunMu(IhaleDurumu durum)
        {
            if (durum == null) return false;
            if (durum.AktifOyuncuEli == null) return false;
            if (durum.AktifOyuncuEli.Count != 13) return false;
            if (durum.IhaleBittiMi()) return false;

            var el = durum.AktifOyuncuEli;

            if (DevamKarari(durum) != null) return true;

            // ─────────────────────────────────────────────────────
            // DURUM 1: Partner 2NT açtı, ben 3♣ soracağım
            // ─────────────────────────────────────────────────────
            if (durum.PartnerTeklifleri.Count > 0 &&
                durum.PartnerTeklifleri.Last() == "2NT" &&
                durum.KendiGercekTeklifSayisi == 0)
            {
                // Rakip müdahale etmedi
                bool rakipGercekTeklifVerdi = durum.Gecmis.Any(h =>
                    durum.Rakipler.Contains(h.Oyuncu) && h.GercekTeklifMi);
                if (rakipGercekTeklifVerdi) return false;

                // En az 4'lü majör var mı?
                int maca = ElDegerlendirici.RenkUzunlugu(el, "Maça");
                int kupa = ElDegerlendirici.RenkUzunlugu(el, "Kupa");

                // 5+ kartlık majör Puppet Stayman'ın işi değil (IkiNTMajorCevap: 5'li doğal 3M, 6+ fit/oyun/slam)
                if (maca >= 5 || kupa >= 5) return false;
                if (maca >= 4 || kupa >= 4) return true;

                // 3'lü majör + oyun gücü (2NT 20-21 + en az 5 HP = 25+): açıcıda 5'li majör
                // olabilir; 5-3 fit 3NT'den güvenlidir. Majör yoksa 3NT'ye gidilir (aşağıya bak).
                int hp = NTA.HcpStd(durum, el);
                return hp >= 5 && (maca == 3 || kupa == 3);
            }

            // ─────────────────────────────────────────────────────
            // DURUM 2: Partner 3♣ dedi (ben 2NT açmıştım), cevap vereceğim
            // ─────────────────────────────────────────────────────
            if (durum.SonGercekTeklif == "3♣" &&
                durum.SonGercekTeklifSahibi == durum.Partner &&
                durum.KendiTeklifleri.Contains("2NT"))
            {
                return true;
            }

            // 3♥/3♠ (5'li majör) sonrası 4NT kilit kart sorusu: açıcının cevabı ve soranın kararı
            string slemKoz;
            if (KilitKartSorusuGeldi(durum, out slemKoz) || KilitKartCevabiGeldi(durum, out slemKoz))
                return true;

            // DURUM 8: ben 3♣ sordum, partner 3NT dedi (majör yok): toplam güç yüksekse slam denemesi
            if (durum.SonGercekTeklif == "3NT" && durum.SonGercekTeklifSahibi == durum.Partner && durum.KendiTeklifleri.Contains("3♣") &&
                durum.KendiTeklifleri.Contains("2NT") == false && NTA.HcpStd(durum, durum.AktifOyuncuEli) >= Math.Min(Deney.Al("BK_PQ", 99), Deney.Al("BK_P6", 99)))
                return true;
            // DURUM 9: ben 2NT açtım, ortak 3♣ sordu, ben 3NT/3♦ dedim, ortak 4NT (nicel, 11-12 HP) dedi: 22+ HP 6NT (tahmin kapısı 33 ister), aksi halde pas
            if (durum.SonGercekTeklif == "4NT" && durum.SonGercekTeklifSahibi == durum.Partner && durum.KendiTeklifleri.Contains("2NT") &&
                durum.PartnerTeklifleri.Contains("3♣") && (durum.KendiTeklifleri.Contains("3NT") || durum.KendiTeklifleri.Contains("3♦")))
                return true;

            // ─────────────────────────────────────────────────────
            // DURUM 3: Partner 3♦ dedi, ben (3♣ soran) cevap vereceğim
            // ─────────────────────────────────────────────────────
            if (durum.SonGercekTeklif == "3♦" &&
                durum.SonGercekTeklifSahibi == durum.Partner &&
                durum.KendiTeklifleri.Contains("3♣") &&
                durum.KendiTeklifleri.Contains("2NT") == false)
            {
                return true;
            }

            // ─────────────────────────────────────────────────────
            // DURUM 4: Ben 3♣ sormuştum, partner 3♥/3♠ (5'li majör) dedi
            // ⚠️ Sadece tek turlu senaryo için
            // ─────────────────────────────────────────────────────
            if ((durum.SonGercekTeklif == "3♥" || durum.SonGercekTeklif == "3♠") &&
                durum.SonGercekTeklifSahibi == durum.Partner &&
                durum.KendiTeklifleri.Contains("3♣") &&
                !durum.KendiTeklifleri.Contains("3♥") &&
                !durum.KendiTeklifleri.Contains("3♠"))
            {
                return true;   // ← SADECE BU!
            }

            // ─────────────────────────────────────────────────────
            // DURUM 5: Partner 3♥/3♠ (Aşama 3) — Açıcı cevap veriyor
            // Senaryo: 2NT - 3♣ - 3♦ - 3♥ (partner "4'lü ♠ var mı?" sordu)
            //          Ben 2NT açan olarak 3♠ (tutuş var) veya 3NT (yok) diyeceğim
            // ─────────────────────────────────────────────────────
            if (durum.SonGercekTeklifSahibi == durum.Partner &&
                durum.KendiTeklifleri.Contains("2NT") &&
                durum.KendiTeklifleri.Contains("3♦"))
            {
                // Partner 3♥ veya 3♠ dedi mi?
                if (durum.SonGercekTeklif == "3♥" || durum.SonGercekTeklif == "3♠")
                    return true;
            }

            // ─────────────────────────────────────────────────────
            // DURUM 6: Partner 3♠/4♥ (Aşama 4) — Cevapçı kontrol gösterecek
            // Senaryo: 2NT - 3♣ - 3♦ - 3♥ (partner "4'lü ♠ var mı?" sordu)
            //          Ben 3♠ (tutuş var) dedim
            //          Şimdi partner kontrol gösterecek
            // ─────────────────────────────────────────────────────
            if (durum.SonGercekTeklifSahibi == durum.Partner &&
                durum.KendiTeklifleri.Contains("3♣") &&
                (durum.KendiTeklifleri.Contains("3♥") || durum.KendiTeklifleri.Contains("3♠")))
            {
                // Partner 3♠ (benim 3♥'ye cevap) veya 4♥ (benim 3♠'ye cevap) dedi mi?
                if ((durum.KendiTeklifleri.Contains("3♥") && durum.SonGercekTeklif == "3♠") ||
                    (durum.KendiTeklifleri.Contains("3♠") && durum.SonGercekTeklif == "4♥"))
                    return true;
            }

            // ─────────────────────────────────────────────────────
            // DURUM 7: Partner 4♣ dedi (6 Key-Card sorusu), ben cevap vereceğim
            // Senaryo: 2NT - 3♣ - 3♦ - 4♣ - ?
            // ─────────────────────────────────────────────────────
            if (durum.SonGercekTeklif == "4♣" &&
                durum.SonGercekTeklifSahibi == durum.Partner &&
                durum.KendiTeklifleri.Contains("2NT") &&
                durum.KendiTeklifleri.Contains("3♦"))
            {
                return true;
            }

            return false;
        }

        public string TeklifVer(IhaleDurumu durum)
        {
            var el = durum.AktifOyuncuEli;

            int maca = ElDegerlendirici.RenkUzunlugu(el, "Maça");
            int kupa = ElDegerlendirici.RenkUzunlugu(el, "Kupa");

            string slemKoz;
            if (!KilitKartSorusuGeldi(durum, out slemKoz) && !KilitKartCevabiGeldi(durum, out slemKoz))
            {
                string devam = DevamKarari(durum);
                if (devam != null) return devam;
            }
            if (KilitKartSorusuGeldi(durum, out slemKoz)) return KilitKartCevabi(durum, el, slemKoz);
            if (KilitKartCevabiGeldi(durum, out slemKoz)) return SlemKarari(durum, el, slemKoz);

            // ─────────────────────────────────────────────────────
            // DURUM 1: Ben 3♣ soruyorum (partner 2NT açtı)
            // ─────────────────────────────────────────────────────
            if (durum.PartnerTeklifleri.Last() == "2NT" &&
                durum.KendiGercekTeklifSayisi == 0)
            {
                return "3♣";
            }

            // ─────────────────────────────────────────────────────
            // DURUM 2: Ben 2NT açmıştım, partner 3♣ dedi → cevap veriyorum
            // ─────────────────────────────────────────────────────
            if (durum.SonGercekTeklif == "3♣" &&
                durum.SonGercekTeklifSahibi == durum.Partner &&
                durum.KendiTeklifleri.Contains("2NT"))
            {
                // 5'li majör var mı?
                if (kupa >= 5) return "3♥";  // 5'li ♥ (doğal)
                if (maca >= 5) return "3♠";  // 5'li ♠ (doğal)

                // 4'lü majör var mı?
                if (kupa == 4 || maca == 4) return "3♦";

                // Hiç majör yok
                return "3NT";
            }

            if (durum.SonGercekTeklif == "3NT" && durum.SonGercekTeklifSahibi == durum.Partner && durum.KendiTeklifleri.Contains("3♣") && durum.KendiTeklifleri.Contains("2NT") == false)
            {
                int hp8 = NTA.HcpStd(durum, el);
                if (hp8 >= Deney.Al("BK_P6", 99)) return "6NT";
                if (hp8 >= Deney.Al("BK_PQ", 99)) return "4NT";
                return "Pas";
            }
            if (durum.SonGercekTeklif == "4NT" && durum.SonGercekTeklifSahibi == durum.Partner && durum.KendiTeklifleri.Contains("2NT") && durum.PartnerTeklifleri.Contains("3♣"))
                return NTA.HcpStd(durum, el) >= 22 ? "6NT" : "Pas";

            // ─────────────────────────────────────────────────────
            // DURUM 3: Ben 3♣ sormuştum, partner 3♦ dedi → 2. tur
            // ─────────────────────────────────────────────────────
            if (durum.SonGercekTeklif == "3♦" &&
                durum.SonGercekTeklifSahibi == durum.Partner &&
                durum.KendiTeklifleri.Contains("3♣"))
            {
                // 4'lü majörlerim var mı?
                bool dortluMacaVar = maca == 4;
                bool dortluKupaVar = kupa == 4;

                // 4-4 majör var mı? (ikisi de 4'lü)
                if (dortluMacaVar && dortluKupaVar)
                {
                    // Slam ilgisi var mı? (16+ HP)
                    int hp = NTA.HcpStd(durum, el);
                    if (hp >= 16) return "4♣";  // Slam ilgisi
                    return "4♦";  // Slam ilgisi yok
                }

                // Sadece 4'lü ♠ var → "4'lü ♠ var mı?" sorusu (3♥)
                if (dortluMacaVar && !dortluKupaVar) return "3♥";

                // Sadece 4'lü ♥ var → "4'lü ♥ var mı?" sorusu (3♠)
                if (dortluKupaVar && !dortluMacaVar) return "3♠";

                // Majör yok → sign-off (toplam güç yüksekse nicel 4NT / 6NT)
                {
                    int hpS = NTA.HcpStd(durum, el);
                    if (hpS >= Deney.Al("BK_P6", 99)) return "6NT";
                    if (hpS >= Deney.Al("BK_PQ", 99)) return "4NT";
                }
                return "3NT";
            }

            // ─────────────────────────────────────────────────────
            // DURUM 4: Ben 3♣ sormuştum, partner 3♥/3♠ (5'li majör) dedi
            // ⚠️ Sadece tek turlu senaryo için
            // ─────────────────────────────────────────────────────
            if ((durum.SonGercekTeklif == "3♥" || durum.SonGercekTeklif == "3♠") &&
                durum.SonGercekTeklifSahibi == durum.Partner &&
                durum.KendiTeklifleri.Contains("3♣") &&
                !durum.KendiTeklifleri.Contains("3♥") &&
                !durum.KendiTeklifleri.Contains("3♠"))
            {
                // "Okunan majörde" fit var mı?
                string okunan = durum.SonGercekTeklif == "3♥" ? "Kupa" : "Maça";
                int fit = ElDegerlendirici.RenkUzunlugu(el, okunan);

                // Fit VAR (3+ kart) → kontrol göster
                if (fit >= 3)
                {
                    // Slam ilgisi: 12+ HP, ya da 11 HP + 4'lü destek + kısa renk (dubl/tekli/şikan) → 4NT kilit kart sorusu
                    int hp4 = NTA.HcpStd(durum, el);
                    bool kisa = new[] { "Maça", "Kupa", "Karo", "Sinek" }.Any(r => ElDegerlendirici.RenkUzunlugu(el, r) <= 2);
                    if (hp4 >= 12 || (hp4 == 11 && fit >= 4 && kisa))
                        return "4NT";
                    return okunan == "Kupa" ? "4♥" : "4♠";
                }

                // Fit YOK → sign-off
                return "3NT";
            }

            // ─────────────────────────────────────────────────────
            // DURUM 5: Partner 3♥/3♠ (Aşama 3) — Açıcı cevap veriyor
            // ─────────────────────────────────────────────────────
            if (durum.SonGercekTeklifSahibi == durum.Partner &&
                durum.KendiTeklifleri.Contains("2NT") &&
                durum.KendiTeklifleri.Contains("3♦") &&
                (durum.SonGercekTeklif == "3♥" || durum.SonGercekTeklif == "3♠"))
            {
                // Partner 3♥ dedi → "4'lü ♠ var mı?" soruyor
                if (durum.SonGercekTeklif == "3♥")
                {
                    // Bende 4'lü ♠ var mı?
                    if (maca == 4)
                        return "3♠";  // Tutuş VAR
                    else
                        return "3NT"; // Tutuş YOK
                }

                // Partner 3♠ dedi → "4'lü ♥ var mı?" soruyor
                if (durum.SonGercekTeklif == "3♠")
                {
                    // Bende 4'lü ♥ var mı?
                    if (kupa == 4)
                        return "4♥";  // Tutuş VAR
                    else
                        return "3NT"; // Tutuş YOK
                }
            }

            // ─────────────────────────────────────────────────────
            // DURUM 6: Partner 3♠/4♥ (Aşama 4) — Ben kontrol göstereceğim
            // ─────────────────────────────────────────────────────
            if (durum.SonGercekTeklifSahibi == durum.Partner &&
                ((durum.KendiTeklifleri.Contains("3♥") && durum.SonGercekTeklif == "3♠") ||
                 (durum.KendiTeklifleri.Contains("3♠") && durum.SonGercekTeklif == "4♥")))
            {
                // Okunan renk hangisi?
                string okunanRenk = durum.KendiTeklifleri.Contains("3♥") ? "Maça" : "Kupa";

                // Slam değeri yoksa (2NT 20-21 + <12 HP) kontrol turu yok: fit bulundu, oyuna git (4♠ / 4♥)
                if (NTA.HcpStd(durum, el) < 12)
                    return okunanRenk == "Kupa" ? "Pas" : "4♠";   // ortak ♥'de zaten 4♥ dedi: pas

                // Önce ♣ kontrolü var mı?
                if (ElDegerlendirici.RenkUzunlugu(el, "Sinek") >= 1 &&
                    (ElDegerlendirici.AsSayisi(el.Where(c => c.Suit == "Sinek").ToList()) > 0 ||
                     ElDegerlendirici.PapazVar(el, "Sinek")))
                    return "4♣";

                // Sonra ♦ kontrolü var mı?
                if (ElDegerlendirici.RenkUzunlugu(el, "Karo") >= 1 &&
                    (ElDegerlendirici.AsSayisi(el.Where(c => c.Suit == "Karo").ToList()) > 0 ||
                     ElDegerlendirici.PapazVar(el, "Karo")))
                    return "4♦";

                // Sonra ♥ kontrolü var mı? (eğer okunan ♠ ise)
                if (okunanRenk == "Maça" &&
                    (ElDegerlendirici.AsSayisi(el.Where(c => c.Suit == "Kupa").ToList()) > 0 ||
                     ElDegerlendirici.PapazVar(el, "Kupa")))
                    return "4♥";

                // Hiç kontrol yoksa → RKCB
                return "4NT";
            }

            // ─────────────────────────────────────────────────────
            // DURUM 7: Partner 4♣ dedi (6 Key-Card sorusu), ben cevap veriyorum
            // ─────────────────────────────────────────────────────
            if (durum.SonGercekTeklif == "4♣" &&
                durum.SonGercekTeklifSahibi == durum.Partner &&
                durum.KendiTeklifleri.Contains("2NT") &&
                durum.KendiTeklifleri.Contains("3♦"))
            {
                // 6 Key-Card = 4 As + 2 majör K
                int asSayisi = ElDegerlendirici.AsSayisi(el);
                int majörPapazSayisi = 0;
                if (ElDegerlendirici.PapazVar(el, "Maça")) majörPapazSayisi++;
                if (ElDegerlendirici.PapazVar(el, "Kupa")) majörPapazSayisi++;

                int keyCardSayisi = asSayisi + majörPapazSayisi;

                // Majör Dam sayısı (♠ Q + ♥ Q)
                int majörDamSayisi = 0;
                if (ElDegerlendirici.KizVar(el, "Maça")) majörDamSayisi++;
                if (ElDegerlendirici.KizVar(el, "Kupa")) majörDamSayisi++;

                switch (keyCardSayisi)
                {
                    case 0:
                    case 1:
                        return "4♦";  // 0-1 Key-Card (nadir)
                    case 2:
                        return "4♦";  // 2 Key-Card
                    case 3:
                        return "4♠";  // 3 Key-Card
                    case 4:
                        // 4 Key-Card → Dam sayısına göre
                        if (majörDamSayisi >= 2) return "5♦";  // 4 + 2 Q
                        if (majörDamSayisi == 1) return "5♣";  // 4 + 1 Q
                        return "4NT";  // 4 Key-Card (Dam yok)
                    case 5:
                        return "5♦";  // 5 Key-Card (nadir)
                    case 6:
                        return "5♦";  // 6 Key-Card (nadir)
                    default:
                        return "4♦";
                }
            }

            return "Pas";
        }
        /// <summary>
        /// Puppet'ın sonraki turları (ilk dizilerde eksik kalan basamaklar); bu durumlardan biri değilse null.
        /// Açıcı: 4♦'ya 4'lü majörünü seçer; cevapçının kontrol teklifine 4NT sorar, cevaba göre 5M / 6M;
        /// 4♣ kilit kart cevabından sonra ♥ teklifini düzeltir ya da pas geçer; sonuç tekliflerini pas geçer.
        /// Cevapçı: 3NT (fit yok) sonrası nicel 6NT / 4NT; 3♠ sorusuna 4♥ cevabında 12+ ile 4NT;
        /// 4♣ cevabından sonra iki kilit kart eksikse 4♥ / 5♥, değilse 6♥ (açıcı gerekirse maçaya çevirir).
        /// </summary>
        public static string DevamKarari(IhaleDurumu d)
        {
            if (d == null || d.AktifOyuncuEli == null || d.SonGercekTeklifSahibi != d.Partner) return null;
            var ben = d.KendiTeklifleri.Where(t => t != "Pas").ToList();
            var ortak = d.PartnerTeklifleri.Where(t => t != "Pas").ToList();
            var el = d.AktifOyuncuEli;
            string son = d.SonGercekTeklif;

            // açıcı
            if (ben.Count >= 2 && ben[0] == "2NT" && ortak.Count >= 2 && ortak[0] == "3♣")
            {
                bool dortluKupa = ElDegerlendirici.RenkUzunlugu(el, "Kupa") == 4;
                if (ben.Count == 2 && ben[1] == "3♦" && ortak.Count == 2 && son == "4♦") return dortluKupa ? "4♥" : "4♠";
                if (ben.Count == 3 && ben[1] == "3♦" && ortak[1] == "4♣")
                    return son == "4♥" || son == "5♥" || son == "6♥" ? (dortluKupa ? "Pas" : son[0] + "♠") : null;
                if (ben.Count == 3 && ben[1] == "3♦" && ben[2] == "3♠" && ortak.Count == 3 && (son == "4♣" || son == "4♦" || son == "4♥"))
                    return "4NT";
                if (ben.Count == 4 && ben[3] == "4NT" && son[0] == '5') return SlemKarari(d, el, "Maça");
                return son == "3NT" || son == "4♥" || son == "4♠" || son == "5♥" || son == "5♠"
                    || son == "6♥" || son == "6♠" || son == "6NT" ? "Pas" : null;
            }

            // cevapçı
            if (ben.Count < 2 || ben[0] != "3♣" || ortak.Count < 3 || ortak[0] != "2NT" || ortak[1] != "3♦") return null;
            if (ben.Count == 4) return son == "5♠" || son == "6♠" ? "Pas" : null;
            if (ben.Count != 2 || ortak.Count != 3) return null;
            int hp = NTA.HcpStd(d, el);
            if ((ben[1] == "3♥" || ben[1] == "3♠") && son == "3NT")
                return hp + NTA.Lo2(d.Anlasma) >= 32 ? "6NT" : hp + NTA.Hi2(d.Anlasma) >= 32 ? "4NT" : "Pas";
            if (ben[1] == "3♠" && son == "4♥") return hp >= 12 ? "4NT" : "Pas";
            if (ben[1] == "4♦" && (son == "4♥" || son == "4♠")) return "Pas";
            if (ben[1] == "4♣")
            {
                int ortakKk = son == "4♦" ? 2 : son == "4♠" ? 3 : son == "4NT" || son == "5♣" || son == "5♦" ? 4 : -1;
                if (ortakKk < 0) return null;
                int benimKk = ElDegerlendirici.AsSayisi(el) + (ElDegerlendirici.PapazVar(el, "Maça") ? 1 : 0) + (ElDegerlendirici.PapazVar(el, "Kupa") ? 1 : 0);
                if (6 - ortakKk - benimKk >= 2) return son == "4♦" ? "4♥" : "5♥";
                return "6♥";
            }
            return null;
        }

        /// <summary>Ben 2NT açtım, 3♣ sonrası majörde anlaşıldı, ortak 4NT sordu mu? (ya da açıcı kontrol teklifime 4NT dedi)</summary>
        private static bool KilitKartSorusuGeldi(IhaleDurumu d, out string koz)
        {
            koz = null;
            if (d.SonGercekTeklif != "4NT" || d.SonGercekTeklifSahibi != d.Partner) return false;
            var ben = d.KendiTeklifleri.Where(t => t != "Pas").ToList();
            var ortak = d.PartnerTeklifleri.Where(t => t != "Pas").ToList();
            if (ben.Count == 3 && ben[0] == "3♣" && ben[1] == "3♥" && ortak.Count == 4 && ortak[2] == "3♠") { koz = "Maça"; return true; }
            if (ben.Count < 2 || ben.Count > 3 || ben[0] != "2NT" || !ortak.Contains("3♣")) return false;
            if (ben.Count == 3 && (ben[1] != "3♦" || ortak.Contains("4♣"))) return false;
            koz = KozAdi(ben[ben.Count - 1]);
            return koz != null;
        }

        /// <summary>Ortak 2NT açtı, majörde anlaşıp ben 4NT sordum, cevap geldi mi?</summary>
        public static bool KilitKartCevabiGeldi(IhaleDurumu d, out string koz)
        {
            koz = null;
            if (d.SonGercekTeklifSahibi != d.Partner) return false;
            var ben = d.KendiTeklifleri.Where(t => t != "Pas").ToList();
            var ortak = d.PartnerTeklifleri.Where(t => t != "Pas").ToList();
            if (ben.Count < 2 || ben.Count > 3 || ben[0] != "3♣" || ben[ben.Count - 1] != "4NT") return false;
            if (ortak.Count != ben.Count + 1 || ortak[0] != "2NT") return false;
            string c = ortak[ortak.Count - 1];
            if (c != "5♣" && c != "5♦" && c != "5♥" && c != "5♠") return false;
            if (ben.Count == 3 && ortak[1] != "3♦") return false;
            koz = KozAdi(ortak[ortak.Count - 2]);
            return koz != null;
        }

        private static string KozAdi(string teklif)
        {
            return teklif == "3♥" || teklif == "4♥" ? "Kupa" : teklif == "3♠" || teklif == "4♠" ? "Maça" : null;
        }

        private static string KilitKartCevabi(IhaleDurumu d, List<Card> el, string koz)
        {
            int kk = ElDegerlendirici.KilitKartSayisi(el, koz);
            if (kk == 2 || kk == 5) return ElDegerlendirici.KizVar(el, koz) ? "5♠" : "5♥";
            bool b1430 = d.Anlasma == null || d.Anlasma.RKCB1430;
            bool birDort = kk == 1 || kk == 4;
            return birDort == b1430 ? "5♣" : "5♦";
        }

        /// <summary>İki veya daha çok kilit kart eksikse 5'te kal, aksi halde 6 (büyük slam bu dizide aranmaz).</summary>
        private static string SlemKarari(IhaleDurumu d, List<Card> el, string koz)
        {
            string cevap = d.SonGercekTeklif;
            bool b1430 = d.Anlasma == null || d.Anlasma.RKCB1430;
            int benim = ElDegerlendirici.KilitKartSayisi(el, koz);
            int[] secenek = cevap == "5♣" ? (b1430 ? new[] { 1, 4 } : new[] { 0, 3 })
                          : cevap == "5♦" ? (b1430 ? new[] { 0, 3 } : new[] { 1, 4 })
                          : new[] { 2, 5 };
            // 2NT açan güçlü el: toplam 5'i aşmayan en büyük seçenek
            int ortak = secenek.Where(s => s + benim <= 5).DefaultIfEmpty(secenek.Min()).Max();
            string sembol = koz == "Kupa" ? "♥" : "♠";
            if (5 - benim - ortak >= 2)
            {
                if (cevap == "5" + sembol) return "Pas";
                return cevap == "5♠" ? "6" + sembol : "5" + sembol;
            }
            return "6" + sembol;
        }
    }
}