// Multi Tools SummerCart64 - plano de fundo do menu.
//
// O firmware guarda o plano de fundo em menu\cache\background.data (ver
// src/menu/ui_components/background.c): um header de 16 bytes big-endian
// (magic "BKG1", largura, altura, tamanho dos pixels) seguido da imagem em RGBA5551
// big-endian, no máximo 640x480. O console escurece a imagem na hora de mostrar;
// o arquivo guarda as cores originais.

using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

internal static class Background
{
    public const uint Magic = 0x424B4731;   // "BKG1"
    public const string RelativePath = @"menu\cache\background.data";

    public static string PathOn(string sdRoot) { return System.IO.Path.Combine(sdRoot, RelativePath); }

    // Lê o arquivo do cartão. Dá erro (com o motivo) quando o firmware também não aceitaria.
    public static Bitmap Read(string path)
    {
        byte[] d = File.ReadAllBytes(path);
        if (d.Length < 16 || Be32(d, 0) != Magic) throw new Exception(L.T("O arquivo não é um plano de fundo do SummerCart64 (cabeçalho BKG1)."));
        int w = (int)Be32(d, 4), h = (int)Be32(d, 8);
        long size = Be32(d, 12);
        if (w <= 0 || h <= 0 || w > Sc64.ImageWidth || h > Sc64.ImageHeight || size != (long)w * h * 2 || d.Length < 16 + size)
            throw new Exception(L.T("O plano de fundo do cartão está incompleto ou com tamanho inválido."));
        Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppRgb);
        N64Pixels.Decode(d, 16, w, h, b);
        return b;
    }

    // Grava uma imagem 640x480 (RGBA do ffmpeg) no formato do firmware.
    public static void Write(byte[] rgba, string output)
    {
        byte[] pixels = Sc64.ToRgba5551(rgba);
        byte[] header = new byte[16];
        Be32(header, 0, Magic);
        Be32(header, 4, Sc64.ImageWidth);
        Be32(header, 8, Sc64.ImageHeight);
        Be32(header, 12, (uint)pixels.Length);
        using (FileStream fs = new FileStream(output, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            fs.Write(header, 0, header.Length);
            fs.Write(pixels, 0, pixels.Length);
            fs.Flush(true);
        }
    }

    private static uint Be32(byte[] b, int o)
    {
        return ((uint)b[o] << 24) | ((uint)b[o + 1] << 16) | ((uint)b[o + 2] << 8) | b[o + 3];
    }

    private static void Be32(byte[] b, int o, uint v)
    {
        b[o] = (byte)(v >> 24); b[o + 1] = (byte)(v >> 16); b[o + 2] = (byte)(v >> 8); b[o + 3] = (byte)v;
    }
}

internal sealed partial class MainForm
{
    private PictureBox bgPreview;
    private Bitmap bgImage;
    private Label bgInfo;
    private Button bgPick, bgOpen;
    private CheckBox bgBackup, bgDarken;

