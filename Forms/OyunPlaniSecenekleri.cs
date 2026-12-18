using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using BricKartOyunu.Class;

namespace BricKartOyunu.Forms
{
    // ═══════════════════════════════════════════════════════════════════════
    // SEÇENEK MODELİ
    // ═══════════════════════════════════════════════════════════════════════

    public enum DagitimKaynagi
    {
        KullaniciGirisi, Rastgele, RastgeleParsiyel, RastgeleOyun, RastgeleSlam,
        Uretilmis, NumaraliRastgele, Kozsuz
    }

    public enum EnIyiEl { Herhangi, KuzeyGuney, DoguBati, Kuzey, Dogu, Guney, Bati }

    public enum DagiticiSecimi { Donusumlu, Kuzey, Dogu, Guney, Bati }

    public enum OyunTuru { Duplicate, Rubber, ChicagoDuplicate, ChicagoRubber, TekEl }

    public enum IpucuGosterimi { Istendiginde, FarkliysaDuyur, FarkliysaGoster, HerZamanGoster }

    /// <summary>Oyun planı ayarlarının tutulduğu veri sınıfı.</summary>
    public class OyunPlaniSecenekleri
    {
        /// <summary>Kayıt biçimi sürümü (ileride alan değişirse eski dosyalar uyarlanır).</summary>
        public int SurumNo = 1;

        // Dağıtım sekmesi
        public DagitimKaynagi DagitimKaynagi = Forms.DagitimKaynagi.Rastgele;
        public EnIyiEl EnIyiEl = Forms.EnIyiEl.Herhangi;
        public DagiticiSecimi Dagitici = DagiticiSecimi.Donusumlu;
        public bool YeniBordNumaralari = false;
        /// <summary>Bord numarasının en fazla alabileceği değer (kulüp oturumundaki bord sayısı); sonrasında numara 1'e döner. Zon 16'lık döngüde kalır.</summary>
        public int BordSayisi = 16;
        /// <summary>"Kullanıcı girişi" kaynağında oynanacak bordların okunduğu PBN dosyası.</summary>
        public string PbnYolu = "";
        /// <summary>PBN dosyasında oyuna başlanacak bordun sıfır tabanlı indeksi (Dağılım Deposu'ndan seçilen bord).</summary>
        public int PbnBaslangic = 0;
        /// <summary>Oyuna başlanacak bord numarası (1 tabanlı; 0 = kaldığı yerden). Briç Oyna açılırken bir kez kullanılır, sonra sıfırlanır.</summary>
        public int IlkBordNo = 0;

        // Oyun sekmesi
        public OyunTuru OyunTuru = Forms.OyunTuru.Duplicate;
        public bool TekrarGorunmez = false;
        public bool TekrarHemen = false;
        public int YapayZekaGecikmesiSn = 0;           // 0, 1 veya 2
        public bool HizliOtomatikOyna = false;
        public bool HerZamanKontratIcinIhale = false;
        public bool OkuGosterme = false;
        public bool ElleriDondurme = false;
        public bool TekKartiOtomatikOyna = true;
        /// <summary>Yapay zekâ uzun düşünürken Seed panelinin altında geçen süre sayacını gösterir.</summary>
        public bool DusunmeSuresiniGoster = true;
        /// <summary>İhalede İpucu istenince açıklamalı ipucu penceresini (öneri, kural, HP, dağılım) gösterir; kapalıyken yalnızca öneri yanıp söner.</summary>
        public bool IpucuPenceresiniGoster = true;

        // Giriş sekmesi
        public IpucuGosterimi IpucuGosterimi = Forms.IpucuGosterimi.Istendiginde;
        public bool ElSonrasiDuraklat = true;
        public bool DosyadanIhaleyiGoster = false;
        public bool DosyadanOyunuGoster = false;
        public bool DosyadanTumElleriGoster = false;
        public bool IpuclariniSesliDuyur = true;
        public bool OyunVeIhaleyiSesliDuyur = false;
        public bool Selamlamalar = true;

        // Bord numaralaması: son oynanan bord (Yeni numara kapalıysa sonraki oturum buradan devam eder)
        public int SonBordNo = 0;

        // Oyuncu türleri: sıra Kuzey, Doğu, Güney, Batı (true = insan)
        public bool[] InsanMi = { false, false, true, false };

        // Oyuncu resimleri: sıra Kuzey, Doğu, Güney, Batı (boş = resim yok)
        public string[] ResimYollari = { "", "", "", "" };

        /// <summary>Kalıcı depodaki ad (dosya: %AppData%\BricKartOyunu\oyun_plani.json).</summary>
        public const string DepoAdi = "oyun_plani";

        /// <summary>Kayıtlı ayarları yükler; dosya yoksa ya da bozuksa varsayılanlar gelir.</summary>
        public static OyunPlaniSecenekleri Yukle()
        {
            var o = AyarDeposu.Yukle<OyunPlaniSecenekleri>(DepoAdi);
            o.Duzelt();
            return o;
        }

