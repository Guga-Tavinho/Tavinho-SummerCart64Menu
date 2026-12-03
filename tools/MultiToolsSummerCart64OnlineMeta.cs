// Multi Tools SummerCart64 - metadados online.
//
// Baixa o metadata.ini (e o description.txt) de cada jogo da pasta "metadatas" do
// repositório do projeto no GitHub, pelo código da ROM:
//   metadatas/metadatas-PT-BR/N/K/T/E/metadata.ini   (também -EN e -ES)
// O idioma segue o idioma escolhido na ferramenta. Como o caminho sai direto do código,
// não precisa listar a pasta (nem gastar o limite da API do GitHub): o arquivo vem do
// raw.githubusercontent.com e, se ele falhar, do espelho do jsDelivr.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Windows.Forms;

internal sealed class OnlineMetaData
{
    public string Code;
    public string Language;   // "PT-BR", "EN" ou "ES"
    public string Text;       // metadata.ini como veio
    public GameMeta Meta;
    public string LongText;   // description.txt, ou null
}

internal static class OnlineMeta
{
    public const string Folder = "metadatas";
    public static readonly string PageUrl = "https://github.com/" + OnlineCatalog.Repo + "/tree/" + OnlineCatalog.Branch + "/" + Folder;
    private const string UserAgent = "MultiToolsSummerCart64";

    // Chaves que a busca online preenche (as que o menu do N64 mostra).
    public static readonly string[] Keys = { "name", "author", "release-date", "website", "age-rating", "short-desc", "osi-license" };

    static OnlineMeta()
    {
        // O .NET Framework 4 não liga o TLS 1.2 sozinho; o GitHub exige.
        try { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; } catch (Exception) { }
    }

    // Idioma dos metadados: o mesmo da ferramenta.
    public static string Language
    {
        get { return L.Code == "en" ? "EN" : L.Code == "es" ? "ES" : "PT-BR"; }
    }

