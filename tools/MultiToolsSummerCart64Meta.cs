// Multi Tools SummerCart64 - metadados dos jogos (metadata.ini).
//
// O firmware procura, nesta ordem (src/menu/rom_info.c):
//   1. <rom>.meta ao lado da ROM, se for um ZIP com metadata.ini dentro;
//   2. <rom>.metadata.ini ao lado da ROM;
//   3. menu\metadata\X\X\X\X\metadata.ini (código interno da ROM).
// Da seção [meta] ele usa name, author, release-date, osi-license, website, age-rating e
// short-desc. O editor mexe só nessas chaves (e em long-desc / description.txt) e mantém o
// resto do arquivo como está: comentários, [boxart], [cartart], seções traduzidas...

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

internal sealed class GameMeta
{
    public const string FileName = "metadata.ini";
    public const string DefaultLongDescName = "description.txt";
    public const int MaxValueBytes = 255;     // limite do leitor do firmware (INI_MAX_VALUE_LENGTH - 1)
    public const int ShortDescMax = 120;

    public static readonly string[] Keys = { "name", "author", "release-date", "osi-license", "website", "age-rating", "short-desc", "long-desc" };

    private static readonly Regex SectionLine = new Regex(@"^\s*\[([^\]]*)\]");
    private static readonly Regex KeyLine = new Regex(@"^\s*([^;#=\[\s][^=]*?)\s*=(.*)$");
    private static readonly Regex CommentedKeyLine = new Regex(@"^\s*[;#]\s*([A-Za-z][A-Za-z0-9_.-]*)\s*=");

    private readonly List<string> lines = new List<string>();
    public string Path;
    public bool Exists;

    // ----- onde fica ------------------------------------------------------------

