// Multi Tools SummerCart64 - interface gráfica (WinForms).
//
// Faz as mesmas conversões do menu de console (N64BoxartTools.cs), usando os
// mesmos scripts e executáveis da pasta tools. Compila com o csc.exe do
// .NET Framework 4 que já vem no Windows (C# 5): veja build_gui.ps1.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

internal static class GuiProgram
{
    [DllImport("user32.dll")]
    private static extern bool SetProcessDPIAware();

    public static bool RestartRequested;
    public static Rectangle? LastBounds;
    public static FormWindowState LastState = FormWindowState.Normal;

    [STAThread]
    private static void Main()
    {
        try { SetProcessDPIAware(); } catch (Exception) { }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        // Ao trocar o idioma a janela é recriada, já com os textos novos.
        do
        {
            RestartRequested = false;
            Application.Run(new MainForm());
        }
        while (RestartRequested);
    }
}

// ---------------------------------------------------------------------------
// Constantes e utilidades compartilhadas
// ---------------------------------------------------------------------------

internal static class Sc64
{
    public const int VideoWidth = 320;
    public const int VideoHeight = 240;
    public const int Fps = 30;
    public const int Seconds = 30;
    public const int MaxFrames = Fps * Seconds;
    public const int SampleRate = 32000;
    public const int AudioChannels = 2;
    public const int ImageWidth = 640;
    public const int ImageHeight = 480;

    public static string VideoFilter
    {
        get { return L.T("Vídeos") + " (*.mp4;*.mkv;*.avi;*.mov;*.webm)|*.mp4;*.mkv;*.avi;*.mov;*.webm|" + L.T("Todos os arquivos") + " (*.*)|*.*"; }
    }
    public static string ImageFilter
    {
        get { return L.T("Imagens") + " (*.png;*.jpg;*.jpeg;*.bmp;*.webp)|*.png;*.jpg;*.jpeg;*.bmp;*.webp|" + L.T("Todos os arquivos") + " (*.*)|*.*"; }
    }
    public static readonly string[] ImageExtensions = { ".png", ".jpg", ".jpeg", ".bmp", ".webp" };

    public static string ToolsDir
    {
        get { return AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar); }
    }

    public static string WorkDir
    {
        get
        {
            DirectoryInfo parent = Directory.GetParent(ToolsDir);
            return parent != null ? parent.FullName : ToolsDir;
        }
    }

    public static string Tool(string name)
    {
        return Path.Combine(ToolsDir, name);
    }

    public static string Script(string name)
    {
        string path = Tool(name);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException(L.T("Arquivo da ferramenta não encontrado: ") + path, path);
        }
        return path;
    }

    public static string Ffmpeg
    {
        get
        {
            string path = Path.Combine(Path.Combine(ToolsDir, "bin"), "ffmpeg.exe");
            return File.Exists(path) ? path : "ffmpeg.exe";
        }
    }

    public static string Q(string value)
    {
        return "\"" + value.Replace("\"", "\\\"") + "\"";
    }

    public static string PowerShellArgs(string script)
    {
        return "-NoProfile -ExecutionPolicy Bypass -File " + Q(Script(script));
    }

    public static void EnsureParentDirectory(string path)
    {
        string parent = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!String.IsNullOrEmpty(parent) && !Directory.Exists(parent))
        {
            Directory.CreateDirectory(parent);
        }
    }

    public static string GetRelativePath(string root, string path)
    {
        string fullRoot = Path.GetFullPath(root);
        if (!fullRoot.EndsWith("\\")) fullRoot += "\\";
        Uri rootUri = new Uri(fullRoot);
        Uri pathUri = new Uri(Path.GetFullPath(path));
        return Uri.UnescapeDataString(rootUri.MakeRelativeUri(pathUri).ToString()).Replace('/', Path.DirectorySeparatorChar);
    }

    public static bool IsImage(string path)
    {
        string ext = Path.GetExtension(path).ToLowerInvariant();
        return Array.IndexOf(ImageExtensions, ext) >= 0;
    }

    public static string ScaleAndPadFilter(int width, int height)
    {
        return "scale=" + width + ":" + height + ":force_original_aspect_ratio=decrease," +
            "pad=" + width + ":" + height + ":(ow-iw)/2:(oh-ih)/2";
    }

    // Converte uma imagem para .scimg (RGBA5551 big-endian, 640x480), igual ao console.
    public static void WriteScimg(byte[] rgba, string output)
    {
        byte[] pixels = ToRgba5551(rgba);
        EnsureParentDirectory(output);
        using (FileStream fs = File.Create(output))
        {
            byte[] header = new byte[16];
            header[0] = (byte)'S';
            header[1] = (byte)'C';
            header[2] = (byte)'I';
            header[3] = (byte)'M';
            WriteBe16(header, 4, ImageWidth);
            WriteBe16(header, 6, ImageHeight);
            WriteBe16(header, 8, 1);
            WriteBe16(header, 10, 0);
            WriteBe32(header, 12, pixels.Length);
            fs.Write(header, 0, header.Length);
            fs.Write(pixels, 0, pixels.Length);
        }
    }

    // RGBA 640x480 (saída do ffmpeg) -> RGBA5551 big-endian, o formato de imagem do console.
    public static byte[] ToRgba5551(byte[] rgba)
    {
        int expected = ImageWidth * ImageHeight * 4;
        if (rgba.Length != expected)
        {
            throw new Exception(L.F("Saída inesperada do ffmpeg: {0} bytes, esperado {1}.", rgba.Length, expected));
        }

        byte[] pixels = new byte[ImageWidth * ImageHeight * 2];
        int dst = 0;
        for (int src = 0; src < rgba.Length; src += 4)
        {
            int r = rgba[src] >> 3;
            int g = rgba[src + 1] >> 3;
            int b = rgba[src + 2] >> 3;
            int a = rgba[src + 3] >= 128 ? 1 : 0;
            int value = (r << 11) | (g << 6) | (b << 1) | a;
            pixels[dst++] = (byte)((value >> 8) & 0xFF);
            pixels[dst++] = (byte)(value & 0xFF);
        }
        return pixels;
    }

    private static void WriteBe16(byte[] buffer, int offset, int value)
    {
        buffer[offset] = (byte)((value >> 8) & 0xFF);
        buffer[offset + 1] = (byte)(value & 0xFF);
    }

    private static void WriteBe32(byte[] buffer, int offset, int value)
    {
        buffer[offset] = (byte)((value >> 24) & 0xFF);
        buffer[offset + 1] = (byte)((value >> 16) & 0xFF);
        buffer[offset + 2] = (byte)((value >> 8) & 0xFF);
        buffer[offset + 3] = (byte)(value & 0xFF);
    }
}

// ---------------------------------------------------------------------------
// Leitura do header da ROM (mesma lógica de show_rom_metadata_path.ps1)
// ---------------------------------------------------------------------------

internal sealed class RomInfo
{
    public string Path;
    public string Title;
    public string GameCode;
    public string ByteOrder;
    public bool IsHomebrew;

