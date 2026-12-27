using System;
using System.Collections.Generic;
using System.Linq;
using BricKartOyunu.Class;
using BricKartOyunu.Class.Bidding;

namespace BricKartOyunu.Tests
{
    /// <summary>
    /// Toplu denetimden çıkan düzeltmelerin tam motor testleri (rakipsiz diziler, Güney sıradaki oyuncu):
    /// 1M–1NT sonrası 17+ HP açıcı, Gerber sonrası devam, üçüncü renk forsingi sonrası 3 kartlık destek.
    /// Geçmiş listesi Güney'in hemen sağındaki rakibin Pas'ı ile biter.
    /// </summary>
    public static class TestRunner_Duzeltmeler
    {
        private static int _gecen, _kalan;
        private static Action<string> _yaz;

        public static int TumTestleriCalistir(Action<string> sonucEkle)
        {
            _gecen = 0; _kalan = 0; _yaz = sonucEkle;
            sonucEkle("════════════════════════════════════════");
            sonucEkle("  DÜZELTME TESTLERİ (1M–1NT, Gerber, TSF)");
            sonucEkle("════════════════════════════════════════");

            // 1♥ – 1NT (pas geçmiş cevaplayan: forcing değil) – açıcı 17+ HP
            T("N1 1H-1NT 17hcp dengeli -> 2NT davet", TestHelpers.ElOlustur("K72", "AQJ95", "K43", "A4"), "2NT", "Pas", "Pas", "1♥", "Pas", "1NT", "Pas");
            T("N2 1H-1NT 6 kupa 17hcp -> 3H davet", TestHelpers.ElOlustur("K2", "AKJ952", "Q43", "A4"), "3♥", "Pas", "Pas", "1♥", "Pas", "1NT", "Pas");
            T("N3 1H-1NT asgari 13hcp -> Pas", TestHelpers.ElOlustur("Q72", "KJ985", "K43", "A4"), "Pas", "Pas", "Pas", "1♥", "Pas", "1NT", "Pas");

            // 1♥ – 2♦ (pas geçmiş cevapçı) – açıcı 17 HP 5♥-4♠: 3NT yerine 2♠ (Bord 5)
            T("N4 P-1H-2D 17hcp 5H4S -> 2S", TestHelpers.ElOlustur("A932", "AT942", "K8", "AQ"), "2♠", "Pas", "Pas", "Pas", "1♥", "Pas", "2♦", "Pas");
            T("N6 1H-2D (Bord 5 gercek ihale, G dagitici) 17hcp 5H4S -> 2S", TestHelpers.ElOlustur("A932", "AT942", "K8", "AQ"), "2♠", "Pas", "1♥", "Pas", "2♦", "Pas");
            T("N7 1H cevap 9hcp 5S 7D -> 1S (2D degil)", TestHelpers.ElOlustur("QJT85", "", "AQ97653", "7"), "1♠", "Pas", "1♥", "Pas");
            T("N8 1H-1S 17hcp 4 maca destek -> 4S (karne ölçümü: davet yerine oyun)", TestHelpers.ElOlustur("A932", "AT942", "K8", "AQ"), "4♠", "Pas", "1♥", "Pas", "1♠", "Pas");
            // 1x–1M sonrası 4 kart destekli açıcı: 16-18 destek puanı 3M davet, 19+ 4M
            T("N39 1C-1H 16hcp+2 kisalik=18 destek -> 3H davet", TestHelpers.ElOlustur("Q2", "AJT9", "72", "AKQT5"), "3♥", "1♣", "Pas", "1♥", "Pas");
            T("N40 1C-1H 17hcp+2 kisalik=19 destek -> 4H", TestHelpers.ElOlustur("K2", "AJT9", "72", "AKQT5"), "4♥", "1♣", "Pas", "1♥", "Pas");
            T("N41 1D-1S 15hcp tek kupa = 17 destek -> 3S davet", TestHelpers.ElOlustur("KJ72", "8", "AKJ54", "K53"), "3♠", "1♦", "Pas", "1♠", "Pas");
            T("N5 P-1H-2D 3 maca -> 3NT (degismez)", TestHelpers.ElOlustur("A93", "AT942", "K82", "AQ"), "3NT", "Pas", "Pas", "Pas", "1♥", "Pas", "2♦", "Pas");
            // Rakip 1♣ açtı, ortak 1♦ ile araya girdi, sağdaki pas: 5'li ♥ ve 7 HP -> 1♥ (ortağın minörüne 3 kartla 2♦ demek yerine majör)
            T("N9 1C-(1D ortak overcall)-P: 5 kupa 7hcp 3 karo -> 1H (2D degil)", TestHelpers.ElOlustur("Q95", "J7532", "J52", "K6"), "1♥", "1♣", "1♦", "Pas");
            T("N10 1C-(1D ortak overcall)-P: 5 maca 7hcp -> 1S", TestHelpers.ElOlustur("J7532", "Q95", "J52", "K6"), "1♠", "1♣", "1♦", "Pas");
            T("N11 1C-(1D ortak overcall)-P: 4 kupa 3 karo 7hcp -> 1H (4+ kartlik yeni renk)", TestHelpers.ElOlustur("Q95", "J753", "J52", "K62"), "1♥", "1♣", "1♦", "Pas");
            T("N12 1C-(1D ortak overcall)-P: 4-4 major 7hcp -> 1H (ucuz olan)", TestHelpers.ElOlustur("Q953", "J753", "J52", "K6"), "1♥", "1♣", "1♦", "Pas");
            T("N13 1C-(1D ortak overcall)-P: 3-3 major, 4 karo 7hcp -> 2D (major yok)", TestHelpers.ElOlustur("Q95", "J75", "J852", "K62"), "2♦", "1♣", "1♦", "Pas");
            // Rakip 1♦ açtı, ben 1♠ ile araya girdim (6'lı ♠), ortak 2NT (davet), sağdaki pas: 11 HP -> 4♠ (Pas değil); 7 HP -> 3♠
            T("N14 1D-(1S ben, 6 maca)-P-2NT-P: 11hcp -> 4S (Pas degil)", TestHelpers.ElOlustur("KQ9843", "7", "K3", "K654"), "4♠", "1♦", "1♠", "Pas", "2NT", "Pas");
            T("N15 1D-(1S ben, 6 maca)-P-2NT-P: 7hcp -> 3S", TestHelpers.ElOlustur("KJ9843", "7", "Q3", "J654"), "3♠", "1♦", "1♠", "Pas", "2NT", "Pas");
            // Rakip 1♦ açtı, ortak pas: dengeli 15 HP (♦AQ durduruyor) -> 1NT (takeout kontra değil); tek kartlı 15 HP -> Dbl (değişmez)
            T("N16 (1D) 15hcp 4432 ♦AQ durduruyor -> 1NT (Dbl degil)", TestHelpers.ElOlustur("KJ76", "A105", "AQ", "J642"), "1NT", "Pas", "1♦");
            T("N17 (1D) 15hcp 4441 tek karo -> Dbl (degismez)", TestHelpers.ElOlustur("AKJ6", "KQ65", "3", "Q642"), "Dbl", "Pas", "1♦");
            T("N18 (1D) 18hcp 4432 ♦AK durduruyor -> Dbl (1NT 15-17)", TestHelpers.ElOlustur("AQ76", "KJ5", "AK", "J642"), "Dbl", "Pas", "1♦");
            T("N19 (1D) 17hcp 4432 ♦AK durduruyor -> 1NT", TestHelpers.ElOlustur("KJ76", "AJ5", "AK", "J642"), "1NT", "Pas", "1♦");
            T("N21 (1C)-1D(ortak)-(1H): 6hcp ♦K9652 5 karo -> 2D (Pas degil)", TestHelpers.ElOlustur("Q64", "52", "K9652", "J98"), "2♦", "1♣", "1♦", "1♥");
            T("N25 1H-P-2H-P-3H(davet): 8hcp 3 kart destek -> 4H (Pas degil)", TestHelpers.ElOlustur("AQT6532", "T54", "74", "Q"), "4♥", "1♥", "Pas", "2♥", "Pas", "3♥", "Pas");
            T("N26 1H-P-2H-P-3H(davet): 6hcp asgari 3 kart destek -> Pas", TestHelpers.ElOlustur("QJ65", "T54", "874", "Q43"), "Pas", "1♥", "Pas", "2♥", "Pas", "3♥", "Pas");
            T("N27 1H-P-2H-P-3H(davet): 7hcp 3 kart destek -> 4H (ölçüme göre %72 yapar)", TestHelpers.ElOlustur("K65", "J54", "Q743", "J43"), "4♥", "1♥", "Pas", "2♥", "Pas", "3♥", "Pas");
            T("N28 1S-P-2S-P-3S(davet): 7hcp 3 kart destek -> 4S (IhaleKoruma vetosu yok)", TestHelpers.ElOlustur("J54", "K65", "Q743", "J43"), "4♠", "1♠", "Pas", "2♠", "Pas", "3♠", "Pas");
            // Turnuva 1970 Mixed Pairs Bord 13: 1♣-1♠-1NT sonrası 9 HP düz el 2♣ puppet + 3NT diyordu (saha 9/9 1NT'de kaldı)
            T("N29 1C-1S-1NT: 9hcp 4333 düz -> Pas (checkback yok)", TestHelpers.ElOlustur("QT75", "KQ", "T875", "Q63"), "Pas", "1♣", "Pas", "1♠", "Pas", "1NT", "Pas");
            T("N30 1C-1S-1NT-2C-2D: 8hcp 5 karo -> Pas (puppet devamı)", TestHelpers.ElOlustur("KT7", "92", "QJ875", "Q63"), "Pas", "1♣", "Pas", "1♠", "Pas", "1NT", "Pas", "2♣", "Pas", "2♦", "Pas");
            T("N31 1C-1S-1NT-2C-2D: 8hcp 5 sinek -> 3C (puppet devamı)", TestHelpers.ElOlustur("QT7", "K2", "875", "KJ863"), "3♣", "1♣", "Pas", "1♠", "Pas", "1NT", "Pas", "2♣", "Pas", "2♦", "Pas");
            T("N32 1D-1H-1NT-2C-2D: 11hcp dengesiz 5 sinek → 2NT davet", TestHelpers.ElOlustur("Q7", "J982", "43", "AKJ85"), "2NT", "1♦", "Pas", "1♥", "Pas", "1NT", "Pas", "2♣", "Pas", "2♦", "Pas");
            T("N33 1C-1S-1NT-2C-2D-2NT: açıcı 14hcp -> 3NT", TestHelpers.ElOlustur("K42", "AJ3", "AJ2", "J982"), "3NT", "1♣", "Pas", "1♠", "Pas", "1NT", "Pas", "2♣", "Pas", "2♦", "Pas", "2NT", "Pas");
            // Turnuva 1970 Mixed Pairs Bord 24: 1♥-2♠(sıçrama)-3♥-4♣-4♥ sonrası ♠ koz sayılıyor, 4NT/6♠ ile 3 batıyordu (6♥ 12 löve yapar)
            Rk("N35 1H-2S(sıçrama)-3H-4C-4H: anlaşılan koz Kupa (ortağın sıçramalı majörü değil)",
                TestHelpers.DurumOlustur(TestHelpers.ElOlustur("KJ96", "K", "AK75", "AQ64"), Player.Guney,
                    new[] { "Pas", "1♥", "Pas", "2♠", "Pas", "3♥", "Pas", "4♣", "Pas", "4♥", "Pas" }).AnlasilanKoz() == "Kupa");
            T("N36 1H-2S-3H-4C-4H-4NT-5C: 6♥ (6♠ degil)", TestHelpers.ElOlustur("KJ96", "K", "AK75", "AQ64"), "6♥", "Pas", "1♥", "Pas", "2♠", "Pas", "3♥", "Pas", "4♣", "Pas", "4♥", "Pas", "4NT", "Pas", "5♣", "Pas");
            // Turnuva 1970 Mixed Pairs Bord 12: 1♥-(1♠)-Dbl(negatif)-(2♠): 15 HP açıcı Pas diyordu, saha 3♥/4♥ oynayıp 9-10 löve aldı
            T("N37 1H-(1S)-Dbl-(2S): 15hcp 5 kupa -> 3H rekabet", TestHelpers.ElOlustur("A8", "KQJ53", "AT", "KT52"), "3♥", "Pas", "1♥", "1♠", "Dbl", "2♠");
            T("N38 1H-(1S)-Dbl-(2S): 12hcp asgari -> Pas", TestHelpers.ElOlustur("82", "KQ953", "A74", "QJ2"), "Pas", "Pas", "1♥", "1♠", "Dbl", "2♠");
            T("N34 1C-1S-1NT-2C-2D-2NT: açıcı 12hcp -> Pas", TestHelpers.ElOlustur("K42", "A63", "QJ2", "J982"), "Pas", "1♣", "Pas", "1♠", "Pas", "1NT", "Pas", "2♣", "Pas", "2♦", "Pas", "2NT", "Pas");
            T("N24 1H-P: 8hcp ♠AQ10653 2 (7 maca) ♥1054 -> 1S (2H destek degil)", TestHelpers.ElOlustur("AQT6532", "T54", "74", "Q"), "1♠", "1♥", "Pas");
            Rk("N23 Durdurucu: ♦QJ ikili durdurucu degil", !ElDegerlendirici.StopperVar(TestHelpers.ElOlustur("K985", "A8", "QJ", "AKQT7"), "Karo"));
            Rk("N23b Durdurucu: ♦QJ5 (3 kart) durdurucu", ElDegerlendirici.StopperVar(TestHelpers.ElOlustur("K985", "A8", "QJ5", "AKQT"), "Karo"));
            Rk("N23c 1C-(1D)-1H-(P): 19hcp ♦QJ ikili -> 3NT degil", new IhaleMotoru(OrtaklikAnlasmasi.Varsayilan()).TeklifVer(TestHelpers.DurumOlustur(TestHelpers.ElOlustur("K985", "A8", "QJ", "AKQT7"), Player.Guney, "1♣", "1♦", "1♥", "Pas")) != "3NT");
            T("N22 1D-P: 9hcp 5 sinek (♠84 ♥K73 ♦J42 ♣AJ975), 2/1 GF -> 1NT (2C degil)", TestHelpers.ElOlustur("84", "K73", "J42", "AJ975"), "1NT", "1♦", "Pas");
            T("N20 1D-P: 9hcp 5 sinek 4 kupa -> 1H (2C degil)", TestHelpers.ElOlustur("Q2", "AJ94", "42", "J6543"), "1♥", "1♦", "Pas");

            // Romen atma (SinyalKurallari.RomenAtma): tek kart = atılan rengi oyna; 2,4 = kalan küçük renk; 6,8 = kalan büyük renk
            R("R1 NT: ♥AQ63 (4 kart, 2 onör, tek 3) -> ♥3 (kupa rengini oyna)", TestHelpers.ElOlustur("8763", "AQ63", "54", "K96"), null, new[] { "Maça", "Sinek", "Karo", "Kupa" }, 3, "Kupa");
            R("R2 NT: onörlü uzun renk yok, tercih ♦ (küçük/orta) -> küçük çift ♥2", TestHelpers.ElOlustur("8763", "9852", "J64", "T9"), null, new[] { "Maça", "Kupa", "Karo", "Sinek" }, 2, "Kupa");
            R("R3 koz ♠: tercih ♦ (kalan büyük renk) -> büyük çift ♥8", TestHelpers.ElOlustur("AKQ5", "863", "KJ42", "73"), "Maça", new[] { "Kupa", "Sinek", "Karo" }, 8, "Kupa");
            R("R4 koz ♠: tercih ♣ (kalan küçük renk) -> küçük çift ♥2", TestHelpers.ElOlustur("AKQ5", "842", "963", "KJ7"), "Maça", new[] { "Kupa", "Karo", "Sinek" }, 2, "Kupa");
            R("R5 uygun çift kart yok (yalnız 9,7,5,3,J,10) -> null (standart seçime dön)", TestHelpers.ElOlustur("975", "9753", "975", "JT3"), null, new[] { "Maça", "Kupa", "Karo", "Sinek" }, -1, null);
            Rk("R6 Anlaşma: RomanDiscards -> Romen yöntemi", SinyalKurallari.Yontem(new OrtaklikAnlasmasi { RomanDiscards = true }) == SinyalKurallari.AtmaYontemi.Romen);
            Rk("R7 Anlaşma: varsayılan -> Standart (değişmez)", SinyalKurallari.Yontem(OrtaklikAnlasmasi.Varsayilan()) == SinyalKurallari.AtmaYontemi.Standart);

            // 1NT – 4♣ (Gerber) – cevap – soranın devamı
            T("G1 1NT-4C-4S: 4 as + 19hcp -> 6NT", TestHelpers.ElOlustur("AK2", "AQ3", "KJ4", "Q762"), "6NT", "1NT", "Pas", "4♣", "Pas", "4♠", "Pas");
            T("G2 1NT-4C-4D: as eksik -> 4NT (bitir)", TestHelpers.ElOlustur("A32", "KQ3", "KJ4", "Q762"), "4NT", "1NT", "Pas", "4♣", "Pas", "4♦", "Pas");

            // 1♣ – 1♠ – 1NT – 2♦ (oyun zorlayıcı checkback) – 2♠ (3 kart destek): cevapçı oyuna kadar devam eder
            T("K1 checkback 2D-2S, 4 maca -> 3NT", TestHelpers.ElOlustur("AJ52", "T4", "AQ43", "Q82"), "3NT", "1♣", "Pas", "1♠", "Pas", "1NT", "Pas", "2♦", "Pas", "2♠", "Pas");
            T("K2 checkback 2D-2S, 5 maca -> 4S", TestHelpers.ElOlustur("AJ852", "T4", "AQ4", "Q82"), "4♠", "1♣", "Pas", "1♠", "Pas", "1NT", "Pas", "2♦", "Pas", "2♠", "Pas");

            // 1♣ – 1♠ – 1NT – 2NT (davet): açıcı 3 kartlık destekle düzeltir
            // Slam sorgusu (yedek mantık): 1♠-2♣-2♠, 22 HP + ♠K75, açıcının 6. maçası → 4♠ ile kapatma, zorlayıcı 3♠
            T("SL1 1S-2C-2S, 22hcp ♠K75 → 3S (slam ilgisi)", TestHelpers.ElOlustur("K75", "AK3", "AQ4", "KQJ2"), "3♠", "1♠", "Pas", "2♣", "Pas", "2♠", "Pas");
            T("SL2 1S-2H-2S, 20hcp 8 kupa → 3H (4H ile kapatma yok)", TestHelpers.ElOlustur("10", "AKQJ1043", "AK6", "K8"), "3♥", "1♠", "Pas", "2♥", "Pas", "2♠", "Pas");
            T("SL3 1S-2H-2S-3H-3S, 20hcp 8 kupa ♦A → 4D kontrol", TestHelpers.ElOlustur("10", "AKQJ1043", "AK6", "K8"), "4♦", "1♠", "Pas", "2♥", "Pas", "2♠", "Pas", "3♥", "Pas", "3♠", "Pas");
            T("SL4 1C-1H-2C-4H, 21hcp 7 sinek, kupa void → 5C (Pas yok)", TestHelpers.ElOlustur("KQ2", "", "AK4", "AKQ10743"), "5♣", "1♣", "Pas", "1♥", "Pas", "2♣", "Pas", "4♥", "Pas");
            // Splinter cevabı (açıcı)
            T("SP1 1S-4D splinter, 12hcp ♦J1082 → 4S (Pas yok)", TestHelpers.ElOlustur("AKQ32", "Q97", "J1082", "3"), "4♠", "1♠", "Pas", "4♦", "Pas");
            T("SP2 1S-4C splinter, 19hcp ♦A → 4D cue", TestHelpers.ElOlustur("AKQ32", "KJ7", "AQ8", "32"), "4♦", "1♠", "Pas", "4♣", "Pas");
            T("SP3 1H-3S splinter, 12hcp → 4H", TestHelpers.ElOlustur("32", "AQ1074", "KJ8", "Q92"), "4♥", "1♥", "Pas", "3♠", "Pas");
            T("C1 1C-1S-1NT-2NT, 3 maca 13hcp -> Pas (4-3 fit riskli)", TestHelpers.ElOlustur("A52", "J973", "A82", "AT3"), "Pas", "1♣", "Pas", "1♠", "Pas", "1NT", "Pas", "2NT", "Pas");
            T("C2 1C-1S-1NT-2NT, 3 maca 14hcp -> 3NT", TestHelpers.ElOlustur("A52", "KJ73", "A82", "AT3"), "3NT", "1♣", "Pas", "1♠", "Pas", "1NT", "Pas", "2NT", "Pas");
            T("C3 1C-1S-1NT-2NT, 2 maca asgari -> Pas", TestHelpers.ElOlustur("K5", "K842", "K954", "A42"), "Pas", "1♣", "Pas", "1♠", "Pas", "1NT", "Pas", "2NT", "Pas");

            // Rekabet: ortak 1♣, rakip 1 seviye müdahale; dengeli güçlü el pas geçmemeli
            T("R1 1C-(1H) 18hcp dengeli, tutuk -> 3NT", TestHelpers.ElOlustur("832", "K93", "AKJ7", "AK2"), "3NT", "1♣", "1♥");
            T("R2 1C-(1D) 14hcp dengeli, tutuk -> 2NT", TestHelpers.ElOlustur("Q82", "K93", "KJ7", "AJ52"), "2NT", "1♣", "1♦");

            // Michaels yapanın, ortağın tercih/davetinden sonraki devamı
            T("MD1 1C-(2C Michaels)-2H tercih, 14hcp 5-5 -> Pas", TestHelpers.ElOlustur("A9864", "AJ975", "Q", "K6"), "Pas", "1♣", "2♣", "Pas", "2♥", "Pas");
            T("MD2 1C-(2C)-2H tercih, 17hcp 5-5 -> 4H", TestHelpers.ElOlustur("AKJ64", "AQ975", "3", "K6"), "4♥", "1♣", "2♣", "Pas", "2♥", "Pas");
            T("MD3 1C-(2C)-2H tercih, 16hcp 5-5 -> 3H davet", TestHelpers.ElOlustur("AKQ64", "AJ975", "Q", "65"), "3♥", "1♣", "2♣", "Pas", "2♥", "Pas");
            T("MD4 1C-(2C)-3H davet, 14hcp -> 4H", TestHelpers.ElOlustur("KJ964", "AJ975", "Q", "K6"), "4♥", "1♣", "2♣", "Pas", "3♥", "Pas");
            T("MD5 1C-(2C)-3H davet, 11hcp -> Pas", TestHelpers.ElOlustur("KJ964", "AJ975", "Q", "65"), "Pas", "1♣", "2♣", "Pas", "3♥", "Pas");
            T("MD6 1S-(2S Michaels)-3H tercih, 15hcp -> 4H", TestHelpers.ElOlustur("3", "AKQ64", "AQ975", "65"), "4♥", "1♠", "2♠", "Pas", "3♥", "Pas");
            T("MD7 1S-(2S)-3H tercih, 14hcp -> Pas", TestHelpers.ElOlustur("3", "AKJ64", "AQ975", "65"), "Pas", "1♠", "2♠", "Pas", "3♥", "Pas");

            // Karne (kaçırılan oyunlar) düzeltmeleri: davet / süper kabul / cue-bid sonrası devamlar
            T("KO3 1NT-2C-2H-2NT, 17hcp -> 3NT", TestHelpers.ElOlustur("Q85", "AJ987", "AK5", "K9"), "3NT", "1NT", "Pas", "2♣", "Pas", "2♥", "Pas", "2NT", "Pas");
            T("KO4 1NT-2C-2H-2NT, 15hcp -> Pas", TestHelpers.ElOlustur("Q85", "AJ987", "KQ5", "K9"), "Pas", "1NT", "Pas", "2♣", "Pas", "2♥", "Pas", "2NT", "Pas");
            T("KO5 1D-1S-1NT-2NT, 14hcp -> 3NT", TestHelpers.ElOlustur("T63", "J72", "AK96", "AQ8"), "3NT", "1♦", "Pas", "1♠", "Pas", "1NT", "Pas", "2NT", "Pas");
            T("KO6 1D-1S-1NT-2NT, 12hcp -> Pas", TestHelpers.ElOlustur("T63", "QJ2", "AK96", "Q85"), "Pas", "1♦", "Pas", "1♠", "Pas", "1NT", "Pas", "2NT", "Pas");
            T("KO7 1C-1S-2D(rev)-2NT, 18hcp -> 3NT", TestHelpers.ElOlustur("A", "KQ4", "KT97", "KQJ76"), "3NT", "1♣", "Pas", "1♠", "Pas", "2♦", "Pas", "2NT", "Pas");
            T("KO8 1H-(Dbl)-Pas-2H cue sonrası doubler 4♠ -> 2S", TestHelpers.ElOlustur("KJ96", "Q2", "A765", "K85"), "2♠", "1♥", "Dbl", "Pas", "2♥", "Pas");
            T("KO9 1H-(Dbl)-P-2H(cue)-P-3D-P: 12hcp ♥ tutuş -> 3NT", TestHelpers.ElOlustur("K952", "AJ765", "Q93", "Q"), "3NT", "1♥", "Dbl", "Pas", "2♥", "Pas", "3♦", "Pas");

            // 5'li majörlü 5-4-2-2 el 1NT açmaz (1M); 5'li minörlü 5-4-2-2 1NT açabilir
            T("NT1 15hcp ♠5 ♥4 2-2 → 1♠ (1NT değil)", TestHelpers.ElOlustur("AKT32", "KJ87", "96", "AT"), "1♠", "Pas", "Pas", "Pas");
            T("NT2 15hcp ♦5 ♣4 2-2 → 1NT", TestHelpers.ElOlustur("K5", "Q3", "AQ843", "KJ72"), "1NT", "Pas", "Pas", "Pas");
            // Rakip 1NT'ye araya girdiyse ortağın 2♦/2♥'i Jacoby transfer DEĞİLDİR (Lebensohl: doğal/zayıf) → transfer tamamlanmaz
            T("JT1 1NT-(2♣)-2♦-(Pas), açıcı ♥2 kart → 2♥ (transfer tamamlama) değil Pas", TestHelpers.ElOlustur("AK10", "Q5", "Q76", "AK854"), "Pas", "1NT", "2♣", "2♦", "Pas");
            T("JT2 1NT-(2♣)-2♥-(Pas), açıcı ♠3 kart → 2♠ (transfer tamamlama) değil Pas", TestHelpers.ElOlustur("AK10", "Q5", "Q76", "AK854"), "Pas", "1NT", "2♣", "2♥", "Pas");
            // 1M - (2 seviyesi müdahale) - dengeli + durdurucu: 2NT (11-12) / 3NT (13-16)
            T("RN1 1♥-(2♣)-?, 15 hcp dengeli ♣K durdurucu → 3NT", TestHelpers.ElOlustur("K54", "Q2", "AQ76", "KJ54"), "3NT", "1♥", "2♣");
            T("RN2 1♥-(2♦)-?, 12 hcp dengeli ♦A durdurucu → 2NT", TestHelpers.ElOlustur("K54", "Q2", "AJ76", "J654"), "2NT", "1♥", "2♦");
            T("RN3 1♥-(2♣)-?, 10 hcp dengeli ♣K durdurucu → 2NT/3NT değil", TestHelpers.ElOlustur("Q54", "J2", "KJ76", "K654"), "Pas", "1♥", "2♣");
            T("CT1 1♦-1♠-2♦, 14 hcp → 3NT", TestHelpers.ElOlustur("AJ984", "AQ32", "JT", "Q7"), "3NT", "1♦", "Pas", "1♠", "Pas", "2♦", "Pas");
            T("CT2 1♦-1♠-1NT, 12 hcp → 2NT", TestHelpers.ElOlustur("AT95", "QJ92", "KQ8", "65"), "2NT", "1♦", "Pas", "1♠", "Pas", "1NT", "Pas");
            T("CT3 1♥-1♠-2♥, 15 hcp → 4♥", TestHelpers.ElOlustur("AKT76", "K3", "A74", "J86"), "4♥", "1♥", "Pas", "1♠", "Pas", "2♥", "Pas");
            T("CT4 1♥-1♠-2♠, 13 hcp → 4♠", TestHelpers.ElOlustur("AQ876", "32", "KJ5", "K32"), "4♠", "1♥", "Pas", "1♠", "Pas", "2♠", "Pas");
            T("CT5 1♥-1♠-2♠, 11 hcp → 4♠ (karne ölçümü: davet yerine oyun)", TestHelpers.ElOlustur("KJ976", "32", "AQ5", "J86"), "4♠", "1♥", "Pas", "1♠", "Pas", "2♠", "Pas");
            T("CT6 1♦-1♠-2♦, 9 hcp → 4. renk/davet yok (3NT/4♠ değil)", TestHelpers.ElOlustur("KJ984", "Q32", "JT", "Q76"), "2♠", "1♦", "Pas", "1♠", "Pas", "2♦", "Pas");
            T("CT7 1♠-2♠-3♠, 10 hcp → 4♠", TestHelpers.ElOlustur("Q54", "J32", "KJ76", "K65"), "4♠", "1♠", "Pas", "2♠", "Pas", "3♠", "Pas");
            T("CT8 1♠-2♠-3♠, 6 hcp asgari → Pas (7+ HP kabul: çift dummy ölçümü)", TestHelpers.ElOlustur("Q54", "J32", "K76", "9653"), "Pas", "1♠", "Pas", "2♠", "Pas", "3♠", "Pas");
            T("MK1 1♦-3♦ (limit), açıcı 18 hcp ♠ durdurucusuz → 5♦ (Pas değil)", TestHelpers.ElOlustur("98", "AK2", "AK63", "AT53"), "5♦", "1♦", "Pas", "3♦", "Pas");
            T("MK2 1♦-3♦, açıcı 21 hcp dengeli, dört renk tutuk → 3NT", TestHelpers.ElOlustur("KJ5", "AQ4", "AQ63", "K72"), "3NT", "1♦", "Pas", "3♦", "Pas");
            T("MK3 1♦-3♦, açıcı 12 hcp → Pas", TestHelpers.ElOlustur("852", "Q42", "AK63", "K72"), "Pas", "1♦", "Pas", "3♦", "Pas");
            // Lebensohl (Reverse): 1♦-1♠-2♥(reverse)-2NT-3♣ röle sonrası cevapçının sign-off'u
            T("LR1 reverse+2NT+3♣ röle, ♦4 kart → 3♦ (açıcının ilk rengine tercih)", TestHelpers.ElOlustur("AQ865", "76", "T654", "53"), "3♦", "1♦", "Pas", "1♠", "Pas", "2♥", "Pas", "2NT", "Pas", "3♣", "Pas");
            T("LR2 reverse+2NT+3♣ röle, ♠6 kart → 3♠", TestHelpers.ElOlustur("AQ8652", "7", "T5", "5432"), "3♠", "1♦", "Pas", "1♠", "Pas", "2♥", "Pas", "2NT", "Pas", "3♣", "Pas");
            T("LR3 reverse+2NT+3♣ röle, ♦1 ♣4 ♠5 → Pas (3♣)", TestHelpers.ElOlustur("AQ865", "763", "5", "T654"), "Pas", "1♦", "Pas", "1♠", "Pas", "2♥", "Pas", "2NT", "Pas", "3♣", "Pas");
            // Cappelletti 2♣ (tek renkli) sonrası rakip 2♦ dedi: Dbl = röle, 2♣'cı uzun rengini söyler, röleci kabul eder
            TC("CP1 1NT-(2♣ Cap)-2♦-Dbl-3♦ , ♥6 → 3♥", TestHelpers.ElOlustur("Q63", "KJ9743", "Q", "973"), "3♥", "1NT", "2♣", "2♦", "Dbl", "3♦");
            TC("CP2 1NT-(2♣ Cap)-2♦-Dbl-Pas , ♥6 → 2♥", TestHelpers.ElOlustur("Q63", "KJ9743", "Q", "973"), "2♥", "1NT", "2♣", "2♦", "Dbl", "Pas");
            TC("CP3 1NT-(2♣ Cap ortak)-2♦ , 11hcp → Dbl (röle)", TestHelpers.ElOlustur("9742", "A6", "954", "AQJ2"), "Dbl", "1NT", "2♣", "2♦");
            TC("CP4 röleci: Dbl ... 3♥ Pas → Pas (kendi ♣'ine kaçmaz)", TestHelpers.ElOlustur("9742", "A6", "954", "AQJ2"), "Pas", "1NT", "2♣", "2♦", "Dbl", "3♦", "3♥", "Pas");
            TC("CP5 röleci 17hcp ♥AQ5: Dbl ... 3♥ Pas → 4♥", TestHelpers.ElOlustur("K2", "AQ5", "A54", "KJ874"), "4♥", "1NT", "2♣", "2♦", "Dbl", "3♦", "3♥", "Pas");

            // Unusual 2NT sonrası 3. seviye: 18 HP + rakip rengi AKQ8 -> ceza kontrası
            T("U1 1C-(2NT)-P-(3H) 18hcp AKQ8 -> Dbl", TestHelpers.ElOlustur("JT97", "AKQ8", "A", "KJ82"), "Dbl", "1♣", "2NT", "Pas", "3♥");
            // 1♣-(1♦)-1♠-(Pas)-2♣: cevapçı 16 HP, 4 kupa -> 2♥ (pas değil)
            T("U2 1C-(1D)-1S-P-2C 16hcp 4H -> 2H", TestHelpers.ElOlustur("AQJ72", "AK54", "764", "Q"), "2♥", "1♣", "1♦", "1♠", "Pas", "2♣", "Pas");

            // 1♦ – Pas: 9 HP ve 7 kartlı sinek -> 2♣ (ortağın renginden düşük renk 1 seviyede söylenemez)
            T("D1 1D-(P) 9hcp 7 sinek -> 2C", TestHelpers.ElOlustur("A42", "53", "K", "QT87642"), "2♣", "1♦", "Pas");
            T("D2 1D-(P) 5hcp 7 sinek -> Pas", TestHelpers.ElOlustur("432", "53", "K", "QT87642"), "Pas", "1♦", "Pas");

            // 3. renk forsingi zinciri: 1♦-1♠-2♦-3♣-3♥ (4. renk sorusu) -> cevapçı tutukla 3NT
            T("F1 1D-1S-2D-3C-3H, kupa AQT2 -> 3NT", TestHelpers.ElOlustur("9764", "AQT2", "Q42", "A9"), "3NT", "1♦", "Pas", "1♠", "Pas", "2♦", "Pas", "3♣", "Pas", "3♥", "Pas");
            T("F2 1D-1S-2D-3C-3H, kupa tutuk yok -> 3NT degil", TestHelpers.ElOlustur("A9764", "9532", "Q42", "A"), "3♠", "1♦", "Pas", "1♠", "Pas", "2♦", "Pas", "3♣", "Pas", "3♥", "Pas");

            // 1♥ – 1♠ – 2♥ (ortak majörü tekrarladı): cevapçı 11+ HP ile pas geçmez
            // Motor Karnesi (30.000 bord): açıcının minimum tekrarından sonra 12-13 HP ile 2NT daveti yerine 3NT -310 IMP
            T("M1 1H-1S-2H, 12hcp dengeli 2 kupa -> 3NT", TestHelpers.ElOlustur("Q8765", "A7", "KJ7", "QT5"), "3NT", "1♥", "Pas", "1♠", "Pas", "2♥", "Pas");
            T("M2 1H-1S-2H, 14hcp 3 kupa -> 4H", TestHelpers.ElOlustur("AKQ86", "J42", "KJ4", "43"), "4♥", "1♥", "Pas", "1♠", "Pas", "2♥", "Pas");
            T("M3 1H-1S-2H, 8hcp -> Pas", TestHelpers.ElOlustur("Q8765", "J42", "KJ4", "43"), "Pas", "1♥", "Pas", "1♠", "Pas", "2♥", "Pas");

            // Jacoby 2NT: açıcı cevabı ve cevapçının devamı
            T("J1 1S-2NT, 11hcp tek kupa -> 3H (kisalik)", TestHelpers.ElOlustur("AQ962", "9", "K92", "Q832"), "3♥", "1♠", "Pas", "2NT", "Pas");
            T("J2 1S-2NT, 12hcp dengeli 5332 -> 4S (asgari)", TestHelpers.ElOlustur("AQ962", "K92", "Q83", "J3"), "4♠", "1♠", "Pas", "2NT", "Pas");
            T("J3 1S-2NT-3H: cevapci 4S", TestHelpers.ElOlustur("KT73", "AQ74", "J4", "KJ6"), "4♠", "1♠", "Pas", "2NT", "Pas", "3♥", "Pas");

            // 1♠ – 1NT (forcing): 6'lı majör ve 21 HP -> 4♠ (2♠ ile durma)
            T("N4 1S-1NT, 6 maca 21hcp -> 4S", TestHelpers.ElOlustur("KQJ732", "AQ7", "K", "AQ8"), "4♠", "1♠", "Pas", "1NT", "Pas");
            T("N5 1S-1NT, 6 maca 12hcp -> 2S", TestHelpers.ElOlustur("KQJ732", "A87", "65", "Q8"), "2♠", "1♠", "Pas", "1NT", "Pas");

            // 1NT – 2♦ – 2♥: 5 kupa ve 9 HP -> 2NT (davet); açıcı 3 kupa asgari -> 3♥
            T("Q1 1NT-2D-2H, 5 kupa 9hcp -> 2NT", TestHelpers.ElOlustur("A42", "KJ972", "J65", "T4"), "2NT", "1NT", "Pas", "2♦", "Pas", "2♥", "Pas");
            T("Q2 1NT-2D-2H-2NT, 3 kupa 15hcp -> 3H", TestHelpers.ElOlustur("KQ4", "A83", "KJ52", "Q64"), "3♥", "1NT", "Pas", "2♦", "Pas", "2♥", "Pas", "2NT", "Pas");
            T("Q3 1NT-2D-2H-2NT, 2 kupa 15hcp -> Pas", TestHelpers.ElOlustur("KQ64", "A8", "KJ52", "Q64"), "Pas", "1NT", "Pas", "2♦", "Pas", "2♥", "Pas", "2NT", "Pas");

            // 1NT açılışından sonra slam araması: 6 kartlı majör + 16 HP transferden sonra 4NT
            T("S1 1NT-2D-2H, 6 kupa 16hcp -> 4NT", TestHelpers.ElOlustur("AK3", "AKJ974", "Q5", "42"), "4NT", "1NT", "Pas", "2♦", "Pas", "2♥", "Pas");
            T("S2 1NT-2D-2H-4NT, 2 anahtar kart + kupa Q -> 5S", TestHelpers.ElOlustur("Q52", "KQ3", "AJ4", "K962"), "5♠", "1NT", "Pas", "2♦", "Pas", "2♥", "Pas", "4NT", "Pas");

            T("S3 1NT-2D-2H-4NT-5S: toplam 5 anahtar kart -> 5NT (kral sorusu)", TestHelpers.ElOlustur("AK3", "AKJ974", "Q5", "42"), "5NT", "1NT", "Pas", "2♦", "Pas", "2♥", "Pas", "4NT", "Pas", "5♠", "Pas");

            // 1M – 1NT (forcing): açıcı 17+ HP ile 2 seviyesinde asgari rebid yapmaz
            T("A1 1H-1NT, 20hcp 5-4-3-1 -> 3D (sicrama)", TestHelpers.ElOlustur("K95", "AKJT5", "AQ74", "K"), "3♦", "1♥", "Pas", "1NT", "Pas");
            T("A2 1H-1NT, 13hcp 5-4-3-1 -> 2D (asgari)", TestHelpers.ElOlustur("K95", "AQJT5", "KQ74", "2"), "2♦", "1♥", "Pas", "1NT", "Pas");
            T("A3 1S-1NT, 18hcp dengeli 5332 -> 2NT", TestHelpers.ElOlustur("AKJ85", "KQ3", "A74", "Q2"), "2NT", "1♠", "Pas", "1NT", "Pas");

            // 1♦ – 1♠: açıcı 17-18 HP + 6 kartlık karo → 3♦ sıçrama (asgari 2♦ değil)
            T("B1 1D-1S, 18hcp 6 karo -> 3D", TestHelpers.ElOlustur("K87", "AK9", "AKJ632", "6"), "3♦", "1♦", "Pas", "1♠", "Pas");
            T("B2 1D-1S, 13hcp 6 karo -> 2D", TestHelpers.ElOlustur("K87", "A92", "KQJ632", "6"), "2♦", "1♦", "Pas", "1♠", "Pas");

            // 1♦ – 1♠ – 3♦ (17-18 HP sıçrama): cevapçı 9 HP ile pas geçmez
            T("B3 1D-1S-3D, 9hcp 5 maca -> 4S", TestHelpers.ElOlustur("A9432", "T4", "T4", "KQ87"), "4♠", "1♦", "Pas", "1♠", "Pas", "3♦", "Pas");
            T("B4 1D-1S-3D, 5hcp -> Pas", TestHelpers.ElOlustur("K9432", "T4", "T64", "J87"), "Pas", "1♦", "Pas", "1♠", "Pas", "3♦", "Pas");
            T("B5 1D-1S-3D, 10hcp 4 maca dengeli -> 3NT", TestHelpers.ElOlustur("KJ43", "Q4", "T64", "AQ87"), "3NT", "1♦", "Pas", "1♠", "Pas", "3♦", "Pas");

            // 1♥ açılışına 4+ maça varsa 1NT (forcing) değil 1♠
            T("E1 1H-?, 5 maca 10hcp -> 1S", TestHelpers.ElOlustur("AKT73", "6", "Q84", "9875"), "1♠", "1♥", "Pas");
            T("E2 1H-?, 4 maca 7hcp -> 1S", TestHelpers.ElOlustur("KJ73", "82", "Q842", "J95"), "1♠", "1♥", "Pas");
            T("E3 1H-?, 2 kupa 2 maca 7hcp -> 1NT", TestHelpers.ElOlustur("Q4", "82", "KJ842", "J953"), "1NT", "1♥", "Pas");

            // 1♦ – (?): 15 HP dengeli, karoda durdurucu (A104) → 1NT müdahalesi
            T("Y1 (1D)-? 15hcp 3-4-4-2 karo durdurucu -> 1NT", TestHelpers.ElOlustur("K93", "AKJ2", "AT43", "T8"), "1NT", "1♦");
            T("Y2 (1D)-? 15hcp dengeli, karoda durdurucu yok -> kontra", TestHelpers.ElOlustur("K93", "AKJ2", "432", "AT8"), "Dbl", "1♦");

            // Zayıf iki açılışına (2♥) karşı 15-18 HP dengeli: durdurucu varsa 2NT, yoksa takeout kontra
            T("Y3 (2H)-? 17hcp dengeli, kupada durdurucu -> 2NT", TestHelpers.ElOlustur("AQ3", "KJ3", "AJ42", "QT8"), "2NT", "2♥");
            T("Y4 (2H)-? 15hcp dengeli, kupada durdurucu yok -> Dbl", TestHelpers.ElOlustur("K93", "432", "AKJ2", "AT8"), "Dbl", "2♥");
            T("Y5 (2H)-? 12hcp dengeli -> Pas", TestHelpers.ElOlustur("K93", "432", "AQJ2", "T98"), "Pas", "2♥");

            // 3♦ engel açılışı, iki pas: pass-out koltuğunda kısa karo + diğer renklerde destek → takeout kontra
            T("P1 (3D)-P-P-? 12hcp 4-5-1-3 -> Dbl", TestHelpers.ElOlustur("A652", "AQT98", "9", "Q54"), "Dbl", "3♦", "Pas", "Pas");
            T("P2 (3D)-P-P-? 5hcp zayif -> Pas", TestHelpers.ElOlustur("J652", "QT98", "9", "Q542"), "Pas", "3♦", "Pas", "Pas");
            T("P3 (3D)-? 14hcp 4-4-1-4 dogrudan -> Dbl", TestHelpers.ElOlustur("KQ74", "AJ95", "2", "KJ96"), "Dbl", "3♦");
            T("P4 (3D)-? 11hcp dogrudan -> Pas", TestHelpers.ElOlustur("KQ74", "AJ95", "2", "J986"), "Pas", "3♦");

            // Ortağın 3♦ engeline takeout kontrası: cevap
            T("P5 (3D)-X-P-? 5 maca zayif -> 3S", TestHelpers.ElOlustur("Q9652", "T98", "9", "J542"), "3♠", "3♦", "Dbl", "Pas");
            T("P6 (3D)-X-P-? karo uzun+onor -> Pas (ceza)", TestHelpers.ElOlustur("J2", "T98", "KQJT96", "Q5"), "Pas", "3♦", "Dbl", "Pas");

            // Gerçek el: Doğu 3♦-P-P'de kontra yaptı, Batı (14 HP, 5 sinek) kontrayı cezaya çevirmez
            T("P7 (3D)-X-P-? 14hcp 4 maca 5 sinek -> 4S (oyun)", TestHelpers.ElOlustur("KQ74", "K", "Q84", "KJT96"), "4♠", "3♦", "Dbl", "Pas");
            T("P8 (3D)-X-P-? 9hcp 4 maca -> 3S (asgari)", TestHelpers.ElOlustur("KJ74", "Q42", "9", "J9654"), "3♠", "3♦", "Dbl", "Pas");

            // Zayıf İki cevabı: açıcı 6 kart vaat eder, 2 kartlık majör desteği + 15 HP → 4M
            TZ("Z1 2H-P-? 15hcp 2 kupa -> 4H", TestHelpers.ElOlustur("A764", "97", "AKQ8", "Q85"), "4♥", "2♥", "Pas");
            TZ("Z2 2H-P-? 14hcp 2 kupa -> Pas", TestHelpers.ElOlustur("A764", "97", "AKJ8", "Q85"), "Pas", "2♥", "Pas");
            TZ("Z3 2H-P-? 15hcp 3 kupa -> 4H", TestHelpers.ElOlustur("A74", "974", "AKQ8", "Q85"), "4♥", "2♥", "Pas");
            // Motor Karnesi: "Oyun kaçırıldı" — çok güçlü elle bozucu/zayıf iki açılışına Pas denmez
            TZ("Z4 2H-P-? 22hcp 1 kupa, yanlar durdurulu -> 3NT", TestHelpers.ElOlustur("AKQ4", "5", "AKJ4", "KQ52"), "3NT", "2♥", "Pas");
            T("PA1 3H-P-? 23hcp 1 kupa -> 4H", TestHelpers.ElOlustur("AKQJ4", "5", "AKQ3", "KJ2"), "4♥", "3♥", "Pas");
            T("PA2 3D-P-? 19hcp 2 karo, hepsi durdurulu -> 3NT", TestHelpers.ElOlustur("AKQ4", "KJ5", "32", "AQ97"), "3NT", "3♦", "Pas");
            // Motor Karnesi: 24 HP'de 3NT yalnızca %41 yapılıyor; 3NT tahmin eşiği 25'e çıktı (5 kartlık renk +0,75, 6 kartlık +1,5)
            // Koruma: V2/V4/V24 (1NT-2NT/2♠ minör transfer sonrası 9 HP 5 kart ya da 8 HP 6 kart → 3NT) bu eşikle de geçer.
            T("PA3 3H-P-? 8hcp 1 kupa -> Pas", TestHelpers.ElOlustur("Q9652", "5", "J832", "T97"), "Pas", "3♥", "Pas");

            // Vugraph Bord 1: 1♠–2♠–3♣(deneme)–4♠ sonrası açıcı (17 HP) Blackwood sormaz; ortak 6-10 HP'nin üst yarısı
            T("V1 1S-2S-3C-4S 17hcp -> Pas (slam yok)", TestHelpers.ElOlustur("AKQJT6", "3", "A74", "QJ2"), "Pas", "Pas", "Pas", "1♠", "Pas", "2♠", "Pas", "3♣", "Pas", "4♠", "Pas");

            // Vugraph Bord 2: 1NT–2NT (karo transferi)–3♦: 9 HP + QJT54 karo = 3NT, 8 HP tek onör zayıf → Pas
            T("V2 1NT-2NT-3D 9hcp QJT54 karo -> 3NT", TestHelpers.ElOlustur("Q92", "K8", "QJT54", "J73"), "3NT", "1NT", "Pas", "2NT", "Pas", "3♦", "Pas");
            T("V3 1NT-2NT-3D 8hcp 5 karo -> Pas", TestHelpers.ElOlustur("J92", "K8", "QJT54", "J73"), "Pas", "1NT", "Pas", "2NT", "Pas", "3♦", "Pas");
            T("V4 1NT-2S-3C 9hcp QJT54 sinek -> 3NT", TestHelpers.ElOlustur("Q92", "K8", "J73", "QJT54"), "3NT", "1NT", "Pas", "2♠", "Pas", "3♣", "Pas");

            // Vugraph Bord 4: (1♥)–? 18 HP, 4-3-2-4, kupada durdurucu yok → güçlü takeout kontra (Pas değil)
            T("V5 (1H)-? 18hcp 4S-3H-2D-4C -> Dbl", TestHelpers.ElOlustur("AJ53", "J86", "KQ", "AK93"), "Dbl", "Pas", "Pas", "1♥");
            // Kontraya 1♠ cevabı 0-8 HP: 18 HP ile 4♠ değil, 2♠ (çift açık 9 el)
            T("V6 (1H)-X-P-1S-P-? 18hcp 4 maca -> 3S (davet, 4S degil)", TestHelpers.ElOlustur("AJ53", "J86", "KQ", "AK93"), "3♠", "Pas", "Pas", "1♥", "Dbl", "Pas", "1♠", "Pas");

            // Vugraph Bord 5: 1♥–1♠ sonrası 16 HP + 7'li kupa (AKQT832) → sıçrama rebid 3♥ (16 HP + 1 uzunluk puanı)
            T("V7 1H-P-1S-P-? 16hcp 7 kupa -> 3H", TestHelpers.ElOlustur("A8", "AKQT832", "K63", "8"), "3♥", "1♥", "Pas", "1♠", "Pas");
            T("V8 1H-P-1S-P-? 14hcp 7 kupa -> 2H (sicrama yok)", TestHelpers.ElOlustur("A8", "KQJT832", "K63", "8"), "2♥", "1♥", "Pas", "1♠", "Pas");

            // Vugraph Bord 8: 1NT–2♦–2♥–3NT (5'li kupa + oyun) sonrası açıcı 3 kartlık destekle 4♥'ye düzeltir
            T("V9 1NT-2D-2H-3NT 15hcp 3 kupa -> 4H", TestHelpers.ElOlustur("AJT7", "K62", "T873", "AK"), "4♥", "1NT", "Pas", "2♦", "Pas", "2♥", "Pas", "3NT", "Pas");
            T("V10 1NT-2D-2H-3NT 2 kupa -> Pas", TestHelpers.ElOlustur("AJT7", "K6", "T8732", "AK"), "Pas", "1NT", "Pas", "2♦", "Pas", "2♥", "Pas", "3NT", "Pas");
            // Vugraph Bord 11: 1♣–1♥–2♥ ortağın desteği, reverse değil → 8 HP ile 3♥ yok
            T("V11 1C-1H-2H-? 8hcp 5 kupa -> Pas", TestHelpers.ElOlustur("J73", "AQJ54", "T42", "42"), "Pas", "1♣", "Pas", "1♥", "Pas", "2♥", "Pas");
            // Vugraph Bord 12: 1♥–1♠–2♥ misfit: tekil kupa + 5'li maça → 2♠ (Pas değil)
            T("V12 1H-1S-2H-? 8hcp 5 maca tekil kupa -> 2S", TestHelpers.ElOlustur("KQ972", "9", "QT532", "J5"), "2♠", "1♥", "Pas", "1♠", "Pas", "2♥", "Pas");

            // Vugraph Bord 19: minör transferi açıkken 8-9 HP düz el 2NT (= karo transferi) demez; Stayman (2♣) ile davet eder
            T("V13 1NT-? 8hcp duz el, minor transferi acik -> 2C", TestHelpers.ElOlustur("975", "AT7", "AT62", "986"), "2♣", "1NT", "Pas");
            T("V14 1NT-2C-2D-? 8hcp duz el -> 2NT (davet)", TestHelpers.ElOlustur("975", "AT7", "AT62", "986"), "2NT", "1NT", "Pas", "2♣", "Pas", "2♦", "Pas");
            T("V15 1C-1D-? 12hcp 4 maca -> 1S (majör 4-4 ara)", TestHelpers.ElOlustur("AT75", "AQT", "74", "QT75"), "1♠", "1♣", "Pas", "1♦", "Pas");
            T("V16 1D-1S-2H(reverse)-? 10hcp 4 kupa 6 maca -> 3H (fit)", TestHelpers.ElOlustur("AKT874", "KT93", "9", "T8"), "3♥", "1♦", "Pas", "1♠", "Pas", "2♥", "Pas");
            T("V17 1D-1S-2H-3H-? 17hcp 4 kupa -> 4H (pas degil)", TestHelpers.ElOlustur("J", "QJ72", "AKT73", "AQ4"), "4♥", "1♦", "Pas", "1♠", "Pas", "2♥", "Pas", "3♥", "Pas");
            T("V18 (1H)-Dbl-P-1S-P-? 18hcp 4 maca -> 3S (davet sicramasi)", TestHelpers.ElOlustur("AJ53", "J86", "KQ", "AK93"), "3♠", "1♥", "Dbl", "Pas", "1♠", "Pas");
            T("V19 (1H)-Dbl-P-1S-P-? 14hcp 4 maca -> 2S (asgari)", TestHelpers.ElOlustur("AJ53", "J86", "KQ", "8K93".Replace("8K","K8")), "2♠", "1♥", "Dbl", "Pas", "1♠", "Pas");
            T("V20 1C-P-1D-P-1S-? 14hcp 6 sinek (rakip rengi) -> Pas (2C degil)", TestHelpers.ElOlustur("43", "K98", "K6", "AKJ863"), "Pas", "1♣", "Pas", "1♦", "Pas", "1♠");
            T("V21 1H-P-2C(Drury)-P-3C(deneme)-P-? 11hcp 3 kupa -> 4H", TestHelpers.ElOlustur("A9654", "632", "AQ", "JT4"), "4♥", "1♥", "Pas", "2♣", "Pas", "3♣", "Pas");
            T("V22 1NT-? 5hcp 5 kupa -> 2D (zayif transfer)", TestHelpers.ElOlustur("542", "K9864", "Q85", "54"), "2♦", "1NT", "Pas");
            T("V23 1D-P-1H-1S-? 11hcp 6 karo AKQJ76 -> 2D (rekabette 6'li rengi tekrarla)", TestHelpers.ElOlustur("J52", "9", "AKQJ76", "T75"), "2♦", "1♦", "Pas", "1♥", "1♠");
            T("V24 1NT-P-2S-P-3C-P 8hcp 6 sinek KJ9862 -> 3NT (minor transfer sonrasi)", TestHelpers.ElOlustur("3", "A62", "432", "KJ9862"), "3NT", "1NT", "Pas", "2♠", "Pas", "3♣", "Pas");
            T("V25 1D-P-1H-P-1S-P-2D-P-2S-P-4S-P: ortak 4M dediyse minor fit yok, Pas (5D degil)", TestHelpers.ElOlustur("QJ82", "T", "AQJT4", "AJ9"), "Pas", "1♦", "Pas", "1♥", "Pas", "1♠", "Pas", "2♦", "Pas", "2♠", "Pas", "4♠", "Pas");
            T("V26 1S-P-2D-P-2S-P-2NT-P: 6-5 void KQT984/-/AQ652/96, 10 kartlik karo uyumu -> 4D (3NT degil)", TestHelpers.ElOlustur("KQT984", "", "AQ652", "96"), "4♦", "1♠", "Pas", "2♦", "Pas", "2♠", "Pas", "2NT", "Pas");
            T("V27 acilis: AKQJ872 / - / T432 / 74 (10 HP, 7 kart) -> 1S", TestHelpers.ElOlustur("AKQJ872", "", "T432", "74"), "1♠");
            T("V28 1H-P-2D-P-?: 5 kupa 4 maca (Hardy: reverse degil) -> 2S", TestHelpers.ElOlustur("KJ84", "AQ632", "K5", "87"), "2♠", "1♥", "Pas", "2♦", "Pas");
            T("V29 1H-P-2D-P-?: 17hp 5-4 kupa/maca -> 2S", TestHelpers.ElOlustur("AJ84", "AKQ32", "K5", "87"), "2♠", "1♥", "Pas", "2♦", "Pas");
            T("V30 1S-P-2D-P-?: 5332 12hp, tek durdurucu eksik (sinek) -> 2S tekrar", TestHelpers.ElOlustur("AQJ52", "K83", "Q74", "J5"), "2♠", "1♠", "Pas", "2♦", "Pas");
            T("V31 1S-P-2D-P-?: 5332 20hp durdurucular tam (Hardy 18-20) -> 3NT", TestHelpers.ElOlustur("AKJ72", "AQ4", "K84", "K5"), "3NT", "1♠", "Pas", "2♦", "Pas");
            T("V32 1D-P-?: 14hp 5 sinek, majorsuz -> 2C (GF)", TestHelpers.ElOlustur("K32", "A5", "Q84", "AQ976"), "2♣", "1♦", "Pas");
            T("V33 1D-P-2C-P-?: 4 kupa, 4 karo -> 2H dogal", TestHelpers.ElOlustur("A5", "KJ84", "KJ97", "K63"), "2♥", "1♦", "Pas", "2♣", "Pas");
            T("V34 1D-P-2C-P-?: dengeli 13hp -> 2NT", TestHelpers.ElOlustur("KJ3", "Q84", "AJ73", "K52"), "2NT", "1♦", "Pas", "2♣", "Pas");
            T("V35 1D-P-2C-P-?: 4 sinek destegi, 4 karo -> 3C", TestHelpers.ElOlustur("A52", "8", "KQJ7", "Q8643"), "3♣", "1♦", "Pas", "2♣", "Pas");
            T("V36 1D-P-2C-P-?: 5 karo, 4 kupa -> 2D (Hardy: 5+ karo majorden once)", TestHelpers.ElOlustur("A5", "KJ84", "KJ973", "63"), "2♦", "1♦", "Pas", "2♣", "Pas");
            T("V37 1S-P-2C-P-2S-P-?: 3 maca destek, 16hp, karo tekli -> 4D splinter (Hardy)", TestHelpers.ElOlustur("KQ4", "AJ3", "5", "KQJ982"), "4♦", "1♠", "Pas", "2♣", "Pas", "2♠", "Pas");
            T("V38 1S-P-2C-P-2S-P-?: 3 maca destek, 13hp -> 4S (hizli varis, splinter degil)", TestHelpers.ElOlustur("KQ4", "J3", "953", "AKJ82"), "4♠", "1♠", "Pas", "2♣", "Pas", "2♠", "Pas");
            T("V39 Serious 3NT: acici 17hp -> 3NT (1S-2D-2S-3S)", TestHelpers.ElOlustur("AKJ854", "AQ2", "K4", "65"), "3NT", "1♠", "Pas", "2♦", "Pas", "2♠", "Pas", "3♠", "Pas");
            T("V40 Serious 3NT cevap: sinek asi -> 4C cue", TestHelpers.ElOlustur("Q63", "86", "AJ9852", "A8"), "4♣", "1♠", "Pas", "2♦", "Pas", "2♠", "Pas", "3♠", "Pas", "3NT", "Pas");
            T("V41 Serious 3NT cevap: kontrol yok -> 4S", TestHelpers.ElOlustur("Q63", "J86", "KJ9852", "8"), "4♠", "1♠", "Pas", "2♦", "Pas", "2♠", "Pas", "3♠", "Pas", "3NT", "Pas");
            T("V42 Serious 3NT sonrasi: tum yanlar kontrollu (Hardy ex120) -> 4NT", TestHelpers.ElOlustur("AKJ854", "AQ2", "K4", "65"), "4NT", "1♠", "Pas", "2♦", "Pas", "2♠", "Pas", "3♠", "Pas", "3NT", "Pas", "4♣", "Pas");
            T("V43 Serious 3NT sonrasi: karo kontrolu yok -> 4D cue degil, 4S", TestHelpers.ElOlustur("AKJ854", "Q72", "986", "6"), "4♠", "1♠", "Pas", "2♦", "Pas", "2♠", "Pas", "3♠", "Pas", "3NT", "Pas", "4♣", "Pas");
            T("V44 Serious 3NT: acici 4H cue sonrasi cevapci karo asi -> 4NT", TestHelpers.ElOlustur("Q63", "86", "AJ9852", "A8"), "4NT", "1♠", "Pas", "2♦", "Pas", "2♠", "Pas", "3♠", "Pas", "3NT", "Pas", "4♣", "Pas", "4♥", "Pas");
            T("V45 1S-2D-3S (acici 6+ maca sicramali): 2 maca destegi -> 4S (3NT degil)", TestHelpers.ElOlustur("Q8", "J4", "AKJ962", "K54"), "4♠", "1♠", "Pas", "2♦", "Pas", "3♠", "Pas");
            T("V46 Splinter 4D sonrasi acici: karoda bos K9, 15hp -> 4S", TestHelpers.ElOlustur("AKJ85", "Q72", "K9", "K64"), "4♠", "1♠", "Pas", "2♣", "Pas", "2♠", "Pas", "4♦", "Pas");
            T("V47 Splinter 4D sonrasi acici: karoda deger yok, 18hp -> 4NT", TestHelpers.ElOlustur("AKJ85", "AQ2", "4", "KQ64"), "4NT", "1♠", "Pas", "2♣", "Pas", "2♠", "Pas", "4♦", "Pas");
            T("V48 1D-2C-2NT: 5C 4H 14hp -> 3NT (acicinin 4lu majoru yok, 3H degil)", TestHelpers.ElOlustur("Q83", "KJ84", "9", "AKJ52"), "3NT", "1♦", "Pas", "2♣", "Pas", "2NT", "Pas");
            T("V49 1D-2C-2NT: 3 karo 12hp dengeli -> 3NT (4D degil)", TestHelpers.ElOlustur("K83", "J4", "962", "AKJ52"), "3NT", "1♦", "Pas", "2♣", "Pas", "2NT", "Pas");
            T("V50 1D-2C-2H: 4 kupa fiti 17hp -> 3H (sluem ilgisi)", TestHelpers.ElOlustur("A3", "KJ84", "96", "AKQ54"), "3♥", "1♦", "Pas", "2♣", "Pas", "2♥", "Pas");
            T("V51 1D-2C-2H: 4 kupa fiti 12hp -> 4H", TestHelpers.ElOlustur("83", "KJ84", "96", "AKJ54"), "4♥", "1♦", "Pas", "2♣", "Pas", "2♥", "Pas");
            T("V52 1S-2D-2S-2NT: acici 5-5 (S+H) -> 3H (3NT degil)", TestHelpers.ElOlustur("AKJ85", "KQ972", "9", "K6"), "3♥", "1♠", "Pas", "2♦", "Pas", "2♠", "Pas", "2NT", "Pas");
            T("V53 3NT sonrasi acici 24hp -> 6NT", TestHelpers.ElOlustur("AKJ85", "AQ2", "K8", "AK6"), "6NT", "1♠", "Pas", "2♦", "Pas", "2♠", "Pas", "3NT", "Pas");
            T("V54 3NT sonrasi acici 17hp -> 4NT (niceliksel)", TestHelpers.ElOlustur("AKJ85", "Q72", "98", "AK6"), "4NT", "1♠", "Pas", "2♦", "Pas", "2♠", "Pas", "3NT", "Pas");
            T("V55 3NT sonrasi acici 13hp -> Pas", TestHelpers.ElOlustur("AKJ85", "Q72", "98", "K64"), "Pas", "1♠", "Pas", "2♦", "Pas", "2♠", "Pas", "3NT", "Pas");
            T("V56 4NT niceliksele cevapci 17hp -> 6NT", TestHelpers.ElOlustur("Q63", "K8", "AKJ985", "A8"), "6NT", "1♠", "Pas", "2♦", "Pas", "2♠", "Pas", "3NT", "Pas", "4NT", "Pas");
            T("V57 4NT niceliksele cevapci 15hp -> Pas", TestHelpers.ElOlustur("K63", "K6", "AJ9852", "A8"), "Pas", "1♠", "Pas", "2♦", "Pas", "2♠", "Pas", "3NT", "Pas", "4NT", "Pas");
            T("V58 1S-(2H)-?: 5D 13hp 2 maca -> 3D serbest artirma (GF)", TestHelpers.ElOlustur("83", "K4", "AQJ962", "K54"), "3♦", "1♠", "2♥");
            T("V59 1S-(2D)-?: 6C 13hp -> 3C", TestHelpers.ElOlustur("83", "K4", "96", "AKQJ952"), "3♣", "1♠", "2♦");
            T("V60 1S-(2H)-?: 5D 11hp -> 3D degil", TestHelpers.ElOlustur("83", "K4", "AQJ962", "954"), "Pas", "1♠", "2♥");
            T("V61 1S-(2H)-3D-P: acici kupa durdurucusu, 14hp -> 3NT", TestHelpers.ElOlustur("AKJ85", "K72", "98", "K64"), "3NT", "1♠", "2♥", "3♦", "Pas");
            T("V62 1S-(2H)-3D-P: acici 6 maca, durdurucu yok -> 3S", TestHelpers.ElOlustur("AKJ854", "972", "98", "K6"), "3♠", "1♠", "2♥", "3♦", "Pas");
            T("V63 1S-(2H)-3D-P: acici 3 karo, durdurucu yok -> 4D", TestHelpers.ElOlustur("AKJ85", "972", "K98", "K6"), "4♦", "1♠", "2♥", "3♦", "Pas");
            T("V64 1S-(2H)-3D-P-3S-P: 2 maca -> 4S", TestHelpers.ElOlustur("83", "K4", "AQJ962", "K54"), "4♠", "1♠", "2♥", "3♦", "Pas", "3♠", "Pas");
            T("V65 1S-(2H)-3D-P-3NT-P: pas", TestHelpers.ElOlustur("83", "K4", "AQJ962", "K54"), "Pas", "1♠", "2♥", "3♦", "Pas", "3NT", "Pas");
            T("V66 1S-(X): 13hp, tekil maca, 5 karo -> Rdbl (3NT degil)", TestHelpers.ElOlustur("8", "K43", "AQJ962", "K54"), "Rdbl", "1♠", "Dbl");
            T("V67 1S-(X): 8hp, tekil maca, 5 karo -> 2D (non-forsing)", TestHelpers.ElOlustur("8", "K43", "QJ9862", "J54"), "2♦", "1♠", "Dbl");
            T("V68 1S-(X): 12hp dengeli, 2 maca -> Rdbl", TestHelpers.ElOlustur("83", "AQ4", "KQ96", "K542"), "Rdbl", "1♠", "Dbl");
            T("V69 1D-1S: kapali 7 karo, durdurucular, 17hp -> 3NT sicramali (Hardy)", TestHelpers.ElOlustur("7", "K85", "AKQJ108", "A54"), "3NT", "1♦", "Pas", "1♠", "Pas");
            T("V70 1D-1S: 7 karo ama sinek durdurucusu yok -> 3NT degil", TestHelpers.ElOlustur("7", "K85", "AKQJ108", "J54"), "2♦", "1♦", "Pas", "1♠", "Pas");
            T("V71 1H-1S: 5-5 (H+C) tekli karo 17hp -> 2C (2NT degil)", TestHelpers.ElOlustur("94", "AKQ85", "2", "AKJ54"), "2♣", "1♥", "Pas", "1♠", "Pas");
            T("V72 RKCB: 5 kilit kart + kiz (3 kilit kart cevabi 0 degil) -> 5NT (GSF)", TestHelpers.ElOlustur("Q963", "A32", "K4", "AKJ5"), "5NT", "1♠", "Pas", "2NT", "Pas", "3♠", "Pas", "3NT", "Pas", "4♦", "Pas", "4NT", "Pas", "5♦", "Pas");
            T("V73 RKCB: 3 kilit kart cevabi ve As eksik -> 6♠ (7 degil)", TestHelpers.ElOlustur("Q963", "A32", "K4", "KJ65"), "6♠", "1♠", "Pas", "2NT", "Pas", "3♠", "Pas", "4♠", "Pas", "4NT", "Pas", "5♣", "Pas");
            T("V74 1S-3D(Bergen limit)-: 19hp 5 kozlu acici -> 4NT (slem)", TestHelpers.ElOlustur("AKJ87", "K5", "AQ5", "Q32"), "4NT", "1♠", "Pas", "3♦", "Pas");
            T("V75 1S-3D-4NT-5C: koz Maca anlasildi, 5NT degil", TestHelpers.ElOlustur("AKJ87", "K5", "AQ5", "Q32"), "5♠", "1♠", "Pas", "3♦", "Pas", "4NT", "Pas", "5♣", "Pas");
            T("V76 Gerber: 4 as + 36hp -> 5C (kral sor), dogrudan 7NT degil", TestHelpers.ElOlustur("QJ4", "AQ5", "AK43", "AQ5"), "5♣", "1NT", "Pas", "4♣", "Pas", "4♥", "Pas");
            T("V77 Gerber kral cevabi: 3 papaz -> 5NT", TestHelpers.ElOlustur("AK5", "KJ4", "QJ52", "K43"), "5NT", "1NT", "Pas", "4♣", "Pas", "4♥", "Pas", "5♣", "Pas");
            T("V78 1NT-4NT niceliksel: 16hp -> 6NT kabul (GSF degil)", TestHelpers.ElOlustur("AK5", "KJ4", "QJ52", "Q43"), "6NT", "1NT", "Pas", "4NT", "Pas");
            T("V79 2C-2NT(poz): 25hp dengeli acici -> 6NT", TestHelpers.ElOlustur("AKQ", "AKJ", "KQ52", "K43"), "6NT", "2♣", "Pas", "2NT", "Pas");
            T("V80 2C-2D-2NT: 14hp cevapci -> 6NT", TestHelpers.ElOlustur("K54", "QJ5", "AJ4", "QJ52"), "6NT", "2♣", "Pas", "2♦", "Pas", "2NT", "Pas");
            T("V81 Cue-bid cevabi: ortak 4D cue, K(kupa) ikinci tur kontrol -> 4H", TestHelpers.ElOlustur("AKJ87", "K5", "AQ5", "Q32"), "4♥", "1♠", "Pas", "2NT", "Pas", "3♠", "Pas", "4♦", "Pas");
            T("V82 Cue-bid cevabi: ortak 4D cue, kontrol gosterilemiyor (4C atlandi) -> 4S", TestHelpers.ElOlustur("AKJ87", "Q5", "K65", "A32"), "4♠", "1♠", "Pas", "2NT", "Pas", "3♠", "Pas", "4♦", "Pas");
            T("V83 Minor fit (karo) 1D-2C-2D-3D: 18hp As(maca) -> 3S cue-bid", TestHelpers.ElOlustur("A5", "K4", "AKJ62", "K432"), "3♠", "1♦", "Pas", "2♣", "Pas", "2♦", "Pas", "3♦", "Pas");
            T("V84 1D-1NT: 5-5 minor 20hp -> 3C (sicrama, Pas degil)", TestHelpers.ElOlustur("5", "K4", "AKJ62", "AKQ43"), "3♣", "1♦", "Pas", "1NT", "Pas");
            T("V85 1D-1S: 5-5 minor 20hp tekli maca -> 3C (3NT degil)", TestHelpers.ElOlustur("5", "K4", "AKJ62", "AKQ43"), "3♣", "1♦", "Pas", "1♠", "Pas");
            T("V86 1NT-(Dbl): 5 kupa zayif -> 2D transfer (sistem acik, Hardy)", TestHelpers.ElOlustur("5", "K8765", "984", "T842"), "2♦", "1NT", "Dbl");
            T("V87 1NT-(Dbl): 4-4 majorler 12hp -> 2C Stayman", TestHelpers.ElOlustur("KJ85", "K765", "K4", "Q94"), "2♣", "1NT", "Dbl");
            T("V88 1NT-(Dbl)-2C Stayman: acici 4 kupa -> 2H", TestHelpers.ElOlustur("KQ4", "AQ52", "KJ4", "Q75"), "2♥", "1NT", "Dbl", "2♣", "Pas");
            T("V89 1NT-(Dbl)-2D transfer: acici 2H ile tamamlar", TestHelpers.ElOlustur("KQ4", "AQ52", "KJ4", "Q75"), "2♥", "1NT", "Dbl", "2♦", "Pas");
            T("V90 1NT-(3D): 4-4 majorler 12hp -> negatif kontra", TestHelpers.ElOlustur("KJ85", "K765", "K4", "Q94"), "Dbl", "1NT", "3♦");
            T("V91 1NT-(3D): 5 maca 12hp -> 3S", TestHelpers.ElOlustur("KJ854", "K65", "K4", "Q94"), "3♠", "1NT", "3♦");
            T("V92 1NT-(3D)-Dbl-Pas: acici 4 maca -> 4S", TestHelpers.ElOlustur("KQ42", "K5", "QT4", "AJ75"), "4♠", "1NT", "3♦", "Dbl", "Pas");
            T("V93 1NT-(3D)-Dbl-Pas: majorsuz, karo durdurucu -> 3NT", TestHelpers.ElOlustur("KQ2", "K65", "K32", "AJ75"), "3NT", "1NT", "3♦", "Dbl", "Pas");
            T("V94 1D-(1H)-Dbl-(2H)-P-P: 13 HP, 4 maca -> 2S yeniden aç", TestHelpers.ElOlustur("J742", "QT", "K72", "AK74"), "2♠", "1♦", "1♥", "Dbl", "2♥", "Pas", "Pas");
            T("V95 1H-(P)-1S-(2NT unusual)-3S: 4 karo destek -> 4D", TestHelpers.ElOlustur("A82", "T972", "K753", "J5"), "4♦", "1♥", "Pas", "1♠", "2NT", "3♠");
            T("V96 1H-(1S)-2H-3S: 6 maca, 10 HP + kisalik -> 4S", TestHelpers.ElOlustur("KT8743", "4", "75", "AK94"), "4♠", "1♥", "1♠", "2♥", "3♠", "Pas");
            T("V97 1C-(P)-?: 12 HP 5-4-2-2, 5 maca -> 1S (2C role degil)", TestHelpers.ElOlustur("KQT94", "K832", "T9", "A7"), "1♠", "1♣", "Pas");
            T("V98 1H-(P)-?: 5 maca + 4-4 minor, 8 HP -> 1S", TestHelpers.ElOlustur("AQJ72", "", "9874", "J986"), "1♠", "1♥", "Pas");
            T("V99 1D-(P)-?: 4 maca, 5 sinek, 6 HP -> 1S (1NT degil)", TestHelpers.ElOlustur("JT86", "73", "Q3", "QJT76"), "1♠", "1♦", "Pas");
            T("V100 1D-(P)-?: 4 maca + 4 karo destek, 7 HP -> 1S (2D degil)", TestHelpers.ElOlustur("9876", "3", "AJT4", "QT97"), "1♠", "1♦", "Pas");
            T("V101 1NT-(3H): 5 maca, oyun degeri -> 3S", TestHelpers.ElOlustur("KQ652", "K5", "K32", "A75"), "3♠", "1NT", "3♥");
            T("V102 1NT-(3H): 4 kupa, oyun degeri -> ceza kontrasi", TestHelpers.ElOlustur("K65", "QJ98", "K32", "AJ5"), "Dbl", "1NT", "3♥");
            T("V103 1NT-(3H): kupa durdurucu -> 3NT", TestHelpers.ElOlustur("KQ5", "K65", "J32", "AQ75"), "3NT", "1NT", "3♥");
            T("V104 1NT-(3S): 5 kupa, oyun degeri -> 4H", TestHelpers.ElOlustur("K5", "KQ652", "K32", "A75"), "4♥", "1NT", "3♠");
            T("V105 1NT-(3S): zayif el -> Pas", TestHelpers.ElOlustur("652", "K65", "AJ32", "975"), "Pas", "1NT", "3♠");
            TS("V106 1H-1S-1NT: 12 HP 7 karo -> 3D davet (Pas degil)", TestHelpers.ElOlustur("AKJ6", "98", "AT87653", ""), "3♦", "Pas", "1♥", "Pas", "1♠", "Pas", "1NT", "Pas");
            TS("V107 1H-1S-1NT: 7 HP 7 karo -> 2D oynamak icin", TestHelpers.ElOlustur("83", "98", "KQJ8765", "J4"), "2♦", "Pas", "1♥", "Pas", "1♠", "Pas", "1NT", "Pas");
            TS("V108 1H-1S-1NT-3D: 12 HP, KQJ karo destek -> 3NT kabul", TestHelpers.ElOlustur("83", "AT762", "KQJ", "Q109"), "3NT", "Pas", "1♥", "Pas", "1♠", "Pas", "1NT", "Pas", "3♦", "Pas");
            TS("V109 1H-1S-1NT-3D: 12 HP, QJ9 karo destek yok -> Pas", TestHelpers.ElOlustur("83", "AT762", "QJ9", "KQ10"), "Pas", "Pas", "1♥", "Pas", "1♠", "Pas", "1NT", "Pas", "3♦", "Pas");

            // 1♣-1♦-1♥-1NT: 1NT cevapçının rebid'i, İki Yönlü Checkback (açanın 1NT'si) devreye girmemeli
            TZ("1♣-1♦-1♥-1NT: açan 12 HP checkback 2NT demez", TestHelpers.ElOlustur("KQJ7", "J875", "103", "KQ10"), "Pas",
                "1♣", "Pas", "1♦", "Pas", "1♥", "Pas", "1NT", "Pas");
            // 1♦-(1♥): 6♠ 14 HP elde minör fit'e (5♦) atlamadan 6'lı majör söylenir (1♠)
            TZ("1♦-(1♥): 6♠ 14 HP ♦ 4'lü → 1♠ (5♦ değil)", TestHelpers.ElOlustur("K108542", "A2", "KJ93", "K"), "1♠",
                "1♦", "1♥");
            // 1♦-(1♥)-1♠-(Pas): açan rakibin ♥ rengini kendi rengi gibi (2♥) söylemez; ♦ rebid
            TZ("1♦-(1♥)-1♠-(Pas): açan 4-4-4-1 12 HP → 2♦ (2♥ cuebid değil)", TestHelpers.ElOlustur("9", "Q864", "AQ62", "A974"), "2♦",
                "1♦", "1♥", "1♠", "Pas");
            AcilisCevapTaramasi(8000);

            sonucEkle("");
            sonucEkle("  ÖZET: ✅ " + _gecen + " geçti, ❌ " + _kalan + " başarısız");
            sonucEkle("════════════════════════════════════════");
            return _kalan;
        }