    private void BuildBackgroundPage()
    {
        Page p = NewPage("fundo", L.T("Plano de fundo"),
            L.T("A imagem que aparece atrás do menu do SummerCart64. Fica no cartão em menu\\cache\\background.data. Qualquer imagem é ajustada para 640x480."));

        p.AddSection(L.T("Plano de fundo atual"));

        FlowLayoutPanel row = new FlowLayoutPanel();
        row.AutoSize = true;
        row.WrapContents = false;
        row.Margin = new Padding(0, 0, 0, 8);
        bgPick = Theme.PrimaryButton(L.T("Escolher novo plano de fundo..."));
        bgPick.Margin = new Padding(0, 0, 8, 0);
        bgPick.Click += delegate { PickBackground(); };
        bgOpen = Theme.SmallButton(L.T("Abrir pasta"));
        bgOpen.Margin = new Padding(0, 4, 0, 0);
        bgOpen.Click += delegate
        {
            string f = Background.PathOn(SdRoot);
            OpenInExplorer(File.Exists(f) ? f : Path.GetDirectoryName(f));
        };
        row.Controls.Add(bgPick);
        row.Controls.Add(bgOpen);
        p.AddFull(row);

        bgBackup = new CheckBox();
        bgBackup.Text = L.T("Guardar uma cópia do plano de fundo atual (em menu\\backup)");
        bgBackup.AutoSize = true;
        bgBackup.ForeColor = Theme.Text;
        bgBackup.Margin = new Padding(0, 0, 0, 10);
        bgBackup.Checked = settings.GetBool("bg.backup", true);
        bgBackup.CheckedChanged += delegate { settings.Set("bg.backup", bgBackup.Checked ? "1" : "0"); };
        p.AddFull(bgBackup);

        bgPreview = new PictureBox();
        bgPreview.Size = new Size(480, 360);
        bgPreview.BackColor = Color.Black;
        bgPreview.SizeMode = PictureBoxSizeMode.Zoom;
        bgPreview.Margin = new Padding(0, 0, 0, 6);
        bgPreview.Cursor = Cursors.Hand;
        bgPreview.AllowDrop = true;
        bgPreview.Click += delegate { PickBackground(); };
        bgPreview.Paint += PaintBackgroundEmpty;
        bgPreview.DragEnter += delegate(object s, DragEventArgs e)
        {
            string[] files = DroppedFiles(e);
            e.Effect = files != null && files.Length == 1 && Sc64.IsImage(files[0]) && SdReady && !running ? DragDropEffects.Copy : DragDropEffects.None;
        };
        bgPreview.DragDrop += delegate(object s, DragEventArgs e)
        {
            string[] files = DroppedFiles(e);
            if (files != null && files.Length == 1) ApplyBackground(files[0]);
        };
        linkTips.SetToolTip(bgPreview, L.T("Clique (ou arraste uma imagem até aqui) para trocar o plano de fundo."));
        p.AddFull(bgPreview);

        bgDarken = new CheckBox();
        bgDarken.Text = L.T("Mostrar escurecido, como aparece no console");
        bgDarken.AutoSize = true;
        bgDarken.ForeColor = Theme.Text;
        bgDarken.Margin = new Padding(0, 0, 0, 4);
        bgDarken.Checked = settings.GetBool("bg.darken", false);
        bgDarken.CheckedChanged += delegate
        {
            settings.Set("bg.darken", bgDarken.Checked ? "1" : "0");
            Image old = bgPreview.Image;
            bgPreview.Image = ShownBackground();
            if (old != null && old != bgImage) old.Dispose();
        };
        p.AddFull(bgDarken);

        bgInfo = p.AddParagraph("", Theme.Muted, new Padding(0, 0, 0, 12));

        p.AddParagraph(L.T(
            "Use uma imagem .png, .jpg, .bmp ou .webp. Imagens que não são 4:3 ganham faixas pretas para caber em 640x480. " +
            "O menu escurece o plano de fundo para o texto ficar legível. " +
            "Para voltar a um plano de fundo antigo, abra menu\\backup e copie o arquivo de volta para menu\\cache com o nome background.data."),
            Theme.Muted, new Padding(0, 0, 0, 8));
        UpdateBackgroundPage();
    }