    public static RomInfo Read(string path)
    {
        byte[] bytes = new byte[64];
        using (FileStream fs = File.OpenRead(path))
        {
            int read = 0;
            while (read < 64)
            {
                int n = fs.Read(bytes, read, 64 - read);
                if (n <= 0) break;
                read += n;
            }
            if (read < 64)
            {
                throw new Exception(L.T("Arquivo muito pequeno para ser uma ROM de N64."));
            }
        }

        string magic = String.Format("{0:X2}{1:X2}{2:X2}{3:X2}", bytes[0], bytes[1], bytes[2], bytes[3]);
        string order;
        if (magic == "80371240")
        {
            order = "Big-endian (.z64)";
        }
        else if (magic == "37804012")
        {
            order = "Byte-swapped (.v64)";
            for (int i = 0; i < 64; i += 2)
            {
                byte t = bytes[i]; bytes[i] = bytes[i + 1]; bytes[i + 1] = t;
            }
        }
        else if (magic == "40123780")
        {
            order = "Little-endian (.n64)";
            for (int i = 0; i < 64; i += 4)
            {
                byte t0 = bytes[i], t1 = bytes[i + 1];
                bytes[i] = bytes[i + 3]; bytes[i + 1] = bytes[i + 2];
                bytes[i + 2] = t1; bytes[i + 3] = t0;
            }
        }
        else if (magic == "80270740")
        {
            order = "64DD IPL/header big-endian";
        }
        else
        {
            throw new Exception(L.F("Este arquivo não parece ser uma ROM de N64 (magic {0}).", magic));
        }

        RomInfo info = new RomInfo();
        info.Path = path;
        info.ByteOrder = order;
        info.Title = Encoding.ASCII.GetString(bytes, 0x20, 20).Trim('\0', ' ');
        info.GameCode = Encoding.ASCII.GetString(bytes, 0x3B, 4);
        if (!Regex.IsMatch(info.GameCode, "^[ -~]{4}$"))
        {
            throw new Exception(L.T("Código interno inválido no header da ROM."));
        }
        info.IsHomebrew = info.GameCode[1] == 'E' && info.GameCode[2] == 'D';
        return info;
    }

    public string MetadataDir(string metadataRoot)
    {
        if (IsHomebrew)
        {
            string safe = Regex.Replace(Title.Trim(), "[\\\\/:*?\"<>|]", "_").Trim();
            if (safe.Length == 0) safe = "unknown";
            return System.IO.Path.Combine(System.IO.Path.Combine(metadataRoot, "homebrew"), safe);
        }
        string dir = metadataRoot;
        for (int i = 0; i < 4; i++)
        {
            dir = System.IO.Path.Combine(dir, GameCode[i].ToString());
        }
        return dir;
    }
}

// ---------------------------------------------------------------------------
// Preferências (últimos caminhos usados)
// ---------------------------------------------------------------------------

internal sealed class Settings
{
    private readonly string path;
    private readonly Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    public Settings()
    {
        string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MultiToolsSummerCart64");
        path = Path.Combine(dir, "gui_settings.ini");
        try
        {
            if (File.Exists(path))
            {
                foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
                {
                    int eq = line.IndexOf('=');
                    if (eq > 0) values[line.Substring(0, eq)] = line.Substring(eq + 1);
                }
            }
        }
        catch (Exception) { }
    }

    public string Get(string key, string fallback)
    {
        string value;
        return values.TryGetValue(key, out value) ? value : fallback;
    }

    public bool GetBool(string key, bool fallback)
    {
        string value = Get(key, null);
        return value == null ? fallback : value == "1";
    }

    public void Set(string key, string value)
    {
        values[key] = (value ?? "").Replace("\r", "").Replace("\n", "");
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            List<string> lines = new List<string>();
            foreach (KeyValuePair<string, string> kv in values) lines.Add(kv.Key + "=" + kv.Value);
            File.WriteAllLines(path, lines.ToArray(), Encoding.UTF8);
        }
        catch (Exception) { }
    }
}

// ---------------------------------------------------------------------------
// Execução de tarefas em segundo plano
// ---------------------------------------------------------------------------

internal sealed class JobContext
{
    private readonly MainForm form;
    public JobContext(MainForm form) { this.form = form; }
    public bool Cancelled { get { return form.CancelRequested; } }
    public void Log(string line) { form.EnqueueLog(line); }
    public void Progress(int current, int total) { form.SetProgress(current, total); }
    public void ThrowIfCancelled() { if (Cancelled) throw new OperationCanceledException(); }

    // Faixa da barra usada pelo trabalho atual (em lote: um pedaço por jogo) e texto antes da etapa.
    public double Base;
    public double Span = 1.0;
    public string Prefix = "";

    // Etapa atual e quanto dela já foi feito (0 a 1).
    public void Report(string stage, double fraction)
    {
        if (fraction < 0) fraction = 0;
        if (fraction > 1) fraction = 1;
        form.SetFraction(Base + Span * fraction, Prefix + stage);
    }
}

internal sealed class Step
{
    public string Title;
    public string FileName;
    public string Arguments;
    public bool Utf8Output;
    public Action<JobContext> Body;

    public static Step Process(string title, string fileName, string arguments, bool utf8)
    {
        Step s = new Step();
        s.Title = title; s.FileName = fileName; s.Arguments = arguments; s.Utf8Output = utf8;
        return s;
    }

    public static Step InProcess(string title, Action<JobContext> body)
    {
        Step s = new Step();
        s.Title = title; s.Body = body;
        return s;
    }
}

// ---------------------------------------------------------------------------
// Página de texto (tela "Como funciona")
// ---------------------------------------------------------------------------

internal sealed class Page : Panel
{
    public readonly string Id;

    private readonly TableLayoutPanel grid;
    private readonly List<Label> wrapLabels = new List<Label>();
    private int row;

    public Page(MainForm form, string id, string title, string description)
    {
        Id = id;
        Dock = DockStyle.Fill;
        AutoScroll = true;
        Padding = new Padding(28, 22, 28, 16);
        BackColor = Theme.PageBack;

        grid = new TableLayoutPanel();
        grid.Dock = DockStyle.Top;
        grid.AutoSize = true;
        grid.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        grid.ColumnCount = 3;
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        Controls.Add(grid);

        Label t = new Label();
        t.Text = title;
        t.Font = Theme.TitleFont;
        t.ForeColor = Theme.Text;
        t.AutoSize = true;
        t.Margin = new Padding(0, 0, 0, 6);
        AddFull(t);

        if (!String.IsNullOrEmpty(description))
        {
            AddParagraph(description, Theme.Muted, new Padding(0, 0, 0, 16));
        }

        Resize += delegate { UpdateWrap(); };
    }

    private void UpdateWrap()
    {
        int width = Math.Max(200, ClientSize.Width - Padding.Horizontal - 8);
        foreach (Label l in wrapLabels) l.MaximumSize = new Size(width, 0);
    }

    private void NewRow()
    {
        grid.RowCount = row + 1;
        grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
    }

    public void AddFull(Control c)
    {
        NewRow();
        grid.Controls.Add(c, 0, row);
        grid.SetColumnSpan(c, 3);
        row++;
    }

    public Label AddParagraph(string text, Color color, Padding margin)
    {
        Label d = new Label();
        d.Text = text;
        d.ForeColor = color;
        d.AutoSize = true;
        d.Margin = margin;
        wrapLabels.Add(d);
        AddFull(d);
        UpdateWrap();
        return d;
    }