        /// <summary>Ayarları kalıcı olarak kaydeder. Başarılıysa true.</summary>
        public bool Kaydet()
        {
            Duzelt();
            return AyarDeposu.Kaydet(DepoAdi, this);
        }

        /// <summary>Kayıtlı dosyayı siler; bir sonraki açılışta varsayılanlar kullanılır.</summary>
        /// <summary>Elle düzenlenmiş ya da eski dosyalardaki geçersiz değerleri onarır.</summary>
        private void Duzelt()
        {
            if (BordSayisi < 1 || BordSayisi > 99) BordSayisi = 16;
            if (InsanMi == null || InsanMi.Length != 4)
            {
                var yeni = new bool[] { false, false, true, false };
                if (InsanMi != null)
                    for (int i = 0; i < Math.Min(4, InsanMi.Length); i++) yeni[i] = InsanMi[i];
                InsanMi = yeni;
            }
            if (ResimYollari == null || ResimYollari.Length != 4)
            {
                var yeni = new string[] { "", "", "", "" };
                if (ResimYollari != null)
                    for (int i = 0; i < Math.Min(4, ResimYollari.Length); i++) yeni[i] = ResimYollari[i] ?? "";
                ResimYollari = yeni;
            }
            for (int i = 0; i < 4; i++) if (ResimYollari[i] == null) ResimYollari[i] = "";
            if (YapayZekaGecikmesiSn < 0) YapayZekaGecikmesiSn = 0;
            if (YapayZekaGecikmesiSn > 2) YapayZekaGecikmesiSn = 2;
            if (SurumNo < 1) SurumNo = 1;
        }

        /// <summary>Yapay zekâ kart/ihale gecikmesi (ms). 0 sn = anlık sayılır (30 ms).</summary>
        public int AiGecikmesiMs()
        {
            return YapayZekaGecikmesiSn <= 0 ? 30 : YapayZekaGecikmesiSn * 1000;
        }

        /// <summary>Otomatik oynatma (tüm eller AI) adım gecikmesi (ms).</summary>
        public int OtomatikOynaGecikmesiMs()
        {
            return HizliOtomatikOyna ? 10 : AiGecikmesiMs();
        }

        /// <summary>Bord numarasına göre fiziksel dağıtıcı (Dönüşümlü: 1=Kuzey, 2=Doğu, 3=Güney, 4=Batı...).</summary>
        public Player FizikselDagitici(int bordNo)
        {
            switch (Dagitici)
            {
                case DagiticiSecimi.Kuzey: return Player.Kuzey;
                case DagiticiSecimi.Dogu: return Player.Dogu;
                case DagiticiSecimi.Guney: return Player.Guney;
                case DagiticiSecimi.Bati: return Player.Bati;
            }
            Player[] sira = { Player.Kuzey, Player.Dogu, Player.Guney, Player.Bati };
            return sira[(((bordNo - 1) % 4) + 4) % 4];
        }

        public OyunPlaniSecenekleri Klonla()
        {
            var k = (OyunPlaniSecenekleri)MemberwiseClone();
            k.InsanMi = (bool[])InsanMi.Clone();
            k.ResimYollari = (string[])ResimYollari.Clone();
            return k;
        }
    }

    /// <summary>PBN dosyasından okunan tek bord.</summary>
    public class PbnBord
    {
        public string Ad = "";
        /// <summary>[Description] etiketi varsa açıklama (yoksa boş).</summary>
        public string Aciklama = "";
        public bool DagiticiVar;
        public Player Dagitici;                      // fiziksel koltuk
        public string[] El = new string[4];          // fiziksel Kuzey, Doğu, Güney, Batı: "S.H.D.C"
        /// <summary>[North]/[East]/[South]/[West] etiketlerindeki oyuncu adları (fiziksel Kuzey, Doğu, Güney, Batı); yoksa boş.</summary>
        public string[] Oyuncu = { "", "", "", "" };
    }

    /// <summary>Basit PBN okuyucu: [Deal], [Dealer], [Event] etiketlerini okur.</summary>
    public static class PbnOkuyucu
    {
        private static string _yol; private static DateTime _zaman; private static List<PbnBord> _onbellek;
        private static readonly Regex Etiket = new Regex("^\\[(\\w+)\\s+\"(.*)\"\\]\\s*$");