    private void PaintBackgroundEmpty(object sender, PaintEventArgs e)
    {
        if (bgPreview.Image != null) return;
        string text = !SdReady ? L.T("Escolha o cartão SD no topo da janela.")
            : L.T("Sem plano de fundo\n\nClique aqui para escolher uma imagem");
        TextRenderer.DrawText(e.Graphics, text, Theme.BaseFont, bgPreview.ClientRectangle, Color.FromArgb(190, 194, 202),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
    }

    // A prévia: a imagem do cartão, ou escurecida como o console mostra (preto com alfa 0xA0 multiplicado).
    private Image ShownBackground()
    {
        if (bgImage == null) return null;
        if (!bgDarken.Checked) return bgImage;
        Bitmap dark = new Bitmap(bgImage.Width, bgImage.Height, PixelFormat.Format32bppRgb);
        using (Graphics g = Graphics.FromImage(dark))
        using (Brush b = new SolidBrush(Color.FromArgb(0xA0, 0, 0, 0)))
        {
            g.DrawImage(bgImage, 0, 0, bgImage.Width, bgImage.Height);
            g.FillRectangle(b, 0, 0, bgImage.Width, bgImage.Height);
        }
        return dark;
    }

    private void UpdateBackgroundPage()
    {
        if (bgPreview == null) return;
        Image old = bgPreview.Image;
        bgPreview.Image = null;
        if (old != null && old != bgImage) old.Dispose();
        if (bgImage != null) { bgImage.Dispose(); bgImage = null; }

        string info;
        Color color = Theme.Muted;
        if (!SdReady) info = L.T("Escolha o cartão SD no topo da janela.");
        else
        {
            string f = Background.PathOn(SdRoot);
            if (!File.Exists(f)) info = L.T("O cartão ainda não tem plano de fundo: o menu usa um fundo escuro liso.");
            else
            {
                try
                {
                    bgImage = Background.Read(f);
                    FileInfo fi = new FileInfo(f);
                    info = Background.RelativePath + "  ·  " + bgImage.Width + "x" + bgImage.Height + "  ·  " + (fi.Length / 1024) + " KB  ·  " +
                        fi.LastWriteTime.ToString(L.T("dd/MM/yyyy HH:mm"));
                }
                catch (Exception ex)
                {
                    info = L.T("Não foi possível ler o plano de fundo do cartão: ") + ex.Message;
                    color = Theme.Error;
                }
            }
        }
        bgPreview.Image = ShownBackground();
        bgPreview.Invalidate();
        bgInfo.Text = info;
        bgInfo.ForeColor = color;
        UpdateBackgroundButtons();
    }

    private void UpdateBackgroundButtons()
    {
        if (bgPick == null) return;
        bgPick.Enabled = !running && SdReady;
        bgOpen.Enabled = SdReady;
        bgBackup.Enabled = SdReady && File.Exists(Background.PathOn(SdRoot));
        bgDarken.Enabled = bgImage != null;
    }

    private void PickBackground()
    {
        if (running) { Warn(L.T("Espere a tarefa atual terminar (ou cancele-a)."), null); return; }
        if (!SdReady) { Warn(L.T("Escolha o cartão SD no topo da janela."), sdCombo); return; }
        using (OpenFileDialog d = new OpenFileDialog())
        {
            d.Title = L.T("Imagem para o plano de fundo");
            d.Filter = Sc64.ImageFilter;
            string last = settings.Get("bg.dir", "");
            if (Directory.Exists(last)) d.InitialDirectory = last;
            if (d.ShowDialog(this) != DialogResult.OK) return;
            settings.Set("bg.dir", Path.GetDirectoryName(d.FileName));
            ApplyBackground(d.FileName);
        }
    }

    private void ApplyBackground(string image)
    {
        if (running) { Warn(L.T("Espere a tarefa atual terminar (ou cancele-a)."), null); return; }
        if (!SdReady) { Warn(L.T("Escolha o cartão SD no topo da janela."), sdCombo); return; }
        if (!File.Exists(image) || !Sc64.IsImage(image)) { Warn(L.T("Escolha uma imagem (.png, .jpg, .bmp, .webp)."), null); return; }

        string root = SdRoot;
        string dst = Background.PathOn(root);
        bool replacing = File.Exists(dst);
        bool backup = replacing && bgBackup.Checked;
        if (replacing && !Confirm(L.F("Trocar o plano de fundo do cartão por \"{0}\"?", Path.GetFileName(image)) +
            (backup ? L.T("\n\nUma cópia do atual fica em menu\\backup.") : L.T("\n\nO atual NÃO será guardado.")))) return;

        string backupDir = Path.Combine(root, @"menu\backup");
        bgPreview.Image = null;
        RunJob(L.T("Trocando o plano de fundo"), Path.GetDirectoryName(dst), Single(Step.InProcess(L.T("Plano de fundo") + " → " + dst, delegate(JobContext ctx)
        {
            ctx.Report(L.T("Convertendo a imagem para 640x480..."), 0.1);
            byte[] rgba = ReadImageRgba(image);
            Directory.CreateDirectory(Path.GetDirectoryName(dst));
            if (backup)
            {
                Directory.CreateDirectory(backupDir);
                string bak = Path.Combine(backupDir, "background_" + DateTime.Now.ToString("yyyy-MM-dd_HHmmss") + ".data");
                File.Copy(dst, bak, true);
                ctx.Log(L.T("  Cópia do plano de fundo antigo: ") + bak);
            }
            ctx.Report(L.T("Gravando no cartão..."), 0.7);
            string part = dst + ".part";
            try
            {
                Background.Write(rgba, part);
                using (Bitmap check = Background.Read(part)) { }   // confere antes de trocar
                if (File.Exists(dst)) File.Delete(dst);
                File.Move(part, dst);
            }
            finally
            {
                try { if (File.Exists(part)) File.Delete(part); } catch (Exception) { }
            }
            ctx.Log(L.F("  Plano de fundo gravado: {0} (de {1})", dst, image));
            ctx.Report(L.T("Plano de fundo trocado."), 1.0);
        })), delegate(bool ok) { UpdateBackgroundPage(); });
    }
}
