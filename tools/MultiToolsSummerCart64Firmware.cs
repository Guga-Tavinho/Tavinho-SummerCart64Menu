// Multi Tools SummerCart64 - instalar a firmware (sc64menu.n64) no cartão SD.
//
// A firmware vem junto da ferramenta (tools\firmware\sc64menu.n64). Ao instalar, a que já
// está no cartão pode ser guardada em menu\backup, e a nova é gravada como ".part" e só
// troca a antiga no fim (se algo der errado, o cartão continua com a firmware anterior).

using System;
using System.Drawing;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

// Informações tiradas do header de uma ROM de N64.
internal sealed class FirmwareInfo
{
    public string Path;
    public long Size;
    public DateTime Date;
    public string Title;
    public string Code;
    public string Hash;   // SHA-256 em hexadecimal
    public string Error;  // não é uma firmware válida

    public string ShortHash { get { return Hash != null ? Hash.Substring(0, 8) : "?"; } }

    public static FirmwareInfo Read(string path)
    {
        FirmwareInfo f = new FirmwareInfo();
        f.Path = path;
        try
        {
            FileInfo fi = new FileInfo(path);
            f.Size = fi.Length;
            f.Date = fi.LastWriteTime;
            using (FileStream s = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                byte[] h = new byte[64];
                int n = s.Read(h, 0, 64);
                if (n < 64 || f.Size < 4096) { f.Error = L.T("o arquivo é pequeno demais para ser uma firmware."); return f; }
                if (!(h[0] == 0x80 && h[1] == 0x37 && h[2] == 0x12 && h[3] == 0x40))
                {
                    if (h[0] == 0x37 && h[1] == 0x80) f.Error = L.T("o arquivo está no formato .v64 (bytes trocados). A firmware precisa estar no formato .z64.");
                    else if (h[0] == 0x40 && h[1] == 0x12) f.Error = L.T("o arquivo está no formato .n64 little-endian. A firmware precisa estar no formato .z64.");
                    else f.Error = L.T("o arquivo não é uma ROM de Nintendo 64.");
                    return f;
                }
                f.Title = Clean(h, 0x20, 20);
                f.Code = Clean(h, 0x3B, 4);
                s.Position = 0;
                using (SHA256 sha = SHA256.Create())
                {
                    f.Hash = BitConverter.ToString(sha.ComputeHash(s)).Replace("-", "").ToLowerInvariant();
                }
            }
        }
        catch (Exception ex)
        {
            f.Error = ex.Message;
        }
        return f;
    }

    private static string Clean(byte[] b, int start, int len)
    {
        StringBuilder s = new StringBuilder();
        for (int i = start; i < start + len; i++) if (b[i] >= 0x20 && b[i] < 0x7F) s.Append((char)b[i]);
        return s.ToString().Trim();
    }

    public string Describe()
    {
        return (Title.Length > 0 ? Title : L.T("sem título")) + "  ·  " + (Size / 1024) + " KB  ·  " +
            Date.ToString(L.T("dd/MM/yyyy HH:mm")) + L.T("  ·  código ") + ShortHash;
    }
}

internal sealed partial class MainForm
{
    public const string FirmwareName = "sc64menu.n64";

    private string fwCustom;          // arquivo escolhido pelo usuário (null = a que vem com a ferramenta)
    private Label fwSourceLabel;
    private Label fwCardLabel;
    private Label fwHint;
    private CheckBox fwBackup;
    private Button fwInstall;
    private Button fwPick;
    private Button fwDefault;
    private FirmwareInfo fwSourceInfo;
    private FirmwareInfo fwCardInfo;

    private static string BundledFirmware
    {
        get { return Sc64.Tool(Path.Combine("firmware", FirmwareName)); }
    }

