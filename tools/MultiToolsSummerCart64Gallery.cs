// Multi Tools SummerCart64 - galeria da prévia em "Meus jogos".
//
// Os botões < e > ao lado da prévia alternam entre o vídeo (boxart_front.bmv), a capa
// (boxart_front.png) e as outras imagens da pasta do jogo: verso e laterais da caixa,
// cartucho (boxart_back.png, boxart_top.png, gamepak_front.png...) e qualquer outra imagem.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

internal sealed class PreviewSlide
{
    public bool Video;
    public bool Missing;   // espaço de uma imagem que o jogo ainda não tem: clicar adiciona
    public string Path;
}

internal sealed partial class MainForm
{
    // Ordem das imagens conhecidas (nomes usados pelo menu do N64); as outras vêm depois, em ordem alfabética.
    private static readonly string[] SlideOrder = {
        "boxart_front", "boxart_back", "boxart_top", "boxart_bottom", "boxart_left", "boxart_right",
        "gamepak_front", "gamepak_back",
    };
    private static readonly string[] SlideExtensions = { ".png", ".jpg", ".jpeg", ".bmp" };

    private Button gPrev, gNext;
    private Label gSlideInfo;
    private readonly List<PreviewSlide> slides = new List<PreviewSlide>();
    private int slideIndex;
    private Bitmap slideImage;          // imagem aberta pela galeria (a capa usa coverImage)
    private GameEntry slideGame;        // para voltar à mesma imagem quando o jogo é atualizado
    private string slidePath;
    private string slideVideoStamp, slideCoverStamp;   // vídeo e capa da última vez (para notar quando mudam)

    private Control BuildPreviewRow()
    {
        TableLayoutPanel row = new TableLayoutPanel();
        row.AutoSize = true;
        row.ColumnCount = 3;
        row.RowCount = 1;
        row.Margin = new Padding(0, 0, 0, 2);
        gPrev = SlideButton("<", L.T("Anterior: vídeo, capa e outras imagens do jogo"));
        gPrev.Click += delegate { StepSlide(-1); };
        gNext = SlideButton(">", L.T("Próxima: vídeo, capa e outras imagens do jogo"));
        gNext.Click += delegate { StepSlide(1); };
        gPrev.Margin = new Padding(0, 0, 4, 0);
        gNext.Margin = new Padding(4, 0, 0, 0);
        gPreview.Margin = new Padding(0);
        row.Controls.Add(gPrev, 0, 0);
        row.Controls.Add(gPreview, 1, 0);
        row.Controls.Add(gNext, 2, 0);

        gSlideInfo = MakeLabel(Theme.Muted, null, new Padding(32, 2, 0, 4));
        gSlideInfo.MaximumSize = new Size(320, 0);

        TableLayoutPanel box = new TableLayoutPanel();
        box.AutoSize = true;
        box.ColumnCount = 1;
        box.Margin = new Padding(0);
        box.Controls.Add(row);
        box.Controls.Add(gSlideInfo);
        return box;
    }

    private Button SlideButton(string text, string tip)
    {
        Button b = new Button();
        b.Text = text;
        b.AutoSize = false;
        b.Size = new Size(28, gPreview.Height);
        b.Font = new Font("Segoe UI Semibold", 12f);
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderColor = Color.FromArgb(210, 214, 220);
        b.BackColor = Color.FromArgb(244, 245, 247);
        b.ForeColor = Theme.Text;
        b.Cursor = Cursors.Hand;
        b.TabStop = false;
        linkTips.SetToolTip(b, tip);
        return b;
    }

    // Vídeo primeiro, depois a capa, depois as outras imagens da pasta do jogo.
    private void BuildSlides(GameEntry g)
    {
        slides.Clear();
        if (g == null || g.Info == null || g.MediaDir == null) return;
        if (g.HasVideo) slides.Add(new PreviewSlide { Video = true, Path = g.VideoPath });
        List<string> standard = new List<string>();
        foreach (string name in SlideOrder)
        {
            string p = Path.Combine(g.MediaDir, name + ".png");
            standard.Add(p.ToLowerInvariant());
            slides.Add(new PreviewSlide { Path = p, Missing = !File.Exists(p) });
        }
        if (!Directory.Exists(g.MediaDir)) return;

        List<string> files = new List<string>();
        try
        {
            foreach (string f in Directory.GetFiles(g.MediaDir))
            {
                string ext = Path.GetExtension(f).ToLowerInvariant();
                if (Array.IndexOf(SlideExtensions, ext) < 0) continue;
                if (standard.Contains(f.ToLowerInvariant())) continue;
                files.Add(f);
            }
        }
        catch (Exception) { return; }
        files.Sort(delegate(string a, string b)
        {
            int ra = SlideRank(a), rb = SlideRank(b);
            if (ra != rb) return ra.CompareTo(rb);
            return String.Compare(Path.GetFileName(a), Path.GetFileName(b), StringComparison.OrdinalIgnoreCase);
        });
        foreach (string f in files) slides.Add(new PreviewSlide { Path = f });
    }

