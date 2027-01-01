// Identifica o jogo e baixa a capa do acervo libretro-thumbnails
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Threading;

class CoverRequest
{
    public string Path, Crc, Region;
    public CoverRequest(string path, string crc, string region) { Path = path; Crc = crc; Region = region; }
}

static class AutoCovers
{
    const string Site = "https://thumbnails.libretro.com/Nintendo%20-%20Nintendo%2064/Named_Boxarts/";
    // cópia do mesmo acervo no GitHub, usada quando o site principal não responde
    const string Mirror = "https://raw.githubusercontent.com/libretro-thumbnails/Nintendo_-_Nintendo_64/master/Named_Boxarts/";
    // A API de Trees precisa da árvore completa; o caminho da pasta é filtrado depois.
    const string MirrorList = "https://api.github.com/repos/libretro-thumbnails/Nintendo_-_Nintendo_64/git/trees/master?recursive=1";
    static int siteFailures;   // depois de duas falhas seguidas, começa pelo espelho

    // nome do jogo na base do Mupen64Plus, achado pelo CRC que está dentro da ROM
    static string GoodName(string engineDir, string crc)
    {
        var file = Path.Combine(engineDir, "mupen64plus.ini");
        if (crc.Length < 17 || !File.Exists(file)) return null;
        var wanted = "CRC=" + crc.Substring(0, 8) + " " + crc.Substring(9, 8);
        string name = null;
        foreach (var line in File.ReadLines(file))
        {
            if (line.StartsWith("[")) name = null;
            else if (line.StartsWith("GoodName=")) name = line.Substring(9);
            else if (line.Equals(wanted, StringComparison.OrdinalIgnoreCase)) return name;
        }
        return null;
    }
    // "Jogo (U) [!]" vira "Jogo (USA)", o padrão usado pelo acervo
    static IEnumerable<string> Names(string engineDir, string rom, string crc)
    {
        yield return Path.GetFileNameWithoutExtension(rom);
        var good = GoodName(engineDir, crc);
        if (good == null) yield break;
        good = Regex.Replace(good, @"\[[^\]]*\]|\(M\d+\)|\(V[\d.]+\)", "");
        good = good.Replace("(U)", "(USA)").Replace("(E)", "(Europe)").Replace("(J)", "(Japan)").Replace("(JU)", "(Japan, USA)");
        yield return Regex.Replace(good, @"\s+", " ").Trim();
    }

    // nomes que o acervo escreve de outro jeito: nome da base do motor, nome no acervo
    static readonly string[,] Aliases = {
        { "Snobow Kids", "Snowboard Kids" },
        { "Chou Snobow Kids", "Snowboard Kids" },
        { "Disney's Donald Duck - Goin' Quackers", "Donald Duck - Goin' Quackers" },
        { "Disney's Tarzan", "Tarzan" },
        { "Elmo's Letter Adventure", "Sesame Street - Elmo's Letter Adventure" },
        { "Elmo's Number Journey", "Sesame Street - Elmo's Number Journey" },
        { "Bass Hunter 64", "In-Fisherman - Bass Hunter 64" },
        { "Bomberman 64 - Arcade Edition", "Bomberman 64" },
        { "Ganbare Goemon - Mononoke Sugoroku", "Goemon - Mononoke Sugoroku" },
        { "Getter Love!!", "Getter Love!! - Cho Renai Party Game Tanjou" },
        { "Kira to Kaiketsu! 64 Tanteidan", "Kiratto Kaiketsu! 64 Tanteidan" },
        { "Kobe Bryant's NBA Courtside", "Kobe Bryant in NBA Courtside" },
        { "Looney Tunes - Duck Dodgers", "Daffy Duck Starring as Duck Dodgers" },
        { "The Legend of Zelda - Majora's Mask - Collector's Edition", "The Legend of Zelda - Majora's Mask" },
        { "Olympic Hockey Nagano '98", "Olympic Hockey 98" },
        { "Pikachu Genki Dechu", "Pikachuu Genki de Chuu" },
        { "Pocket Monsters Snap", "Pokemon Snap" },
        { "Pokemon Snap Station", "Pokemon Snap" },
        { "Puyo Puyo 4 - Puyo Puyo Party", "Puyo Puyoon Party" },
        { "Quake 64", "Quake" },
        { "Roadsters Trophy", "Roadsters" },
        { "Rockman Dash", "Rockman Dash - Hagane no Boukenshin" },
        { "Super Mario 64 - Shindou Edition", "Super Mario 64" },
        { "Tokisora Senshi Turok", "Jikuu Senshi Turok" },
        { "Transformers - Beast Wars Transmetal", "Transformers - Beast Wars Transmetals" },
        { "Uchhannanchan no Hono no Challenger - Denryu IraIra Bou", "Utchan Nanchan no Hono no Challenger - Denryuu Ira Ira Bou" },
        { "Wave Race 64", "Wave Race 64 - Kawasaki Jet Ski" },
        { "Wave Race 64 - Shindou Edition", "Wave Race 64 - Kawasaki Jet Ski" },
        { "Zelda no Densetsu - Toki no Ocarina - Zelda Collection Version", "Zelda no Densetsu - Toki no Ocarina" },
        { "FIFA - Road to World Cup 98 - World Cup heno Michi", "FIFA - Road to World Cup 98 - World Cup e no Michi" }
    };