        /// <summary>İki Yönlü Checkback kapalı anlaşmayla (genel mantık yedeği) test.</summary>
        private static void TS(string ad, List<Card> el, string beklenen, params string[] gecmis)
        {
            var an = OrtaklikAnlasmasi.Varsayilan();
            an.ZayifIki = true; an.TwoWayCheckback = false; an.NewMinorForcing = false;
            var durum = TestHelpers.DurumOlustur(el, Player.Guney, gecmis);
            durum.Anlasma = an;
            var motor = new IhaleMotoru(an);
            string r = motor.TeklifVer(durum);
            bool gecti = r == beklenen;
            if (gecti) _gecen++; else _kalan++;
            _yaz((gecti ? "✅ " : "❌ ") + ad + " → " + r + (gecti ? "" : "   [beklenen: " + beklenen + "]"));
        }

        private static void TZ(string ad, List<Card> el, string beklenen, params string[] gecmis)
        {
            var an = OrtaklikAnlasmasi.Varsayilan();
            an.ZayifIki = true;
            var durum = TestHelpers.DurumOlustur(el, Player.Guney, gecmis);
            durum.Anlasma = an;
            var motor = new IhaleMotoru(an);
            string r = motor.TeklifVer(durum);
            bool gecti = r == beklenen;
            if (gecti) _gecen++; else _kalan++;
            _yaz((gecti ? "✅ " : "❌ ") + ad + " → " + r + (gecti ? "" : "   [beklenen: " + beklenen + "]"));
        }

