// Multi Tools SummerCart64 - vídeos online.
//
// Lista os vídeos da pasta "videos" do repositório do projeto no GitHub, acha o vídeo
// de cada jogo pelo nome e baixa (os vídeos ficam no Git LFS, servidos por
// media.githubusercontent.com). Depois de baixado, o vídeo passa pela mesma conversão
// de um vídeo do computador.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

internal sealed class OnlineVideo
{
    public string FileName;   // "Mario Kart 64 (USA)-video.mp4"
    public string Title;      // "Mario Kart 64 (USA)"
    public string Url;
    public string Key;        // GameLibrary.MatchKey(Title)
    public string Search;     // texto para a busca (minúsculo, sem acento)
}

internal static class OnlineCatalog
{
    public const string Repo = "Guga-Tavinho/Tavinho-SummerCart64Menu";
    public const string Branch = "main";
    public const string Folder = "videos";
    public const string PageUrl = "https://github.com/" + Repo + "/tree/" + Branch + "/" + Folder;
    private const string UserAgent = "MultiToolsSummerCart64";
    private const string MediaBase = "https://media.githubusercontent.com/media/" + Repo + "/" + Branch + "/" + Folder + "/";

    static OnlineCatalog()
    {
        // O .NET Framework 4 não liga o TLS 1.2 sozinho; o GitHub exige.
        try { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; } catch (Exception) { }
    }

    public static bool IsUrl(string source)
    {
        return source != null && source.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
    }

    // Nome para mostrar de um vídeo do computador ou da internet.
    public static string SourceName(string source)
    {
        if (!IsUrl(source)) return Path.GetFileName(source);
        int slash = source.LastIndexOf('/');
        return Uri.UnescapeDataString(source.Substring(slash + 1));
    }

    // De onde veio a última lista (para mostrar ao usuário).
    public static string LastSource = "";

    // Roda fora da thread da janela. Tenta a API do GitHub (lista mais atual); se o GitHub
    // recusar (limite de 60 consultas por hora sem login), usa o espelho do jsDelivr; sem
    // internet, usa a última lista salva neste computador.
    public static List<OnlineVideo> Fetch()
    {
        List<string> names = null;
        string error = null;
        try
        {
            names = FromGitHub();
            LastSource = "GitHub";
        }
        catch (Exception ex) { error = ex.Message; }
        if (names == null)
        {
            try
            {
                names = FromJsDelivr();
                LastSource = L.T("jsDelivr (espelho do GitHub)");
            }
            catch (Exception) { }
        }
        if (names != null) SaveCache(names);
        else
        {
            names = LoadCache();
            if (names == null) throw new Exception(error);
            LastSource = L.T("lista salva neste computador");
        }

        List<OnlineVideo> list = new List<OnlineVideo>();
        foreach (string name in names)
        {
            if (!GameLibrary.HasExtension(name, GameLibrary.VideoExtensions)) continue;
            OnlineVideo v = new OnlineVideo();
            v.FileName = name;
            v.Title = TitleOf(name);
            v.Url = MediaBase + Uri.EscapeDataString(name);
            v.Key = GameLibrary.MatchKey(v.Title);
            v.Search = SearchKey(v.Title);
            list.Add(v);
        }
        list.Sort(delegate(OnlineVideo a, OnlineVideo b) { return String.Compare(a.Title, b.Title, StringComparison.CurrentCultureIgnoreCase); });
        return list;
    }

