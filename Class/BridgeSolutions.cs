using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;

namespace BricKartOyunu.Class
{
    // ═══════════════════════════════════════════════════════════════════════
    // bridgesoln.com (Bridge Solutions) sayfalarını ayrıştırır; PBN üretimi Vugraph sınıfındadır.
    //   /clubs                                  → kulüpler (<a class="ui-club-card" href=".../club/<kod>">)
    //   /club/<kod>                             → son turnuvalar (sayfadaki "var events = [...]" JSON'u)
    //   /club/<kod>/tournament/<no>             → çift sıralaması (…/pairsummary/<çiftNo> bağlantıları)
    //   …/tournament/<no>/pairsummary/<çiftNo>  → çiftin bordları; her satırdaki data-masa özniteliği:
    //        bord, dagitim "N:S.H.D.C …", dagitan, zon, kontrat, deklaran, sonuc, skor "NS +50", adlar{N,E,S,W}
    // Takım turnuvalarının yapısı farklıdır (stage/round), desteklenmez.
    // ═══════════════════════════════════════════════════════════════════════
    public static class BridgeSolutions
    {
        public const string SiteKoku = "https://bridgesoln.com";
        private const RegexOptions SL = RegexOptions.Singleline | RegexOptions.IgnoreCase;

        public static List<KulupOge> KulupListesiAyristir(string html)
        {
            var liste = new List<KulupOge>();
            var gorulen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Match m in Regex.Matches(html, @"<a\s+class=""ui-club-card""\s+href=""[^""]*/club/([^/""?#]+)""(.*?)</a>", SL))
            {
                string kod = m.Groups[1].Value;
                string ad = Vugraph.Temiz(Regex.Match(m.Groups[2].Value, @"<strong[^>]*>(.*?)</strong>", SL).Groups[1].Value);
                string yer = Vugraph.Temiz(Regex.Match(m.Groups[2].Value, @"<small[^>]*>(.*?)</small>", SL).Groups[1].Value);
                if (gorulen.Add(kod)) liste.Add(new KulupOge { Kod = kod, Ad = ad.Length > 0 ? ad : kod, Yer = yer });
            }
            return liste.OrderBy(k => k.Ad, StringComparer.Create(new CultureInfo("tr-TR"), true)).ToList();
        }

        /// <summary>Kulüp sayfasının listelediği turnuvalar (site yalnızca sonuncuları verir). EventId = turnuva adresi.</summary>
        public static List<TurnuvaOge> TakvimAyristir(string html)
        {
            var m = Regex.Match(html, @"var events\s*=\s*(\[.*?\]);", SL);
            if (!m.Success) throw new Exception("Kulüp sayfasında turnuva listesi bulunamadı.");
            var sonuc = new List<TurnuvaOge>();
            var ayar = new JsonSerializerSettings { DateParseHandling = DateParseHandling.None };
            foreach (var o in JsonConvert.DeserializeObject<JArray>(m.Groups[1].Value, ayar))
            {
                DateTime gun;
                if (!DateTime.TryParseExact((string)o["start"], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out gun)) continue;
                sonuc.Add(new TurnuvaOge { EventId = (string)o["url"], Ad = WebUtility.HtmlDecode((string)o["title"]), Gun = gun });
            }
            return sonuc.OrderBy(t => t.Gun).ThenBy(t => t.EventId, StringComparer.Ordinal).ToList();
        }