        /// <summary>
        /// Rastgele elde genel tutarlılık taraması (rakip Pas): ortak 1 seviyede MİNÖR açtığında cevaplayan
        /// (a) 5+ kartlı majörü varken NT / minör destek / aynı-kısa yeni minör demez,
        /// (b) 4'lü majörü (5'li yok) varken 6+ HP ile minör destek / 1NT demez. İhlal çıkarsa test düşer.
        /// </summary>
        private static void AcilisCevapTaramasi(int n)
        {
            var koltuk = new[] { Player.Guney, Player.Bati, Player.Kuzey, Player.Dogu };
            string[] renkler = { "Maça", "Kupa", "Karo", "Sinek" };
            var an = OrtaklikAnlasmasi.Varsayilan();
            int ihlal = 0, taranan = 0; var ornek = new List<string>();
            for (int seed = 1; seed <= n; seed++)
            {
                var r = new Random(seed * 7919);
                var dk = new List<Card>();
                foreach (var s in renkler) for (int v = 2; v <= 14; v++) dk.Add(new Card { Suit = s, Value = v });
                var kar = new List<Card>(dk); kar.Sort((x, y) => 0);
                for (int i = kar.Count - 1; i > 0; i--) { int j = r.Next(i + 1); var tmp = kar[i]; kar[i] = kar[j]; kar[j] = tmp; }
                var eller = new Dictionary<Player, List<Card>>();
                for (int i = 0; i < 4; i++) eller[koltuk[i]] = kar.GetRange(i * 13, 13);
                var m = new IhaleMotoru(an);
                var d = new IhaleDurumu { AktifOyuncu = koltuk[seed % 4], Anlasma = an };
                var l = new List<string>(); var who = new List<Player>(); int g = 0;
                try
                {
                    while (!d.IhaleBittiMi() && g++ < 4)
                    {
                        d.AktifOyuncuEli = eller[d.AktifOyuncu]; who.Add(d.AktifOyuncu);
                        string tk = m.TeklifVer(d); l.Add(tk); d.HamleEkle(tk);
                    }
                }
                catch (Exception) { continue; }
                int io = l.FindIndex(x => x != "Pas");
                if (io < 0 || io + 2 >= l.Count) continue;
                string op = l[io];
                if (op != "1♣" && op != "1♦") continue;
                if (l[io + 1] != "Pas") continue;
                var ep = eller[who[io + 2]]; string c = l[io + 2]; int hp = ElDegerlendirici.HCP(ep);
                taranan++;
                if (hp < 6 || c == "Pas") continue;
                string osm = op.Substring(1);
                int sp = ElDegerlendirici.RenkUzunlugu(ep, "Maça"), he = ElDegerlendirici.RenkUzunlugu(ep, "Kupa");
                bool nt = c.EndsWith("NT"); string rs = c.Substring(1);
                bool destek = rs == osm;
                bool yeniMinor = (rs == "♣" || rs == "♦") && rs != osm;
                int yuz = yeniMinor ? ElDegerlendirici.RenkUzunlugu(ep, rs == "♣" ? "Sinek" : "Karo") : 0;
                int major = Math.Max(sp, he);
                bool kotu = (major >= 5 && (nt || destek || (yeniMinor && yuz <= major)))
                         || (major == 4 && (destek || (nt && c == "1NT")));
                if (kotu) { ihlal++; if (ornek.Count < 3) ornek.Add("#" + seed + " " + op + "-(P)-" + c + " [" + ep.Count + "k ♠" + sp + " ♥" + he + " " + hp + "HP]"); }
            }
            bool gecti = ihlal == 0;
            if (gecti) _gecen++; else _kalan++;
            _yaz((gecti ? "✅ " : "❌ ") + "TARAMA 1m-(P)-cevap: majör önceliği (" + taranan + " el)" + (gecti ? "" : " → " + ihlal + " ihlal: " + string.Join("; ", ornek)));
        }