    private void BuildFirmwarePage()
    {
        Page p = NewPage("firmware", L.T("Instalar firmware"),
            L.F("Coloca a firmware do SummerCart64 ({0}) na raiz do cartão SD. Se o cartão já tiver uma, ela é substituída.", FirmwareName));

        p.AddSection(L.T("Firmware que será instalada"));
        fwSourceLabel = p.AddParagraph("", Theme.Text, new Padding(0, 0, 0, 4));

        FlowLayoutPanel pickRow = new FlowLayoutPanel();
        pickRow.AutoSize = true;
        pickRow.WrapContents = false;
        pickRow.Margin = new Padding(0, 4, 0, 12);
        pickRow.Controls.Add(BuildFirmwareOnlineButton());
        fwPick = Theme.SmallButton(L.T("Usar outro arquivo .n64..."));
        fwPick.Margin = new Padding(0, 4, 8, 0);
        fwPick.Click += delegate { PickFirmwareFile(); };
        fwDefault = Theme.SmallButton(L.T("Voltar para a firmware da ferramenta"));
        fwDefault.Margin = new Padding(0, 4, 0, 0);
        fwDefault.Click += delegate { fwCustom = null; UpdateFirmwarePage(); };
        pickRow.Controls.Add(fwPick);
        pickRow.Controls.Add(fwDefault);
        p.AddFull(pickRow);
        BuildFirmwareOnlineLabel(p);

        p.AddSection(L.T("No cartão SD"));
        fwCardLabel = p.AddParagraph("", Theme.Text, new Padding(0, 0, 0, 10));

        fwBackup = new CheckBox();
        fwBackup.Text = L.T("Guardar uma cópia da firmware atual do cartão (em menu\\backup)");
        fwBackup.AutoSize = true;
        fwBackup.Checked = settings.GetBool("fw.backup", true);
        fwBackup.ForeColor = Theme.Text;
        fwBackup.Margin = new Padding(0, 0, 0, 12);
        fwBackup.CheckedChanged += delegate { settings.Set("fw.backup", fwBackup.Checked ? "1" : "0"); };
        p.AddFull(fwBackup);

        fwInstall = Theme.PrimaryButton(L.T("Instalar no cartão"));
        fwInstall.Margin = new Padding(0, 0, 0, 10);
        fwInstall.Click += delegate { InstallFirmware(); };
        p.AddFull(fwInstall);

        fwHint = p.AddParagraph("", Theme.Muted, new Padding(0, 0, 0, 8));

        p.AddSection(L.T("Depois de instalar"));
        p.AddParagraph(L.T(
            "Ejete o cartão com segurança, coloque no SummerCart64 e ligue o console. " +
            "Se quiser voltar à firmware anterior, use \"Usar outro arquivo .n64...\" e escolha a cópia em menu\\backup " +
            "(o arquivo termina em .n64.bak)."),
            Theme.Muted, new Padding(0, 0, 0, 8));
    }

    private void PickFirmwareFile()
    {
        using (OpenFileDialog d = new OpenFileDialog())
        {
            d.Title = L.F("Escolha a firmware ({0})", FirmwareName);
            d.Filter = L.T("Firmware do SummerCart64") + " (*.n64;*.z64;*.bak)|*.n64;*.z64;*.bak|" + L.T("Todos os arquivos") + " (*.*)|*.*";
            string last = settings.Get("fw.dir", "");
            if (Directory.Exists(last)) d.InitialDirectory = last;
            if (d.ShowDialog(this) != DialogResult.OK) return;
            settings.Set("fw.dir", Path.GetDirectoryName(d.FileName));
            FirmwareInfo info = FirmwareInfo.Read(d.FileName);
            if (info.Error != null)
            {
                Warn(L.T("Este arquivo não pode ser usado como firmware: ") + info.Error, null);
                return;
            }
            fwCustom = d.FileName;
            UpdateFirmwarePage();
        }
    }

    // Atualiza o que a tela mostra (arquivo escolhido e o que já está no cartão).
    private void UpdateFirmwarePage()
    {
        if (fwSourceLabel == null) return;
        string source = fwCustom ?? BundledFirmware;
        fwSourceInfo = File.Exists(source) ? FirmwareInfo.Read(source) : null;
        if (fwSourceInfo == null)
        {
            fwSourceLabel.Text = L.F("A firmware não veio junto da ferramenta (falta tools\\firmware\\{0}). Use \"Usar outro arquivo .n64...\".", FirmwareName);
            fwSourceLabel.ForeColor = Theme.Error;
        }
        else if (fwSourceInfo.Error != null)
        {
            fwSourceLabel.Text = Path.GetFileName(source) + ": " + fwSourceInfo.Error;
            fwSourceLabel.ForeColor = Theme.Error;
        }
        else
        {
            fwSourceLabel.Text = (fwCustom == null ? L.T("Firmware da ferramenta (Tavinho.games)")
                : UsingDownloadedFirmware ? L.T("Firmware baixada do GitHub (Tavinho.games)")
                : L.T("Arquivo escolhido: ") + fwCustom) +
                "\n" + fwSourceInfo.Describe();
            fwSourceLabel.ForeColor = Theme.Text;
        }
        fwDefault.Visible = fwCustom != null;

        fwCardInfo = null;
        string hint = "";
        if (!SdReady)
        {
            fwCardLabel.Text = L.T("Escolha o cartão SD no topo da janela.");
            fwCardLabel.ForeColor = Theme.Muted;
        }
        else
        {
            string onCard = Path.Combine(SdRoot, FirmwareName);
            if (!File.Exists(onCard))
            {
                fwCardLabel.Text = L.F("O cartão ainda não tem firmware ({0}). Ela será instalada.", FirmwareName);
                fwCardLabel.ForeColor = Theme.Text;
            }
            else
            {
                fwCardInfo = FirmwareInfo.Read(onCard);
                bool same = fwSourceInfo != null && fwSourceInfo.Hash != null && fwCardInfo.Hash == fwSourceInfo.Hash;
                if (same)
                {
                    fwCardLabel.Text = L.T("✓  O cartão já tem esta mesma firmware.\n") + fwCardInfo.Describe();
                    fwCardLabel.ForeColor = Theme.Success;
                    hint = L.T("Instalar de novo não muda nada, mas pode ser feito (por exemplo, se o arquivo do cartão estiver corrompido).");
                }
                else
                {
                    fwCardLabel.Text = L.T("O cartão tem outra firmware, que será substituída:\n") +
                        (fwCardInfo.Error != null ? FirmwareName + " (" + fwCardInfo.Error + ")" : fwCardInfo.Describe());
                    fwCardLabel.ForeColor = Theme.Text;
                }
            }
        }
        fwBackup.Enabled = fwCardInfo != null && fwSourceInfo != null && fwCardInfo.Hash != fwSourceInfo.Hash;
        fwHint.Text = hint;
        UpdateFirmwareButtons();
    }