    // Arquivo que o firmware vai ler para esta ROM. isZip = é um .meta (ZIP), que esta ferramenta não edita.
    public static string Locate(string romPath, RomInfo info, string sdRoot, out bool isZip)
    {
        isZip = false;
        string noExt = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(romPath), System.IO.Path.GetFileNameWithoutExtension(romPath));
        string meta = noExt + ".meta";
        if (File.Exists(meta) && IsZip(meta)) { isZip = true; return meta; }
        string beside = noExt + ".metadata.ini";
        if (File.Exists(beside)) return beside;
        return DatabasePath(info, sdRoot);
    }

    // menu\metadata\X\X\X\X\metadata.ini, ou null se o código da ROM não serve como nome de pasta.
    public static string DatabasePath(RomInfo info, string sdRoot)
    {
        if (info == null || info.GameCode == null || info.GameCode.Length != 4) return null;
        string dir = System.IO.Path.Combine(sdRoot, @"menu\metadata");
        char[] bad = System.IO.Path.GetInvalidFileNameChars();
        foreach (char c in info.GameCode)
        {
            if (c == ' ' || c == '.' || Array.IndexOf(bad, c) >= 0) return null;
            dir = System.IO.Path.Combine(dir, c.ToString());
        }
        return System.IO.Path.Combine(dir, FileName);
    }

    private static bool IsZip(string path)
    {
        try
        {
            using (FileStream s = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                return s.ReadByte() == 'P' && s.ReadByte() == 'K';
            }
        }
        catch (Exception) { return false; }
    }

    // ----- ler -------------------------------------------------------------------

    public static GameMeta Load(string path)
    {
        GameMeta m = new GameMeta();
        m.Path = path;
        m.Exists = File.Exists(path);
        if (m.Exists) m.AddText(File.ReadAllText(path, new UTF8Encoding(false)));
        return m;
    }

    // Um metadata.ini que não está no disco (ex.: baixado da internet). Path fica null.
    public static GameMeta Parse(string text)
    {
        GameMeta m = new GameMeta();
        m.AddText(text ?? "");
        return m;
    }

    private void AddText(string text)
    {
        if (text.Length > 0 && text[0] == '﻿') text = text.Substring(1);
        foreach (string l in text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n')) lines.Add(l);
        if (lines.Count > 0 && lines[lines.Count - 1].Length == 0) lines.RemoveAt(lines.Count - 1);
    }

    // O arquivo inteiro como texto (LF), como Save() gravaria.
    public string Text
    {
        get { return String.Join("\n", lines.ToArray()) + "\n"; }
    }

    // Valor de uma chave da seção [meta] (a última, como no firmware), ou "" se não houver.
    public string Get(string key)
    {
        string value = "";
        int start, end;
        if (!FindMeta(out start, out end)) return "";
        for (int i = start + 1; i < end; i++)
        {
            Match m = KeyLine.Match(lines[i]);
            if (m.Success && m.Groups[1].Value == key) value = ParseValue(m.Groups[2].Value);
        }
        return value;
    }

    // Mesma leitura do firmware (ini_parser.c): aspas com \" e \\, ou texto até ; ou #.
    private static string ParseValue(string raw)
    {
        string v = raw.TrimStart(' ', '\t');
        if (v.Length > 0 && (v[0] == '"' || v[0] == '\''))
        {
            char q = v[0];
            StringBuilder sb = new StringBuilder();
            for (int i = 1; i < v.Length; i++)
            {
                char c = v[i];
                if (c == q) break;
                if (c == '\\' && i + 1 < v.Length && (v[i + 1] == q || v[i + 1] == '\\')) { sb.Append(v[i + 1]); i++; continue; }
                sb.Append(c);
            }
            return sb.ToString();
        }
        int cut = v.IndexOfAny(new char[] { ';', '#' });
        if (cut >= 0) v = v.Substring(0, cut);
        return v.TrimEnd(' ', '\t');
    }

    // ----- alterar ---------------------------------------------------------------

    // Grava (ou tira, se vazio) uma chave em [meta], mexendo só nas linhas dessa chave.
    public void Set(string key, string value)
    {
        value = (value ?? "").Replace("\r", " ").Replace("\n", " ");
        int start, end;
        if (!FindMeta(out start, out end))
        {
            if (value.Length == 0) return;
            int at = 0;
            lines.Insert(at, "[meta]");
            if (lines.Count > 1 && lines[1].Trim().Length > 0) lines.Insert(1, "");
            start = 0; end = 1;
        }

        int active = -1, commented = -1;
        for (int i = start + 1; i < end; i++)
        {
            Match m = KeyLine.Match(lines[i]);
            if (m.Success && m.Groups[1].Value == key)
            {
                if (active >= 0) { lines[active] = "; " + key + " = "; }   // repetida: só a última valia
                active = i;
                continue;
            }
            Match c = CommentedKeyLine.Match(lines[i]);
            if (c.Success && c.Groups[1].Value == key && commented < 0) commented = i;
        }

        if (value.Length == 0)
        {
            if (active >= 0) lines[active] = "; " + key + " = ";
            return;
        }
        string line = key + " = " + FormatValue(value);
        if (active >= 0) { lines[active] = line; return; }
        if (commented >= 0) { lines[commented] = line; return; }

        // Chave nova: logo depois da última chave (ativa ou comentada) da seção [meta].
        int after = start;
        for (int i = start + 1; i < end; i++)
        {
            if (KeyLine.IsMatch(lines[i]) || CommentedKeyLine.IsMatch(lines[i])) after = i;
        }
        lines.Insert(after + 1, line);
    }

    // Igual ao ini_save do firmware: aspas quando o valor tem ; # aspas ou espaço nas pontas.
    private static string FormatValue(string v)
    {
        bool quote = v.Length > 0 && (v[0] == ' ' || v[0] == '\t' || v[v.Length - 1] == ' ' || v[v.Length - 1] == '\t' ||
            v.IndexOfAny(new char[] { ';', '#', '"', '\'' }) >= 0);
        if (!quote) return v;
        return "\"" + v.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
    }

    private bool FindMeta(out int start, out int end)
    {
        start = -1; end = lines.Count;
        for (int i = 0; i < lines.Count; i++)
        {
            Match m = SectionLine.Match(lines[i]);
            if (!m.Success) continue;
            if (start >= 0) { end = i; return true; }
            if (m.Groups[1].Value == "meta") start = i;
        }
        return start >= 0;
    }

    // ----- gravar ----------------------------------------------------------------

    public void Save()
    {
        if (!Exists && lines.Count > 0 && !lines[0].StartsWith(";"))
        {
            lines.Insert(0, "; ROM metadata - https://n64brew.dev/wiki/ROM_Metadata");
            lines.Insert(1, "; Created by Multi Tools SummerCart64");
        }
        // O firmware pede LF; UTF-8 sem BOM.
        WriteText(Path, String.Join("\n", lines.ToArray()) + "\n");
        Exists = true;
    }

    public static void WriteText(string path, string text)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
        string part = path + ".part";
        File.WriteAllText(part, text, new UTF8Encoding(false));
        if (File.Exists(path)) File.Delete(path);
        File.Move(part, path);
    }

    // Arquivo da descrição longa (long-desc), na mesma pasta do metadata.ini.
    public string LongDescPath()
    {
        string name = System.IO.Path.GetFileName(Get("long-desc").Replace('/', '\\'));
        if (name.Length == 0) name = DefaultLongDescName;
        return System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Path), name);
    }

    public static int Utf8Bytes(string s) { return Encoding.UTF8.GetByteCount(s ?? ""); }

    // AAAA-MM-DD, ou AAAA-MM / AAAA quando o dia (ou o mês) não é conhecido. A firmware mostra o texto como está.
    public static bool IsValidDate(string s)
    {
        DateTime d;
        if (Regex.IsMatch(s, @"^\d{4}$")) return true;
        if (Regex.IsMatch(s, @"^\d{4}-\d{2}$")) s += "-01";
        return Regex.IsMatch(s, @"^\d{4}-\d{2}-\d{2}$") &&
            DateTime.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d);
    }
}