        private static void TC(string ad, List<Card> el, string beklenen, params string[] gecmis)
        {
            var durum = TestHelpers.DurumOlustur(el, Player.Guney, gecmis);
            var an = OrtaklikAnlasmasi.Varsayilan();
            an.Cappelletti = true; an.Dont = false;
            var motor = new IhaleMotoru(an);
            string r = motor.TeklifVer(durum);
            bool gecti = r == beklenen;
            if (gecti) _gecen++; else _kalan++;
            _yaz((gecti ? "✅ " : "❌ ") + ad + " → " + r + (gecti ? "" : "   [beklenen: " + beklenen + "]"));
        }

        private static void R(string ad, List<Card> el, string koz, string[] atmaSirasi, int beklenenDeger, string beklenenRenk)
        {
            var yan = el.Where(c => c.Suit != koz).ToList();
            string acik;
            Card k = SinyalKurallari.RomenAtma(atmaSirasi.ToList(), yan, koz, null, out acik);
            bool gecti = beklenenDeger < 0 ? k == null : (k != null && k.Value == beklenenDeger && k.Suit == beklenenRenk);
            if (gecti) _gecen++; else _kalan++;
            _yaz((gecti ? "✅ " : "❌ ") + ad + " → " + (k == null ? "null" : k.Suit + " " + k.Value) + (gecti ? "" : "   [beklenen: " + (beklenenDeger < 0 ? "null" : beklenenRenk + " " + beklenenDeger) + "]"));
        }

        private static void Rk(string ad, bool kosul)
        {
            if (kosul) _gecen++; else _kalan++;
            _yaz((kosul ? "✅ " : "❌ ") + ad);
        }
        private static void T(string ad, List<Card> el, string beklenen, params string[] gecmis)
        {
            var durum = TestHelpers.DurumOlustur(el, Player.Guney, gecmis);
            var motor = new IhaleMotoru(OrtaklikAnlasmasi.Varsayilan());
            string r = motor.TeklifVer(durum);
            bool gecti = r == beklenen;
            if (gecti) _gecen++; else _kalan++;
            _yaz((gecti ? "✅ " : "❌ ") + ad + " → " + r + (gecti ? "" : "   [beklenen: " + beklenen + "]"));
        }
    }
}