    private void UpdateFirmwareButtons()
    {
        if (fwInstall == null) return;
        bool ok = !running && SdReady && fwSourceInfo != null && fwSourceInfo.Error == null;
        fwInstall.Enabled = ok;
        fwPick.Enabled = !running;
        fwDefault.Enabled = !running;
        UpdateFirmwareOnlineButton();
    }

    private void InstallFirmware()
    {
        if (running) { Warn(L.T("Espere a tarefa atual terminar (ou cancele-a)."), null); return; }
        UpdateFirmwarePage();
        if (!SdReady) { Warn(L.T("Escolha o cartão SD no topo da janela."), sdCombo); return; }
        FirmwareInfo src = fwSourceInfo;
        if (src == null || src.Error != null) return;

        string root = SdRoot;
        string dst = Path.Combine(root, FirmwareName);
        bool replacing = fwCardInfo != null;
        bool same = replacing && fwCardInfo.Hash == src.Hash;
        bool backup = replacing && !same && fwBackup.Checked;

        if (replacing && !same && !Confirm(L.F("Substituir a firmware do cartão ({0}) por esta?\n\n", root) +
            L.T("Atual:  ") + (fwCardInfo.Error != null ? fwCardInfo.Error : fwCardInfo.Describe()) + "\n" +
            L.T("Nova:   ") + src.Describe() +
            (backup ? L.T("\n\nUma cópia da atual fica em menu\\backup.") : L.T("\n\nA atual NÃO será guardada.")))) return;
        if (same && !Confirm(L.T("O cartão já tem esta mesma firmware. Gravar de novo mesmo assim?"))) return;

        string backupDir = Path.Combine(root, @"menu\backup");
        RunJob(L.T("Instalando a firmware"), root, Single(Step.InProcess("Firmware → " + dst, delegate(JobContext ctx)
        {
            if (backup)
            {
                Directory.CreateDirectory(backupDir);
                string name = "sc64menu_" + DateTime.Now.ToString("yyyy-MM-dd_HHmmss") + ".n64.bak";
                string bak = Path.Combine(backupDir, name);
                CopyWithProgress(ctx, dst, bak, L.T("Guardando a firmware atual..."), 0.0, 0.4);
                ctx.Log(L.T("  Cópia da firmware antiga: ") + bak);
            }
            CopyWithProgress(ctx, src.Path, dst, L.T("Gravando a firmware no cartão..."), backup ? 0.4 : 0.0, 0.95);
            ctx.Report(L.T("Conferindo..."), 0.97);
            FirmwareInfo check = FirmwareInfo.Read(dst);
            if (check.Hash != src.Hash)
                throw new Exception(L.T("A firmware gravada no cartão não confere com o arquivo original. Tente de novo (ou troque o cartão)."));
            ctx.Log(L.F("  Firmware instalada e conferida: {0} ({1})", dst, src.Describe()));
            ctx.Report(L.T("Firmware instalada."), 1.0);
        })), delegate(bool ok)
        {
            UpdateSdState(SdRoot);
            UpdateFirmwarePage();
            if (ok)
            {
                MessageBox.Show(this, L.T("Firmware instalada no cartão.\n\nEjete o cartão com segurança e coloque no SummerCart64."),
                    L.T("Instalar firmware"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        });
    }

    // Copia um arquivo mostrando o andamento. Grava em ".part" e só troca o destino no fim.
    private void CopyWithProgress(JobContext ctx, string from, string to, string stage, double a, double b)
    {
        string part = to + ".part";
        bool ok = false;
        try
        {
            using (FileStream input = new FileStream(from, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1 << 16))
            using (FileStream output = new FileStream(part, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16))
            {
                long total = input.Length, done = 0;
                byte[] buffer = new byte[1 << 18];
                int n;
                while ((n = input.Read(buffer, 0, buffer.Length)) > 0)
                {
                    ctx.ThrowIfCancelled();
                    output.Write(buffer, 0, n);
                    done += n;
                    ctx.Report(stage, a + (b - a) * (total > 0 ? (double)done / total : 1));
                }
                output.Flush(true);
            }
            if (File.Exists(to)) File.Delete(to);
            File.Move(part, to);
            ok = true;
        }
        finally
        {
            if (!ok) { try { if (File.Exists(part)) File.Delete(part); } catch (Exception) { } }
        }
    }
}
