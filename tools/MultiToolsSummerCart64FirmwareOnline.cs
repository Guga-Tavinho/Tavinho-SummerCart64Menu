// Multi Tools SummerCart64 - atualização da firmware pelo GitHub.
//
// A firmware é publicada nas releases do projeto como "sc64menu.n64". A API do GitHub
// informa o SHA-256 do arquivo, então dá para saber se há uma firmware nova sem baixá-la.
// Se a API recusar (limite de consultas sem login), baixa o arquivo da release e compara.
// A firmware baixada fica em %LOCALAPPDATA%\MultiToolsSummerCart64\firmware.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Threading;
using System.Windows.Forms;

internal sealed class OnlineFirmware
{
    public string Url;
    public string Hash;        // SHA-256 em hexadecimal (null quando a API não respondeu)
    public long Size;
    public DateTime Date;      // quando o arquivo foi publicado (DateTime.MinValue = não se sabe)

    public string DateText
    {
        get { return Date == DateTime.MinValue ? "?" : Date.ToString(L.T("dd/MM/yyyy")); }
    }
}

internal static class FirmwareCatalog
{
    public const string ReleasesUrl = "https://github.com/" + OnlineCatalog.Repo + "/releases";
    private const string Api = "https://api.github.com/repos/" + OnlineCatalog.Repo + "/releases?per_page=30";
    // Endereço fixo do arquivo na release "releases" (usado quando a API não responde).
    private const string DirectUrl = ReleasesUrl + "/download/releases/" + MainForm.FirmwareName;

    static FirmwareCatalog()
    {
        try { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; } catch (Exception) { }
    }

    // Roda fora da thread da janela. Acha o sc64menu.n64 mais recente das releases publicadas.
    public static OnlineFirmware Fetch()
    {
        object[] releases;
        try
        {
            releases = OnlineCatalog.ParseJson(OnlineCatalog.GetText(Api, "application/vnd.github+json")) as object[];
        }
        catch (WebException ex)
        {
            if (ex.Response == null) throw new Exception(L.T("sem conexão com o GitHub (") + ex.Message + ")");
            releases = null;   // limite de consultas etc.: baixa direto da release
        }
        if (releases == null)
        {
            OnlineFirmware direct = new OnlineFirmware();
            direct.Url = DirectUrl;
            direct.Date = DateTime.MinValue;
            return direct;
        }

        OnlineFirmware best = null;
        foreach (object o in releases)
        {
            Dictionary<string, object> r = o as Dictionary<string, object>;
            if (r == null || True(r, "draft") || True(r, "prerelease")) continue;
            object[] assets = r.ContainsKey("assets") ? r["assets"] as object[] : null;
            if (assets == null) continue;
            foreach (object ao in assets)
            {
                Dictionary<string, object> a = ao as Dictionary<string, object>;
                if (a == null || !String.Equals(Str(a, "name"), MainForm.FirmwareName, StringComparison.OrdinalIgnoreCase)) continue;
                OnlineFirmware f = new OnlineFirmware();
                f.Url = Str(a, "browser_download_url");
                if (f.Url == null) continue;
                string digest = Str(a, "digest");
                if (digest != null && digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
                    f.Hash = digest.Substring(7).Trim().ToLowerInvariant();
                try { f.Size = Convert.ToInt64(a["size"], CultureInfo.InvariantCulture); } catch (Exception) { }
                f.Date = ParseDate(Str(a, "updated_at") ?? Str(r, "published_at"));
                if (best == null || f.Date > best.Date) best = f;
            }
        }
        if (best == null) throw new Exception(L.F("nenhuma release do GitHub tem o arquivo {0}.", MainForm.FirmwareName));
        return best;
    }

    private static string Str(Dictionary<string, object> d, string key)
    {
        return d.ContainsKey(key) ? d[key] as string : null;
    }

    private static bool True(Dictionary<string, object> d, string key)
    {
        return d.ContainsKey(key) && d[key] is bool && (bool)d[key];
    }

    private static DateTime ParseDate(string s)
    {
        DateTime t;
        if (s != null && DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out t))
            return t.ToLocalTime();
        return DateTime.MinValue;
    }
}

internal sealed partial class MainForm
{
    private Button fwOnline;
    private Label fwOnlineLabel;
    private bool fwChecking;