    // só o título: sem região, versão, acentos, artigos e pontuação; "II" vira "2" e "ZER0" vira "ZERO"
    static string Key(string name)
    {
        var text = Regex.Replace(name, @"\([^)]*\)|\[[^\]]*\]", "").ToLowerInvariant().Normalize(NormalizationForm.FormD);
        text = new string(text.Where(c => c != '\'' && CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());
        text = Regex.Replace(text, "(?<=[a-z])0|0(?=[a-z])", "o");
        var words = Regex.Split(text, @"[^\p{L}\p{Nd}]+").Where(w => w != "" && w != "the" && w != "a" && w != "an" && w != "and")
            .Select(w => w == "ii" ? "2" : w == "iii" ? "3" : w);
        return string.Concat(words.ToArray());
    }

    static string Digits(string s) { return new string(s.Where(char.IsDigit).ToArray()); }

    // letras trocadas, faltando ou sobrando entre dois nomes
    static int Distance(string a, string b)
    {
        var row = Enumerable.Range(0, b.Length + 1).ToArray();
        for (int i = 1; i <= a.Length; i++)
        {
            int corner = row[0];
            row[0] = i;
            for (int j = 1; j <= b.Length; j++)
            {
                int up = row[j];
                row[j] = Math.Min(Math.Min(up, row[j - 1]) + 1, corner + (a[i - 1] == b[j - 1] ? 0 : 1));
                corner = up;
            }
        }
        return row[b.Length];
    }

    // nomes de arquivo do acervo. O índice fica em cache para acelerar novas buscas e permitir uso offline.
    static List<string> Index(List<string> log, string dataDir)
    {
        var cache = Path.Combine(dataDir, "libretro-index.txt");
        try
        {
            if (File.Exists(cache) && (DateTime.UtcNow - File.GetLastWriteTimeUtc(cache)).TotalDays < 14)
            {
                var saved = File.ReadAllLines(cache).Where(x => x.EndsWith(".png", StringComparison.OrdinalIgnoreCase)).ToList();
                if (saved.Count > 0) return saved;
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }

        List<string> result = null;
        try
        {
            var page = Encoding.UTF8.GetString(Fetch(Site));
            siteFailures = 0;
            result = Regex.Matches(page, "href=[\"']([^\"'?#]+\\.png)(?:\\?[^\"']*)?[\"']", RegexOptions.IgnoreCase)
                .Cast<Match>()
                .Select(m => Uri.EscapeDataString(Uri.UnescapeDataString(Path.GetFileName(m.Groups[1].Value))))
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (result.Count == 0) result = null;
        }
        catch (WebException ex) { Note(log, "Lista do acervo: " + ex.Message); }

        if (result == null)
        {
            try
            {
                var json = Encoding.UTF8.GetString(Fetch(MirrorList));
                result = Regex.Matches(json, "\"path\"\\s*:\\s*\"([^\"]+\\.png)\"", RegexOptions.IgnoreCase)
                    .Cast<Match>()
                    .Select(m => m.Groups[1].Value.Replace('\\', '/'))
                    .Where(path => path.StartsWith("Named_Boxarts/", StringComparison.OrdinalIgnoreCase))
                    .Select(path => Uri.EscapeDataString(Uri.UnescapeDataString(Path.GetFileName(path))))
                    .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                if (result.Count == 0) result = null;
            }
            catch (WebException ex) { Note(log, "Lista do espelho: " + ex.Message); }
        }

        if (result != null && result.Count > 0)
        {
            try { File.WriteAllLines(cache, result.ToArray()); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return result;
        }

        // Mesmo sem internet, aproveita um índice antigo se houver.
        try { if (File.Exists(cache)) return File.ReadAllLines(cache).Where(x => x.EndsWith(".png", StringComparison.OrdinalIgnoreCase)).ToList(); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return new List<string>();
    }

    static string RegionTag(string region)
    {
        if (region == "EUA") return "USA";
        if (region == "Japão") return "Japan";
        if (region == "Europa") return "Europe";
        if (region == "Brasil") return "Brazil";
        if (region == "Austrália") return "Australia";
        if (region == "Alemanha") return "Germany";
        if (region == "França") return "France";
        if (region == "Itália") return "Italy";
        if (region == "Espanha") return "Spain";
        if (region == "Holanda") return "Netherlands";
        if (region == "Canadá") return "Canada";
        if (region == "China") return "China";
        if (region == "Coreia") return "Korea";
        return "";
    }

    static bool HasRegionTag(string name, string tag)
    {
        if (tag == "") return false;
        return Regex.IsMatch(name, "\\((?:[^)]*[, ]\\s*)?" + Regex.Escape(tag) + "(?:[, ]|\\))", RegexOptions.IgnoreCase);
    }

    static int RegionScore(string file, string region)
    {
        var name = Uri.UnescapeDataString(file);
        var desired = RegionTag(region);
        bool beta = Regex.IsMatch(name, "Beta|Proto|Demo", RegexOptions.IgnoreCase);
        bool european = region == "Europa" || region == "Alemanha" || region == "França" || region == "Itália" || region == "Espanha" || region == "Holanda";
        int score = beta ? -20 : 0;
        if (HasRegionTag(name, desired)) score += 12;
        else if (HasRegionTag(name, "World")) score += 8;
        else if (HasRegionTag(name, "USA")) score += region == "EUA" || region == "" ? 6 : 2;
        else if (HasRegionTag(name, "Europe")) score += european ? 10 : 2;
        else if (HasRegionTag(name, "Japan")) score += region == "Japão" ? 6 : 1;
        return score;
    }

    static double Similarity(string a, string b)
    {
        if (a.Length == 0 || b.Length == 0) return 0;
        if (Digits(a) != Digits(b)) return 0;
        int length = Math.Max(a.Length, b.Length);
        double edit = 1.0 - (double)Distance(a, b) / length;
        var aa = Regex.Split(a, "(?<=[a-z])(?=[0-9])|(?<=[0-9])(?=[a-z])").Where(x => x.Length > 1).ToArray();
        var bb = Regex.Split(b, "(?<=[a-z])(?=[0-9])|(?<=[0-9])(?=[a-z])").Where(x => x.Length > 1).ToArray();
        double tokens = aa.Length == 0 || bb.Length == 0 ? 0 : (double)aa.Intersect(bb).Count() / Math.Max(aa.Length, bb.Length);
        return edit * 0.82 + tokens * 0.18;
    }

    // Encontra a capa por nome/CRC, compara títulos com tolerância a variações e prioriza a região real da ROM.
    static string Closest(List<string> index, List<string> names, string region)
    {
        if (index == null || index.Count == 0) return null;
        var keys = names.Select(Key).Where(k => k.Length > 0).Distinct().ToList();
        for (int i = 0; i < Aliases.GetLength(0); i++)
            if (keys.Contains(Key(Aliases[i, 0]))) keys.Add(Key(Aliases[i, 1]));

        var titles = index.ToLookup(h => Key(Uri.UnescapeDataString(h).Replace(".png", "")));
        var exact = keys.Where(titles.Contains).Distinct().SelectMany(k => titles[k]).Distinct().ToList();
        if (exact.Count > 0)
            return exact.OrderByDescending(h => RegionScore(h, region))
                .ThenBy(h => h.Length).FirstOrDefault();

        var best = new List<KeyValuePair<string, double>>();
        foreach (var key in keys.Where(k => k.Length >= 7))
        {
            var scored = titles.Select(t => new { Title = t.Key, Score = Similarity(key, t.Key) })
                .Where(t => t.Score >= 0.82)
                .OrderByDescending(t => t.Score).Take(3).ToList();
            if (scored.Count == 0) continue;
            // Exige uma diferença clara entre o primeiro e o segundo resultado para evitar capas erradas.
            if (scored.Count > 1 && scored[0].Score - scored[1].Score < 0.035) continue;
            best.Add(new KeyValuePair<string, double>(scored[0].Title, scored[0].Score));
        }
        if (best.Count == 0) return null;
        var top = best.OrderByDescending(x => x.Value).First();
        if (best.Count > 1 && top.Value - best.OrderByDescending(x => x.Value).Skip(1).First().Value < 0.035) return null;
        return titles[top.Key].OrderByDescending(h => RegionScore(h, region)).ThenBy(h => h.Length).FirstOrDefault();
    }

    // sem limite curto, uma conexão travada segura todas as outras capas
    class Web : WebClient
    {
        protected override WebRequest GetWebRequest(Uri address)
        {
            var r = base.GetWebRequest(address);
            r.Timeout = 15000;
            var http = r as HttpWebRequest;
            if (http != null) { http.ReadWriteTimeout = 15000; http.UserAgent = "Hexa4"; }
            return r;
        }
    }

    static byte[] Fetch(string url)
    {
        using (var web = new Web()) return web.DownloadData(url);
    }

    static void Note(List<string> log, string line) { lock (log) log.Add(line); }

    static string Escape(string name)
    {
        return Uri.EscapeDataString(Regex.Replace(name, "[&*/:`<>?\\\\|\\\"]", "_")) + ".png";
    }

    static bool Missing(WebException ex)
    {
        var r = ex.Response as HttpWebResponse;
        return r != null && r.StatusCode == HttpStatusCode.NotFound;
    }

    static bool IsImage(byte[] d)
    {
        return d.Length > 8 && (d[0] == 0x89 && d[1] == 'P' && d[2] == 'N' && d[3] == 'G' || d[0] == 0xFF && d[1] == 0xD8);
    }

    // null: a fonte não tem essa capa
    static byte[] FromMirror(string file, List<string> log)
    {
        try
        {
            for (int hop = 0; hop < 3; hop++)
            {
                var data = Fetch(Mirror + file);
                if (IsImage(data)) return data;
                // no GitHub, algumas capas são atalhos: o conteúdo é o nome do arquivo de verdade
                var other = data.Length < 300 ? Encoding.UTF8.GetString(data).Trim() : "";
                if (!other.EndsWith(".png")) break;
                file = Uri.EscapeDataString(other);
            }
        }
        catch (WebException ex) { if (!Missing(ex)) throw; }
        Note(log, "404: " + Mirror + file);
        return null;
    }

    static byte[] Get(string file, List<string> log)
    {
        if (siteFailures < 2)
            try
            {
                var data = Fetch(Site + file);
                siteFailures = 0;
                if (IsImage(data)) return data;
            }
            catch (WebException ex)
            {
                if (Missing(ex)) Note(log, "404: " + Site + file);
                else
                {
                    siteFailures++;
                    Note(log, "Site principal: " + ex.Message);
                }
            }
        // Um 404 no site principal não significa que o espelho também não tenha a capa.
        try { return FromMirror(file, log); }
        catch (WebException) { return FromMirror(file, log); }   // uma segunda tentativa
    }

    static bool Download(string file, string target, List<string> log)
    {
        var data = Get(file, log);
        if (data == null) return false;
        var temp = target + ".tmp";
        try
        {
            File.WriteAllBytes(temp, data);
            File.Move(temp, target);
            return true;
        }
        finally { File.Delete(temp); }
    }

    // games: pares de caminho da ROM e CRC
    public static void Run(string engineDir, string dataDir, List<CoverRequest> games, Action<string, int, int> arrived, Action<string> done)
    {
        var worker = new BackgroundWorker { WorkerReportsProgress = true };
        worker.DoWork += (s, e) =>
        {
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;   // TLS 1.2
            ServicePointManager.DefaultConnectionLimit = Math.Max(ServicePointManager.DefaultConnectionLimit, 4);
            siteFailures = 0;
            var dir = Path.Combine(dataDir, "capas");
            Directory.CreateDirectory(dir);
            var wanted = games.Where(g => !new[] { ".png", ".jpg", ".jpeg", ".bmp" }.Any(x => File.Exists(Path.Combine(dir, Path.GetFileNameWithoutExtension(g.Path)) + x)))
                // duas ROMs com o mesmo nome dividem a mesma capa
                .GroupBy(g => Path.GetFileNameWithoutExtension(g.Path), StringComparer.OrdinalIgnoreCase).Select(g => g.First()).ToList();
            int found = 0, missing = 0, finished = 0;
            var log = new List<string>();
            var index = new Lazy<List<string>>(() => Index(log, dataDir));
            Parallel.ForEach(wanted, new ParallelOptions { MaxDegreeOfParallelism = 4 }, g =>
            {
                var target = Path.Combine(dir, Path.GetFileNameWithoutExtension(g.Path)) + ".png";
                bool ok = false;
                var label = Path.GetFileNameWithoutExtension(g.Path);
                // um jogo com problema não pode parar os outros
                try
                {
                    var names = Names(engineDir, g.Path, g.Crc).ToList();
                    label = string.Join(" | ", names);
                    ok = names.Any(n => Download(Escape(n), target, log));
                    if (!ok)
                    {
                        var close = Closest(index.Value, names, g.Region);
                        ok = close != null && Download(close, target, log);
                    }
                    if (!ok) Note(log, "Sem capa: " + label);
                }
                catch (Exception ex) { Note(log, "Falha: " + label + ": " + ex.Message); }
                lock (log)
                {
                    if (ok) found++; else missing++;
                    worker.ReportProgress(++finished, new object[] { ok ? g.Path : null, wanted.Count });
                }
            });
            File.WriteAllLines(Path.Combine(dataDir, "capas_log.txt"), log.ToArray());
            e.Result = found + missing == 0 ? null : L.T("Capas baixadas: ") + found + L.T(". Não encontradas: ") + missing + ".";   // nada a fazer: fica a contagem de jogos
        };
        worker.ProgressChanged += (s, e) =>   // na janela principal, onde o cache é usado
        {
            var v = (object[])e.UserState;
            var rom = (string)v[0];
            if (rom != null) Covers.Forget(rom);
            arrived(rom, e.ProgressPercentage, (int)v[1]);
        };
        worker.RunWorkerCompleted += (s, e) => done(e.Error == null ? (string)e.Result : L.T("Não foi possível baixar as capas: ") + e.Error.Message);
        worker.RunWorkerAsync();
    }
}