    internal static string GetText(string url, string accept)
    {
        HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
        req.UserAgent = UserAgent;
        if (accept != null) req.Accept = accept;
        req.Timeout = 20000;
        req.ReadWriteTimeout = 20000;
        using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
        using (StreamReader r = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
        {
            return r.ReadToEnd();
        }
    }

    internal static object ParseJson(string json)
    {
        JavaScriptSerializer js = new JavaScriptSerializer();
        js.MaxJsonLength = Int32.MaxValue;
        return js.DeserializeObject(json);
    }

    private static List<string> FromJsDelivr()
    {
        Dictionary<string, object> root = ParseJson(GetText("https://data.jsdelivr.com/v1/packages/gh/" + Repo + "@" + Branch + "?structure=flat", null)) as Dictionary<string, object>;
        object[] files = root != null && root.ContainsKey("files") ? root["files"] as object[] : null;
        if (files == null) throw new Exception(L.T("jsDelivr sem lista de arquivos."));
        string prefix = "/" + Folder + "/";
        List<string> names = new List<string>();
        foreach (object o in files)
        {
            Dictionary<string, object> e = o as Dictionary<string, object>;
            string path = e != null && e.ContainsKey("name") ? e["name"] as string : null;
            if (path == null || !path.StartsWith(prefix, StringComparison.Ordinal)) continue;
            string name = path.Substring(prefix.Length);
            if (name.Length > 0 && name.IndexOf('/') < 0) names.Add(name);
        }
        if (names.Count == 0) throw new Exception(L.T("jsDelivr sem vídeos."));
        return names;
    }

    private static string CachePath
    {
        get { return Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MultiToolsSummerCart64"), "online_videos.txt"); }
    }

    private static void SaveCache(List<string> names)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(CachePath));
            File.WriteAllLines(CachePath, names.ToArray(), Encoding.UTF8);
        }
        catch (Exception) { }
    }

    private static List<string> LoadCache()
    {
        try
        {
            if (!File.Exists(CachePath)) return null;
            List<string> names = new List<string>();
            foreach (string l in File.ReadAllLines(CachePath, Encoding.UTF8)) if (l.Trim().Length > 0) names.Add(l.Trim());
            return names.Count > 0 ? names : null;
        }
        catch (Exception) { return null; }
    }

    private static List<string> FromGitHub()
    {
        string json;
        try
        {
            json = GetText("https://api.github.com/repos/" + Repo + "/contents/" + Folder + "?ref=" + Branch, "application/vnd.github+json");
        }
        catch (WebException ex)
        {
            HttpWebResponse resp = ex.Response as HttpWebResponse;
            if (resp != null && ((int)resp.StatusCode == 403 || (int)resp.StatusCode == 429))
                throw new Exception(L.T("O GitHub limitou as consultas deste computador por enquanto (limite por hora). Tente de novo daqui a pouco."));
            if (resp != null && (int)resp.StatusCode == 404)
                throw new Exception(L.T("A pasta de vídeos não foi encontrada no GitHub:\n") + PageUrl);
            throw new Exception(L.T("Não foi possível falar com o GitHub. Confira a internet.") + "\n\n(" + ex.Message + ")");
        }

        object[] items = ParseJson(json) as object[];
        if (items == null) throw new Exception(L.T("O GitHub respondeu algo inesperado ao listar os vídeos."));
        List<string> names = new List<string>();
        foreach (object o in items)
        {
            Dictionary<string, object> e = o as Dictionary<string, object>;
            if (e == null) continue;
            string type = e.ContainsKey("type") ? e["type"] as string : null;
            string name = e.ContainsKey("name") ? e["name"] as string : null;
            if (type == "file" && name != null) names.Add(name);
        }
        return names;
    }

    // "Mario Kart 64 (USA)-video.mp4" -> "Mario Kart 64 (USA)"
    public static string TitleOf(string fileName)
    {
        string t = Path.GetFileNameWithoutExtension(fileName);
        foreach (string suffix in new string[] { "-video", "_video", " video" })
        {
            if (t.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)) { t = t.Substring(0, t.Length - suffix.Length); break; }
        }
        return t.Trim();
    }

    // Minúsculo, sem acento, só letras/números e espaços.
    public static string SearchKey(string s)
    {
        string d = (s ?? "").ToLowerInvariant().Normalize(NormalizationForm.FormD);
        StringBuilder b = new StringBuilder(d.Length);
        foreach (char c in d)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            b.Append(Char.IsLetterOrDigit(c) ? c : ' ');
        }
        return " " + Regex.Replace(b.ToString(), @"\s+", " ").Trim() + " ";
    }

    public static bool MatchesSearch(OnlineVideo v, string query)
    {
        foreach (string word in SearchKey(query).Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
        {
            if (v.Search.IndexOf(word, StringComparison.Ordinal) < 0 && v.Key.IndexOf(word, StringComparison.Ordinal) < 0) return false;
        }
        return true;
    }

    private static List<string> Tags(string name)
    {
        List<string> tags = new List<string>();
        foreach (Match m in Regex.Matches(name ?? "", @"\(([^)]*)\)"))
            foreach (string t in m.Groups[1].Value.Split(','))
                if (t.Trim().Length > 0) tags.Add(t.Trim().ToLowerInvariant());
        return tags;
    }

    // Melhor vídeo para o jogo: mesmo nome de arquivo; senão o mesmo nome sem região/versão
    // (preferindo a mesma região); senão pelo título gravado na ROM. null se não achar.
    public static OnlineVideo BestMatch(GameEntry g, List<OnlineVideo> list)
    {
        if (g == null || list == null) return null;
        string rom = g.Name;
        foreach (OnlineVideo v in list)
            if (String.Equals(v.Title, rom, StringComparison.OrdinalIgnoreCase)) return v;

        List<string> keys = new List<string>();
        keys.Add(GameLibrary.MatchKey(rom));
        if (g.Info != null && g.Info.Title.Length > 0) keys.Add(GameLibrary.MatchKey(g.Info.Title));
        List<string> romTags = Tags(rom);
        foreach (string key in keys)
        {
            if (key.Length == 0) continue;
            OnlineVideo best = null;
            int bestScore = -1;
            foreach (OnlineVideo v in list)
            {
                if (v.Key != key) continue;
                int score = 0;
                foreach (string t in Tags(v.Title)) if (romTags.Contains(t)) score += 10;
                // Sem região em comum: prefere a versão americana, depois a europeia.
                if (v.Title.IndexOf("(USA)", StringComparison.OrdinalIgnoreCase) >= 0) score += 2;
                else if (v.Title.IndexOf("(Europe)", StringComparison.OrdinalIgnoreCase) >= 0) score += 1;
                if (score > bestScore || (score == bestScore && v.Title.Length < best.Title.Length)) { best = v; bestScore = score; }
            }
            if (best != null) return best;
        }
        return null;
    }
}

