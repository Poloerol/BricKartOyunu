using System;
using System.Collections.Generic;
using BricKartOyunu.Class;
using BricKartOyunu.Class.Bidding;
using BricKartOyunu.Class.Bidding.Conventions;

namespace BricKartOyunu.Tests
{
    /// <summary>
    /// Temel Mantık yedeğinin paylaştığı açıkları kapatan kuralların testleri (Motor Karnesi, 30.000 bord):
    ///  • 1x-1Y-2x (açıcının minimum tekrarı) sonrası cevapçı 12-13 HP ile Pas yerine 3NT (-310 IMP);
    ///  • 1M-1NT-3M (açıcının daveti) sonrası cevapçı 7+ HP ile 4M (-54 IMP);
    ///  • zayıf iki açılışına ortağın 3 seviyede minör müdahalesi sonrası 9+ HP ile 3NT / 5m (-352 IMP).
    /// Güney daima sıradaki oyuncudur; geçmiş Güney'in sağındaki oyuncuyla biter.
    /// </summary>
    public static class TestRunner_YedekAciklari
    {
        private static int _gecen, _kalan;
        private static Action<string> _yaz;

        public static int TumTestleriCalistir(Action<string> sonucEkle)
        {
            _gecen = 0; _kalan = 0; _yaz = sonucEkle;
            sonucEkle("════════════════════════════════════════");
            sonucEkle("  YEDEK AÇIKLARI TESTLERİ");
            sonucEkle("════════════════════════════════════════");
            // Cevapçı İkinci Tur: 1♦ (ortak) - 1♠ (ben) - 2♦ (ortak)
            U("YA1 1D-1S-2D 13hcp dengeli -> 3NT", new CevapciIkinciTur(), TestHelpers.ElOlustur("AQ874", "K98", "32", "KJ3"), "3NT", "1♦", "Pas", "1♠", "Pas", "2♦", "Pas");
            U("YA2 1D-1S-2D 12hcp dengeli -> 3NT", new CevapciIkinciTur(), TestHelpers.ElOlustur("AJ874", "K98", "32", "KJ3"), "3NT", "1♦", "Pas", "1♠", "Pas", "2♦", "Pas");
            U("YA3 1D-1S-2D 11hcp -> davet yok (Pas)", new CevapciIkinciTur(), TestHelpers.ElOlustur("AT874", "QJ98", "2", "A32"), null, "1♦", "Pas", "1♠", "Pas", "2♦", "Pas");
            U("YA4 1H-1S-2H 12hcp 3 kupa -> 3H (uyum önce)", new CevapciIkinciTur(), TestHelpers.ElOlustur("AJ874", "K98", "32", "KJ3"), "3♥", "1♥", "Pas", "1♠", "Pas", "2♥", "Pas");
            // Oyun Daveti Kabulü: 1♠ (ortak) - 1NT (ben, 6-9) - 3♠ (ortak, davet)
            U("YA5 1S-1NT-3S 8hcp -> 4S", new OyunDavetiKabul(), TestHelpers.ElOlustur("K72", "Q82", "J762", "Q53"), "4♠", "1♠", "Pas", "1NT", "Pas", "3♠", "Pas");
            U("YA6 1S-1NT-3S 6hcp -> Pas", new OyunDavetiKabul(), TestHelpers.ElOlustur("K72", "982", "J762", "Q53"), null, "1♠", "Pas", "1NT", "Pas", "3♠", "Pas");
            // Müdahale Oyun Cevabı: rakip 2♠, ortak 3♦, sağ rakip Pas
            U("YA7 (2S)-3D-P 13hcp ♠ durdurucu -> 3NT", new MudahaleOyunCevap(), TestHelpers.ElOlustur("AT98", "AJ84", "T82", "A5"), "3NT", "2♠", "3♦", "Pas");
            U("YA8 (2S)-3D-P 14hcp ♠ yok, 4 karo -> 5D", new MudahaleOyunCevap(), TestHelpers.ElOlustur("432", "AKJ4", "KJ82", "Q5"), "5♦", "2♠", "3♦", "Pas");
            U("YA9 (2S)-3D-P 5hcp -> Pas", new MudahaleOyunCevap(), TestHelpers.ElOlustur("T32", "J842", "Q82", "A54"), null, "2♠", "3♦", "Pas");
            U("YA10 (2H)-3C-P 10hcp ♥ durdurucu -> 3NT", new MudahaleOyunCevap(), TestHelpers.ElOlustur("J974", "KQJ2", "A632", "3"), "3NT", "2♥", "3♣", "Pas");
            // 3 seviye majör müdahalesi: (2♠) - 3♥ (ortak) - Pas
            U("YA11 (2S)-3H-P 9hcp 3 kupa -> 4H", new MudahaleOyunCevap(), TestHelpers.ElOlustur("T32", "KJ4", "Q852", "A94"), "4♥", "2♠", "3♥", "Pas");
            U("YA12 (2S)-3H-P 9hcp 2 kupa -> Pas", new MudahaleOyunCevap(), TestHelpers.ElOlustur("T32", "K4", "QJ852", "A94"), null, "2♠", "3♥", "Pas");
            // Zayıf ikiye takeout kontra: (2♥) - Dbl (ben) - Pas - 3♣ (ortak) - Pas
            U("YA13 (2H)-X-P-3C-P 17hcp ♥ durdurucu -> 3NT", new MudahaleOyunCevap(), TestHelpers.ElOlustur("AQ98", "KJ4", "AT7", "K82"), "3NT", "2♥", "Dbl", "Pas", "3♣", "Pas");
            U("YA14 (2H)-X-P-3C-P 17hcp ♥ yok -> uygun değil", new MudahaleOyunCevap(), TestHelpers.ElOlustur("AQJ8", "432", "AKT", "K82"), null, "2♥", "Dbl", "Pas", "3♣", "Pas");
            // Açıcı 1NT sonrası: 1♦ - 1NT (ortak) - Pas
            U("YA15 1D-1NT 20hcp dengeli -> 3NT", new AciciBirNTSonrasi(), TestHelpers.ElOlustur("AQ4", "KJ5", "AKJ3", "Q82"), "3NT", "1♦", "Pas", "1NT", "Pas");
            U("YA16 1D-1NT 14hcp -> Pas", new AciciBirNTSonrasi(), TestHelpers.ElOlustur("KQ4", "J95", "AQJ32", "82"), null, "1♦", "Pas", "1NT", "Pas");
            // 4NT'ye standart RKCB 1430 cevabı: void kilit kart sayılmaz, cevabı değiştirmez (1♠-2♣-2♥-3♠-4♣-4NT, Güney sinekte void)
            M("YA17 4NT'ye 1 kilit kart (♠A) + ♣ void -> 5♣ (1430: 1/4)", TestHelpers.ElOlustur("A8765", "KQT87", "QJ2", ""), "5♣", "1♠", "Pas", "2♣", "Pas", "2♥", "Pas", "3♠", "Pas", "4♣", "Pas", "4NT", "Pas");
            M("YA18 4NT'ye 2 kilit kart (♠A, ♠K; ♠Q yok) + ♣ void -> 5♥", TestHelpers.ElOlustur("AK765", "KQT87", "QJ2", ""), "5♥", "1♠", "Pas", "2♣", "Pas", "2♥", "Pas", "3♠", "Pas", "4♣", "Pas", "4NT", "Pas");
            M("YA19 4NT'ye 3 kilit kart (♠A, ♠K, ♥A) + ♣ void -> 5♦ (1430: 0/3)", TestHelpers.ElOlustur("AK765", "AQT87", "QJ2", ""), "5♦", "1♠", "Pas", "2♣", "Pas", "2♥", "Pas", "3♠", "Pas", "4♣", "Pas", "4NT", "Pas");
            // Stayman devamı: majör fiti yoksa 17+ HP ile 3NT yerine 6NT (1NT 15-17 ile birleşik şlem bölgesi)
            M("YA21 1NT-2♣-2♥, 18 HP kupa fiti yok -> 6NT", TestHelpers.ElOlustur("A973", "AK9", "K843", "A7"), "6NT", "1NT", "Pas", "2♣", "Pas", "2♥", "Pas");
            M("YA22 1NT-2♣-2♥, 17 HP kupa fiti yok -> 6NT", TestHelpers.ElOlustur("A973", "AK9", "K843", "K7"), "6NT", "1NT", "Pas", "2♣", "Pas", "2♥", "Pas");
            M("YA23 1NT-2♣-2♥, 16 HP kupa fiti yok -> 3NT", TestHelpers.ElOlustur("A973", "AK9", "K843", "Q7"), "3NT", "1NT", "Pas", "2♣", "Pas", "2♥", "Pas");
            // Ortak 2NT (18-19) dedi, fit minörde ama el dengeli: 6♦ yerine 6NT (aynı löve, daha çok puan)
            M("YA24 1♦-1♥-2NT, 17 HP dengeli karo fiti -> 6NT (6♦ değil)", TestHelpers.ElOlustur("K2", "QJT3", "AQJT", "KJ6"), "6NT", "1♦", "Pas", "1♥", "Pas", "2NT", "Pas");
            // 2NT açılışına uzun majörlü cevaplar (açıcıda her renkte en az 2 kart): 5'li = doğal 3M, 6+ = fit (slam değerinde 6M)
            M("YA25 2NT-?, 5'li kupa 8 HP -> 3♦ (Jacoby transfer)", TestHelpers.ElOlustur("2", "AKQ96", "J87", "KJ76"), "3♦", "2NT", "Pas");
            M("YA26 2NT-?, 7'li kupa 14 HP -> 6♥ (fit bulundu, slam)", TestHelpers.ElOlustur("", "AKQ9632", "J8", "KJ76"), "6♥", "2NT", "Pas");
            M("YA27 2NT-3♦ (transfer), açıcı 3♥ ile kabul eder", TestHelpers.ElOlustur("A82", "K32", "J87", "KJ76"), "3♥", "Pas", "Pas", "2NT", "Pas", "3♦", "Pas");
            M("YA28 2NT-3♦-3♥, 5'li kupa 8 HP -> 3NT (açıcı seçer)", TestHelpers.ElOlustur("2", "AKQ96", "J87", "KJ76"), "3NT", "2NT", "Pas", "3♦", "Pas", "3♥", "Pas");
            M("YA29 2NT-3♦-3♥-3NT, açıcıda 3 kupa -> 4♥", TestHelpers.ElOlustur("A82", "K32", "J87", "KJ76"), "4♥", "Pas", "Pas", "2NT", "Pas", "3♦", "Pas", "3♥", "Pas", "3NT", "Pas");
            M("YA49 2NT-3♥ (maça transferi), açıcı 3♠ ile kabul eder", TestHelpers.ElOlustur("A82", "A32", "J87", "KJ76"), "3♠", "Pas", "Pas", "2NT", "Pas", "3♥", "Pas");
            M("YA50 2NT-3♦-3♥-3NT, açıcıda 2 kupa -> Pas", TestHelpers.ElOlustur("A82", "K3", "J872", "KJ76"), "Pas", "Pas", "Pas", "2NT", "Pas", "3♦", "Pas", "3♥", "Pas", "3NT", "Pas");
            // 2♣-2♦-2NT (açıcı dengeli 23+, oyuna kadar zorlayıcı): 5'li majör = doğal 3M, 6+ majör = oyun (4M) ya da 9+ HP ile 6M
            M("YA30 2♣-2♦-2NT, 5'li kupa -> 3♥", TestHelpers.ElOlustur("J8", "QJ974", "832", "J76"), "3♥", "2♣", "Pas", "2♦", "Pas", "2NT", "Pas");
            M("YA31 2♣-2♦-2NT, 7'li kupa 3 HP -> 4♥ (fit bulundu, oyun)", TestHelpers.ElOlustur("J87", "QJ9742", "32", "J7"), "4♥", "2♣", "Pas", "2♦", "Pas", "2NT", "Pas");
            M("YA32 2♣-2♦-2NT-3♥, açıcıda 3 kupa -> 4♥", TestHelpers.ElOlustur("AK3", "KQ2", "AQ4", "QJ52"), "4♥", "2♣", "Pas", "2♦", "Pas", "2NT", "Pas", "3♥", "Pas");
            // 2♣-2♦ sonrası açıcının tekrarı: 2M = 5+ majör + 23+ (dengesiz), 3M = 17-22 HP uzun majör, dengeli = 2NT
            M("YA33 2♣-2♦, 25 HP 5-4-3-1 5♠ -> 2♠", TestHelpers.ElOlustur("AKQ95", "AKQ4", "AK3", "6"), "2♠", "2♣", "Pas", "2♦", "Pas");
            M("YA34 2♣-2♦, 25 HP 5-4-3-1 5♥ -> 2♥", TestHelpers.ElOlustur("6", "AKQ95", "AK3", "AKQ4"), "2♥", "2♣", "Pas", "2♦", "Pas");
            M("YA35 2♣-2♦, 17 HP 6♠ (AKQJ96) -> 3♠", TestHelpers.ElOlustur("AKQJ96", "3", "K42", "A76"), "3♠", "2♣", "Pas", "2♦", "Pas");
            M("YA36 2♣-2♦, 24 HP 5-3-3-2 5♠ dengeli -> 2NT", TestHelpers.ElOlustur("AKQ95", "AKJ", "Q43", "KQ"), "2NT", "2♣", "Pas", "2♦", "Pas");
            // 2♣ istisnası: 18-21 HP + 6+ kartlık sağlam majör (A/K/Q'dan ikisi) + en çok 4 kayıp
            M("YA115 19 HP, 6'lı sağlam maça, 4 kayıp -> 2♣", TestHelpers.ElOlustur("AKQJ96", "3", "KQ2", "A76"), "2♣");
            M("YA116 18 HP, 6'lı sağlam kupa, 4 kayıp -> 2♣", TestHelpers.ElOlustur("A7", "AKQT96", "KQ3", "92"), "2♣");
            M("YA117 17 HP (sınırın altı) -> 1♠", TestHelpers.ElOlustur("AKQJ96", "3", "K42", "A76"), "1♠");
            M("YA118 20 HP ama 5 kayıp -> 1♠", TestHelpers.ElOlustur("AKJ965", "KJ3", "KJ4", "A"), "1♠");
            M("YA119 20 HP, 6'lı majörde yalnız As (sağlam değil) -> 1♠", TestHelpers.ElOlustur("AJT965", "AKQ", "AQ2", "4"), "1♠");
            M("YA120 19 HP, 5'li majör (6'dan kısa) -> 1♠", TestHelpers.ElOlustur("AKQJ9", "AKQ", "5432", "4"), "1♠");
            M("YA121 18 HP, uzun renk minör -> 1♣", TestHelpers.ElOlustur("A7", "3", "KQ2", "AKQ9765"), "1♣");
            M("YA122 2♣-2♦, 19 HP istisna eli -> 3♠", TestHelpers.ElOlustur("AKQJ96", "3", "KQ2", "A76"), "3♠", "2♣", "Pas", "2♦", "Pas");
            // 1♣/1♦ + sıçramalı yeni renk (18+ HP) sonrası açıcı: BB akış şeması "Rebid after jump shift"
            M("YA37 1♣-2♠, 19 HP oynanmamış 4'lü karo -> 3♦ (3NT değil)", TestHelpers.ElOlustur("KJ", "K", "QJ83", "AKQT43"), "3♦", "1♣", "Pas", "2♠", "Pas");
            M("YA38 1♣-2♠, 3 maça destek -> 3♠", TestHelpers.ElOlustur("KJ4", "K", "QJ8", "AKQT43"), "3♠", "1♣", "Pas", "2♠", "Pas");
            M("YA39 1♣-2♠, destek yok, 4'lü renk yok, 6'lı sinek -> 3♣", TestHelpers.ElOlustur("K2", "Q3", "J32", "AKQ943"), "3♣", "1♣", "Pas", "2♠", "Pas");
            // Rakibin zayıf iki açılışına ortağın 2NT müdahalesi sonrası doğal cevap
            M("YA40 (2♦)-2NT-(Pas), 13 HP dengeli -> 3NT", TestHelpers.ElOlustur("KQ85", "AQ4", "873", "Q94"), "3NT", "Pas", "2♦", "2NT", "Pas");
            M("YA41 (2♦)-2NT-(Pas), 11 HP 6'lı maça -> 4♠", TestHelpers.ElOlustur("KJT984", "AT962", "K", "5"), "4♠", "Pas", "2♦", "2NT", "Pas");
            M("YA42 (2♥)-2NT-(Pas), 5 HP dengeli -> Pas", TestHelpers.ElOlustur("9852", "Q94", "K862", "Q9"), "Pas", "Pas", "2♥", "2NT", "Pas");
            M("YA43 (2♠)-2NT-(Pas), 19 HP dengeli -> 6NT", TestHelpers.ElOlustur("A5", "AKQ4", "KJ86", "KQ4"), "6NT", "Pas", "2♠", "2NT", "Pas");
            // Negatif kontradan sonra rakip müdahale rengini yükseltince açıcı, kontranın gösterdiği majöre fit varsa onu söyler
            M("YA44 1♦-(1♠)-Kontra-(2♠), 19 HP 4'lü kupa -> 4♥", TestHelpers.ElOlustur("QJT", "AKQT", "AKT8", "32"), "4♥", "1♦", "1♠", "Dbl", "2♠");
            M("YA45 1♦-(1♠)-Kontra-(2♠), 13 HP 4'lü kupa -> 3♥", TestHelpers.ElOlustur("QJ5", "KT74", "AKT82", "3"), "3♥", "1♦", "1♠", "Dbl", "2♠");
            // 1m-(Pas)-1M-(1NT): açıcı 6+ kartlı rengini tekrarlar; 7'li renk ve 14+ HP ile 3 seviyede davet (Pas felaketti)
            M("YA51 1♣-Pas-1♥-(1NT), 14 HP 7'li sinek -> 3♣", TestHelpers.ElOlustur("T3", "A4", "A7", "KQJ9875"), "3♣", "1♣", "Pas", "1♥", "1NT");
            M("YA52 1♣-Pas-1♥-(1NT), 13 HP 6'lı sinek -> 2♣", TestHelpers.ElOlustur("T3", "K4", "A73", "KQJ985"), "2♣", "1♣", "Pas", "1♥", "1NT");
            // Daha önce pas geçmiş cevapçı da ortağın 2NT açılışına Puppet Stayman (3♣) ile devam eder (KendiTeklifleri Pas'ı da sayıyordu)
            M("YA46 Pas-Pas-2NT-Pas, 4'lü maça 7 HP -> 3♣ (Puppet)", TestHelpers.ElOlustur("AJ84", "96", "653", "Q965"), "3♣", "Pas", "Pas", "2NT", "Pas");
            // Ortağın 1NT müdahalesine (rakip 1♠ açtı) Jacoby transfer: 5'li kupa → 2♦, müdahaleci 2♥ ile tamamlar
            M("YA47 (1♠)-1NT-(Pas), 5'li kupa 4 HP -> 2♦ transfer", TestHelpers.ElOlustur("942", "A9852", "843", "75"), "2♦", "Pas", "1♠", "1NT", "Pas");
            M("YA48 (1♠)-1NT-(Pas)-2♦: müdahaleci 2♥ ile tamamlar", TestHelpers.ElOlustur("AQT", "QJ7", "T965", "KQJ"), "2♥", "Pas", "Pas", "Pas", "1♠", "1NT", "Pas", "2♦", "Pas");
            // Ortağın 1NT müdahalesine Stayman (2♣): 4'lü majör, 9 HP; müdahaleci 4'lü majörünü söyler; uyumda 3M/4M
            M("YA53 (1♦)-1NT-(Pas), 4'lü maça 8 HP -> 2♣ Stayman", TestHelpers.ElOlustur("KJ84", "962", "A53", "654"), "2♣", "Pas", "1♦", "1NT", "Pas");
            M("YA54 (1♦)-1NT-(Pas)-2♣: 4'lü kupa -> 2♥", TestHelpers.ElOlustur("AQT", "KJ72", "KQ5", "J96"), "2♥", "Pas", "Pas", "Pas", "1♦", "1NT", "Pas", "2♣", "Pas");
            M("YA55 (1♦)-1NT-(Pas)-2♣-2♠: 4'lü maça 11 HP -> 4♠", TestHelpers.ElOlustur("KJ84", "962", "A53", "KQ4"), "4♠", "Pas", "1♦", "1NT", "Pas", "2♣", "Pas", "2♠", "Pas");
            // 1♠-1NT-2♥ sonrası cevapçı: ♥'da 1 kart, ♠'da 2 kart → 2♠ (ilk renge tercih; Pas 4-1 uyumda kalmaktı)
            M("YA57 1♠-1NT-2♥, ♥ tek ♠ çift, 6♣ 9 HP -> 2♠ (tercih)", TestHelpers.ElOlustur("T5", "T", "Q976", "AQJT32"), "2♠", "Pas", "1♠", "Pas", "1NT", "Pas", "2♥", "Pas");
            M("YA58 1♠-1NT-2♥, 3 kupa -> Pas (uyum)", TestHelpers.ElOlustur("T5", "QT7", "Q97", "AQJ32"), "Pas", "Pas", "1♠", "Pas", "1NT", "Pas", "2♥", "Pas");
            M("YA59 1♥-1♠ sonrası açıcı 5-5 (♥+♦) -> 2♦ (Forcing NT cevapçı bloğuna düşmez)", TestHelpers.ElOlustur("76", "Q10965", "AKJ107", "Q"), "2♦", "1♥", "Pas", "1♠", "Pas");
            M("YA60 1♥-2♥-2♠(deneme)-3♥ (yardım yok) -> açıcı Pas (4♥ değil)", TestHelpers.ElOlustur("T86", "AQJ97", "AQ", "A42"), "Pas", "1♥", "Pas", "2♥", "Pas", "2♠", "Pas", "3♥", "Pas");
            {   // YA61: New Minor Forcing açıkken 1♣-1♠-1NT-2♦-2♥ sonrası 5♠ 11 HP cevapçı davet eder (2NT), oyuna (3NT) atlamaz
                var an61 = OrtaklikAnlasmasi.Varsayilan(); an61.NewMinorForcing = true;
                var du61 = TestHelpers.DurumOlustur(TestHelpers.ElOlustur("KQJ107", "J52", "KJ9", "83"), Player.Guney, "1♣", "Pas", "1♠", "Pas", "1NT", "Pas", "2♦", "Pas", "2♥", "Pas");
                string r61 = new IhaleMotoru(an61).TeklifVer(du61);
                bool g61 = r61 == "2NT";
                if (g61) _gecen++; else _kalan++;
                _yaz((g61 ? "✅ " : "❌ ") + "YA61 NMF 1♣-1♠-1NT-2♦-2♥ sonrası 5♠ 11 HP -> 2NT (davet) → " + (r61 ?? "(null)") + (g61 ? "" : "   [beklenen: 2NT]"));
            }
            {   // YA62: Sandwich 1NT açıkken (1♣)-Pas-(1♠)-1NT ortağın aralığı 8-15 HP (doğal 1NT müdahalesi 15-18 değil)
                var an62 = OrtaklikAnlasmasi.Varsayilan(); an62.Sandwich1NT = true;
                var du62 = TestHelpers.DurumOlustur(TestHelpers.ElOlustur("K107", "Q1082", "J92", "853"), Player.Guney, "Pas", "Pas", "1♣", "Pas", "1♠", "1NT", "3♠");
                du62.Anlasma = an62;
                var ar62 = IhaleKoruma.PartnerAraligi(du62);
                bool g62 = ar62.Min == 8 && ar62.Max == 15;
                if (g62) _gecen++; else _kalan++;
                _yaz((g62 ? "✅ " : "❌ ") + "YA62 Sandwich 1NT ortağın aralığı 8-15 HP → " + ar62.Min + "-" + ar62.Max + (g62 ? "" : "   [beklenen: 8-15]"));
            }
            M("YA63 1♣-Dbl-(2♣): 9 HP 4♠ AKJ9 -> 2♠ (rekabette takeout kontraya cevap, Pas değil)", TestHelpers.ElOlustur("AKJ9", "653", "J654", "42"), "2♠", "1♣", "Dbl", "2♣");
            M("YA64 Açılış: 21 HP ♥KQJ10973 (7 kart, 3 büyük onör) -> 4♥ (1♥ ortağın Pas'ıyla oyunu kaçırır)", TestHelpers.ElOlustur("AJ", "KQJ10973", "K10", "AK"), "4♥");
            // Cevapçıda iki 4'lü majör: önce ucuz renk (1♥); 5-5'te önce pahalı (1♠)
            M("YA65 1♦-?, 12 HP ♠9642 ♥KJ54 4-4 majör -> 1♥", TestHelpers.ElOlustur("9642", "KJ54", "K", "KQ43"), "1♥", "Pas", "1♦", "Pas");
            M("YA66 1♦-?, 12 HP ♠KJ642 ♥Q9754 5-5 majör -> 1♠", TestHelpers.ElOlustur("KJ642", "Q9754", "K", "43"), "1♠", "Pas", "1♦", "Pas");
            // Reverse sonrası 9+ HP cevap: 3 kart destekle (4-3 fit) reverse rengini söyle; fit yok ve durdurucular tamsa 3NT
            M("YA67 1♦-1♥-2♠-?, 11 HP ♠Q62 ♥J953 (3 kart maça desteği) -> 3♠", TestHelpers.ElOlustur("Q62", "J953", "KQ7", "QJ5"), "3♠", "Pas", "1♦", "Pas", "1♥", "Pas", "2♠", "Pas");
            M("YA68 1♣-1♥-2♠-?, 10 HP ♠32 ♥KJ843 fit yok, durdurucular tam -> 3NT", TestHelpers.ElOlustur("32", "KJ843", "K64", "QJ5"), "3NT", "Pas", "1♣", "Pas", "1♥", "Pas", "2♠", "Pas");
            M("YA69 1♦-2♣ (2/1): dengeli 5 karo, majörler tutuk, 14 HP -> 2NT", TestHelpers.ElOlustur("A98", "KQ7", "AJT54", "T5"), "2NT", "1♦", "Pas", "2♣", "Pas");
            M("YA70 1♦-2♣ (2/1): dengeli 5 karo, bir majör tutuksuz -> 2♦", TestHelpers.ElOlustur("AK8", "973", "AJT54", "Q5"), "2♦", "1♦", "Pas", "2♣", "Pas");
            M("YA71 2♥ açılışına uyumsuz 13 HP, 4'lü maça, 5'li renk yok -> Pas", TestHelpers.ElOlustur("KJ84", "3", "AT64", "QJ72"), "Pas", "2♥", "Pas");
            M("YA72 2♥ açılışına 13 HP tek kupa, 4'lü maça, 5'li karo -> Pas (2♠ değil)", TestHelpers.ElOlustur("KJ84", "3", "AQT64", "QJ7"), "Pas", "2♥", "Pas");
            M("YA73 pas geçmiş el: P-P-1♣-(1♥)-?, 9 HP 4'lü maça -> Dbl (negatif kontr)", TestHelpers.ElOlustur("K842", "J983", "", "KQT85"), "Dbl", "Pas", "Pas", "1♣", "1♥");
            M("YA75 pas geçmiş el: P-P-1♣-(1♥)-?, 9 HP 3 maça, 5'li sinek, tek karo -> 3♣", TestHelpers.ElOlustur("K42", "J983", "8", "KQT85"), "3♣", "Pas", "Pas", "1♣", "1♥");
            M("YA74 1♣-(1♥)-P-P, açıcı 14 HP 6'lı sinek, 2 kupa -> 2♣ (yeniden açış)", TestHelpers.ElOlustur("J", "Q4", "AQ52", "AJ7632"), "2♣", "1♣", "1♥", "Pas", "Pas");
            M("YA76 1♦-(1♠)-Dbl-P: açıcı 4 küçük maçayla ceza pası vermez -> teklif (2♦)", TestHelpers.ElOlustur("Q762", "T83", "AQ853", "A"), "2♦", "Pas", "Pas", "1♦", "1♠", "Dbl", "Pas");
            M("YA77 Bord 56: 1♣-(1♥), dengeli, kupa tutuk -> 5♣ değil 3NT", TestHelpers.ElOlustur("Q74", "KJ8", "J2", "KQT54"), "3NT", "1♣", "1♥");
            M("YA78 Bord 93: 2♣-2♦-3NT, 5 kupa -> 4♥", TestHelpers.ElOlustur("QT5", "T7643", "T", "9832"), "4♥", "2♣", "Pas", "2♦", "Pas", "3NT", "Pas");
            M("YA79 Bord 120: 2NT, 6 maça, Texas kapalı -> transfer 3♥", TestHelpers.ElOlustur("J96542", "J97", "KJT9", ""), "3♥", "Pas", "Pas", "2NT", "Pas");
            M("YA80 1♣-(2♦)-Dbl-2♥: negatif kontracı 9 HP -> Pas (4♥ değil)", TestHelpers.ElOlustur("AK76", "QT85", "T7", "T54"), "Pas", "1♣", "2♦", "Dbl", "Pas", "2♥", "Pas");
            M("YA81 aynı dizi, 11 puan -> davet 3♥", TestHelpers.ElOlustur("AK76", "QJ85", "T7", "T54"), "3♥", "1♣", "2♦", "Dbl", "Pas", "2♥", "Pas");
            M("YA82 aynı dizi, 13+ puan -> 4♥", TestHelpers.ElOlustur("AK76", "KJ85", "T7", "Q54"), "4♥", "1♣", "2♦", "Dbl", "Pas", "2♥", "Pas");
            M("YA83 (2♦)-Dbl sonrası açıcı 17 HP, 4 kupa -> 3♥ sıçrama", TestHelpers.ElOlustur("Q2", "AK43", "A4", "KJ872"), "3♥", "1♣", "2♦", "Dbl", "Pas");
            M("YA84 Bord 8: pas geçmiş el, 3 maça + 5 kupa -> 2♥ (4♠ değil)", TestHelpers.ElOlustur("K65", "AQ862", "65", "QT6"), "2♥", "Pas", "Pas", "Pas", "1♠", "Pas");
            M("YA85 Bord 8: açıcı 4 kupa, sinek yok -> 4♥", TestHelpers.ElOlustur("Q8432", "KJ93", "AK83", ""), "4♥", "Pas", "Pas", "Pas", "1♠", "Pas", "2♥", "Pas");
            M("YA86 pas geçmiş 2♥, açıcı düz minimum 4 kupa -> 3♥", TestHelpers.ElOlustur("AQ842", "KJ93", "Q8", "74"), "3♥", "Pas", "Pas", "Pas", "1♠", "Pas", "2♥", "Pas");
            M("YA87 pas geçmiş 2♥ - 3♥ sonrası 11 HP -> 4♥", TestHelpers.ElOlustur("K65", "AQ862", "65", "QT6"), "4♥", "Pas", "Pas", "Pas", "1♠", "Pas", "2♥", "Pas", "3♥", "Pas");
            M("YA88 Bord 575: 1NT-(2♣)-3♠, 2 maça -> 3NT (Pas yok)", TestHelpers.ElOlustur("K4", "AT4", "AKJ93", "J65"), "3NT", "1NT", "2♣", "3♠", "Pas");
            M("YA89 aynı dizi, 3 maça -> 4♠", TestHelpers.ElOlustur("K42", "AT4", "AKJ9", "J65"), "4♠", "1NT", "2♣", "3♠", "Pas");
            M("YA90 Bord 32: 7'li sağlam kupa 17 HP -> 4♥", TestHelpers.ElOlustur("A8", "AKQJT85", "94", "K9"), "4♥", "1♥", "Pas", "1♠", "2♣");
            M("YA91 Bord 46: 1NT transferi sonrası 5 kupa, tekil sinek -> 3NT (açıcı seçer)", TestHelpers.ElOlustur("J62", "KQT76", "KJ75", "4"), "3NT", "1NT", "Pas", "2♦", "Pas", "2♥", "Pas");
            {   // YA92: Sandwich 1NT diyen, ortağın seçtiği rengi yükseltmez
                var an92 = OrtaklikAnlasmasi.Varsayilan(); an92.Sandwich1NT = true;
                var du92 = TestHelpers.DurumOlustur(TestHelpers.ElOlustur("", "KQ5432", "A983", "KT5"), Player.Guney, "1♣", "Pas", "1♠", "1NT", "Pas", "2♦", "Pas");
                du92.Anlasma = an92;
                string r92 = new IhaleMotoru(an92).TeklifVer(du92);
                bool g92 = r92 == "Pas";
                if (g92) _gecen++; else _kalan++;
                _yaz((g92 ? "✅ " : "❌ ") + "YA92 Sandwich 1NT - ortağın 2♦ seçimi -> Pas → " + (r92 ?? "(null)") + (g92 ? "" : "   [beklenen: Pas]"));
            }
            M("YA93 Bord 3: 7'li maça, rakip 1NT-2♦ araya girdi -> 2♠", TestHelpers.ElOlustur("AKT9652", "98", "KT7", "J"), "2♠", "1♣", "Pas", "1♠", "1NT", "Pas", "2♦");
            M("YA94 Bord 1: 1♠ araya girdim, ortak 2♠ -> Pas (12 HP ile 4♠ yok)", TestHelpers.ElOlustur("AKQ76", "T862", "Q", "J95"), "Pas", "1♣", "1♠", "Pas", "2♠", "Pas");
            M("YA96 Bord 9: 6-6 minör, 1♦-(Dbl)-1♥ sonrası 3♣ (2♦ değil)", TestHelpers.ElOlustur("2", "", "AKT832", "AKT763"), "3♣", "1♦", "Dbl", "1♥", "Pas");
            M("YA97 Bord 9: 3♣ sıçraması, iki minörde eşit uyum ve 7 HP -> açılan renk 5♦", TestHelpers.ElOlustur("A65", "JT84", "J94", "J92"), "5♦", "1♦", "Dbl", "1♥", "Pas", "3♣", "Pas");
            M("YA98 Michaels 20 HP 3 kaybeden: (1♥)-2♥-2♠ sonrası 3♣ (4♠ değil)", TestHelpers.ElOlustur("AKQ73", "A", "A", "QJT974"), "3♣", "1♥", "2♥", "Pas", "2♠", "Pas");
            M("YA99 3♣'ye 4 maça + ♣K ile 4♣", TestHelpers.ElOlustur("9852", "8732", "T92", "K3"), "4♣", "1♥", "2♥", "Pas", "2♠", "Pas", "3♣", "Pas");
            M("YA100 4♣ sonrası 4 anahtar kartla 6♠", TestHelpers.ElOlustur("AKQ73", "A", "A", "QJT974"), "6♠", "1♥", "2♥", "Pas", "2♠", "Pas", "3♣", "Pas", "4♣", "Pas");
            M("YA104 Bord 15: ortağın 2♥ müdahalesine 12 HP düz el, 3'lü kupa -> 3♥ davet (4♥ değil)", TestHelpers.ElOlustur("AQ94", "Q98", "J10", "K743"), "3♥", "Pas", "1♠", "2♥", "Pas");
            M("YA105 Bord 8: kontra yaptım, ortak 3♥ dedi, kupada tekliyim, 6'lı karo 18 HP -> 3NT değil 4♦", TestHelpers.ElOlustur("A2", "10", "AJ9765", "AKQ2"), "4♦", "Pas", "1♦", "1♠", "Pas", "2♠", "Dbl", "Pas", "3♥", "Pas");
            U("YA106 Bord 10: 1NT-(2♣)-Pas-2♦-Pas-(2♥), kupada tekli, 5'li maça -> 2♠ düzeltme", new Cappelletti(), TestHelpers.ElOlustur("QJ983", "7", "743", "Q652"), "2♠", "1NT", "Pas", "Pas", "2♣", "Pas", "2♦", "Pas", "2♥", "Pas");
            U("YA107 aynı ama kupada 3 kart -> düzeltme yok (Pas)", new Cappelletti(), TestHelpers.ElOlustur("QJ98", "743", "7", "Q6532"), null, "1NT", "Pas", "Pas", "2♣", "Pas", "2♦", "Pas", "2♥", "Pas");
            M("YA108 Bord 14: 1♦-(1♥)-1♠, tekli maça 4-4-4-1 14 HP -> 1NT (2♦ değil)", TestHelpers.ElOlustur("Q", "KT73", "K765", "AQ43"), "1NT", "1♦", "1♥", "1♠", "Pas");
            M("YA109 aynı el, rakip susarken 1♦-1♠ -> 1NT (2♥ reverse değil)", TestHelpers.ElOlustur("Q", "KT73", "K765", "AQ43"), "1NT", "1♦", "Pas", "1♠", "Pas");
            U("YA110 Bord 16: 1♥-1♠-1NT sonrası KQJ'li 6'lı maça, tekli kupa 9 HP -> 3♠ davet", new TemelMantik(), TestHelpers.ElOlustur("KQJ965", "4", "54", "K532"), "3♠", "Pas", "Pas", "1♥", "Pas", "1♠", "Pas", "1NT", "Pas");
            M("YA111 3♠ davetini A8 ve 13 HP ile açıcı kabul eder -> 4♠", TestHelpers.ElOlustur("A8", "QJ763", "A108", "Q109"), "4♠", "Pas", "Pas", "1♥", "Pas", "1♠", "Pas", "1NT", "Pas", "3♠", "Pas");
            M("YA112 1♣-2♥-3♥-4♠ Kickback: koz açılış rengi değil, 3 kilit kart -> 5♣ (Pas değil)", TestHelpers.ElOlustur("53", "AK97", "A9", "Q9765"), "5♣", "Pas", "1♣", "Pas", "2♥", "Pas", "3♥", "Pas", "4♠", "Pas");
            M("YA113 soran 5♣'i okur: tek kilit kart eksik, güç yeterli -> 6♥", TestHelpers.ElOlustur("AQ", "T862", "KQJ6", "AK8"), "6♥", "1♣", "Pas", "2♥", "Pas", "3♥", "Pas", "4♠", "Pas", "5♣", "Pas");
            M("YA114 2NT açışına 4 HP ve 5'li karo -> 3NT (Pas değil)", TestHelpers.ElOlustur("43", "93", "K8643", "JT42"), "3NT", "Pas", "2NT", "Pas");
            {   // YA123-124: 2NT 20-22 profili, 2♣ Güçlü kapalı
                var an123 = OrtaklikAnlasmasi.Varsayilan(); an123.NT2Range = 6; an123.IkiliSinekGuclu = false;
                Action<string, List<Card>, string[], string> dene = (ad, el, gec, bek) =>
                {
                    var sonuc = new IhaleMotoru(an123).TeklifVer(TestHelpers.DurumOlustur(el, Player.Guney, gec));
                    if (sonuc == bek) _gecen++; else _kalan++;
                    _yaz((sonuc == bek ? "✅ " : "❌ ") + ad + " → " + sonuc + (sonuc == bek ? "" : "   [beklenen: " + bek + "]"));
                };
                dene("YA123 22 HP dengesiz el 2♣ açmaz (23+) -> 1♦", TestHelpers.ElOlustur("AKT5", "K", "AKQ8", "KT93"), new[] { "Pas", "Pas", "Pas" }, "1♦");
                dene("YA124 ortağın 2♣ açışına röle -> 2♦ (2NT değil)", TestHelpers.ElOlustur("J72", "A42", "J72", "A875"), new[] { "Pas", "Pas", "2♣", "Pas" }, "2♦");
            }
            M("YA125 Puppet 2NT-3♣-3♥, 11 HP + 4'lü kupa + dubl -> 4NT (4♥ değil)", TestHelpers.ElOlustur("84", "A643", "QT2", "KQ95"), "4NT", "Pas", "Pas", "2NT", "Pas", "3♣", "Pas", "3♥", "Pas");
            M("YA126 2NT açan 4NT'ye kilit kartla cevap verir -> 5♣ (Pas değil)", TestHelpers.ElOlustur("AJ7", "KQJT95", "AK", "A7"), "5♣", "Pas", "Pas", "2NT", "Pas", "3♣", "Pas", "3♥", "Pas", "4NT", "Pas");
            M("YA127 soran 5♣ cevabıyla 6♥", TestHelpers.ElOlustur("84", "A643", "QT2", "KQ95"), "6♥", "Pas", "Pas", "2NT", "Pas", "3♣", "Pas", "3♥", "Pas", "4NT", "Pas", "5♣", "Pas");
            M("YA128 1♠-Pas-2♠-Kontr-3♥: 6-6 kupa/karo, maça şikan 17 HP -> 6♥ (Pas değil)", TestHelpers.ElOlustur("", "AKT983", "AKQJ43", "3"), "6♥", "1♠", "Pas", "2♠", "Dbl", "Pas", "3♥", "Pas");
            M("YA129 1♣-2♣-2NT: 6'lı sinek, tekli yok, 14 HP -> 3NT (5♣ değil)", TestHelpers.ElOlustur("QJ", "A8", "QT7", "KQT985"), "3NT", "1♣", "Pas", "2♣", "Pas", "2NT", "Pas");
            M("YA130 1♦-1♥-2♦: cevapçı 10 HP -> 2NT davet (Pas değil)", TestHelpers.ElOlustur("982", "KQJ63", "AT6", "63"), "2NT", "1♦", "Pas", "1♥", "Pas", "2♦", "Pas");
            M("YA131 1♥-1♠: açıcı 6'lı kupa, 16 HP -> 3♥ (2♥ değil)", TestHelpers.ElOlustur("A", "QJ9854", "AJ", "AT54"), "3♥", "1♥", "Pas", "1♠", "Pas");
            M("YA132 sıçramalı tekrara 7+ HP ve 2 destekle 4♥", TestHelpers.ElOlustur("KQ753", "87", "A52", "982"), "4♥", "1♥", "Pas", "1♠", "Pas", "3♥", "Pas");
            M("YA133 davete (2NT) açıcı 14 HP ile kabul -> 3NT", TestHelpers.ElOlustur("Q2", "AT", "KT5", "AJ9874"), "3NT", "1♣", "Pas", "1♥", "Pas", "2♣", "Pas", "2NT", "Pas");
            M("YA134 1NT'ye 16 HP dengeli, Gerber açık -> 4♣ (3NT değil)", TestHelpers.ElOlustur("Q98", "853", "AKQT", "AJ3"), "4♣", "Pas", "1NT", "Pas");
            M("YA135 1NT'ye 17 HP dengeli, 4'lü majör olsa da -> 6NT", TestHelpers.ElOlustur("AQ98", "K53", "AQJ", "J43"), "6NT", "Pas", "1NT", "Pas");
            M("YA136 4NT davetine 17 HP'li açıcı -> 6NT", TestHelpers.ElOlustur("AK63", "AK2", "Q93", "J76"), "6NT", "1NT", "Pas", "4NT", "Pas");
            M("YA137 4NT davetine asgari (15 HP) açıcı -> Pas", TestHelpers.ElOlustur("AK63", "KQ2", "J93", "Q64"), "Pas", "1NT", "Pas", "4NT", "Pas");
            M("YA138 2NT'ye 11 HP dengeli -> 4NT daveti", TestHelpers.ElOlustur("Q85", "K6", "Q64", "KJT93"), "4NT", "Pas", "2NT", "Pas");
            M("YA139 2/1: açıcı kupamı 3 ile destekledi, 14 HP -> 4NT (4♠ değil)", TestHelpers.ElOlustur("983", "AQJ93", "AK", "732"), "4NT", "1♠", "Pas", "2♥", "Pas", "3♥", "Pas");
            M("YA140 4NT cevabı 5♥ -> 6♥", TestHelpers.ElOlustur("983", "AQJ93", "AK", "732"), "6♥", "1♠", "Pas", "2♥", "Pas", "3♥", "Pas", "4NT", "Pas", "5♥", "Pas");
            M("YA141 2/1 hızlı 4♠ sonrası 19 HP açıcı -> 4NT (Pas değil)", TestHelpers.ElOlustur("KQJ75", "KT2", "J", "AKQT"), "4NT", "1♠", "Pas", "2♥", "Pas", "3♥", "Pas", "4♠", "Pas");
            M("YA142 2♣-2♦-3♥: 9+ HP, As ve 2 destekle 6♥ (3NT değil)", TestHelpers.ElOlustur("J987", "83", "KJ942", "A9"), "6♥", "2♣", "Pas", "2♦", "Pas", "3♥", "Pas");
            M("YA143 2♣-2♦-3NT: dengeli 8 HP -> 6NT (25+8 = 33)", TestHelpers.ElOlustur("K643", "Q32", "Q854", "J2"), "6NT", "2♣", "Pas", "2♦", "Pas", "3NT", "Pas");
            M("YA144 2♣-2♦-3NT: dengeli 3 HP -> Pas", TestHelpers.ElOlustur("8643", "Q32", "8542", "J2"), "Pas", "2♣", "Pas", "2♦", "Pas", "3NT", "Pas");
            M("YA154 1♦-1♠-1NT: cevapçı 11 HP -> 2NT (Pas değil)", TestHelpers.ElOlustur("Q732", "KQ", "A83", "T764"), "2NT", "1♦", "Pas", "1♠", "Pas", "1NT", "Pas");
            M("YA155 1♦-1♥-1♠-2NT: açıcı 14 HP -> 3NT", TestHelpers.ElOlustur("AJ75", "QJ4", "KJ64", "Q9"), "3NT", "1♦", "Pas", "1♥", "Pas", "1♠", "Pas", "2NT", "Pas");
            M("YA156 1♠-1NT-2♦: cevapçı 11 HP, 3 maça -> 3♠", TestHelpers.ElOlustur("Q85", "K98", "983", "AQJ4"), "3♠", "1♠", "Pas", "1NT", "Pas", "2♦", "Pas");
            M("YA157 1♦-1♠-2NT: cevapçı dengeli 13 HP -> 6NT", TestHelpers.ElOlustur("AQ32", "K32", "Q32", "K32"), "6NT", "1♦", "Pas", "1♠", "Pas", "2NT", "Pas");
            M("YA158 1♦-1♥-2♦: ♦ teklisiyle davet yok -> Pas", TestHelpers.ElOlustur("Q4", "9872", "K", "AJ9532"), "Pas", "1♦", "Pas", "1♥", "Pas", "2♦", "Pas");
            M("YA159 1♦-1♥-2♦-2NT: tekli, 7'li karo -> 3♦ (3NT değil)", TestHelpers.ElOlustur("AK3", "A4", "J1098542", "T"), "3♦", "1♦", "Pas", "1♥", "Pas", "2♦", "Pas", "2NT", "Pas");
            M("YA160 balans 1♦, cevapçı 2♦'ya döndü: zayıf tercih -> Pas", TestHelpers.ElOlustur("A3", "KQ82", "T5432", "A2"), "Pas", "1♣", "Pas", "Pas", "1♦", "Pas", "1♠", "Pas", "1NT", "Pas", "2♦", "Pas");
            M("YA161 1NT-2♦-Dbl-2♠: maçada AK96, 8 HP -> ceza kontrası", TestHelpers.ElOlustur("AK96", "T6", "J642", "932"), "Dbl", "Pas", "Pas", "1NT", "2♦", "Dbl", "2♠", "Pas", "Pas");
            M("YA164 1♦-1♥: 12 HP 6-5 -> 2♣ (oyun zorlayan sıçrama yok)", TestHelpers.ElOlustur("K", "6", "AJT942", "A8432"), "2♣", "1♦", "Pas", "1♥", "Pas");
            M("YA165 1♦-1♥-3♣: 13 HP 6'lı ♥ -> 3♥ (4♥ ile kapatmaz)", TestHelpers.ElOlustur("T42", "KQJ975", "Q5", "KQ"), "3♥", "1♦", "Pas", "1♥", "Pas", "3♣", "Pas");
            M("YA166 1♦-1♥-3♣-3♥: açıcı tekliyle 4♥", TestHelpers.ElOlustur("A", "6", "AKJT94", "AQ432"), "4♥", "1♦", "Pas", "1♥", "Pas", "3♣", "Pas", "3♥", "Pas");
            M("YA167 1♦-1♥-2♣-2♠-3♦-3♥: dördüncü renk sonrası açıcı 4♥ (pas değil)", TestHelpers.ElOlustur("K", "6", "AJT942", "A8432"), "4♥", "1♦", "Pas", "1♥", "Pas", "2♣", "Pas", "2♠", "Pas", "3♦", "Pas", "3♥", "Pas");
            M("YA168 1♠ açışı: 12 HP, 5'li ♥, maça teklisi -> 2♥ (1NT değil)", TestHelpers.ElOlustur("3", "AKT74", "KQ9", "T942"), "2♥", "Pas", "1♠", "Pas");
            M("YA169 7'li ♥, ortak iki kez pas, rakip 3♣: tek başına 4♥ değil 3♥", TestHelpers.ElOlustur("Q", "AQJT843", "AJ3", "54"), "3♥", "1♥", "2♣", "Pas", "Pas", "2♥", "Pas", "Pas", "3♣");
            {   // YA163: kontra / teklif yasallığı (araya pas girse de kontra geçerli)
                Func<string, Player, string, bool> yasal = (gec, p, t) =>
                {
                    var sira = new[] { Player.Kuzey, Player.Dogu, Player.Guney, Player.Bati };
                    var st = new BiddingState(); st.Reset(Player.Dogu); int i = 1;
                    foreach (var x in gec.Split(' ')) st.ApplyBid(sira[i++ % 4], Bid.Parse(x));
                    return BidValidator.IsLegal(st, p, Bid.Parse(t));
                };
                Action<string, bool> y = (ad, ok) => { if (ok) _gecen++; else _kalan++; _yaz((ok ? "✅ " : "❌ ") + ad); };
                y("YA163a 1♥-1♠-Pas-Pas: açıcı (D) kontra verebilir", yasal("1♥ 1♠ Pas Pas", Player.Dogu, "Dbl"));
                y("YA163b ortağın teklifine kontra verilemez", !yasal("1♥ Pas", Player.Bati, "Dbl"));
                y("YA163c Dbl-Pas-Pas: sürkontr geçerli", yasal("1♥ Dbl Pas Pas", Player.Dogu, "RDbl"));
                y("YA163d yeni kontrattan sonra ikinci kontra geçerli", yasal("1♥ Dbl 1♠ Pas Pas", Player.Guney, "Dbl"));
                y("YA163e 1♠ üstüne 1♥ geçersiz", !yasal("1♠", Player.Guney, "1♥"));
            }
            {   // YA162: Cappelletti 2♦ (iki majör) üstüne doğrudan kontra
                var anC = OrtaklikAnlasmasi.Varsayilan(); anC.Cappelletti = true;
                var d = TestHelpers.DurumOlustur(TestHelpers.ElOlustur("AK96", "T6", "J642", "932"), Player.Guney, "Pas", "Pas", "1NT", "2♦"); d.Anlasma = anC;
                string s = new IhaleMotoru(anC).TeklifVer(d);
                bool ok = s == "Dbl"; if (ok) _gecen++; else _kalan++;
                _yaz((ok ? "✅ " : "❌ ") + "YA162 1NT-(2♦ iki majör): maçada AK96, 8 HP -> Dbl → " + s);
            }
            {   // YA145-153: Puppet'ın sonraki turları (Puppet açık profil)
                var anP = OrtaklikAnlasmasi.Varsayilan(); anP.PuppetStayman = true;
                Action<string, List<Card>, string, string> pu = (ad, el, bek, gec) =>
                {
                    var p = (gec.Replace(" ", " Pas ") + " Pas").Split(' ');
                    var d = TestHelpers.DurumOlustur(el, Player.Guney, p); d.Anlasma = anP;
                    string s = new IhaleMotoru(anP).TeklifVer(d);
                    bool ok = s == bek; if (ok) _gecen++; else _kalan++;
                    _yaz((ok ? "✅ " : "❌ ") + ad + " → " + s + (ok ? "" : "   [beklenen: " + bek + "]"));
                };
                pu("YA145 4♦'ya (4-4, slamsız) açıcı 4'lü ♥'ini seçer", TestHelpers.ElOlustur("AQ3", "KQJ4", "AK5", "K32"), "4♥", "2NT 3♣ 3♦ 4♦");
                pu("YA146 4♦'ya açıcı 4'lü ♠'ini seçer", TestHelpers.ElOlustur("KQJ4", "AQ3", "AK5", "K32"), "4♠", "2NT 3♣ 3♦ 4♦");
                pu("YA147 cevapçı kontrol teklifine açıcı 4NT sorar (Pas değil)", TestHelpers.ElOlustur("KQJ4", "AQ3", "AK5", "K32"), "4NT", "2NT 3♣ 3♦ 3♥ 3♠ 4♣");
                pu("YA148 3♠ sorusu -> 4♥, 12+ HP -> 4NT", TestHelpers.ElOlustur("32", "AJ32", "KQ32", "Q32"), "4NT", "2NT 3♣ 3♦ 3♠ 4♥");
                pu("YA149 3♠ sorusu -> 4♥, zayıf el pas", TestHelpers.ElOlustur("32", "J932", "KQ32", "432"), "Pas", "2NT 3♣ 3♦ 3♠ 4♥");
                pu("YA150 majör sorusu -> 3NT, 12 HP -> 6NT", TestHelpers.ElOlustur("KJ32", "32", "AQ32", "Q32"), "6NT", "2NT 3♣ 3♦ 3♥ 3NT");
                pu("YA151 4♣ cevabı 4♠ (3 kk) + bende 2 kk -> 6♥", TestHelpers.ElOlustur("AJ32", "KQ32", "KQ2", "32"), "6♥", "2NT 3♣ 3♦ 4♣ 4♠");
                pu("YA152 6♥: açıcıda 4'lü ♥ yok -> 6♠", TestHelpers.ElOlustur("KQJ4", "AQ3", "AK5", "K32"), "6♠", "2NT 3♣ 3♦ 4♣ 4♠ 6♥");
                pu("YA153 sonuç teklifine açıcı pas", TestHelpers.ElOlustur("KQJ4", "AQ3", "AK5", "K32"), "Pas", "2NT 3♣ 3♦ 3♥ 3♠ 4♠");
            }
            {   // YA101-103: limit majör raise açıkken 1M-3M daveti (Bord 12)
                var an101 = OrtaklikAnlasmasi.IkiBirTemel();
                Func<string, List<Card>, string[], string, bool> dene = (ad, el, gec, bek) =>
                {
                    var du = TestHelpers.DurumOlustur(el, Player.Guney, gec); du.Anlasma = an101;
                    string r = new IhaleMotoru(an101).TeklifVer(du);
                    bool ok = r == bek;
                    if (ok) _gecen++; else _kalan++;
                    _yaz((ok ? "✅ " : "❌ ") + ad + " → " + (r ?? "(null)") + (ok ? "" : "   [beklenen: " + bek + "]"));
                    return ok;
                };
                dene("YA101 Bord 12: ortak 1♠, 11 HP düz el, 3'lü maça -> 3♠ davet (4♠ değil)", TestHelpers.ElOlustur("J104", "K752", "J9", "AQ102"), new[] { "Pas", "1♠", "Pas" }, "3♠");
                dene("YA102 1♠-3♠ daveti, 16 HP açıcı -> 4♠", TestHelpers.ElOlustur("AK853", "Q4", "KQ52", "Q4"), new[] { "1♠", "Pas", "3♠", "Pas" }, "4♠");
                dene("YA103 1♠-3♠ daveti, 10 HP açıcı -> Pas", TestHelpers.ElOlustur("AQ853", "Q4", "Q652", "94"), new[] { "1♠", "Pas", "3♠", "Pas" }, "Pas");
            }
            var kozDurum = TestHelpers.DurumOlustur(TestHelpers.ElOlustur("A8765", "KQT87", "QJ2", ""), Player.Guney, "1♠", "Pas", "2♣", "Pas", "2♥", "Pas", "3♠", "Pas", "4♣", "Pas");
            string koz = kozDurum.AnlasilanKoz();
            bool kozTamam = koz == "Maça";
            if (kozTamam) _gecen++; else _kalan++;
            _yaz((kozTamam ? "✅ " : "❌ ") + "YA20 4. seviye 4♣ (ortağın doğal rengi) kozu değiştirmez → " + koz + (kozTamam ? "" : "   [beklenen: Maça]"));
            sonucEkle("  ÖZET: ✅ " + _gecen + " geçti, ❌ " + _kalan + " başarısız");
            sonucEkle("════════════════════════════════════════");
            return _kalan;
        }

        private static void M(string ad, List<Card> el, string beklenen, params string[] gecmis)
        {
            var durum = TestHelpers.DurumOlustur(el, Player.Guney, gecmis);
            string r = new IhaleMotoru(OrtaklikAnlasmasi.Varsayilan()).TeklifVer(durum);
            bool gecti = r == beklenen;
            if (gecti) _gecen++; else _kalan++;
            _yaz((gecti ? "✅ " : "❌ ") + ad + " → " + (r ?? "(null)") + (gecti ? "" : "   [beklenen: " + beklenen + "]"));
        }

        private static void U(string ad, IKonvansiyon k, List<Card> el, string beklenen, params string[] gecmis)
        {
            var durum = TestHelpers.DurumOlustur(el, Player.Guney, gecmis);
            string r = k.UygunMu(durum) ? k.TeklifVer(durum) : null;
            bool gecti = r == beklenen;
            if (gecti) _gecen++; else _kalan++;
            _yaz((gecti ? "✅ " : "❌ ") + ad + " → " + (r ?? "(uygun değil)") + (gecti ? "" : "   [beklenen: " + (beklenen ?? "(uygun değil)") + "]"));
        }
    }
}