    public void AddSection(string text)
    {
        Label l = new Label();
        l.Text = text.ToUpperInvariant();
        l.Font = Theme.SectionFont;
        l.ForeColor = Theme.Muted;
        l.AutoSize = true;
        l.Margin = new Padding(0, 14, 0, 4);
        AddFull(l);
    }

}

// ---------------------------------------------------------------------------
// Aparência
// ---------------------------------------------------------------------------

internal static class Theme
{
    public static readonly Color Sidebar = Color.FromArgb(28, 31, 38);
    public static readonly Color SidebarHover = Color.FromArgb(44, 48, 58);
    public static readonly Color SidebarActive = Color.FromArgb(52, 58, 72);
    public static readonly Color SidebarText = Color.FromArgb(214, 218, 226);
    public static readonly Color SidebarMuted = Color.FromArgb(132, 139, 153);
    public static readonly Color Accent = Color.FromArgb(0, 122, 204);
    public static readonly Color AccentDark = Color.FromArgb(0, 96, 168);
    public static readonly Color PageBack = Color.FromArgb(250, 250, 251);
    public static readonly Color Text = Color.FromArgb(30, 33, 40);
    public static readonly Color Muted = Color.FromArgb(100, 106, 118);
    public static readonly Color LogBack = Color.FromArgb(24, 26, 31);
    public static readonly Color LogText = Color.FromArgb(205, 210, 218);
    public static readonly Color Success = Color.FromArgb(30, 132, 73);
    public static readonly Color Error = Color.FromArgb(192, 57, 43);

    public static readonly Font BaseFont = new Font("Segoe UI", 9.75f);
    public static readonly Font TitleFont = new Font("Segoe UI Semibold", 15f);
    public static readonly Font SectionFont = new Font("Segoe UI Semibold", 8.25f);
    public static readonly Font NavFont = new Font("Segoe UI", 9.75f);
    public static readonly Font MonoFont = new Font("Consolas", 9f);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

    public static void SetCue(TextBox box, string text)
    {
        EventHandler apply = delegate { SendMessage(box.Handle, 0x1501, (IntPtr)1, text); };
        if (box.IsHandleCreated) apply(box, EventArgs.Empty);
        box.HandleCreated += apply;
    }

    // Troca o texto de dica de uma caixa já criada (sem acumular eventos).
    public static void UpdateCue(TextBox box, string text)
    {
        if (box.IsHandleCreated) SendMessage(box.Handle, 0x1501, (IntPtr)1, text);
    }

    public static Button SmallButton(string text)
    {
        Button b = new Button();
        b.Text = text;
        b.AutoSize = true;
        b.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        b.Padding = new Padding(6, 1, 6, 1);
        b.UseVisualStyleBackColor = true;
        return b;
    }

    public static Button PrimaryButton(string text)
    {
        Button b = new Button();
        b.Text = text;
        b.AutoSize = true;
        b.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        b.Padding = new Padding(16, 5, 16, 5);
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderSize = 0;
        b.BackColor = Accent;
        b.ForeColor = Color.White;
        b.Font = new Font("Segoe UI Semibold", 10f);
        b.Cursor = Cursors.Hand;
        b.EnabledChanged += delegate { b.BackColor = b.Enabled ? Accent : Color.FromArgb(160, 170, 182); };
        return b;
    }
}

// ---------------------------------------------------------------------------
// Janela principal
// ---------------------------------------------------------------------------

internal sealed partial class MainForm : Form
{
    private readonly Settings settings = new Settings();
    private readonly Dictionary<string, Panel> pages = new Dictionary<string, Panel>();
    private readonly Dictionary<string, Button> navButtons = new Dictionary<string, Button>();
    private readonly List<string> pendingLog = new List<string>();
    private readonly object logLock = new object();
    private readonly System.Windows.Forms.Timer uiTimer = new System.Windows.Forms.Timer();
    private static readonly Regex ProgressLine = new Regex(@"^\s*\[(\d+)/(\d+)\]");

    private Panel pageHost;
    private ComboBox sdCombo;
    private Label sdState;
    private TextBox logBox;
    private ProgressBar progress;
    private Label statusLabel;
    private Button cancelButton;
    private Button openOutputButton;
    private Panel currentPage;

    private volatile bool running;
    private volatile bool cancelRequested;
    private volatile int progressCurrent;
    private volatile int progressTotal;
    private volatile int progressPermille = -1;   // 0..1000, ou -1 se ainda não se sabe
    private volatile string progressStage;
    private Panel jobBanner;
    private Label bannerText;
    private Label bannerPercent;
    private Button bannerCancel;
    private Process currentProcess;
    private readonly object processLock = new object();
    private DateTime jobStarted;
    private string jobTitle;
    private string lastOutputPath;

    public bool CancelRequested { get { return cancelRequested; } }