        /// <summary>Turnuva adı, tarihi ve çiftleri. Bordlar, çift seçilince çift sayfasından okunur.</summary>
        public static TurnuvaBilgisi TurnuvaAyristir(string html, string adres)
        {
            var t = new TurnuvaBilgisi { EventId = adres, Kaynak = adres };
            t.Ad = Vugraph.Temiz(Regex.Match(html, @"<h1[^>]*>(.*?)</h1>", SL).Groups[1].Value);
            // Tarih başlıkta "(17.12.2026)" ya da yalnız açıklama etiketinde "17.12.2026 tarihinde" biçiminde
            string baslik = Regex.Match(html, @"<title>(.*?)</title>", SL).Groups[1].Value;
            DateTime gun;
            if (DateTime.TryParseExact(TarihMetni(baslik, html), "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out gun))
                t.Tarih = gun;

            var gorulen = new HashSet<int>();
            foreach (Match satir in Regex.Matches(html, @"<tr\b.*?</tr>", SL))
            {
                string s = satir.Value;
                var bag = Regex.Match(s, @"href=""[^""]*/tournament/\d+(?:/[^""]*?)?/(imp)?pairsummary/(\d+)""", SL);
                if (!bag.Success) continue;
                var oyuncular = Regex.Matches(s, @"class=""ui-player__name"">(.*?)</span>", SL).Cast<Match>()
                                     .Select(x => Vugraph.Temiz(x.Groups[1].Value)).Where(x => x.Length > 0).ToArray();
                int no = int.Parse(bag.Groups[2].Value);
                if (oyuncular.Length == 0 || !gorulen.Add(no)) continue;
                if (bag.Groups[1].Success) t.Puanlama = "IMP";
                t.Ciftler.Add(new CiftOge
                {
                    No = no,
                    Oyuncular = oyuncular,
                    Sira = Vugraph.Temiz(Regex.Match(s, @"<td class=""ui-rank"">(.*?)</td>", SL).Groups[1].Value),
                    Skor = Regex.Match(Vugraph.Temiz(Regex.Match(s, @"<td class=""ui-pct"">(.*?)</td>", SL).Groups[1].Value), @"^-?[\d.,]+").Value,   // yanındaki "Karışık" etiketi alınmaz
                    Adres = Regex.Match(bag.Value, @"""(.*)""").Groups[1].Value
                });
            }
            return t;
        }

        private static string TarihMetni(string baslik, string html)
        {
            var m = Regex.Match(baslik, @"\((\d{2}\.\d{2}\.\d{4})\)");
            if (!m.Success) m = Regex.Match(html, @"<meta[^>]*content=""[^""]*?(\d{2}\.\d{2}\.\d{4}) tarihinde");
            return m.Groups[1].Value;
        }

        /// <summary>Çift listesi olmayan (çok seanslı) turnuva sayfasındaki seans bağlantıları.</summary>
        public static List<TurnuvaOge> SeanslariAyristir(string html, string adres, DateTime gun)
        {
            var liste = new List<TurnuvaOge>();
            string kendisi = Regex.Match(adres, @"/tournament/(\d+)").Groups[1].Value;
            var gorulen = new HashSet<string> { kendisi };
            foreach (Match m in Regex.Matches(html, @"<a\b[^>]*href=""([^""]*/club/[^/""]+/tournament/(\d+))""[^>]*>(.*?)</a>", SL))
            {
                if (!gorulen.Add(m.Groups[2].Value)) continue;
                string ad = Vugraph.Temiz(m.Groups[3].Value);
                liste.Add(new TurnuvaOge { EventId = m.Groups[1].Value, Ad = ad.Length > 0 ? ad : "Turnuva " + m.Groups[2].Value, Gun = gun });
            }
            return liste;
        }

        /// <summary>Çift sayfasındaki bordlar. Okunamayanların nedeni <paramref name="atlananlar"/> listesine yazılır.</summary>
        public static List<BordDetayi> CiftinBordlari(string html, CiftOge cift, List<string> atlananlar)
        {
            var liste = new Dictionary<int, BordDetayi>();
            var oyuncular = new HashSet<string>(cift.Oyuncular.Select(Anahtar));
            foreach (Match m in Regex.Matches(html, @"data-masa=""([^""]*)""", SL))
            {
                var v = JsonConvert.DeserializeObject<JObject>(WebUtility.HtmlDecode(m.Groups[1].Value));
                int no = (int?)v["bord"] ?? 0;
                if (no <= 0 || liste.ContainsKey(no)) continue;

                string[] el;
                try
                {
                    el = Eller(Metin(v["dagitim"]));
                    Vugraph.DogrulaEller(el);
                }
                catch (Exception ex) { atlananlar.Add("Bord " + no + ": " + ex.Message); continue; }

                var b = new BordDetayi { No = no, El = el };
                string dagitan = Metin(v["dagitan"]).ToUpperInvariant();
                if (dagitan.Length == 1 && "NESW".Contains(dagitan)) b.Dagitici = dagitan[0];
                string zon = Metin(v["zon"]).ToUpperInvariant();
                b.Zon = zon == "ALL" || zon == "BOTH" ? "All" : zon == "NS" || zon == "EW" ? zon : "None";

                var adlar = v["adlar"] as JObject;
                for (int i = 0; i < 4; i++)
                    b.Isim[i] = adlar == null ? "" : Vugraph.Ascii(Metin(adlar["NESW"[i].ToString()]));

                bool dogudaBatida = adlar != null && (oyuncular.Contains(Anahtar(b.Isim[1])) || oyuncular.Contains(Anahtar(b.Isim[3])));
                b.Secili = Sonuc(v);
                if (dogudaBatida) b.Secili.EwCift = cift.No; else b.Secili.NsCift = cift.No;
                liste.Add(no, b);
            }

            // Tabloda olup el kaydı düğmesi bulunmayan bordlar
            foreach (Match m in Regex.Matches(html, @"/pairsummary/" + cift.No + @"/board/(\d+)""", SL))
            {
                int no = int.Parse(m.Groups[1].Value);
                string not = "Bord " + no + ": el kaydı yok.";
                if (!liste.ContainsKey(no) && !atlananlar.Any(a => a.StartsWith("Bord " + no + ":"))) atlananlar.Add(not);
            }
            return liste.Values.OrderBy(b => b.No).ToList();
        }

        private static string Anahtar(string ad) { return Vugraph.Ascii(ad).ToUpperInvariant(); }

        private static string Metin(JToken t) { return t == null || t.Type == JTokenType.Null ? "" : t.ToString().Trim(); }

        /// <summary>"N:S.H.D.C S.H.D.C …" dizisini K, D, G, B sırasına çevirir.</summary>
        private static string[] Eller(string dagitim)
        {
            var m = Regex.Match(dagitim.ToUpperInvariant(), @"^([NESW]):(.+)$");
            var parcalar = m.Success ? m.Groups[2].Value.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries) : new string[0];
            if (parcalar.Length != 4) throw new Exception("Eller yayınlanmamış.");
            int ilk = "NESW".IndexOf(m.Groups[1].Value, StringComparison.Ordinal);
            var el = new string[4];
            for (int i = 0; i < 4; i++) el[(ilk + i) % 4] = parcalar[i].Replace("-", "").Replace("10", "T");
            return el;
        }

        private static SahaSonucu Sonuc(JObject v)
        {
            string kontrat = Metin(v["kontrat"]);
            var skor = Regex.Match(Metin(v["skor"]), @"^(NS|EW)?\s*(.*)$", RegexOptions.IgnoreCase);
            string deger = skor.Groups[2].Value;
            string ns = skor.Groups[1].Value.ToUpperInvariant() == "EW" ? "" : deger;
            string ew = ns.Length == 0 ? deger : "";
            if (kontrat.StartsWith("Pas", StringComparison.OrdinalIgnoreCase)) { kontrat = ""; ns = "Pas"; }

            return Vugraph.SonucAyristir(new JObject
            {
                ["c"] = kontrat.Replace("*", "X"),
                ["by"] = Metin(v["deklaran"]),
                ["r"] = Metin(v["sonuc"]),
                ["s"] = new JArray(ns, ew)
            });
        }
    }
}