    private static string DownloadedFirmware
    {
        get
        {
            return Path.Combine(Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MultiToolsSummerCart64"), "firmware"), FirmwareName);
        }
    }

    private bool UsingDownloadedFirmware
    {
        get { return fwCustom != null && String.Equals(Path.GetFullPath(fwCustom), DownloadedFirmware, StringComparison.OrdinalIgnoreCase); }
    }

    private Control BuildFirmwareOnlineButton()
    {
        fwOnline = Theme.PrimaryButton(L.T("Procurar atualização online"));
        fwOnline.Margin = new Padding(0, 0, 8, 0);
        fwOnline.Click += delegate { CheckFirmwareOnline(); };
        linkTips.SetToolTip(fwOnline, L.T("Procura nas releases do projeto no GitHub uma firmware mais nova e, se houver, baixa e instala no cartão."));
        return fwOnline;
    }

    private Label BuildFirmwareOnlineLabel(Page p)
    {
        fwOnlineLabel = p.AddParagraph("", Theme.Muted, new Padding(0, 0, 0, 12));
        fwOnlineLabel.Visible = false;
        return fwOnlineLabel;
    }

    private void UpdateFirmwareOnlineButton()
    {
        if (fwOnline == null) return;
        fwOnline.Enabled = !running && !fwChecking;
    }

    private void ShowFirmwareOnlineInfo(string text, System.Drawing.Color color)
    {
        fwOnlineLabel.Text = text;
        fwOnlineLabel.ForeColor = color;
        fwOnlineLabel.Visible = text.Length > 0;
    }

    private void CheckFirmwareOnline()
    {
        if (running) { Warn(L.T("Espere a tarefa atual terminar (ou cancele-a)."), null); return; }
        if (fwChecking) return;
        fwChecking = true;
        UpdateFirmwareOnlineButton();
        UseWaitCursor = true;
        SetStatus(L.T("Procurando atualização da firmware no GitHub..."), Theme.Text);
        Thread t = new Thread(delegate()
        {
            OnlineFirmware found = null;
            string error = null;
            try { found = FirmwareCatalog.Fetch(); }
            catch (Exception ex) { error = ex.Message; }
            try
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    fwChecking = false;
                    UseWaitCursor = false;
                    UpdateFirmwareOnlineButton();
                    if (found == null)
                    {
                        SetStatus(L.T("Não foi possível procurar a firmware online."), Theme.Error);
                        ShowFirmwareOnlineInfo(L.T("Não foi possível procurar a firmware online: ") + error, Theme.Error);
                        Warn(L.T("Não foi possível procurar a firmware online: ") + error + "\n\n" + FirmwareCatalog.ReleasesUrl, null);
                        return;
                    }
                    FirmwareFound(found);
                });
            }
            catch (Exception) { }
        });
        t.IsBackground = true;
        t.Start();
    }

    private void FirmwareFound(OnlineFirmware f)
    {
        UpdateFirmwarePage();
        if (f.Hash != null)
        {
            ShowFirmwareOnlineInfo(L.F("No GitHub: firmware de {0}  ·  {1} KB  ·  código {2}", f.DateText, f.Size / 1024, f.Hash.Substring(0, 8)), Theme.Muted);
            if (AlreadyLatest(f)) return;
            if (File.Exists(DownloadedFirmware) && FirmwareInfo.Read(DownloadedFirmware).Hash == f.Hash)
            {
                UseDownloadedFirmware(f);   // já foi baixada antes
                return;
            }
            SetStatus(L.T("Há uma firmware nova no GitHub."), Theme.Text);
            if (!Confirm(L.F("Há uma firmware nova no GitHub (de {0}, {1} KB).\n\nBaixar agora?", f.DateText, f.Size / 1024))) return;
        }
        else
        {
            ShowFirmwareOnlineInfo(L.T("O GitHub não informou a versão da firmware; ela será baixada para comparar."), Theme.Muted);
            if (!Confirm(L.F("Não deu para consultar a versão da firmware no GitHub agora.\n\nBaixar a firmware da release ({0}) para comparar com a do cartão?", FirmwareName))) return;
        }
        DownloadFirmware(f);
    }

    // true quando o cartão (ou a firmware escolhida para instalar) já é a do GitHub.
    private bool AlreadyLatest(OnlineFirmware f)
    {
        if (fwCardInfo != null && fwCardInfo.Hash == f.Hash)
        {
            SetStatus(L.T("O cartão já tem a firmware mais recente."), Theme.Success);
            ShowFirmwareOnlineInfo(L.F("✓  O cartão já tem a firmware mais recente do GitHub (de {0}).", f.DateText), Theme.Success);
            MessageBox.Show(this, L.T("O cartão já tem a firmware mais recente do GitHub. Não há o que atualizar."),
                L.T("Instalar firmware"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            return true;
        }
        // A firmware que vem com a ferramenta já é a mais nova: volta para ela.
        if (fwCustom != null && File.Exists(BundledFirmware) && FirmwareInfo.Read(BundledFirmware).Hash == f.Hash)
        {
            fwCustom = null;
            UpdateFirmwarePage();
        }
        if (fwSourceInfo != null && fwSourceInfo.Hash == f.Hash)
        {
            ShowFirmwareOnlineInfo(L.F("A firmware que será instalada já é a mais recente do GitHub (de {0}).", f.DateText), Theme.Muted);
            OfferInstall(L.T("A firmware que será instalada já é a mais recente do GitHub, mas o cartão tem outra."));
            return true;
        }
        return false;
    }

    private void OfferInstall(string why)
    {
        SetStatus(why, Theme.Text);
        if (!SdReady)
        {
            MessageBox.Show(this, why + "\n\n" + L.T("Escolha o cartão SD no topo da janela e clique em \"Instalar no cartão\"."),
                L.T("Instalar firmware"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        InstallFirmware();   // pergunta antes de substituir (mostra a atual e a nova)
    }

    private void UseDownloadedFirmware(OnlineFirmware f)
    {
        fwCustom = DownloadedFirmware;
        UpdateFirmwarePage();
        ShowFirmwareOnlineInfo(L.F("Firmware nova baixada do GitHub (de {0}). Ela é a que será instalada.", f.DateText), Theme.Success);
        OfferInstall(L.T("A firmware nova do GitHub está pronta para instalar."));
    }

    private void DownloadFirmware(OnlineFirmware f)
    {
        string target = DownloadedFirmware;
        string dir = Path.GetDirectoryName(target);
        bool compareAfter = f.Hash == null;   // sem a versão do GitHub: compara depois de baixar
        RunJob(L.T("Baixando a firmware do GitHub"), dir, Single(Step.InProcess("GitHub → " + FirmwareName, delegate(JobContext ctx)
        {
            Directory.CreateDirectory(dir);
            string part = target + ".part";
            try
            {
                DownloadFile(ctx, f.Url, part);
                ctx.Report(L.T("Conferindo..."), 0.97);
                FirmwareInfo info = FirmwareInfo.Read(part);
                if (info.Error != null) throw new Exception(L.T("O arquivo baixado não é uma firmware válida: ") + info.Error);
                if (f.Hash != null && info.Hash != f.Hash)
                    throw new Exception(L.T("O arquivo baixado não confere com o do GitHub (SHA-256). Tente de novo."));
                if (File.Exists(target)) File.Delete(target);
                File.Move(part, target);
                f.Hash = info.Hash;
                ctx.Log(L.F("  Firmware baixada e conferida: {0} ({1})", target, FirmwareInfo.Read(target).Describe()));
                ctx.Report(L.T("Firmware baixada."), 1.0);
            }
            finally
            {
                try { if (File.Exists(part)) File.Delete(part); } catch (Exception) { }
            }
        })), delegate(bool ok)
        {
            if (!ok) return;
            UpdateFirmwarePage();
            if (compareAfter && AlreadyLatest(f)) return;
            UseDownloadedFirmware(f);
        });
    }

    // Roda na thread da tarefa. Usa o mesmo cancelamento do download de vídeos.
    private void DownloadFile(JobContext ctx, string url, string path)
    {
        string stage = L.T("Baixando a firmware...");
        ctx.Report(stage, 0);
        HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
        req.UserAgent = "MultiToolsSummerCart64";
        req.Timeout = 30000;
        req.ReadWriteTimeout = 30000;
        lock (processLock) currentDownload = req;
        try
        {
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (Stream src = resp.GetResponseStream())
            using (FileStream fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16))
            {
                long total = resp.ContentLength, got = 0;
                byte[] buffer = new byte[1 << 16];
                int n;
                while ((n = src.Read(buffer, 0, buffer.Length)) > 0)
                {
                    ctx.ThrowIfCancelled();
                    fs.Write(buffer, 0, n);
                    got += n;
                    ctx.Report(stage + "  " + (got / 1024) + " KB" + (total > 0 ? L.F(" de {0}", (total / 1024) + " KB") : ""),
                        total > 0 ? 0.95 * got / total : 0);
                }
                if (total > 0 && got < total) throw new Exception(L.T("o download parou no meio. Tente de novo."));
            }
        }
        catch (WebException ex)
        {
            if (ctx.Cancelled) throw new OperationCanceledException();
            HttpWebResponse resp = ex.Response as HttpWebResponse;
            if (resp != null && (int)resp.StatusCode == 404)
                throw new Exception(L.F("A firmware ({0}) não foi encontrada nas releases do GitHub: {1}", FirmwareName, FirmwareCatalog.ReleasesUrl));
            throw new Exception(L.F("Não foi possível baixar {0}: {1}", FirmwareName, ex.Message));
        }
        catch (IOException)
        {
            if (ctx.Cancelled) throw new OperationCanceledException();
            throw;
        }
        finally
        {
            lock (processLock) currentDownload = null;
        }
    }
}