    // Os códigos das pastas são letras maiúsculas e números (ex.: NKTE).
    public static bool ValidCode(string code)
    {
        if (code == null || code.Length != 4) return false;
        foreach (char c in code)
        {
            if (!((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9'))) return false;
        }
        return true;
    }

    private static string RelPath(string code, string language, string file)
    {
        return Folder + "/metadatas-" + language + "/" + code[0] + "/" + code[1] + "/" + code[2] + "/" + code[3] + "/" + file;
    }

    // Roda fora da thread da janela. null = não há metadados online para este código.
    // Sem internet (ou com o GitHub e o jsDelivr fora do ar), lança exceção.
    public static OnlineMetaData Fetch(string code, string language)
    {
        if (!ValidCode(code)) return null;
        string text = Get(RelPath(code, language, GameMeta.FileName));
        if (text == null) return null;
        OnlineMetaData d = new OnlineMetaData();
        d.Code = code;
        d.Language = language;
        d.Text = text.Replace("\r\n", "\n").Replace('\r', '\n');
        d.Meta = GameMeta.Parse(d.Text);
        if (d.Meta.Get("name").Length == 0 && d.Meta.Get("short-desc").Length == 0) return null;
        string[] parts = d.Meta.Get("long-desc").Replace('\\', '/').Split('/');
        string longName = parts[parts.Length - 1].Trim();
        if (longName.Length > 0)
        {
            try
            {
                string t = Get(RelPath(code, language, longName));
                if (t != null) d.LongText = t.Replace("\r\n", "\n").Replace('\r', '\n').TrimEnd();
            }
            catch (Exception) { }   // sem a descrição longa ainda dá para usar o resto
        }
        return d;
    }

    // Texto de um arquivo do repositório; null se ele não existe (404).
    private static string Get(string rel)
    {
        string[] urls = {
            "https://raw.githubusercontent.com/" + OnlineCatalog.Repo + "/" + OnlineCatalog.Branch + "/" + rel,
            "https://cdn.jsdelivr.net/gh/" + OnlineCatalog.Repo + "@" + OnlineCatalog.Branch + "/" + rel,
        };
        Exception first = null;
        foreach (string url in urls)
        {
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                req.UserAgent = UserAgent;
                req.Timeout = 20000;
                req.ReadWriteTimeout = 20000;
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (StreamReader r = new StreamReader(resp.GetResponseStream(), new UTF8Encoding(false)))
                {
                    string s = r.ReadToEnd();
                    if (s.Length > 0 && s[0] == '﻿') s = s.Substring(1);
                    return s;
                }
            }
            catch (WebException ex)
            {
                HttpWebResponse resp = ex.Response as HttpWebResponse;
                if (resp != null && (int)resp.StatusCode == 404) return null;
                if (first == null) first = ex;
            }
        }
        throw new Exception(L.T("Não foi possível acessar o GitHub: ") + first.Message);
    }

    // Grava os metadados baixados no cartão. Arquivo novo: cópia do que veio. Arquivo que já
    // existe: troca só os campos que vieram preenchidos e mantém o resto (comentários, capas...).
    // Devolve o caminho do description.txt gravado, ou null.
    public static string Write(string metaPath, OnlineMetaData d)
    {
        GameMeta local = GameMeta.Load(metaPath);
        if (!local.Exists)
        {
            GameMeta.WriteText(metaPath, d.Text.TrimEnd('\n') + "\n");
            local = GameMeta.Load(metaPath);
        }
        else
        {
            foreach (string k in Keys)
            {
                string v = d.Meta.Get(k);
                if (v.Length > 0) local.Set(k, v);
            }
        }
        string longPath = null;
        if (!String.IsNullOrEmpty(d.LongText))
        {
            longPath = local.LongDescPath();
            GameMeta.WriteText(longPath, d.LongText + "\n");
            local.Set("long-desc", Path.GetFileName(longPath));
        }
        else if (local.Get("long-desc").Length > 0 && !File.Exists(local.LongDescPath()))
        {
            local.Set("long-desc", "");   // não deixa o menu apontar para um arquivo que não existe
        }
        local.Save();
        return longPath;
    }
}

internal sealed partial class MainForm
{
    private Button mOnline, metaOnlineAll;
    private bool metaOnlineBusy;

    private Button BuildMetaOnlineButton()
    {
        mOnline = Theme.SmallButton(L.T("Buscar online"));
        mOnline.Margin = new Padding(0, 4, 8, 6);
        mOnline.Click += delegate { FetchOnlineMeta(); };
        linkTips.SetToolTip(mOnline, L.T("Busca os metadados deste jogo no GitHub do projeto, pelo código da ROM, e preenche os campos. Confira e clique em Salvar."));
        return mOnline;
    }

    private Button BuildMetaOnlineAllButton()
    {
        metaOnlineAll = Theme.SmallButton(L.T("Buscar metadados online"));
        metaOnlineAll.Margin = new Padding(0, 2, 8, 0);
        metaOnlineAll.Click += delegate { DownloadMetaForChecked(); };
        return metaOnlineAll;
    }

    private bool CanFetchOnline(GameEntry g)
    {
        return g != null && g.Info != null && !g.MetaIsZip && g.MetaPath != null && OnlineMeta.ValidCode(g.Code);
    }

    private void UpdateMetaOnlineButtons()
    {
        if (mOnline != null) mOnline.Enabled = metaFile != null && !metaOnlineBusy && CanFetchOnline(metaGame);
        if (metaOnlineAll != null)
        {
            int n = CheckedMetaGames().Count;
            metaOnlineAll.Text = n > 0 ? L.F("Buscar metadados online ({0})", n) : L.T("Buscar metadados online");
            metaOnlineAll.Enabled = !running && !metaOnlineBusy && SdReady && n > 0;
            linkTips.SetToolTip(metaOnlineAll, n > 0
                ? L.T("Baixa do GitHub do projeto os metadados de cada jogo marcado e grava direto no cartão.")
                : L.T("Marque os jogos na lista (ou \"Todos\") para buscar os metadados deles."));
        }
    }

    // ----- um jogo: preenche os campos (o usuário confere e salva) ---------------------

    private void FetchOnlineMeta()
    {
        GameEntry g = metaGame;
        if (metaFile == null || g == null || metaOnlineBusy) return;
        if (!OnlineMeta.ValidCode(g.Code))
        {
            Warn(L.F("O código desta ROM ({0}) não tem metadados online.", g.Code), null);
            return;
        }
        string language = OnlineMeta.Language;
        metaOnlineBusy = true;
        UpdateMetaOnlineButtons();
        UseWaitCursor = true;
        SetStatus(L.F("Buscando os metadados de {0} no GitHub...", g.Name), Theme.Text);
        Thread t = new Thread(delegate()
        {
            OnlineMetaData d = null;
            string error = null;
            try { d = OnlineMeta.Fetch(g.Code, language); }
            catch (Exception ex) { error = ex.Message; }
            try
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    metaOnlineBusy = false;
                    UseWaitCursor = false;
                    UpdateMetaOnlineButtons();
                    if (error != null)
                    {
                        SetStatus(L.T("Não foi possível buscar os metadados online."), Theme.Error);
                        Warn(error, null);
                        return;
                    }
                    if (d == null)
                    {
                        SetStatus(L.F("Não há metadados online para {0}.", g.Name), Theme.Muted);
                        Warn(L.F("Não há metadados online para este jogo (código {0}).", g.Code) + "\n\n" + OnlineMeta.PageUrl, null);
                        return;
                    }
                    if (metaGame != g || metaFile == null) return;   // trocou de jogo enquanto buscava
                    FillFromOnline(d);
                    SetStatus(L.F("Metadados online de {0} preenchidos. Confira e clique em Salvar.", g.Name), Theme.Success);
                    EnqueueLog(L.F("Metadados online ({0}) de {1}: ", d.Language, g.Name) + OnlineMeta.PageUrl);
                });
            }
            catch (Exception) { }
        });
        t.IsBackground = true;
        t.Start();
    }

    private void FillFromOnline(OnlineMetaData d)
    {
        Dictionary<string, TextBox> boxes = new Dictionary<string, TextBox>();
        boxes["name"] = mName;
        boxes["author"] = mAuthor;
        boxes["release-date"] = mDate;
        boxes["website"] = mWebsite;
        boxes["osi-license"] = mLicense;
        boxes["short-desc"] = mShort;
        foreach (KeyValuePair<string, TextBox> b in boxes)
        {
            string v = d.Meta.Get(b.Key);
            if (v.Length > 0) b.Value.Text = v;
        }
        string age = d.Meta.Get("age-rating");
        if (age.Length > 0) FillAgeItems(age);
        if (!String.IsNullOrEmpty(d.LongText)) mLong.Text = d.LongText.Replace("\n", "\r\n");
        UpdateShortCount();
        UpdateMetaButtons();
    }

    // ----- vários jogos: grava direto no cartão -------------------------------------------

    private void RunOnlineMetaBatch(List<KeyValuePair<GameEntry, string>> chosen, string language)
    {
        string metadataRoot = Path.Combine(SdRoot, @"menu\metadata");
        List<string> notFound = new List<string>();
        int done = 0;
        RunJob(L.T("Baixando metadados online"), metadataRoot, Single(Step.InProcess(L.T("Metadados online"), delegate(JobContext ctx)
        {
            int n = chosen.Count;
            List<string> failed = new List<string>();
            for (int i = 0; i < n; i++)
            {
                ctx.ThrowIfCancelled();
                GameEntry g = chosen[i].Key;
                ctx.Report(L.F("Baixando metadados...  jogo {0} de {1}:  ", i + 1, n) + g.Name, (double)i / n);
                OnlineMetaData d;
                try { d = OnlineMeta.Fetch(g.Code, language); }
                catch (Exception ex)
                {
                    if (ctx.Cancelled) throw new OperationCanceledException();
                    // Sem internet não adianta seguir para os outros jogos.
                    throw new Exception(ex.Message + (done > 0 ? "\n\n" + L.F("{0} jogos já tinham sido gravados.", done) : ""));
                }
                if (d == null)
                {
                    notFound.Add(g.Name + " (" + g.Code + ")");
                    ctx.Log(L.T("  Sem metadados online: ") + g.Name + " (" + g.Code + ")");
                    continue;
                }
                try
                {
                    string longPath = OnlineMeta.Write(g.MetaPath, d);
                    done++;
                    ctx.Log(L.T("Metadados gravados: ") + g.MetaPath);
                    if (longPath != null) ctx.Log(L.T("Descrição longa gravada: ") + longPath);
                }
                catch (Exception ex)
                {
                    failed.Add(g.Name + ": " + ex.Message.Split('\n')[0].Trim());
                    ctx.Log(L.T("  ERRO: ") + g.Name + ": " + ex.Message.Replace("\n", " "));
                }
                finally
                {
                    GameEntry refresh = g;
                    BeginInvoke((MethodInvoker)delegate
                    {
                        try { GameLibrary.UpdateMedia(refresh, SdRoot); } catch (Exception) { }
                        RefreshGame(refresh);
                    });
                }
            }
            ctx.Report(L.T("Baixando metadados..."), 1);
            ctx.Log(L.F("Metadados online gravados em {0} de {1} jogos.", done, n));
            if (failed.Count > 0)
            {
                throw new Exception(L.F("{0} de {1} jogos receberam os metadados. Não deu certo em:\n\n", done, n) + String.Join("\n", failed.ToArray()));
            }
        })), delegate(bool ok)
        {
            foreach (KeyValuePair<GameEntry, string> m in chosen)
            {
                try { GameLibrary.UpdateMedia(m.Key, SdRoot); } catch (Exception) { }
                RefreshGame(m.Key);
            }
            RefreshMetaList();
            if (metaGame != null && !MetaDirty) ShowMeta(metaGame);
            if (ok && notFound.Count > 0)
            {
                List<string> shown = notFound.GetRange(0, Math.Min(10, notFound.Count));
                MessageBox.Show(this,
                    L.F("Metadados gravados em {0} de {1} jogos.", done, chosen.Count) + "\n\n" +
                    L.F(notFound.Count == 1 ? "{0} jogo não tem metadados online:" : "{0} jogos não têm metadados online:", notFound.Count) + "\n" +
                    String.Join("\n", shown.ToArray()) + (notFound.Count > shown.Count ? "\n..." : ""),
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        });
    }
}