    private static int SlideRank(string path)
    {
        int i = Array.IndexOf(SlideOrder, Path.GetFileNameWithoutExtension(path).ToLowerInvariant());
        return i < 0 ? SlideOrder.Length : i;
    }

    private static string SlideLabel(PreviewSlide s)
    {
        if (s.Video) return L.T("Vídeo");
        switch (Path.GetFileNameWithoutExtension(s.Path).ToLowerInvariant())
        {
            case "boxart_front": return L.T("Capa (frente)");
            case "boxart_back": return L.T("Capa (verso)");
            case "boxart_top": return L.T("Lateral de cima");
            case "boxart_bottom": return L.T("Lateral de baixo");
            case "boxart_left": return L.T("Lateral esquerda");
            case "boxart_right": return L.T("Lateral direita");
            case "gamepak_front": return L.T("Cartucho (frente)");
            case "gamepak_back": return L.T("Cartucho (verso)");
            default: return L.T("Imagem");
        }
    }

    // Chamado por ShowGame: monta a lista e mostra o primeiro item (ou o mesmo de antes).
    private void ShowSlides(GameEntry g)
    {
        BuildSlides(g);
        string videoStamp = g != null && g.HasVideo ? FileStamp(g.VideoPath) : null;
        string coverStamp = g != null && g.HasCover ? FileStamp(g.CoverPath) : null;
        bool sameGame = g == slideGame;
        bool videoChanged = sameGame && videoStamp != null && videoStamp != slideVideoStamp;
        bool coverChanged = sameGame && coverStamp != null && coverStamp != slideCoverStamp;
        slideGame = g;
        slideVideoStamp = videoStamp;
        slideCoverStamp = coverStamp;

        // Vídeo novo (ou trocado): ele vai para a frente. Capa nova: mostra a capa.
        // Se nada mudou (ex.: metadados salvos), continua no mesmo item.
        int start = 0;
        string want = videoChanged ? g.VideoPath : coverChanged ? g.CoverPath : sameGame ? slidePath : null;
        if (want != null)
        {
            bool found = false;
            for (int i = 0; i < slides.Count; i++)
                if (String.Equals(slides[i].Path, want, StringComparison.OrdinalIgnoreCase)) { start = i; found = true; }
            if (!found && sameGame && !videoChanged && !coverChanged) start = Math.Max(0, Math.Min(slideIndex, slides.Count - 1));
        }
        if (slides.Count == 0)
        {
            slidePath = null;
            slideIndex = 0;
            gSlideInfo.Text = "";
            UpdateSlideButtons();
            return;
        }
        ShowSlide(start);
    }

    private static string FileStamp(string path)
    {
        try
        {
            FileInfo f = new FileInfo(path);
            return f.Exists ? f.Length + ":" + f.LastWriteTimeUtc.Ticks : null;
        }
        catch (Exception) { return null; }
    }

    // Imagem que "Remover" apaga: a que está na prévia; com o vídeo na prévia (ou nada), a capa.
    private string ImageToRemove(GameEntry g)
    {
        if (g == null || g.Info == null) return null;
        if (g == slideGame && slideIndex >= 0 && slideIndex < slides.Count && !slides[slideIndex].Video)
            return !slides[slideIndex].Missing && File.Exists(slides[slideIndex].Path) ? slides[slideIndex].Path : null;
        return g.HasCover ? g.CoverPath : null;
    }

    // Item que está na prévia agora (vídeo, capa, verso...), ou null.
    private PreviewSlide CurrentSlide(GameEntry g)
    {
        if (g == null || g != slideGame || slideIndex < 0 || slideIndex >= slides.Count) return null;
        return slides[slideIndex];
    }

    private bool CanRemoveSelected(GameEntry g)
    {
        PreviewSlide s = CurrentSlide(g);
        if (s == null) return false;
        if (s.Video) return g.HasVideo || g.HasAudio;
        return !s.Missing && File.Exists(s.Path);
    }

    private string RemoveTip(GameEntry g)
    {
        PreviewSlide s = CurrentSlide(g);
        if (s == null || (!s.Video && s.Missing)) return L.T("Apaga do cartão a mídia que está na prévia.");
        return L.F("Apaga do cartão: {0}", s.Video ? L.T("vídeo e áudio") : SlideLabel(s) + " (" + Path.GetFileName(s.Path) + ")");
    }

    // "Remover": apaga o que está na prévia (o vídeo com o áudio, ou a imagem).
    private void RemoveSelected(GameEntry g)
    {
        PreviewSlide s = CurrentSlide(g);
        if (s == null) return;
        if (s.Video) RemoveVideo(g);
        else if (!s.Missing) RemoveCover(g);
    }