    public MainForm()
    {
        L.Init(settings.Get("ui.lang", ""));
        AutoScaleDimensions = new SizeF(96f, 96f);
        Text = "Multi Tools SummerCart64";
        Font = Theme.BaseFont;
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1200, 780);
        MinimumSize = new Size(1000, 640);
        BackColor = Theme.PageBack;
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }

        BuildLayout();
        BuildPages();

        uiTimer.Interval = 120;
        uiTimer.Tick += delegate { FlushUi(); };
        uiTimer.Start();

        if (GuiProgram.LastBounds.HasValue)
        {
            StartPosition = FormStartPosition.Manual;
            Bounds = GuiProgram.LastBounds.Value;
            WindowState = GuiProgram.LastState;
        }

        string lastPage = settings.Get("ui.page", "jogos");
        ShowPage(pages.ContainsKey(lastPage) ? lastPage : "jogos");
        CheckTools();

        FormClosing += OnClosingForm;
    }

    // ----- layout ---------------------------------------------------------

    private void BuildLayout()
    {
        // Barra lateral
        Panel sidebar = new Panel();
        sidebar.Dock = DockStyle.Left;
        sidebar.Width = 250;
        sidebar.BackColor = Theme.Sidebar;

        FlowLayoutPanel nav = new FlowLayoutPanel();
        nav.Dock = DockStyle.Fill;
        nav.FlowDirection = FlowDirection.TopDown;
        nav.WrapContents = false;
        nav.AutoScroll = true;
        nav.Padding = new Padding(0, 0, 0, 12);
        sidebar.Controls.Add(nav);

        Panel brand = new Panel();
        brand.Width = 250;
        brand.Height = 78;
        brand.Margin = new Padding(0);
        Label brandTitle = new Label();
        brandTitle.Text = "Multi Tools\nSummerCart64";
        brandTitle.Font = new Font("Segoe UI Semibold", 12.5f);
        brandTitle.ForeColor = Color.White;
        brandTitle.AutoSize = true;
        brandTitle.Location = new Point(18, 12);
        brand.Controls.Add(brandTitle);
        nav.Controls.Add(brand);

        AddNav(nav, "jogos", L.T("Meus jogos"));
        AddNav(nav, "metadados", L.T("Metadados"));
        AddNav(nav, "telas", L.T("Descanso de tela"));
        AddNav(nav, "fundo", L.T("Plano de fundo"));
        AddNav(nav, "firmware", L.T("Instalar firmware"));
        AddNav(nav, "inicio", L.T("Como funciona"));
        AddLanguagePicker(nav);

        Label credit = new Label();
        credit.Text = "Firmware by Tavinho.games";
        credit.ForeColor = Theme.SidebarMuted;
        credit.AutoSize = true;
        credit.Margin = new Padding(18, 22, 0, 0);
        nav.Controls.Add(credit);
        AddSocialLinks(nav);

        // Barra superior com o cartão SD
        Panel top = new Panel();
        top.Dock = DockStyle.Top;
        top.Height = 52;
        top.BackColor = Color.White;
        top.Padding = new Padding(20, 0, 20, 0);
        top.Paint += delegate(object s, PaintEventArgs e)
        {
            using (Pen p = new Pen(Color.FromArgb(226, 228, 233)))
                e.Graphics.DrawLine(p, 0, top.Height - 1, top.Width, top.Height - 1);
        };

        FlowLayoutPanel sdBar = new FlowLayoutPanel();
        sdBar.Dock = DockStyle.Fill;
        sdBar.FlowDirection = FlowDirection.LeftToRight;
        sdBar.WrapContents = false;
        sdBar.Padding = new Padding(0, 11, 0, 0);

        Label sdLabel = new Label();
        sdLabel.Text = L.T("Cartão SD:");
        sdLabel.AutoSize = true;
        sdLabel.Margin = new Padding(0, 6, 8, 0);
        sdLabel.ForeColor = Theme.Text;
        sdBar.Controls.Add(sdLabel);

        sdCombo = new ComboBox();
        sdCombo.Width = 300;
        sdCombo.DropDownStyle = ComboBoxStyle.DropDown;
        sdCombo.Margin = new Padding(0, 2, 6, 0);
        sdCombo.DropDown += delegate { FillDrives(); };
        sdCombo.TextChanged += delegate { OnSdChanged(); };
        sdBar.Controls.Add(sdCombo);

        Button sdBrowse = Theme.SmallButton(L.T("Procurar..."));
        sdBrowse.Margin = new Padding(0, 1, 12, 0);
        sdBrowse.Click += delegate
        {
            using (FolderBrowserDialog d = new FolderBrowserDialog())
            {
                d.Description = L.T("Escolha a raiz do cartão SD (onde fica o sc64menu.n64)");
                if (Directory.Exists(SdRoot)) d.SelectedPath = SdRoot;
                if (d.ShowDialog(this) == DialogResult.OK) sdCombo.Text = d.SelectedPath;
            }
        };
        sdBar.Controls.Add(sdBrowse);

        sdState = new Label();
        sdState.AutoSize = true;
        sdState.Margin = new Padding(0, 6, 0, 0);
        sdBar.Controls.Add(sdState);
        top.Controls.Add(sdBar);

        ToolTip tips = new ToolTip();
        tips.SetToolTip(sdCombo, L.T("Raiz do cartão SD. Usada para preencher as pastas menu\\metadata e menu\\images."));

        // Área de páginas + registro (redimensionável)
        SplitContainer split = new SplitContainer();
        split.Dock = DockStyle.Fill;
        split.Orientation = Orientation.Horizontal;
        split.BackColor = Color.FromArgb(226, 228, 233);
        split.SplitterWidth = 5;
        split.FixedPanel = FixedPanel.Panel2;

        pageHost = split.Panel1;
        pageHost.BackColor = Theme.PageBack;

        Panel logPanel = split.Panel2;
        logPanel.BackColor = Color.White;

        TableLayoutPanel logTop = new TableLayoutPanel();
        logTop.Dock = DockStyle.Top;
        logTop.Height = 42;
        logTop.ColumnCount = 4;
        logTop.RowCount = 1;
        logTop.Padding = new Padding(16, 5, 12, 4);
        logTop.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        logTop.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        logTop.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        logTop.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        statusLabel = new Label();
        statusLabel.Text = L.T("Pronto.");
        statusLabel.AutoSize = false;
        statusLabel.AutoEllipsis = true;
        statusLabel.Height = 22;
        statusLabel.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        statusLabel.TextAlign = ContentAlignment.MiddleLeft;
        statusLabel.ForeColor = Theme.Text;
        statusLabel.Margin = new Padding(0, 0, 12, 0);
        logTop.Controls.Add(statusLabel, 0, 0);

        openOutputButton = Theme.SmallButton(L.T("Abrir pasta de saída"));
        openOutputButton.Enabled = false;
        openOutputButton.Click += delegate { OpenInExplorer(lastOutputPath); };
        logTop.Controls.Add(openOutputButton, 1, 0);

        cancelButton = Theme.SmallButton(L.T("Cancelar"));
        cancelButton.Enabled = false;
        cancelButton.Click += delegate { CancelJob(); };
        logTop.Controls.Add(cancelButton, 2, 0);

        Button clear = Theme.SmallButton(L.T("Limpar registro"));
        clear.Click += delegate { logBox.Clear(); };
        logTop.Controls.Add(clear, 3, 0);

        // Faixa de progresso (aparece embaixo do cartão SD enquanto uma tarefa roda).
        jobBanner = new Panel();
        jobBanner.Dock = DockStyle.Top;
        jobBanner.Height = 70;
        jobBanner.BackColor = Color.FromArgb(232, 241, 251);
        jobBanner.Padding = new Padding(20, 9, 16, 10);
        jobBanner.Visible = false;

        TableLayoutPanel bt = new TableLayoutPanel();
        bt.Dock = DockStyle.Fill;
        bt.ColumnCount = 3;
        bt.RowCount = 2;
        bt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        bt.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 64f));
        bt.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        bt.RowStyles.Add(new RowStyle(SizeType.Absolute, 26f));
        bt.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        bannerText = new Label();
        bannerText.AutoSize = false;
        bannerText.AutoEllipsis = true;
        bannerText.Dock = DockStyle.Fill;
        bannerText.TextAlign = ContentAlignment.MiddleLeft;
        bannerText.Font = new Font("Segoe UI Semibold", 10f);
        bannerText.ForeColor = Theme.Text;
        bannerText.Margin = new Padding(0);
        bt.Controls.Add(bannerText, 0, 0);

        progress = new ProgressBar();
        progress.Dock = DockStyle.Fill;
        progress.Margin = new Padding(0, 4, 0, 2);
        progress.Maximum = 1000;
        bt.Controls.Add(progress, 0, 1);

        bannerPercent = new Label();
        bannerPercent.AutoSize = false;
        bannerPercent.Dock = DockStyle.Fill;
        bannerPercent.TextAlign = ContentAlignment.MiddleRight;
        bannerPercent.Font = new Font("Segoe UI Semibold", 12f);
        bannerPercent.ForeColor = Theme.AccentDark;
        bannerPercent.Margin = new Padding(0);
        bt.Controls.Add(bannerPercent, 1, 0);
        bt.SetRowSpan(bannerPercent, 2);

        bannerCancel = Theme.SmallButton(L.T("Cancelar"));
        bannerCancel.Anchor = AnchorStyles.Right;
        bannerCancel.Margin = new Padding(14, 0, 0, 0);
        bannerCancel.Click += delegate { CancelJob(); };
        bt.Controls.Add(bannerCancel, 2, 0);
        bt.SetRowSpan(bannerCancel, 2);
        jobBanner.Controls.Add(bt);

        logBox = new TextBox();
        logBox.Multiline = true;
        logBox.ReadOnly = true;
        logBox.ScrollBars = ScrollBars.Vertical;
        logBox.WordWrap = true;
        logBox.Dock = DockStyle.Fill;
        logBox.BorderStyle = BorderStyle.None;
        logBox.BackColor = Theme.LogBack;
        logBox.ForeColor = Theme.LogText;
        logBox.Font = Theme.MonoFont;

        Panel logFrame = new Panel();
        logFrame.Dock = DockStyle.Fill;
        logFrame.BackColor = Theme.LogBack;
        logFrame.Padding = new Padding(12, 8, 4, 8);
        logFrame.Controls.Add(logBox);

        logPanel.Controls.Add(logFrame);
        logPanel.Controls.Add(logTop);

        Controls.Add(split);
        Controls.Add(jobBanner);
        Controls.Add(top);
        Controls.Add(sidebar);

        Load += delegate
        {
            try
            {
                // Não deixa a janela maior que a tela (notebooks com 768 px de altura).
                Rectangle area = Screen.FromControl(this).WorkingArea;
                if (Width > area.Width || Height > area.Height)
                {
                    Bounds = new Rectangle(area.Left, area.Top, Math.Min(Width, area.Width), Math.Min(Height, area.Height));
                }
                split.Panel2MinSize = 90;
                split.SplitterDistance = Math.Max(200, split.Height - 150);
            }
            catch (Exception) { }
        };
    }

    private void AddNavGroup(FlowLayoutPanel nav, string text)
    {
        Label l = new Label();
        l.Text = text.ToUpperInvariant();
        l.Font = Theme.SectionFont;
        l.ForeColor = Theme.SidebarMuted;
        l.AutoSize = true;
        l.Margin = new Padding(18, 16, 0, 4);
        nav.Controls.Add(l);
    }

    private void AddNav(FlowLayoutPanel nav, string id, string text)
    {
        Button b = new Button();
        b.Text = "   " + text;
        b.TextAlign = ContentAlignment.MiddleLeft;
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = Theme.SidebarHover;
        b.FlatAppearance.MouseDownBackColor = Theme.SidebarActive;
        b.BackColor = Theme.Sidebar;
        b.ForeColor = Theme.SidebarText;
        b.Font = Theme.NavFont;
        b.Width = 238;
        b.Height = 34;
        b.Margin = new Padding(6, 0, 6, 1);
        b.Cursor = Cursors.Hand;
        b.Click += delegate { ShowPage(id); };
        nav.Controls.Add(b);
        navButtons[id] = b;
    }

    private void ShowPage(string id)
    {
        Panel page = pages[id];
        if (currentPage == page) return;
        if (currentPage != null) currentPage.Visible = false;
        currentPage = page;
        page.Visible = true;
        page.BringToFront();
        foreach (KeyValuePair<string, Button> kv in navButtons)
        {
            bool active = kv.Key == id;
            kv.Value.BackColor = active ? Theme.SidebarActive : Theme.Sidebar;
            kv.Value.ForeColor = active ? Color.White : Theme.SidebarText;
        }
        settings.Set("ui.page", id);
        OnViewShown(id);
    }

    private Page NewPage(string id, string title, string description)
    {
        Page p = new Page(this, id, title, description);
        p.Visible = false;
        pages[id] = p;
        pageHost.Controls.Add(p);
        return p;
    }

    // ----- cartão SD ------------------------------------------------------

    private string SdRoot
    {
        get { return sdCombo.Text.Trim().Trim('"').Trim(); }
    }

    private void FillDrives()
    {
        string current = sdCombo.Text;
        sdCombo.Items.Clear();
        foreach (DriveInfo d in DriveInfo.GetDrives())
        {
            try
            {
                if (d.DriveType == DriveType.Removable && d.IsReady)
                {
                    sdCombo.Items.Add(d.RootDirectory.FullName);
                }
            }
            catch (Exception) { }
        }
        sdCombo.Text = current;
    }

    private string DetectSdCard()
    {
        string fallback = null;
        foreach (DriveInfo d in DriveInfo.GetDrives())
        {
            try
            {
                if (d.DriveType != DriveType.Removable || !d.IsReady) continue;
                string root = d.RootDirectory.FullName;
                if (File.Exists(Path.Combine(root, "sc64menu.n64"))) return root;
                if (fallback == null && Directory.Exists(Path.Combine(root, "menu"))) fallback = root;
            }
            catch (Exception) { }
        }
        return fallback;
    }

    private void OnSdChanged()
    {
        string root = SdRoot;
        UpdateSdState(root);
        UpdateFirmwarePage();
        UpdateBackgroundPage();
        ScheduleSdRescan();
    }

    private void UpdateSdState(string root)
    {
        bool exists = false, firmware = false;
        try
        {
            exists = root.Length > 0 && Directory.Exists(root);
            firmware = exists && File.Exists(Path.Combine(root, "sc64menu.n64"));
        }
        catch (Exception) { }
        if (root.Length == 0) { sdState.Text = L.T("Nenhum cartão escolhido"); sdState.ForeColor = Theme.Muted; }
        else if (!exists) { sdState.Text = L.T("Pasta não encontrada"); sdState.ForeColor = Theme.Error; }
        else if (firmware) { sdState.Text = L.T("✓ sc64menu.n64 encontrado"); sdState.ForeColor = Theme.Success; }
        else { sdState.Text = L.T("Sem sc64menu.n64 nesta pasta"); sdState.ForeColor = Theme.Muted; }
    }

    // ----- páginas ----------------------------------------------------------

    private void BuildPages()
    {
        BuildLibraryPage();
        BuildMetaPage();
        BuildScreensaverPage();
        BuildBackgroundPage();
        BuildFirmwarePage();
        BuildHomePage();

        string sd = settings.Get("ui.sd", "");
        string detected = DetectSdCard();
        if (detected != null && (sd.Length == 0 || !Directory.Exists(sd))) sd = detected;
        sdCombo.Text = sd;
        OnSdChanged();
    }

    private void BuildHomePage()
    {
        Page p = NewPage("inicio", L.T("Como funciona"),
            L.T("Esta ferramenta coloca vídeos, capas e imagens no cartão SD do SummerCart64, já no formato que o firmware lê."));

        p.AddSection(L.T("Passo a passo"));
        p.AddParagraph(L.T(
            "1.  Coloque o cartão SD no computador. Ele aparece sozinho em \"Cartão SD\", no topo da janela. " +
            "Cartão novo ou firmware desatualizada? Use \"Instalar firmware\", no menu ao lado.\n" +
            "2.  Em \"Meus jogos\" aparecem todas as ROMs do cartão, com a capa, o vídeo e o áudio que cada uma já tem.\n" +
            "3.  Escolha um jogo e clique em \"Buscar vídeo local\" (ou arraste o .mp4 até o jogo). " +
            "O vídeo é convertido e gravado direto na pasta certa do cartão.\n" +
            "4.  Tem muitos jogos? Marque os jogos na lista (ou \"Todos\") e clique em \"Buscar vídeos online\" para baixar do GitHub do projeto os vídeos deles.\n" +
            "5.  Em \"Descanso de tela\", adicione as imagens que aparecem quando o console fica parado.\n" +
            "6.  Ejete o cartão com segurança e coloque de volta no SummerCart64.\n\n" +
            "Você não precisa converter nada antes: a ferramenta converte vídeos, áudios e imagens sozinha, " +
            "no formato e no tamanho que o firmware usa."),
            Theme.Text, new Padding(0, 0, 0, 8));

        p.AddSection(L.T("Onde cada arquivo fica no cartão SD"));
        Label tree = new Label();
        tree.Font = Theme.MonoFont;
        tree.ForeColor = Theme.Text;
        tree.AutoSize = true;
        tree.Margin = new Padding(0, 2, 0, 8);
        tree.Text = L.T(
            "SD:\\\n" +
            "├── sc64menu.n64                 firmware\n" +
            "└── menu\\\n" +
            "    ├── cache\\background.data    plano de fundo\n" +
            "    ├── images\\                  descanso de tela (.scimg)\n" +
            "    └── metadata\\N\\G\\E\\E\\        código interno da ROM\n" +
            "        ├── boxart_front.png     capa\n" +
            "        ├── boxart_front.bmv     vídeo 320x240, 30 fps, 30 s\n" +
            "        ├── boxart_front_small.bmv vídeo 160x120 da lista\n" +
            "        └── boxart_front.wav64   áudio do vídeo");
        p.AddFull(tree);

        p.AddSection(L.T("Formatos"));
        p.AddParagraph(L.T(
            ".bmv  vídeo pré-convertido para o N64      .wav64  áudio VADPCM, 32000 Hz, estéreo\n" +
            ".scimg  imagem 640x480 pré-tratada para o descanso de tela"),
            Theme.Muted, new Padding(0, 0, 0, 8));

        p.AddSection(L.T("Redes sociais"));
        int px = IconPixels(22);
        FlowLayoutPanel links = new FlowLayoutPanel();
        links.FlowDirection = FlowDirection.TopDown;
        links.WrapContents = false;
        links.AutoSize = true;
        links.Margin = new Padding(0, 2, 0, 8);
        links.Controls.Add(SocialLinkRow(Social.GitHub(px, Color.FromArgb(31, 35, 40)), Social.GitHubText, Social.GitHubUrl));
        links.Controls.Add(SocialLinkRow(Social.Instagram(px), Social.InstagramText, Social.InstagramUrl));
        links.Controls.Add(SocialLinkRow(Social.YouTube(px), Social.YouTubeText, Social.YouTubeUrl));
        p.AddFull(links);
    }

    // ----- passos reutilizados ------------------------------------------------

    private static List<Step> Single(Step s)
    {
        List<Step> list = new List<Step>();
        list.Add(s);
        return list;
    }

    private static Step AudioStep(string input, string output)
    {
        Sc64.EnsureParentDirectory(output);
        string args = Sc64.PowerShellArgs("video_audio_to_wav64.ps1") +
            " -InputVideo " + Sc64.Q(input) + " -OutputWav64 " + Sc64.Q(output) +
            " -SampleRate " + Sc64.SampleRate + " -Channels " + Sc64.AudioChannels;
        return Step.Process(L.T("Áudio") + " → " + Path.GetFileName(output), "powershell.exe", args, false);
    }

    private byte[] ReadImageRgba(string input)
    {
        ProcessStartInfo psi = new ProcessStartInfo();
        psi.FileName = Sc64.Ffmpeg;
        psi.Arguments = "-nostdin -y -loglevel error -i " + Sc64.Q(input) +
            " -vf " + Sc64.Q(Sc64.ScaleAndPadFilter(Sc64.ImageWidth, Sc64.ImageHeight)) +
            " -frames:v 1 -f rawvideo -pix_fmt rgba -";
        psi.WorkingDirectory = Sc64.WorkDir;
        psi.UseShellExecute = false;
        psi.CreateNoWindow = true;
        psi.RedirectStandardOutput = true;
        psi.RedirectStandardError = true;

        using (Process process = Process.Start(psi))
        using (MemoryStream output = new MemoryStream())
        {
            lock (processLock) currentProcess = process;
            try
            {
                string error = null;
                Thread errThread = new Thread(delegate() { error = process.StandardError.ReadToEnd(); });
                errThread.IsBackground = true;
                errThread.Start();
                process.StandardOutput.BaseStream.CopyTo(output);
                process.WaitForExit();
                errThread.Join();
                if (cancelRequested) throw new OperationCanceledException();
                if (process.ExitCode != 0)
                {
                    throw new Exception(L.F("ffmpeg não conseguiu ler a imagem {0}: {1}", Path.GetFileName(input), (error ?? "").Trim()));
                }
                return output.ToArray();
            }
            finally
            {
                lock (processLock) currentProcess = null;
            }
        }
    }

    // ----- validação ------------------------------------------------------------

    private void Warn(string message, Control focus)
    {
        MessageBox.Show(this, message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        if (focus != null) focus.Focus();
    }

    // ----- execução -------------------------------------------------------------

    // "after" roda na thread da janela quando a tarefa termina (true = deu certo).
    private void RunJob(string title, string outputPath, List<Step> steps, Action<bool> after)
    {
        if (running) return;
        jobAfter = after;
        settings.Set("ui.sd", SdRoot);
        settings.Save();

        running = true;
        cancelRequested = false;
        progressCurrent = 0;
        progressTotal = 0;
        progressPermille = -1;
        progressStage = null;
        jobTitle = title;
        jobStarted = DateTime.Now;
        lastOutputPath = outputPath;
        SetBusy(true);
        if (logBox.TextLength > 0) EnqueueLog("");
        EnqueueLog("==== " + title + "  (" + jobStarted.ToString("HH:mm:ss") + ")");

        Thread worker = new Thread(delegate()
        {
            string error = null;
            JobContext ctx = new JobContext(this);
            try
            {
                foreach (Step step in steps)
                {
                    ctx.ThrowIfCancelled();
                    EnqueueLog("> " + step.Title);
                    if (step.Body != null) step.Body(ctx);
                    else RunProcess(step);
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception ex) { error = ex.Message; }

            BeginInvoke((MethodInvoker)delegate { FinishJob(error); });
        });
        worker.IsBackground = true;
        worker.Start();
    }

    private void RunProcess(Step step)
    {
        ProcessStartInfo psi = new ProcessStartInfo();
        psi.FileName = step.FileName;
        psi.Arguments = step.Arguments;
        psi.WorkingDirectory = Sc64.WorkDir;
        psi.UseShellExecute = false;
        psi.CreateNoWindow = true;
        psi.RedirectStandardOutput = true;
        psi.RedirectStandardError = true;
        Encoding enc = step.Utf8Output ? Encoding.UTF8 : Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage);
        psi.StandardOutputEncoding = enc;
        psi.StandardErrorEncoding = enc;
        psi.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
        psi.EnvironmentVariables["PYTHONUNBUFFERED"] = "1";

        Process process;
        try
        {
            process = Process.Start(psi);
        }
        catch (System.ComponentModel.Win32Exception)
        {
            throw new Exception(L.F("Não foi possível iniciar {0}. Verifique se a pasta tools está completa.", Path.GetFileName(step.FileName)));
        }

        using (process)
        {
            lock (processLock) currentProcess = process;
            try
            {
                string[] lastLine = new string[1];
                ManualResetEvent outDone = new ManualResetEvent(false);
                ManualResetEvent errDone = new ManualResetEvent(false);
                process.OutputDataReceived += delegate(object s, DataReceivedEventArgs e)
                {
                    if (e.Data == null) outDone.Set(); else { EnqueueLog(e.Data); if (e.Data.Trim().Length > 0) lastLine[0] = e.Data.Trim(); }
                };
                process.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e)
                {
                    if (e.Data == null) errDone.Set(); else { EnqueueLog(e.Data); if (e.Data.Trim().Length > 0) lastLine[0] = e.Data.Trim(); }
                };
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                process.WaitForExit();
                outDone.WaitOne(3000);
                errDone.WaitOne(3000);

                if (cancelRequested) throw new OperationCanceledException();
                if (process.ExitCode != 0)
                {
                    throw new Exception(L.F("{0} falhou.", step.Title) +
                        (lastLine[0] != null ? "\n\n" + lastLine[0] : "") +
                        L.T("\n\nVeja o registro para mais detalhes."));
                }
            }
            finally
            {
                lock (processLock) currentProcess = null;
            }
        }
    }

    private void CancelJob()
    {
        if (!running) return;
        cancelRequested = true;
        cancelButton.Enabled = false;
        bannerCancel.Enabled = false;
        progressStage = L.T("Cancelando...");
        AbortDownload();
        SetStatus(L.T("Cancelando..."), Theme.Muted);
        lock (processLock)
        {
            if (currentProcess != null)
            {
                try
                {
                    // Mata a árvore inteira (powershell -> ffmpeg/audioconv64).
                    ProcessStartInfo kill = new ProcessStartInfo("taskkill.exe", "/PID " + currentProcess.Id + " /T /F");
                    kill.CreateNoWindow = true;
                    kill.UseShellExecute = false;
                    Process.Start(kill).WaitForExit(5000);
                }
                catch (Exception) { }
            }
        }
    }

    private void FinishJob(string error)
    {
        FlushUi();
        running = false;
        SetBusy(false);
        Action<bool> after = jobAfter;
        jobAfter = null;
        if (after != null)
        {
            try { after(error == null && !cancelRequested); }
            catch (Exception ex) { EnqueueLog(L.T("Aviso: ") + ex.Message); }
        }
        string elapsed = FormatElapsed(DateTime.Now - jobStarted);
        if (cancelRequested)
        {
            EnqueueLog(L.T("Cancelado pelo usuário."));
            SetStatus(L.F("{0}: cancelado.", jobTitle), Theme.Muted);
        }
        else if (error != null)
        {
            EnqueueLog(L.T("ERRO: ") + error);
            SetStatus(L.F("{0}: erro.", jobTitle), Theme.Error);
            FlushUi();
            MessageBox.Show(this, error, L.T("Erro - ") + jobTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        else
        {
            EnqueueLog(L.F("Concluído em {0}.", elapsed));
            SetStatus(L.F("{0}: concluído em {1}.", jobTitle, elapsed), Theme.Success);
            openOutputButton.Enabled = lastOutputPath != null && (File.Exists(lastOutputPath) || Directory.Exists(lastOutputPath));
        }
        FlushUi();
    }

    private void SetBusy(bool busy)
    {
        UpdateLibraryButtons();
        UpdateScreensaverButtons();
        UpdateFirmwareButtons();
        UpdateBackgroundButtons();
        UpdateMetaOnlineButtons();
        cancelButton.Enabled = busy;
        bannerCancel.Enabled = busy;
        openOutputButton.Enabled = false;
        progress.Style = ProgressBarStyle.Marquee;
        progress.MarqueeAnimationSpeed = 30;
        bannerText.Text = jobTitle + "...";
        bannerPercent.Text = "";
        jobBanner.Visible = busy;
        sdCombo.Enabled = !busy;
        if (busy) SetStatus(jobTitle + "...", Theme.Text);
    }

    private void SetStatus(string text, Color color)
    {
        statusLabel.Text = text;
        statusLabel.ForeColor = color;
    }

    // Chamado de qualquer thread.
    public void EnqueueLog(string line)
    {
        Match m = ProgressLine.Match(line);
        if (m.Success)
        {
            int current, total;
            if (Int32.TryParse(m.Groups[1].Value, out current) && Int32.TryParse(m.Groups[2].Value, out total))
            {
                SetProgress(current - 1, total);
            }
        }
        lock (logLock) pendingLog.Add(line);
    }

    public void SetProgress(int current, int total)
    {
        progressTotal = total;
        progressCurrent = current;
        if (total > 0) progressPermille = (int)Math.Max(0, Math.Min(1000, (long)current * 1000 / total));
    }

    // Chamado de qualquer thread: andamento total da tarefa (0 a 1) e a etapa atual.
    public void SetFraction(double fraction, string stage)
    {
        progressPermille = (int)Math.Round(Math.Max(0, Math.Min(1, fraction)) * 1000);
        if (stage != null && !cancelRequested) progressStage = stage;
    }

    // A barra do Windows anima devagar quando o valor sobe; descer um pouco a faz pular direto.
    private void SetBarValue(int value)
    {
        value = Math.Max(0, Math.Min(progress.Maximum, value));
        if (value == progress.Value) return;
        if (value < progress.Maximum)
        {
            progress.Value = value + 1;
            progress.Value = value;
        }
        else
        {
            progress.Maximum = value + 1;
            progress.Value = value + 1;
            progress.Maximum = value;
        }
    }

    private void FlushUi()
    {
        string text = null;
        lock (logLock)
        {
            if (pendingLog.Count > 0)
            {
                text = String.Join("\r\n", pendingLog.ToArray()) + "\r\n";
                pendingLog.Clear();
            }
        }
        if (text != null)
        {
            if (logBox.TextLength > 400000)
            {
                logBox.Text = logBox.Text.Substring(logBox.TextLength - 200000);
            }
            logBox.AppendText(text);
        }

        if (running)
        {
            int permille = progressPermille;
            int total = progressTotal;
            string stage = progressStage;
            string count = total > 0 ? L.F("{0} de {1}", Math.Min(total, progressCurrent + 1), total) : null;
            string elapsed = FormatElapsed(DateTime.Now - jobStarted);
            if (permille >= 0)
            {
                if (progress.Style != ProgressBarStyle.Continuous) progress.Style = ProgressBarStyle.Continuous;
                SetBarValue(permille);
                bannerPercent.Text = (permille / 10) + "%";
            }
            string banner = stage ?? (jobTitle + (count != null ? ": " + count : "..."));
            if (bannerText.Text != banner) bannerText.Text = banner;
            if (!cancelRequested)
            {
                statusLabel.Text = jobTitle + (count != null ? ": " + count : "...") +
                    (permille >= 0 ? "  ·  " + (permille / 10) + "%" : "") + "  ·  " + elapsed;
            }
        }
    }

    private static string FormatElapsed(TimeSpan t)
    {
        if (t.TotalHours >= 1) return ((int)t.TotalHours) + "h" + t.Minutes.ToString("00") + "m";
        if (t.TotalMinutes >= 1) return ((int)t.TotalMinutes) + "m" + t.Seconds.ToString("00") + "s";
        return t.Seconds + "s";
    }

    private void OpenInExplorer(string path)
    {
        if (String.IsNullOrEmpty(path)) return;
        try
        {
            if (File.Exists(path)) Process.Start("explorer.exe", "/select," + Sc64.Q(path));
            else if (Directory.Exists(path)) Process.Start("explorer.exe", Sc64.Q(path));
        }
        catch (Exception) { }
    }

    private void CheckTools()
    {
        List<string> missing = new List<string>();
        string[] needed = {
            "video_audio_to_wav64.ps1", @"bin\ffmpeg.exe", @"bin\audioconv64.exe"
        };
        foreach (string n in needed)
        {
            if (!File.Exists(Sc64.Tool(n))) missing.Add(n);
        }
        if (missing.Count > 0)
        {
            EnqueueLog(L.F("Atenção: arquivos não encontrados ao lado do programa ({0}):", Sc64.ToolsDir));
            foreach (string n in missing) EnqueueLog("  - " + n);
            EnqueueLog(L.T("Algumas conversões podem falhar. Use o MultiToolsSummerCart64Gui.exe completo."));
            SetStatus(L.T("Faltam arquivos da ferramenta. Veja o registro."), Theme.Error);
        }
    }

    private void OnClosingForm(object sender, FormClosingEventArgs e)
    {
        if (!ConfirmLeaveMeta())
        {
            e.Cancel = true;
            GuiProgram.RestartRequested = false;
            return;
        }
        if (running)
        {
            if (MessageBox.Show(this, L.T("Uma conversão está em andamento. Cancelar e sair?"), Text,
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                e.Cancel = true;
                return;
            }
            CancelJob();
        }
        StopPlayer();
        settings.Set("ui.sd", SdRoot);
        settings.Save();
        GuiProgram.LastState = WindowState == FormWindowState.Maximized ? FormWindowState.Maximized : FormWindowState.Normal;
        GuiProgram.LastBounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
    }

    // ----- idioma ---------------------------------------------------------------

    private static readonly string[][] Languages =
    {
        new string[] { "pt", "Português" },
        new string[] { "en", "English" },
        new string[] { "es", "Español" },
    };

    private void AddLanguagePicker(FlowLayoutPanel nav)
    {
        AddNavGroup(nav, L.T("Idioma"));
        FlowLayoutPanel row = new FlowLayoutPanel();
        row.AutoSize = true;
        row.WrapContents = false;
        row.Margin = new Padding(6, 0, 6, 0);
        foreach (string[] lang in Languages)
        {
            string code = lang[0];
            bool active = code == L.Code;
            Button b = new Button();
            b.Text = lang[1];
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = active ? Theme.SidebarActive : Theme.SidebarHover;
            b.FlatAppearance.MouseDownBackColor = Theme.SidebarActive;
            b.BackColor = active ? Theme.SidebarActive : Theme.Sidebar;
            b.ForeColor = active ? Color.White : Theme.SidebarText;
            b.Font = new Font("Segoe UI", 9f);
            b.Width = 78;
            b.Height = 30;
            b.Margin = new Padding(0, 0, 1, 0);
            b.Cursor = Cursors.Hand;
            b.Click += delegate { SwitchLanguage(code); };
            row.Controls.Add(b);
        }
        nav.Controls.Add(row);
    }

    // ----- redes sociais ---------------------------------------------------------

    private readonly ToolTip linkTips = new ToolTip();

    // Tamanho em pixels de um ícone de "logical" pixels, na escala da tela.
    private static int IconPixels(int logical)
    {
        using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) return (int)Math.Round(logical * g.DpiX / 96f);
    }

    private void AddSocialLinks(FlowLayoutPanel nav)
    {
        FlowLayoutPanel row = new FlowLayoutPanel();
        row.AutoSize = true;
        row.WrapContents = false;
        row.Margin = new Padding(12, 8, 0, 0);
        int px = IconPixels(22);
        AddSocialButton(row, Social.GitHub(px, Theme.SidebarText), Social.GitHubUrl, "GitHub @Guga-Tavinho");
        AddSocialButton(row, Social.Instagram(px), Social.InstagramUrl, "Instagram @tavinho.games");
        AddSocialButton(row, Social.YouTube(px), Social.YouTubeUrl, L.T("Canal no YouTube"));
        nav.Controls.Add(row);
    }

    private void AddSocialButton(FlowLayoutPanel row, Image icon, string url, string name)
    {
        Button b = new Button();
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = Theme.SidebarHover;
        b.FlatAppearance.MouseDownBackColor = Theme.SidebarActive;
        b.BackColor = Theme.Sidebar;
        b.Image = icon;
        b.ImageAlign = ContentAlignment.MiddleCenter;
        b.Size = new Size(36, 36);
        b.Margin = new Padding(0, 0, 4, 0);
        b.Cursor = Cursors.Hand;
        b.AccessibleName = name;
        b.Click += delegate { OpenUrl(url); };
        linkTips.SetToolTip(b, name + "\n" + url);
        row.Controls.Add(b);
    }

    // Linha "ícone + endereço" para as páginas (fundo claro).
    private Control SocialLinkRow(Image icon, string text, string url)
    {
        FlowLayoutPanel row = new FlowLayoutPanel();
        row.AutoSize = true;
        row.WrapContents = false;
        row.Margin = new Padding(0, 0, 0, 6);
        PictureBox pic = new PictureBox();
        pic.Image = icon;
        pic.SizeMode = PictureBoxSizeMode.CenterImage;
        pic.Size = new Size(22, 22);
        pic.Margin = new Padding(0, 0, 8, 0);
        pic.Cursor = Cursors.Hand;
        pic.Click += delegate { OpenUrl(url); };
        LinkLabel link = new LinkLabel();
        link.Text = text;
        link.AutoSize = true;
        link.LinkColor = Theme.Accent;
        link.ActiveLinkColor = Theme.AccentDark;
        link.VisitedLinkColor = Theme.Accent;
        link.LinkBehavior = LinkBehavior.HoverUnderline;
        link.Margin = new Padding(0, 2, 0, 0);
        link.LinkClicked += delegate { OpenUrl(url); };
        row.Controls.Add(pic);
        row.Controls.Add(link);
        return row;
    }

    private void OpenUrl(string url)
    {
        try { Process.Start(url); }
        catch (Exception ex) { Warn(L.T("Não foi possível abrir o link: ") + url + "\n\n" + ex.Message, null); }
    }

    private void SwitchLanguage(string code)
    {
        if (code == L.Code) return;
        if (running) { Warn(L.T("Espere a tarefa atual terminar (ou cancele-a)."), null); return; }
        settings.Set("ui.lang", code);
        L.Code = code;
        GuiProgram.RestartRequested = true;
        Close();
    }
}
