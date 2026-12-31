// Identifica o jogo e baixa a capa do acervo libretro-thumbnails
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;

static class AutoCovers
{
    const string Site = "https://thumbnails.libretro.com/Nintendo%20-%20Nintendo%2064/Named_Boxarts/";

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

    // só o título: sem região, versão, marcas e pontuação
    static string Key(string name)
    {
        return new string(Regex.Replace(name, @"\([^)]*\)|\[[^\]]*\]", "").ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
    }

    // nomes de arquivo (já codificados para URL) que o acervo tem de verdade
    static List<string> Index(List<string> log)
    {
        try
        {
            using (var web = Client())
                return Regex.Matches(web.DownloadString(Site), "href=\"([^\"?/]+\\.png)\"", RegexOptions.IgnoreCase)
                    .Cast<Match>().Select(m => m.Groups[1].Value).ToList();
        }
        catch (WebException ex) { log.Add("Lista do acervo: " + ex.Message); return new List<string>(); }
    }

    // o mais parecido: mesmo título, região do seu jogo, sem beta, nome mais curto
    static string Closest(List<string> index, List<string> names)
    {
        var all = string.Join(" ", names);
        var region = Regex.IsMatch(all, @"\((E|Europe)\b") ? "(Europe" : Regex.IsMatch(all, @"\((J|Japan)\b") ? "(Japan" : "(USA";
        var keys = names.Select(Key).Where(k => k.Length > 0).ToList();
        return index.Where(h => keys.Contains(Key(Uri.UnescapeDataString(h).Replace(".png", ""))))
            .OrderByDescending(h => Uri.UnescapeDataString(h).Contains(region))
            .ThenBy(h => Regex.IsMatch(Uri.UnescapeDataString(h), "Beta|Proto|Demo"))
            .ThenBy(h => h.Length).FirstOrDefault();
    }

    static WebClient Client()
    {
        var web = new WebClient { Encoding = System.Text.Encoding.UTF8 };
        web.Headers[HttpRequestHeader.UserAgent] = "Hexa4";
        return web;
    }

    static string Escape(string name)
    {
        return Uri.EscapeDataString(Regex.Replace(name, "[&*/:`<>?\\\\|\\\"]", "_")) + ".png";
    }

    static bool Download(string file, string target, List<string> log)
    {
        var temp = target + ".tmp";
        try
        {
            using (var web = Client()) web.DownloadFile(Site + file, temp);
            using (Image.FromFile(temp)) { }   // confere se veio mesmo uma imagem
            File.Move(temp, target);
            return true;
        }
        catch (WebException ex)
        {
            var r = ex.Response as HttpWebResponse;
            if (r != null && r.StatusCode == HttpStatusCode.NotFound) { log.Add("404: " + Site + file); return false; }
            throw;
        }
        finally { File.Delete(temp); }
    }

    // games: pares de caminho da ROM e CRC
    public static void Run(string engineDir, string dataDir, List<KeyValuePair<string, string>> games, Action<string> done)
    {
        var worker = new BackgroundWorker();
        var got = new List<string>();
        worker.DoWork += (s, e) =>
        {
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;   // TLS 1.2
            var dir = Path.Combine(dataDir, "capas");
            Directory.CreateDirectory(dir);
            int found = 0, missing = 0;
            var log = new List<string>();
            List<string> index = null;
            foreach (var g in games)
            {
                var target = Path.Combine(dir, Path.GetFileNameWithoutExtension(g.Key));
                if (new[] { ".png", ".jpg", ".jpeg", ".bmp" }.Any(x => File.Exists(target + x))) continue;
                var names = Names(engineDir, g.Key, g.Value).ToList();
                bool ok = names.Any(n => Download(Escape(n), target + ".png", log));
                if (!ok)
                {
                    if (index == null) index = Index(log);
                    var close = Closest(index, names);
                    ok = close != null && Download(close, target + ".png", log);
                }
                if (ok) { found++; got.Add(g.Key); }
                else { missing++; log.Add("Sem capa: " + string.Join(" | ", names)); }
            }
            File.WriteAllLines(Path.Combine(dataDir, "capas_log.txt"), log.ToArray());
            e.Result = found + missing == 0 ? null : L.T("Capas baixadas: ") + found + L.T(". Não encontradas: ") + missing + ".";   // nada a fazer: fica a contagem de jogos
        };
        worker.RunWorkerCompleted += (s, e) =>
        {
            foreach (var rom in got) Covers.Forget(rom);   // na janela principal, onde o cache é usado
            done(e.Error == null ? (string)e.Result : L.T("Não foi possível baixar as capas: ") + e.Error.Message);
        };
        worker.RunWorkerAsync();
    }
}