    private static bool IsMainCover(GameEntry g, string path)
    {
        return g != null && String.Equals(path, g.CoverPath, StringComparison.OrdinalIgnoreCase);
    }

    private void StepSlide(int delta)
    {
        if (slides.Count < 2) return;
        ShowSlide((slideIndex + delta + slides.Count) % slides.Count);
    }

    private void ShowSlide(int index)
    {
        GameEntry g = selectedGame;
        StopPlayer();
        ClearSlideImage();
        slideIndex = index;
        PreviewSlide s = slides[index];
        slidePath = s.Path;
        string detail = "";

        if (s.Missing)
        {
            gPreview.Image = null;
            gPreview.Tag = L.F("Sem imagem: {0}", SlideLabel(s)) + "\n\n" + L.T("Clique aqui para adicionar");
            gPreview.Cursor = Cursors.Hand;
            detail = L.T("sem imagem");
            if (g != null && !g.HasVideo && IsMainCover(g, s.Path))
                gCaption.Text = L.T("Este jogo ainda não tem vídeo nem capa. Clique na prévia para adicionar a capa, ou use \"Buscar vídeo local\".");
            else
                gCaption.Text = L.T("Clique na prévia para escolher uma imagem. Ela é ajustada para o tamanho do menu do N64 (até 158x158).");
        }
        else if (s.Video)
        {
            string error = StartPlayer(s.Path);
            if (error == null)
            {
                SetState(gVideoState, true, L.T("Vídeo") + "  " + Math.Round(playing.Seconds) + " s");
                gCaption.Text = PlayingCaption(g);
                if (g != null && g.HasAudio && gSound.Checked) StartAudio(g);
                detail = Math.Round(playing.Seconds) + " s";
            }
            else
            {
                SetState(gVideoState, false, L.T("Vídeo com problema"));
                gVideoState.ForeColor = Theme.Error;
                gCaption.Text = error;
            }
            gPreview.Cursor = Cursors.Hand;
        }
        else
        {
            gPreview.Cursor = Cursors.Hand;
            Bitmap img = null;
            bool isCover = g != null && String.Equals(s.Path, g.CoverPath, StringComparison.OrdinalIgnoreCase);
            if (isCover && coverImage != null) img = coverImage;
            else
            {
                try { img = slideImage = N64Pixels.LoadImageCopy(s.Path); }
                catch (Exception) { img = null; }
            }
            gPreview.Image = img;
            gPreview.Tag = img == null ? L.T("Não foi possível abrir a imagem") : "";
            if (img != null) detail = img.Width + "x" + img.Height;
            if (isCover && g != null && !g.HasVideo)
                gCaption.Text = L.T("Este jogo ainda não tem vídeo. Mostrando a capa.") + " " + L.T("Clique na imagem para trocar por outra.");
            else
                gCaption.Text = L.T("Clique na imagem para trocar por outra.") + (slides.Count > 1 ? " " + L.T("Use < e > para ver o vídeo, a capa e as outras imagens.") : "");
        }

        string info = L.F("{0} de {1}", index + 1, slides.Count) + "  ·  " + SlideLabel(s);
        if (!s.Video) info += "  ·  " + Path.GetFileName(s.Path);
        if (detail.Length > 0) info += "  ·  " + detail;
        gSlideInfo.Text = info;
        UpdateSlideButtons();
        UpdateLibraryButtons();
        gPreview.Invalidate();
    }

    // Clique na prévia: no vídeo, pausa/continua; numa imagem, escolhe o arquivo (adiciona ou troca).
    private void PreviewClicked()
    {
        if (slideIndex >= 0 && slideIndex < slides.Count && !slides[slideIndex].Video && selectedGame == slideGame)
        {
            PickImageFor(selectedGame, slides[slideIndex].Path);
            return;
        }
        TogglePause();
    }

    private void PickImageFor(GameEntry g, string target)
    {
        if (!CanEdit(g)) return;
        string label = SlideLabel(new PreviewSlide { Path = target });
        using (OpenFileDialog d = new OpenFileDialog())
        {
            d.Title = label + " (" + Path.GetFileName(target) + ") - " + g.Name;
            d.Filter = Sc64.ImageFilter;
            string last = settings.Get("lib.coverdir", "");
            if (Directory.Exists(last)) d.InitialDirectory = last;
            if (d.ShowDialog(this) != DialogResult.OK) return;
            settings.Set("lib.coverdir", Path.GetDirectoryName(d.FileName));
            ApplyImage(g, d.FileName, target);
        }
    }

    private void ClearSlideImage()
    {
        if (slideImage == null) return;
        if (gPreview.Image == slideImage) gPreview.Image = null;
        slideImage.Dispose();
        slideImage = null;
    }

    private void UpdateSlideButtons()
    {
        if (gPrev == null) return;
        bool many = slides.Count > 1;
        gPrev.Enabled = many;
        gNext.Enabled = many;
    }
}