// ---------------------------------------------------------------------------
// Janela principal: vídeos online
// ---------------------------------------------------------------------------

internal sealed partial class MainForm
{
    private const double DownloadShare = 0.25;   // parte da barra usada para baixar um vídeo
    private List<OnlineVideo> onlineVideos;
    private bool onlineLoading;
    private HttpWebRequest currentDownload;
    private Button gOnlineVideo;
    private Button gameOnlineButton;

    // Busca a lista (uma vez por sessão, ou de novo com refresh) e chama "then" na thread da janela.
    private void WithOnlineVideos(bool refresh, Action<List<OnlineVideo>> then)
    {
        if (!refresh && onlineVideos != null) { then(onlineVideos); return; }
        if (onlineLoading) return;
        onlineLoading = true;
        UseWaitCursor = true;
        SetStatus(L.T("Buscando a lista de vídeos online no GitHub..."), Theme.Text);
        Thread t = new Thread(delegate()
        {
            List<OnlineVideo> list = null;
            string error = null;
            try { list = OnlineCatalog.Fetch(); }
            catch (Exception ex) { error = ex.Message; }
            try
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    onlineLoading = false;
                    UseWaitCursor = false;
                    if (list == null)
                    {
                        SetStatus(L.T("Não foi possível buscar os vídeos online."), Theme.Error);
                        Warn(error, null);
                        return;
                    }
                    onlineVideos = list;
                    SetStatus(L.F("{0} vídeos online disponíveis (lista: {1}).", list.Count, OnlineCatalog.LastSource), Theme.Text);
                    then(list);
                });
            }
            catch (Exception) { }
        });
        t.IsBackground = true;
        t.Start();
    }

    // ----- um jogo ----------------------------------------------------------------

    private void PickOnlineVideoFor(GameEntry g)
    {
        if (!CanEdit(g)) return;
        WithOnlineVideos(false, delegate(List<OnlineVideo> list)
        {
            if (selectedGame != g || running) return;
            OnlineVideo chosen = ShowOnlineDialog(g, list);
            if (chosen != null) ApplyVideo(g, chosen.Url);
        });
    }

    private OnlineVideo ShowOnlineDialog(GameEntry g, List<OnlineVideo> all)
    {
        using (Form f = new Form())
        {
            f.AutoScaleDimensions = new SizeF(96f, 96f);
            f.AutoScaleMode = AutoScaleMode.Dpi;
            f.Text = L.F("Vídeo online para {0}", g.Name);
            f.Icon = Icon;
            f.Font = Theme.BaseFont;
            f.StartPosition = FormStartPosition.CenterParent;
            f.ClientSize = new Size(640, 540);
            f.MinimumSize = new Size(480, 400);
            f.MinimizeBox = false;
            f.MaximizeBox = false;
            f.ShowInTaskbar = false;
            f.BackColor = Color.White;

            TableLayoutPanel t = new TableLayoutPanel();
            t.Dock = DockStyle.Fill;
            t.Padding = new Padding(16, 14, 16, 12);
            t.ColumnCount = 1;
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            f.Controls.Add(t);

            OnlineVideo best = OnlineCatalog.BestMatch(g, all);
            Label top = MakeLabel(Theme.Text, null, new Padding(0, 0, 0, 8));
            top.MaximumSize = new Size(600, 0);
            top.Text = L.F("{0} vídeos no GitHub ({1}). ", all.Count, OnlineCatalog.Repo) +
                (best != null
                    ? L.T("O vídeo com o nome deste jogo já está selecionado.")
                    : L.T("Nenhum vídeo tem o nome exato deste jogo: procure pelo nome abaixo.")) +
                L.T(" O vídeo é baixado e convertido sozinho.");
            t.Controls.Add(top, 0, 0);

            TextBox search = new TextBox();
            search.Dock = DockStyle.Fill;
            search.Margin = new Padding(0, 0, 0, 8);
            t.Controls.Add(search, 0, 1);

            ListView list = new ListView();
            list.View = View.Details;
            list.FullRowSelect = true;
            list.HideSelection = false;
            list.MultiSelect = false;
            list.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            list.Dock = DockStyle.Fill;
            list.BorderStyle = BorderStyle.FixedSingle;
            list.Columns.Add(L.T("Vídeo"), 560);
            list.Resize += delegate { list.Columns[0].Width = Math.Max(200, list.ClientSize.Width - 4); };
            t.Controls.Add(list, 0, 2);

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.FlowDirection = FlowDirection.RightToLeft;
            buttons.Dock = DockStyle.Fill;
            buttons.AutoSize = true;
            buttons.Margin = new Padding(0, 10, 0, 0);
            Button cancel = Theme.SmallButton(L.T("Cancelar"));
            cancel.DialogResult = DialogResult.Cancel;
            cancel.Margin = new Padding(0, 4, 0, 0);
            Button ok = Theme.PrimaryButton(L.T("Baixar e aplicar"));
            ok.DialogResult = DialogResult.OK;
            ok.Margin = new Padding(8, 0, 0, 0);
            Button page = Theme.SmallButton(L.T("Abrir no GitHub"));
            page.Margin = new Padding(0, 4, 8, 0);
            page.Click += delegate { try { System.Diagnostics.Process.Start(OnlineCatalog.PageUrl); } catch (Exception) { } };
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(ok);
            buttons.Controls.Add(page);
            t.Controls.Add(buttons, 0, 3);
            f.AcceptButton = ok;
            f.CancelButton = cancel;

            OnlineVideo[] selected = new OnlineVideo[] { best };
            Action fill = delegate
            {
                string q = search.Text.Trim();
                list.BeginUpdate();
                list.Items.Clear();
                ListViewItem select = null;
                // Sem busca: a sugestão vem primeiro, depois todos.
                if (q.Length == 0 && best != null)
                {
                    ListViewItem s = new ListViewItem(best.Title + L.T("   (sugestão)"));
                    s.Tag = best;
                    s.Font = new Font(Theme.BaseFont, FontStyle.Bold);
                    list.Items.Add(s);
                }
                foreach (OnlineVideo v in all)
                {
                    if (q.Length > 0 && !OnlineCatalog.MatchesSearch(v, q)) continue;
                    if (q.Length == 0 && v == best) continue;
                    ListViewItem item = new ListViewItem(v.Title);
                    item.Tag = v;
                    list.Items.Add(item);
                }
                foreach (ListViewItem item in list.Items) if (item.Tag == selected[0]) { select = item; break; }
                if (select == null && list.Items.Count > 0 && q.Length > 0) select = list.Items[0];
                if (select != null) { select.Selected = true; select.Focused = true; select.EnsureVisible(); }
                list.EndUpdate();
                ok.Enabled = list.SelectedItems.Count > 0;
            };
            list.SelectedIndexChanged += delegate
            {
                if (list.SelectedItems.Count > 0) selected[0] = (OnlineVideo)list.SelectedItems[0].Tag;
                ok.Enabled = list.SelectedItems.Count > 0;
            };
            list.DoubleClick += delegate { if (list.SelectedItems.Count > 0) { f.DialogResult = DialogResult.OK; f.Close(); } };
            search.TextChanged += delegate { fill(); };
            search.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if ((e.KeyCode == Keys.Down || e.KeyCode == Keys.Up) && list.Items.Count > 0) { list.Focus(); e.Handled = true; }
            };
            // Só preenche com a janela já criada: antes disso a seleção da lista não vale.
            f.Shown += delegate { fill(); search.Focus(); };

            if (f.ShowDialog(this) != DialogResult.OK || list.SelectedItems.Count == 0) return null;
            return (OnlineVideo)list.SelectedItems[0].Tag;
        }
    }

    // ----- baixar ------------------------------------------------------------------------

    // Roda na thread da tarefa. Baixa "url" para "path" mostrando o andamento entre from e to.
    private void DownloadVideo(JobContext ctx, string url, string path, double from, double to)
    {
        ctx.Report(L.T("Baixando o vídeo..."), from);
        HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
        req.UserAgent = "MultiToolsSummerCart64";
        req.Timeout = 30000;
        req.ReadWriteTimeout = 30000;
        lock (processLock) currentDownload = req;
        bool ok = false;
        try
        {
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (Stream src = resp.GetResponseStream())
            using (FileStream fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16))
            {
                long total = resp.ContentLength, got = 0;
                string totalText = total > 0 ? FormatMb(total) : null;
                byte[] buffer = new byte[1 << 16];
                int n;
                while ((n = src.Read(buffer, 0, buffer.Length)) > 0)
                {
                    ctx.ThrowIfCancelled();
                    fs.Write(buffer, 0, n);
                    got += n;
                    ctx.Report(L.T("Baixando o vídeo...") + "  " + FormatMb(got) + (totalText != null ? L.F(" de {0}", totalText) : ""),
                        total > 0 ? from + (to - from) * got / total : from);
                }
                if (total > 0 && got < total) throw new Exception(L.F("o download parou no meio ({0} de {1}).", FormatMb(got), totalText));
                if (got < 1024) throw new Exception(L.T("o arquivo baixado está vazio ou não é um vídeo."));
            }
            ctx.Log(L.T("  Baixado: ") + OnlineCatalog.SourceName(url) + " (" + FormatMb(new FileInfo(path).Length) + ")");
            ok = true;
        }
        catch (WebException ex)
        {
            if (ctx.Cancelled) throw new OperationCanceledException();
            HttpWebResponse resp = ex.Response as HttpWebResponse;
            if (resp != null && (int)resp.StatusCode == 404) throw new Exception(L.T("Vídeo não encontrado no GitHub: ") + OnlineCatalog.SourceName(url));
            throw new Exception(L.F("Não foi possível baixar {0}: {1}", OnlineCatalog.SourceName(url), ex.Message));
        }
        catch (IOException)
        {
            if (ctx.Cancelled) throw new OperationCanceledException();
            throw;
        }
        finally
        {
            lock (processLock) currentDownload = null;
            if (!ok) { try { if (File.Exists(path)) File.Delete(path); } catch (Exception) { } }
        }
        ctx.Report(L.T("Baixando o vídeo..."), to);
    }

    // Chamado pelo Cancelar.
    private void AbortDownload()
    {
        lock (processLock)
        {
            if (currentDownload != null) { try { currentDownload.Abort(); } catch (Exception) { } }
        }
    }

    // Roda na thread da tarefa: baixa (se for da internet), converte e grava no cartão,
    // usando a faixa inteira de progresso do ctx.
    private void PutVideo(JobContext ctx, string source, string dir, string tmp)
    {
        double b = ctx.Base, s = ctx.Span;
        string dl = null;
        try
        {
            string local = source;
            if (OnlineCatalog.IsUrl(source))
            {
                dl = NewTempDir();
                local = Path.Combine(dl, "video" + Path.GetExtension(OnlineCatalog.SourceName(source)));
                ctx.Log(L.T("  Baixando do GitHub: ") + OnlineCatalog.SourceName(source));
                DownloadVideo(ctx, source, local, 0, DownloadShare);
                ctx.Base = b + s * DownloadShare;
                ctx.Span = s * (1 - DownloadShare);
            }
            ConvertVideoInto(ctx, local, tmp);
            CopyIntoGame(ctx, dir, tmp, true, CopyFrom, 1.0);
        }
        finally
        {
            ctx.Base = b;
            ctx.Span = s;
            if (dl != null) TryDeleteDirectory(dl);
        }
    }
}