        public static List<PbnBord> Oku(string yol)
        {
            var liste = new List<PbnBord>();
            if (string.IsNullOrEmpty(yol) || !File.Exists(yol)) return liste;
            DateTime z = File.GetLastWriteTimeUtc(yol);
            if (_onbellek != null && _yol == yol && _zaman == z) return _onbellek;

            string ad = "", deal = null, dealer = null, acik = "";
            var adlar = new[] { "", "", "", "" };
            foreach (var satir in File.ReadAllLines(yol))
            {
                var m = Etiket.Match(satir.Trim());
                if (!m.Success) continue;
                string tag = m.Groups[1].Value, deger = m.Groups[2].Value;
                if ((tag == "Event" || tag == "Deal") && deal != null)
                {
                    var b = Coz(deal, dealer, ad, acik);
                    if (b != null) { b.Oyuncu = adlar; liste.Add(b); }
                    ad = ""; deal = null; dealer = null; acik = ""; adlar = new[] { "", "", "", "" };
                }
                if (tag == "Event") ad = deger;
                else if (tag == "Description") acik = deger;
                else if (tag == "Dealer") dealer = deger;
                else if (tag == "Deal") deal = deger;
                else if (tag == "North") adlar[0] = OyuncuAdiTemizle(deger);
                else if (tag == "East") adlar[1] = OyuncuAdiTemizle(deger);
                else if (tag == "South") adlar[2] = OyuncuAdiTemizle(deger);
                else if (tag == "West") adlar[3] = OyuncuAdiTemizle(deger);
            }
            if (deal != null)
            {
                var b = Coz(deal, dealer, ad, acik);
                if (b != null) { b.Oyuncu = adlar; liste.Add(b); }
            }
            _yol = yol; _zaman = z; _onbellek = liste;
            return liste;
        }

        /// <summary>
        /// Turnuva çıktısı PBN'lerinde aynı bord her masada ayrı kayıt olarak tekrarlanır (234 kayıt, ~26 bord).
        /// Sıralı oynarken aynı dağılımın art arda gelmemesi için her dağılımın ilk kaydı tutulur, sıra korunur.
        /// </summary>
        public static List<PbnBord> Tekil(List<PbnBord> bordlar)
        {
            var gorulen = new HashSet<string>();
            var sonuc = new List<PbnBord>();
            foreach (var b in bordlar)
                if (gorulen.Add(string.Join("|", b.El))) sonuc.Add(b);
            return sonuc;
        }

        /// <summary>PBN'de bilinmeyen oyuncu "-" ya da "?" yazılır: boş sayılır.</summary>
        private static string OyuncuAdiTemizle(string s)
        {
            s = (s ?? "").Trim();
            return s == "-" || s == "?" ? "" : s;
        }

        private static int KoltukNo(char c)
        {
            switch (char.ToUpperInvariant(c)) { case 'N': return 0; case 'E': return 1; case 'S': return 2; case 'W': return 3; }
            return -1;
        }

        private static PbnBord Coz(string deal, string dealer, string ad, string aciklama)
        {
            if (deal.Length < 3 || deal[1] != ':') return null;
            int bas = KoltukNo(deal[0]);
            if (bas < 0) return null;
            var eller = deal.Substring(2).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (eller.Length != 4) return null;
            var b = new PbnBord { Ad = ad, Aciklama = aciklama ?? "" };
            var gorulen = new HashSet<string>();
            for (int j = 0; j < 4; j++)
            {
                var renkler = eller[j].Replace("10", "T").Split('.');
                if (renkler.Length != 4) return null;
                int n = 0;
                for (int r = 0; r < 4; r++)
                {
                    if (renkler[r] == "-") renkler[r] = "";
                    foreach (char k in renkler[r])
                    {
                        if ("AKQJT98765432".IndexOf(char.ToUpperInvariant(k)) < 0) return null;
                        if (!gorulen.Add(r.ToString() + char.ToUpperInvariant(k))) return null;
                        n++;
                    }
                }
                if (n != 13) return null;
                b.El[(bas + j) % 4] = string.Join(".", renkler).ToUpperInvariant();
            }
            if (!string.IsNullOrEmpty(dealer) && KoltukNo(dealer[0]) >= 0)
            {
                b.DagiticiVar = true;
                b.Dagitici = new[] { Player.Kuzey, Player.Dogu, Player.Guney, Player.Bati }[KoltukNo(dealer[0])];
            }
            return b;
        }

        /// <summary>Bordu iç koltuk sırasıyla (Kuzey, Doğu, Güney, Batı) 52 kartlık desteye çevirir.</summary>
        public static List<string> Deste(PbnBord b)
        {
            var fizSira = new[] { Player.Kuzey, Player.Dogu, Player.Guney, Player.Bati };
            string[] sembol = { "S", "H", "D", "C" };
            var deste = new List<string>(52);
            foreach (var ic in fizSira)
            {
                int idx = Array.IndexOf(fizSira, KoltukHaritasi.Fiz(ic));
                var renkler = b.El[idx].Split('.');
                for (int r = 0; r < 4; r++)
                    foreach (char k in renkler[r])
                        deste.Add((k == 'T' ? "10" : k.ToString()) + sembol[r] + ".png");
            }
            return deste;
        }
    }
}
