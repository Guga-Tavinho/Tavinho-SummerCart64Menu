// Multi Tools SummerCart64 - telas "Meus jogos" e "Descanso de tela".
//
// Lê o cartão SD do mesmo jeito que o firmware: procura as ROMs, calcula a pasta
// menu\metadata de cada uma e mostra a capa (.png), o vídeo (.bmv) e o áudio
// (.wav64) que já existem. O .bmv e o .scimg são decodificados aqui mesmo para a
// prévia. As conversões usam os mesmos passos das outras telas (MainForm).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

// ---------------------------------------------------------------------------
// Pixels do N64 (RGBA5551 big-endian) -> Bitmap
// ---------------------------------------------------------------------------

internal static class N64Pixels
{
    private static readonly int[] Expand5 = BuildExpand();

    private static int[] BuildExpand()
    {
        int[] t = new int[32];
        for (int i = 0; i < 32; i++) t[i] = (i << 3) | (i >> 2);
        return t;
    }

    public static void Decode(byte[] src, int offset, int width, int height, Bitmap target)
    {
        int count = width * height;
        int[] px = new int[count];
        for (int i = 0, o = offset; i < count; i++, o += 2)
        {
            int v = (src[o] << 8) | src[o + 1];
            px[i] = unchecked((int)0xFF000000) |
                (Expand5[(v >> 11) & 31] << 16) |
                (Expand5[(v >> 6) & 31] << 8) |
                Expand5[(v >> 1) & 31];
        }
        BitmapData d = target.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
        try
        {
            if (d.Stride == width * 4)
            {
                Marshal.Copy(px, 0, d.Scan0, count);
            }
            else
            {
                for (int y = 0; y < height; y++)
                    Marshal.Copy(px, y * width, new IntPtr(d.Scan0.ToInt64() + (long)y * d.Stride), width);
            }
        }
        finally
        {
            target.UnlockBits(d);
        }
    }

    // Lê um .scimg (header "SCIM", largura/altura big-endian, pixels RGBA5551).
    public static Bitmap ReadScimg(string path)
    {
        byte[] data = File.ReadAllBytes(path);
        if (data.Length < 16 || data[0] != 'S' || data[1] != 'C' || data[2] != 'I' || data[3] != 'M')
            throw new Exception(L.T("Não é um arquivo .scimg válido."));
        int w = (data[4] << 8) | data[5];
        int h = (data[6] << 8) | data[7];
        if (w <= 0 || h <= 0 || w > 1024 || h > 1024 || data.Length < 16 + w * h * 2)
            throw new Exception(L.T("Arquivo .scimg incompleto."));
        Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppRgb);
        Decode(data, 16, w, h, b);
        return b;
    }

    // Carrega uma imagem sem deixar o arquivo preso (dá para apagar/substituir depois).
    public static Bitmap LoadImageCopy(string path)
    {
        byte[] bytes = File.ReadAllBytes(path);
        using (MemoryStream ms = new MemoryStream(bytes))
        using (Image img = Image.FromStream(ms))
        {
            return new Bitmap(img);
        }
    }

    // Reduz mantendo a proporção, centralizada num fundo.
    public static Bitmap Fit(Image src, int w, int h, Color back)
    {
        Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(b))
        {
            g.Clear(back);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            float s = Math.Min((float)w / src.Width, (float)h / src.Height);
            int dw = Math.Max(1, (int)Math.Round(src.Width * s));
            int dh = Math.Max(1, (int)Math.Round(src.Height * s));
            g.DrawImage(src, (w - dw) / 2, (h - dh) / 2, dw, dh);
        }
        return b;
    }

    public static Bitmap Placeholder(int w, int h, string text, Color back, Color fore)
    {
        Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(b))
        using (Font f = new Font("Segoe UI Semibold", Math.Max(7f, h / 6f), GraphicsUnit.Pixel))
        using (Brush br = new SolidBrush(fore))
        {
            g.Clear(back);
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            StringFormat sf = new StringFormat();
            sf.Alignment = StringAlignment.Center;
            sf.LineAlignment = StringAlignment.Center;
            g.DrawString(text, f, br, new RectangleF(0, 0, w, h), sf);
        }
        return b;
    }
}

// ---------------------------------------------------------------------------
// Vídeo .bmv do firmware: header de 16 bytes + quadros RGBA5551 big-endian
// "SC64VID\0", largura e altura (LE16), fps, flags, número de quadros (LE16)
// ---------------------------------------------------------------------------

internal sealed class BmvVideo : IDisposable
{
    public int Width;
    public int Height;
    public int Fps;
    public int FrameCount;
    private FileStream stream;
    private byte[] buffer;

    public static BmvVideo Open(string path)
    {
        FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16);
        try
        {
            byte[] h = new byte[16];
            if (ReadFull(fs, h, 16) < 16 || Encoding.ASCII.GetString(h, 0, 7) != "SC64VID" || h[7] != 0)
                throw new Exception(L.T("Não é um vídeo .bmv válido."));
            BmvVideo v = new BmvVideo();
            v.Width = h[8] | (h[9] << 8);
            v.Height = h[10] | (h[11] << 8);
            v.Fps = h[12] != 0 ? h[12] : 30;
            v.FrameCount = h[14] | (h[15] << 8);
            if (v.Width <= 0 || v.Height <= 0 || v.Width > 640 || v.Height > 480 || v.FrameCount <= 0)
                throw new Exception(L.T("Header do .bmv inválido."));
            long available = (fs.Length - 16) / (v.Width * v.Height * 2);
            if (available < v.FrameCount) v.FrameCount = (int)available;
            if (v.FrameCount <= 0) throw new Exception(L.T("O .bmv não tem quadros (arquivo incompleto)."));
            v.stream = fs;
            v.buffer = new byte[v.Width * v.Height * 2];
            return v;
        }
        catch
        {
            fs.Dispose();
            throw;
        }
    }

    public double Seconds { get { return (double)FrameCount / Fps; } }

    public IntPtr FileHandle { get { return stream.SafeFileHandle.DangerousGetHandle(); } }

    public void ReadFrame(int index, Bitmap target)
    {
        stream.Position = 16L + (long)index * buffer.Length;
        if (ReadFull(stream, buffer, buffer.Length) < buffer.Length) throw new EndOfStreamException();
        N64Pixels.Decode(buffer, 0, Width, Height, target);
    }

    public void Dispose()
    {
        if (stream != null) { stream.Dispose(); stream = null; }
    }

    private static int ReadFull(Stream s, byte[] b, int count)
    {
        int read = 0;
        while (read < count)
        {
            int n = s.Read(b, read, count - read);
            if (n <= 0) break;
            read += n;
        }
        return read;
    }
}

// ---------------------------------------------------------------------------
// Áudio .wav64 do firmware (libdragon, versão 6 do arquivo)
//
// Header de 28 bytes (big-endian): "WV64", versão, formato, canais, bits,
// frequência, amostras, loop, início dos dados, tamanho do estado. No formato
// VADPCM vem depois um header extra de 96 bytes (preditores, ordem, flags,
// tabelas Huffman) e o codebook. Cada quadro tem 9 bytes = 16 amostras; em
// estéreo os quadros alternam esquerdo/direito. Mesma lógica do decodificador
// de referência do libdragon (src/audio/wav64_vadpcm.c).
// ---------------------------------------------------------------------------

internal sealed class Wav64Pcm
{
    public int Rate;
    public int Channels;
    public short[] Samples;   // intercalado (L, R, L, R...)
    public double Seconds { get { return (double)Samples.Length / Channels / Rate; } }
}

internal static class Wav64Decoder
{
    private const int HeaderSize = 28;
    private const int VadpcmExtSize = 96;

    public static Wav64Pcm Decode(string path)
    {
        byte[] d = File.ReadAllBytes(path);
        if (d.Length < HeaderSize || d[0] != 'W' || d[1] != 'V' || d[2] != '6' || d[3] != '4')
            throw new Exception(L.T("não é um arquivo .wav64"));
        int version = d[4], format = d[5], channels = d[6], bits = d[7];
        if (version != 6) throw new Exception(L.F("versão {0} do .wav64 não suportada na prévia", version));
        int rate = Be32(d, 8);
        int len = Be32(d, 12);
        int start = Be32(d, 20);
        if (channels < 1 || channels > 2 || rate < 1000 || rate > 96000 || len <= 0 || len > 20000000 || start < HeaderSize || start > d.Length)
            throw new Exception(L.T("header do .wav64 inválido"));

        Wav64Pcm pcm = new Wav64Pcm();
        pcm.Rate = rate;
        pcm.Channels = channels;
        pcm.Samples = new short[(long)len * channels];
        if (format == 0) DecodeRaw(d, start, bits, pcm.Samples);
        else if (format == 1) DecodeVadpcm(d, start, channels, len, pcm.Samples);
        else throw new Exception(L.F("formato de áudio {0} não suportado na prévia", format));
        return pcm;
    }

    private static void DecodeRaw(byte[] d, int start, int bits, short[] output)
    {
        int step = bits == 8 ? 1 : 2;
        for (int i = 0; i < output.Length; i++)
        {
            int p = start + i * step;
            if (p + step > d.Length) break;
            output[i] = step == 1 ? (short)((sbyte)d[p] << 8) : (short)((d[p] << 8) | d[p + 1]);
        }
    }

    private static void DecodeVadpcm(byte[] d, int start, int channels, int len, short[] output)
    {
        int ext = HeaderSize;
        int npred = (sbyte)d[ext];
        int order = (sbyte)d[ext + 1];
        int flags = (d[ext + 2] << 8) | d[ext + 3];
        bool huffman = (flags & 1) != 0;
        if (npred < 1 || npred > 16 || order < 1 || order > 8) throw new Exception(L.T("codebook VADPCM inválido"));

        int cbStart = ext + VadpcmExtSize;
        int cbCount = Math.Max(0, (start - cbStart) / 2);
        short[] codebook = new short[Math.Max(cbCount, channels * 8 * 8 + npred * order * 8)];
        for (int i = 0; i < cbCount; i++) codebook[i] = (short)((d[cbStart + 2 * i] << 8) | d[cbStart + 2 * i + 1]);

        // Tabelas Huffman: o 1º nibble do quadro usa a tabela 0, o 2º a tabela 1, o resto a tabela 2.
        byte[][] tables = new byte[3][];
        if (huffman)
        {
            for (int t = 0; t < 3; t++)
            {
                tables[t] = new byte[256];
                int ctx = ext + 20 + t * 24;
                for (int j = 0; j < 16; j++)
                {
                    int bitLen = (d[ctx + j / 2] >> (4 * (~j & 1))) & 0xF;
                    if (bitLen == 0xF || bitLen > 8) continue;
                    int shift = 8 - bitLen;
                    int code = d[ctx + 8 + j] << shift;
                    byte value = (byte)((j << 4) | bitLen);
                    for (int k = 0; k < (1 << shift) && code + k < 256; k++) tables[t][code + k] = value;
                }
            }
        }

        int nframes = (len + 15) / 16;
        short[][] state = new short[channels][];
        for (int c = 0; c < channels; c++) state[c] = new short[8];
        byte[] frame = new byte[9];
        short[] decoded = new short[16];
        int[] acc = new int[8];
        int[] residuals = new int[8];
        long bitpos = 0;
        int rawPos = start;

        for (int f = 0; f < nframes; f++)
        {
            for (int c = 0; c < channels; c++)
            {
                if (huffman)
                {
                    for (int j = 0; j < 9; j++)
                    {
                        byte code1 = tables[j == 0 ? 0 : 2][Peek8(d, start, bitpos)];
                        bitpos += code1 & 0xF;
                        byte code2 = tables[j == 0 ? 1 : 2][Peek8(d, start, bitpos)];
                        bitpos += code2 & 0xF;
                        frame[j] = (byte)((code1 & 0xF0) | (code2 >> 4));
                    }
                }
                else
                {
                    for (int j = 0; j < 9; j++) frame[j] = rawPos + j < d.Length ? d[rawPos + j] : (byte)0;
                    rawPos += 9;
                }
                DecodeFrame(frame, codebook, c * 8 * 8, npred, order, state[c], decoded, acc, residuals);
                int baseSample = f * 16;
                for (int s = 0; s < 16 && baseSample + s < len; s++)
                    output[(baseSample + s) * channels + c] = decoded[s];
            }
        }
    }

    private static int Peek8(byte[] d, int start, long bitpos)
    {
        long p = start + (bitpos >> 3);
        int hi = p < d.Length ? d[p] : 0;
        int lo = p + 1 < d.Length ? d[p + 1] : 0;
        return (((hi << 8) | lo) >> (8 - (int)(bitpos & 7))) & 0xFF;
    }

    private static void DecodeFrame(byte[] fr, short[] cb, int cbase, int npred, int order, short[] state, short[] dest, int[] acc, int[] res)
    {
        int scaling = fr[0] >> 4;
        int index = fr[0] & 15;
        if (index >= npred) index = 0;
        int pbase = cbase + order * index * 8;
        for (int vector = 0; vector < 2; vector++)
        {
            for (int i = 0; i < 8; i++) acc[i] = 0;
            for (int k = 0; k < order; k++)
            {
                int sample = state[8 - order + k];
                for (int i = 0; i < 8; i++) acc[i] += sample * cb[pbase + k * 8 + i];
            }
            for (int i = 0; i < 4; i++)
            {
                int b = fr[1 + 4 * vector + i];
                res[2 * i] = Ext4(b >> 4);
                res[2 * i + 1] = Ext4(b & 15);
            }
            int v = pbase + (order - 1) * 8;
            for (int k = 0; k < 8; k++)
            {
                int residual = res[k] << scaling;
                acc[k] += residual << 11;
                for (int i = 0; i < 7 - k; i++) acc[k + 1 + i] += residual * cb[v + i];
            }
            for (int i = 0; i < 8; i++)
            {
                int s = acc[i] >> 11;
                if (s > 32767) s = 32767; else if (s < -32768) s = -32768;
                dest[8 * vector + i] = (short)s;
                state[i] = (short)s;
            }
        }
    }

    private static int Ext4(int x) { return x > 7 ? x - 16 : x; }

    private static int Be32(byte[] d, int o) { return (d[o] << 24) | (d[o + 1] << 16) | (d[o + 2] << 8) | d[o + 3]; }
}

// Toca o PCM decodificado a partir de um ponto (para acompanhar a prévia do vídeo).
internal sealed class PreviewAudio : IDisposable
{
    private readonly byte[] pcm;
    private readonly int rate;
    private readonly int channels;
    private System.Media.SoundPlayer player;
    private MemoryStream stream;

    public PreviewAudio(Wav64Pcm source)
    {
        rate = source.Rate;
        channels = source.Channels;
        pcm = new byte[source.Samples.Length * 2];
        Buffer.BlockCopy(source.Samples, 0, pcm, 0, pcm.Length);   // PCM do Windows é little-endian
    }

    public void PlayFrom(double seconds)
    {
        Stop();
        int block = channels * 2;
        long offset = (long)(Math.Max(0, seconds) * rate) * block;
        if (offset >= pcm.Length) return;
        int size = (int)(pcm.Length - offset);
        stream = new MemoryStream(44 + size);
        BinaryWriter w = new BinaryWriter(stream);
        w.Write(Encoding.ASCII.GetBytes("RIFF"));
        w.Write(36 + size);
        w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
        w.Write(16);
        w.Write((short)1);
        w.Write((short)channels);
        w.Write(rate);
        w.Write(rate * block);
        w.Write((short)block);
        w.Write((short)16);
        w.Write(Encoding.ASCII.GetBytes("data"));
        w.Write(size);
        w.Write(pcm, (int)offset, size);
        w.Flush();
        stream.Position = 0;
        player = new System.Media.SoundPlayer(stream);
        player.Play();
    }

    public void Stop()
    {
        if (player != null) { player.Stop(); player.Dispose(); player = null; }
        if (stream != null) { stream.Dispose(); stream = null; }
    }

    public void Dispose() { Stop(); }
}

// ---------------------------------------------------------------------------
// Jogos do cartão SD
// ---------------------------------------------------------------------------

internal sealed class GameEntry
{
    public string RomPath;
    public string RelativePath;
    public string Name;
    public string Error;
    public RomInfo Info;
    public string MediaDir;     // pasta que o firmware usa (ou onde a mídia será gravada)
    public bool HasCover;
    public bool HasVideo;
    public bool HasSmallVideo;  // boxart_front_small.bmv, a cópia 160x120 que a lista do firmware usa
    public bool HasAudio;
    public string MetaPath;    // metadata.ini que o firmware lê (pode ainda não existir)
    public bool MetaIsZip;      // o jogo usa um .meta (ZIP) ao lado da ROM
    public bool HasMeta;
    public int Thumb;

    public string Code { get { return Info != null ? Info.GameCode : "?"; } }
    public string CoverPath { get { return Path.Combine(MediaDir, GameLibrary.CoverName); } }
    public string VideoPath { get { return Path.Combine(MediaDir, GameLibrary.VideoName); } }
    public string SmallVideoPath { get { return Path.Combine(MediaDir, SmallVideo.Name); } }
    public string AudioPath { get { return Path.Combine(MediaDir, GameLibrary.AudioName); } }
}

internal static class GameLibrary
{
    public const string CoverName = "boxart_front.png";
    public const string VideoName = "boxart_front.bmv";
    public const string AudioName = "boxart_front.wav64";
    public const int CoverMax = 158;   // BOXART_WIDTH_MAX / BOXART_HEIGHT_MAX do firmware

    public static readonly string[] RomExtensions = { ".z64", ".n64", ".v64", ".rom" };
    public static readonly string[] VideoExtensions = { ".mp4", ".mkv", ".avi", ".mov", ".webm" };
    private static readonly string[] SkipDirs = { "menu", "System Volume Information", "$RECYCLE.BIN", "RECYCLER" };

    public static bool HasExtension(string path, string[] list)
    {
        return Array.IndexOf(list, Path.GetExtension(path).ToLowerInvariant()) >= 0;
    }

    public static List<GameEntry> Scan(string sdRoot)
    {
        List<GameEntry> result = new List<GameEntry>();
        Stack<KeyValuePair<string, int>> stack = new Stack<KeyValuePair<string, int>>();
        stack.Push(new KeyValuePair<string, int>(sdRoot, 0));
        while (stack.Count > 0)
        {
            KeyValuePair<string, int> cur = stack.Pop();
            string[] files, dirs;
            try
            {
                files = Directory.GetFiles(cur.Key);
                dirs = Directory.GetDirectories(cur.Key);
            }
            catch (Exception) { continue; }

            foreach (string f in files)
            {
                if (!HasExtension(f, RomExtensions)) continue;
                if (cur.Value == 0 && String.Equals(Path.GetFileName(f), "sc64menu.n64", StringComparison.OrdinalIgnoreCase)) continue;
                result.Add(Load(f, sdRoot));
            }
            if (cur.Value >= 8) continue;
            foreach (string d in dirs)
            {
                string name = Path.GetFileName(d);
                bool skip = name.StartsWith(".");
                foreach (string s in SkipDirs) if (String.Equals(name, s, StringComparison.OrdinalIgnoreCase)) skip = true;
                if (skip) continue;
                try
                {
                    FileAttributes a = File.GetAttributes(d);
                    if ((a & (FileAttributes.Hidden | FileAttributes.System)) != 0) continue;
                }
                catch (Exception) { continue; }
                stack.Push(new KeyValuePair<string, int>(d, cur.Value + 1));
            }
        }
        result.Sort(delegate(GameEntry a, GameEntry b) { return String.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase); });
        return result;
    }

    public static GameEntry Load(string romPath, string sdRoot)
    {
        GameEntry g = new GameEntry();
        g.RomPath = romPath;
        g.Name = Path.GetFileNameWithoutExtension(romPath);
        try { g.RelativePath = Sc64.GetRelativePath(sdRoot, romPath); } catch (Exception) { g.RelativePath = romPath; }
        try { g.Info = RomInfo.Read(romPath); }
        catch (Exception ex) { g.Error = ex.Message; }
        UpdateMedia(g, sdRoot);
        return g;
    }

    public static void UpdateMedia(GameEntry g, string sdRoot)
    {
        g.HasCover = g.HasVideo = g.HasSmallVideo = g.HasAudio = false;
        g.MediaDir = null;
        g.MetaPath = null;
        g.MetaIsZip = g.HasMeta = false;
        if (g.Info == null) return;
        g.MediaDir = FindMediaDir(g.Info, sdRoot);
        g.HasCover = File.Exists(g.CoverPath);
        g.HasVideo = File.Exists(g.VideoPath);
        g.HasSmallVideo = File.Exists(g.SmallVideoPath);
        g.HasAudio = File.Exists(g.AudioPath);
        try
        {
            bool zip;
            g.MetaPath = GameMeta.Locate(g.RomPath, g.Info, sdRoot, out zip);
            g.MetaIsZip = zip;
            g.HasMeta = g.MetaPath != null && File.Exists(g.MetaPath);
        }
        catch (Exception) { }
    }

    // Mesma ordem do firmware (boxart.c): metadata\A\B\C\D, metadata\A\B\C (sem
    // região), depois a pasta antiga menu\boxart. O firmware usa a primeira que
    // existir; se ela não tiver mídia, gravamos na pasta completa A\B\C\D.
    public static string FindMediaDir(RomInfo info, string sdRoot)
    {
        string full = info.MetadataDir(Path.Combine(sdRoot, @"menu\metadata"));
        if (info.IsHomebrew) return full;
        string oldFull = info.MetadataDir(Path.Combine(sdRoot, @"menu\boxart"));
        string[] order = { full, Path.GetDirectoryName(full), oldFull, Path.GetDirectoryName(oldFull) };
        foreach (string dir in order)
        {
            if (!Directory.Exists(dir)) continue;
            return HasAnyMedia(dir) ? dir : full;
        }
        return full;
    }

    private static bool HasAnyMedia(string dir)
    {
        return File.Exists(Path.Combine(dir, CoverName)) || File.Exists(Path.Combine(dir, VideoName)) || File.Exists(Path.Combine(dir, AudioName));
    }

    // "Mario Kart 64 (USA) [!]" -> "mariokart64": usado para ligar vídeos às ROMs pelo nome.
    public static string MatchKey(string name)
    {
        string s = Regex.Replace(name, @"\([^)]*\)|\[[^\]]*\]", " ").ToLowerInvariant().Normalize(NormalizationForm.FormD);
        StringBuilder sb = new StringBuilder();
        foreach (char c in s)
        {
            if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9')) sb.Append(c);
        }
        return sb.ToString();
    }
}

// ---------------------------------------------------------------------------
// Telas da janela principal
// ---------------------------------------------------------------------------

internal sealed partial class MainForm
{
    private static readonly Color ThumbBack = Color.FromArgb(36, 39, 46);

    private List<GameEntry> games = new List<GameEntry>();
    private GameEntry selectedGame;
    private volatile int scanGeneration;
    private bool scanning;
    private bool selectionPending;
    private System.Windows.Forms.Timer sdDebounce;
    private Action<bool> jobAfter;
    private volatile string releasedDir;   // pasta sendo gravada: a prévia não abre arquivos dela
    private IntPtr playNotify = IntPtr.Zero;   // aviso do Windows quando pedem para ejetar o cartão

    private Panel libraryView;
    private ListView gameList;
    private ImageList gameThumbs;
    private TextBox gameSearch;
    private ComboBox gameFilter;
    private Label gameSummary;
    private Label gameEmpty;
    private Button gameRemoveAllButton;
    private Button gameRescanButton;

    private Label gTitle, gSub, gRom, gFolder, gCaption, gCoverState, gVideoState, gAudioState;
    private PictureBox gPreview, gCover;
    private Button gApplyVideo, gRemove, gOpenFolder;
    private ContextMenuStrip gameMenu;
    private Bitmap coverImage;

    private BmvVideo playing;
    private Bitmap playFrame;
    private readonly Stopwatch playClock = new Stopwatch();
    private int playLast = -1;
    private System.Windows.Forms.Timer playTimer;
    private PreviewAudio previewAudio;
    private volatile int audioGeneration;
    private CheckBox gSound;

    private Panel screensaverView;
    private ListView shotList;
    private ImageList shotThumbs;
    private Label shotSummary, shotEmpty, shotName, shotInfo;
    private PictureBox shotPreview;
    private Button shotAdd, shotRemove, shotOpen, shotRefresh;
    private volatile int shotGeneration;
    private Bitmap shotImage;

    // ----- infraestrutura -------------------------------------------------------

    private Panel NewView(string id)
    {
        Panel p = new Panel();
        p.Dock = DockStyle.Fill;
        p.Visible = false;
        p.BackColor = Theme.PageBack;
        p.Padding = new Padding(20, 14, 20, 12);
        pages[id] = p;
        pageHost.Controls.Add(p);
        return p;
    }

    private void ScheduleSdRescan()
    {
        if (sdDebounce == null)
        {
            sdDebounce = new System.Windows.Forms.Timer();
            sdDebounce.Interval = 350;
            sdDebounce.Tick += delegate
            {
                sdDebounce.Stop();
                RescanGames();
                RescanScreensaver();
            };
        }
        sdDebounce.Stop();
        sdDebounce.Start();
    }

    private void OnViewShown(string id)
    {
        if (id == "firmware") UpdateFirmwarePage();
        if (id == "fundo") UpdateBackgroundPage();
        if (id != "jogos")
        {
            StopPlayer();
        }
        else if (selectedGame != null && playing == null)
        {
            ShowGame(selectedGame);
        }
    }

    private bool SdReady
    {
        get
        {
            try { return SdRoot.Length > 0 && Directory.Exists(SdRoot); }
            catch (Exception) { return false; }
        }
    }

    private bool Confirm(string text)
    {
        return MessageBox.Show(this, text, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
    }

    private static string NewTempDir()
    {
        string dir = Path.Combine(Path.GetTempPath(), "MultiToolsSC64_" + Guid.NewGuid().ToString("N").Substring(0, 10));
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static void TryDeleteDirectory(string dir)
    {
        try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch (Exception) { }
    }

    private static Label MakeLabel(Color color, Font font, Padding margin)
    {
        Label l = new Label();
        l.AutoSize = true;
        l.ForeColor = color;
        if (font != null) l.Font = font;
        l.Margin = margin;
        return l;
    }

    private static string[] DroppedFiles(DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return null;
        return e.Data.GetData(DataFormats.FileDrop) as string[];
    }

    // ----- Meus jogos: layout ------------------------------------------------------

    private void BuildLibraryPage()
    {
        libraryView = NewView("jogos");

        // Cabeçalho: título, resumo e ferramentas da lista
        TableLayoutPanel header = new TableLayoutPanel();
        header.Dock = DockStyle.Top;
        header.AutoSize = true;
        header.ColumnCount = 1;
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        header.Padding = new Padding(0, 0, 0, 10);

        // Título e resumo à esquerda; "Remover todos os vídeos" à direita, longe dos botões que aplicam.
        TableLayoutPanel titleBar = new TableLayoutPanel();
        titleBar.AutoSize = true;
        titleBar.Dock = DockStyle.Fill;
        titleBar.Margin = new Padding(0);
        titleBar.ColumnCount = 2;
        titleBar.RowCount = 1;
        titleBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        titleBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        FlowLayoutPanel titleRow = new FlowLayoutPanel();
        titleRow.AutoSize = true;
        titleRow.WrapContents = false;
        titleRow.Margin = new Padding(0);
        Label title = MakeLabel(Theme.Text, Theme.TitleFont, new Padding(0, 0, 12, 0));
        title.Text = L.T("Meus jogos");
        gameSummary = MakeLabel(Theme.Muted, null, new Padding(0, 9, 0, 0));
        titleRow.Controls.Add(title);
        titleRow.Controls.Add(gameSummary);
        titleBar.Controls.Add(titleRow, 0, 0);

        gameRemoveAllButton = Theme.SmallButton(L.T("Remover todos os vídeos..."));
        gameRemoveAllButton.Anchor = AnchorStyles.Right | AnchorStyles.Bottom;
        gameRemoveAllButton.Margin = new Padding(8, 0, 0, 0);
        gameRemoveAllButton.Click += delegate { RemoveAllVideos(); };
        titleBar.Controls.Add(gameRemoveAllButton, 1, 0);
        header.Controls.Add(titleBar);

        // Em janela estreita (ou em espanhol) os botões descem para uma segunda linha em vez de sumir.
        FlowLayoutPanel tools = new FlowLayoutPanel();
        tools.AutoSize = true;
        tools.WrapContents = true;
        tools.Dock = DockStyle.Fill;
        tools.Margin = new Padding(0, 6, 0, 0);

        tools.Controls.Add(BuildAllGamesCheck());

        gameSearch = new TextBox();
        gameSearch.Width = 220;
        gameSearch.Margin = new Padding(0, 3, 8, 0);
        Theme.SetCue(gameSearch, L.T("Buscar por nome ou código"));
        gameSearch.TextChanged += delegate { RefreshGameList(); };
        tools.Controls.Add(gameSearch);

        gameFilter = new ComboBox();
        gameFilter.DropDownStyle = ComboBoxStyle.DropDownList;
        gameFilter.Width = 160;
        gameFilter.Margin = new Padding(0, 3, 8, 0);
        gameFilter.Items.AddRange(new object[] { L.T("Todos os jogos"), L.T("Sem vídeo"), L.T("Com vídeo"), L.T("Sem capa"), L.T("Com capa") });
        gameFilter.SelectedIndex = 0;
        gameFilter.SelectedIndexChanged += delegate { RefreshGameList(); };
        tools.Controls.Add(gameFilter);

        gameRescanButton = Theme.SmallButton(L.T("Atualizar"));
        gameRescanButton.Margin = new Padding(0, 2, 8, 0);
        gameRescanButton.Click += delegate { RescanGames(); };
        tools.Controls.Add(gameRescanButton);

        gameOnlineButton = Theme.SmallButton(L.T("Buscar vídeos online"));
        gameOnlineButton.Margin = new Padding(0, 2, 0, 0);
        gameOnlineButton.Click += delegate { DownloadVideosForChecked(); };
        tools.Controls.Add(gameOnlineButton);
        header.Controls.Add(tools);

        // Lista de jogos
        gameThumbs = new ImageList();
        gameThumbs.ColorDepth = ColorDepth.Depth32Bit;
        gameThumbs.ImageSize = new Size(48, 36);   // menor que a miniatura (64x48): sobra espaço para a caixa de marcar

        gameList = new ListView();
        gameList.View = View.Details;
        gameList.FullRowSelect = true;
        gameList.HideSelection = false;
        gameList.MultiSelect = false;
        gameList.SmallImageList = gameThumbs;
        gameList.HeaderStyle = ColumnHeaderStyle.Nonclickable;
        gameList.Dock = DockStyle.Fill;
        gameList.BorderStyle = BorderStyle.FixedSingle;
        gameList.AllowDrop = true;
        gameList.Columns.Add(L.T("Jogo"), 240);
        gameList.Columns.Add(L.T("Código"), 62);
        gameList.Columns.Add(L.T("Capa"), 48, HorizontalAlignment.Center);
        gameList.Columns.Add(L.T("Vídeo"), 48, HorizontalAlignment.Center);
        gameList.Columns.Add(L.T("Áudio"), 48, HorizontalAlignment.Center);
        gameList.Columns.Add(L.T("Pasta da ROM"), 96);
        // Em inglês/espanhol alguns títulos são mais compridos: as colunas crescem até caber o título.
        for (int c = 1; c < gameList.Columns.Count; c++)
        {
            int need = TextRenderer.MeasureText(gameList.Columns[c].Text, gameList.Font).Width + 14;
            if (gameList.Columns[c].Width < need) gameList.Columns[c].Width = need;
        }
        gameList.Resize += delegate
        {
            int others = 0;
            for (int i = 1; i < gameList.Columns.Count; i++) others += gameList.Columns[i].Width;
            // Reserva a barra de rolagem vertical (com centenas de jogos ela sempre aparece).
            int w = gameList.Width - 4 - SystemInformation.VerticalScrollBarWidth - others;
            w = Math.Max(110, w);
            if (gameList.Columns[0].Width != w) gameList.Columns[0].Width = w;
        };
        gameList.SelectedIndexChanged += delegate
        {
            if (selectionPending) return;
            selectionPending = true;
            BeginInvoke((MethodInvoker)delegate { selectionPending = false; OnGameSelected(); });
        };
        gameList.ItemActivate += delegate
        {
            if (selectedGame != null && selectedGame.MediaDir != null && Directory.Exists(selectedGame.MediaDir))
                OpenInExplorer(selectedGame.MediaDir);
        };
        gameList.DragEnter += OnGameListDrag;
        gameList.DragOver += OnGameListDrag;
        gameList.DragDrop += delegate(object s, DragEventArgs e)
        {
            string[] files = DroppedFiles(e);
            ListViewItem item = ItemAt(e);
            if (files == null || files.Length == 0 || item == null) return;
            HandleDroppedFile((GameEntry)item.Tag, files[0]);
        };
        WireGameChecks();
        BuildGameMenu();
        gameList.ContextMenuStrip = gameMenu;

        gameEmpty = new Label();
        gameEmpty.Dock = DockStyle.Fill;
        gameEmpty.TextAlign = ContentAlignment.MiddleCenter;
        gameEmpty.BackColor = Color.White;
        gameEmpty.ForeColor = Theme.Muted;
        gameEmpty.BorderStyle = BorderStyle.FixedSingle;
        gameEmpty.Visible = false;

        Panel listHost = new Panel();
        listHost.Dock = DockStyle.Fill;
        listHost.Controls.Add(gameList);
        listHost.Controls.Add(gameEmpty);
        gameEmpty.BringToFront();

        Panel spacer = new Panel();
        spacer.Dock = DockStyle.Right;
        spacer.Width = 14;

        Panel details = BuildGameDetails();

        libraryView.Controls.Add(listHost);
        libraryView.Controls.Add(spacer);
        libraryView.Controls.Add(details);
        libraryView.Controls.Add(header);

        playTimer = new System.Windows.Forms.Timer();
        playTimer.Interval = 15;
        playTimer.Tick += delegate { PlayTick(); };

        ShowGame(null);
    }

    private Panel BuildGameDetails()
    {
        Panel details = new Panel();
        details.Dock = DockStyle.Right;
        details.Width = 444;
        details.BackColor = Color.White;
        details.Padding = new Padding(16, 14, 12, 12);
        details.AutoScroll = true;

        TableLayoutPanel d = new TableLayoutPanel();
        d.Dock = DockStyle.Top;
        d.AutoSize = true;
        d.ColumnCount = 1;
        details.Controls.Add(d);

        gTitle = MakeLabel(Theme.Text, new Font("Segoe UI Semibold", 13f), new Padding(0, 0, 0, 2));
        gTitle.MaximumSize = new Size(340, 0);
        d.Controls.Add(gTitle);
        gSub = MakeLabel(Theme.Muted, null, new Padding(0, 0, 0, 0));
        gSub.MaximumSize = new Size(340, 0);
        d.Controls.Add(gSub);
        gRom = MakeLabel(Theme.Muted, null, new Padding(0, 0, 0, 6));
        gRom.MaximumSize = new Size(340, 0);
        d.Controls.Add(gRom);

        gPreview = new PictureBox();
        gPreview.Size = new Size(320, 240);
        gPreview.BackColor = Color.Black;
        gPreview.SizeMode = PictureBoxSizeMode.Zoom;
        gPreview.Margin = new Padding(0, 0, 0, 4);
        gPreview.Paint += delegate(object s, PaintEventArgs e)
        {
            string text = gPreview.Tag as string;
            if (gPreview.Image != null || String.IsNullOrEmpty(text)) return;
            TextRenderer.DrawText(e.Graphics, text, Theme.BaseFont, gPreview.ClientRectangle, Color.FromArgb(150, 155, 165),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
        };
        gPreview.Click += delegate { PreviewClicked(); };
        d.Controls.Add(gPreview);

        gCaption = MakeLabel(Theme.Muted, null, new Padding(0, 0, 0, 8));
        gCaption.MaximumSize = new Size(340, 0);
        d.Controls.Add(gCaption);

        gSound = new CheckBox();
        gSound.Text = L.T("Tocar o som na prévia");
        gSound.AutoSize = true;
        gSound.Checked = settings.GetBool("lib.sound", true);
        gSound.ForeColor = Theme.Text;
        gSound.Margin = new Padding(0, 0, 0, 8);
        gSound.CheckedChanged += delegate
        {
            settings.Set("lib.sound", gSound.Checked ? "1" : "0");
            GameEntry g = selectedGame;
            if (gSound.Checked && playing != null && g != null && g.HasAudio) StartAudio(g);
            else StopAudio();
            if (playing != null && playClock.IsRunning) gCaption.Text = PlayingCaption(g);
        };
        d.Controls.Add(gSound);

        TableLayoutPanel coverRow = new TableLayoutPanel();
        coverRow.AutoSize = true;
        coverRow.ColumnCount = 2;
        coverRow.Margin = new Padding(0, 0, 0, 6);
        gCover = new PictureBox();
        gCover.Size = new Size(GameLibrary.CoverMax, 112);
        gCover.BackColor = Color.FromArgb(238, 240, 243);
        gCover.SizeMode = PictureBoxSizeMode.Zoom;
        gCover.Margin = new Padding(0, 0, 12, 0);
        gCover.Paint += delegate(object s, PaintEventArgs e)
        {
            if (gCover.Image != null) return;
            TextRenderer.DrawText(e.Graphics, L.T("sem capa"), Theme.BaseFont, gCover.ClientRectangle, Theme.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        };
        coverRow.Controls.Add(gCover, 0, 0);

        FlowLayoutPanel states = new FlowLayoutPanel();
        states.FlowDirection = FlowDirection.TopDown;
        states.AutoSize = true;
        states.WrapContents = false;
        states.Margin = new Padding(0, 4, 0, 0);
        gCoverState = MakeLabel(Theme.Muted, null, new Padding(0, 0, 0, 6));
        gVideoState = MakeLabel(Theme.Muted, null, new Padding(0, 0, 0, 6));
        gAudioState = MakeLabel(Theme.Muted, null, new Padding(0, 0, 0, 6));
        states.Controls.Add(gCoverState);
        states.Controls.Add(gVideoState);
        states.Controls.Add(gAudioState);
        coverRow.Controls.Add(states, 1, 0);
        d.Controls.Add(coverRow);

        gFolder = MakeLabel(Theme.Muted, null, new Padding(0, 0, 0, 10));
        gFolder.MaximumSize = new Size(340, 0);
        d.Controls.Add(gFolder);


        FlowLayoutPanel row1 = new FlowLayoutPanel();
        row1.AutoSize = true;
        row1.WrapContents = false;
        row1.Margin = new Padding(0, 8, 0, 10);
        gApplyVideo = Theme.PrimaryButton(L.T("Buscar vídeo local"));
        gApplyVideo.Margin = new Padding(0, 0, 6, 0);
        gApplyVideo.Padding = new Padding(10, 5, 10, 5);
        gApplyVideo.Click += delegate { PickVideoFor(selectedGame); };
        gOnlineVideo = Theme.PrimaryButton(L.T("Buscar vídeo online"));
        gOnlineVideo.Margin = new Padding(0, 0, 6, 0);
        gOnlineVideo.Padding = new Padding(10, 5, 10, 5);
        gOnlineVideo.Click += delegate { PickOnlineVideoFor(selectedGame); };
        row1.Controls.Add(gApplyVideo);
        row1.Controls.Add(gOnlineVideo);
        d.Controls.Add(row1);

        FlowLayoutPanel row2 = new FlowLayoutPanel();
        row2.AutoSize = true;
        row2.Margin = new Padding(0, 0, 0, 10);
        gRemove = Theme.SmallButton(L.T("Remover"));
        gRemove.Click += delegate { RemoveSelected(selectedGame); };
        gOpenFolder = Theme.SmallButton(L.T("Abrir pasta"));
        gOpenFolder.Click += delegate { if (selectedGame != null) OpenInExplorer(selectedGame.MediaDir); };
        row2.Controls.Add(gRemove);
        row2.Controls.Add(gOpenFolder);
        d.Controls.Add(row2);

        Label hint = MakeLabel(Theme.Muted, null, new Padding(0, 0, 0, 0));
        hint.MaximumSize = new Size(340, 0);
        hint.Text = L.T("Dica: arraste um vídeo ou uma imagem até o jogo na lista (ou até aqui), ou use \"Buscar vídeo online\" " +
            "para baixar do GitHub do projeto. A conversão (vídeo, áudio e tamanho da capa) é feita automaticamente.");
        d.Controls.Add(hint);

        // Ordem final: ações logo abaixo do nome, para não precisar rolar.
        Control previewRow = BuildPreviewRow();
        d.Controls.Clear();
        foreach (Control c in new Control[] { gTitle, gSub, row1, previewRow, gCaption, gSound, coverRow, row2, gFolder, gRom, hint })
            d.Controls.Add(c);

        WireDetailsDrop(details);
        return details;
    }

    private void WireDetailsDrop(Control c)
    {
        c.AllowDrop = true;
        c.DragEnter += delegate(object s, DragEventArgs e)
        {
            string[] files = DroppedFiles(e);
            e.Effect = files != null && files.Length > 0 && selectedGame != null && selectedGame.Info != null && IsMediaFile(files[0])
                ? DragDropEffects.Copy : DragDropEffects.None;
        };
        c.DragDrop += delegate(object s, DragEventArgs e)
        {
            string[] files = DroppedFiles(e);
            if (files != null && files.Length > 0 && selectedGame != null) HandleDroppedFile(selectedGame, files[0]);
        };
        foreach (Control child in c.Controls) WireDetailsDrop(child);
    }

    private void BuildGameMenu()
    {
        gameMenu = new ContextMenuStrip();
        ToolStripMenuItem video = new ToolStripMenuItem(L.T("Buscar vídeo local"), null, delegate { PickVideoFor(selectedGame); });
        ToolStripMenuItem online = new ToolStripMenuItem(L.T("Buscar vídeo online"), null, delegate { PickOnlineVideoFor(selectedGame); });
        ToolStripMenuItem rm = new ToolStripMenuItem(L.T("Remover"), null, delegate { RemoveSelected(selectedGame); });
        ToolStripMenuItem folder = new ToolStripMenuItem(L.T("Abrir pasta da mídia"), null, delegate { if (selectedGame != null) OpenInExplorer(selectedGame.MediaDir); });
        ToolStripMenuItem rom = new ToolStripMenuItem(L.T("Mostrar a ROM no Explorer"), null, delegate { if (selectedGame != null) OpenInExplorer(selectedGame.RomPath); });
        ToolStripMenuItem copy = new ToolStripMenuItem(L.T("Copiar caminho da pasta da mídia"), null, delegate
        {
            if (selectedGame != null && selectedGame.MediaDir != null) { Clipboard.SetText(selectedGame.MediaDir); SetStatus(L.T("Caminho copiado."), Theme.Success); }
        });
        ToolStripMenuItem meta = new ToolStripMenuItem(L.T("Editar metadados..."), null, delegate { EditMetaFor(selectedGame); });
        ToolStripMenuItem metaOnline = new ToolStripMenuItem(L.T("Buscar metadados online"), null, delegate
        {
            GameEntry g = selectedGame;
            EditMetaFor(g);
            if (metaGame == g) FetchOnlineMeta();
        });
        gameMenu.Items.AddRange(new ToolStripItem[] { video, online, meta, metaOnline, new ToolStripSeparator(), rm, new ToolStripSeparator(), folder, rom, copy });
        gameMenu.Opening += delegate(object s, System.ComponentModel.CancelEventArgs e)
        {
            Point p = gameList.PointToClient(Cursor.Position);
            ListViewItem item = gameList.GetItemAt(p.X, p.Y);
            if (item != null && !item.Selected) { item.Selected = true; item.Focused = true; OnGameSelected(); }
            GameEntry g = selectedGame;
            if (g == null) { e.Cancel = true; return; }
            bool ok = g.Info != null && !running;
            video.Enabled = online.Enabled = ok;
            meta.Enabled = g.Info != null;
            metaOnline.Enabled = g.Info != null && !g.MetaIsZip && g.MetaPath != null && OnlineMeta.ValidCode(g.Code);
            rm.Enabled = ok && CanRemoveSelected(g);
            rm.ToolTipText = RemoveTip(g);
            folder.Enabled = g.MediaDir != null && Directory.Exists(g.MediaDir);
            copy.Enabled = g.MediaDir != null;
        };
    }

    private ListViewItem ItemAt(DragEventArgs e)
    {
        Point p = gameList.PointToClient(new Point(e.X, e.Y));
        return gameList.GetItemAt(p.X, p.Y);
    }

    private void OnGameListDrag(object sender, DragEventArgs e)
    {
        string[] files = DroppedFiles(e);
        ListViewItem item = ItemAt(e);
        if (files == null || files.Length == 0 || item == null || !IsMediaFile(files[0]) || ((GameEntry)item.Tag).Info == null)
        {
            e.Effect = DragDropEffects.None;
            return;
        }
        e.Effect = DragDropEffects.Copy;
        if (!item.Selected) { item.Selected = true; item.Focused = true; }
    }

    private static bool IsMediaFile(string path)
    {
        return File.Exists(path) && (GameLibrary.HasExtension(path, GameLibrary.VideoExtensions) || Sc64.IsImage(path));
    }

    private void HandleDroppedFile(GameEntry g, string file)
    {
        if (GameLibrary.HasExtension(file, GameLibrary.VideoExtensions)) ApplyVideo(g, file);
        else if (Sc64.IsImage(file)) ApplyCover(g, file);
    }

    // ----- Meus jogos: dados ------------------------------------------------------

    private void RescanGames()
    {
        int gen = ++scanGeneration;
        string root = SdRoot;
        string keep = selectedGame != null ? selectedGame.RomPath : settings.Get("lib.selected", null);
        games = new List<GameEntry>();
        gameThumbs.Images.Clear();
        gameThumbs.Images.Add(N64Pixels.Placeholder(64, 48, "N64", ThumbBack, Color.FromArgb(110, 116, 128)));
        if (!SdReady)
        {
            scanning = false;
            RefreshGameList();
            RefreshMetaList();
            return;
        }
        scanning = true;
        RefreshGameList();
        RefreshMetaList();

        Thread t = new Thread(delegate()
        {
            List<GameEntry> found;
            try { found = GameLibrary.Scan(root); }
            catch (Exception) { found = new List<GameEntry>(); }
            try
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    if (gen != scanGeneration) return;
                    scanning = false;
                    games = found;
                    RefreshGameList();
                    RefreshMetaList();
                    if (keep != null) SelectGame(keep);
                    StartGameThumbs(gen, found);
                });
            }
            catch (Exception) { }
        });
        t.IsBackground = true;
        t.Start();
    }

    private void StartGameThumbs(int gen, List<GameEntry> list)
    {
        Thread t = new Thread(delegate()
        {
            foreach (GameEntry g in list)
            {
                if (gen != scanGeneration) return;
                Bitmap b = MakeGameThumb(g);
                if (b == null) continue;
                try
                {
                    BeginInvoke((MethodInvoker)delegate { if (gen == scanGeneration) SetGameThumb(g, b); });
                }
                catch (Exception) { return; }
            }
        });
        t.IsBackground = true;
        t.Priority = ThreadPriority.BelowNormal;
        t.Start();
    }

    private static Bitmap MakeGameThumb(GameEntry g)
    {
        if (g.Info == null) return null;
        Bitmap src = null;
        try
        {
            if (g.HasCover)
            {
                src = N64Pixels.LoadImageCopy(g.CoverPath);
            }
            else if (g.HasVideo)
            {
                using (BmvVideo v = BmvVideo.Open(g.VideoPath))
                {
                    src = new Bitmap(v.Width, v.Height, PixelFormat.Format32bppRgb);
                    v.ReadFrame(Math.Min(v.Fps * 2, v.FrameCount - 1), src);
                }
            }
        }
        catch (Exception)
        {
            if (src != null) src.Dispose();
            src = null;
        }
        if (src == null) return null;
        using (src) return N64Pixels.Fit(src, 64, 48, ThumbBack);
    }

    private void SetGameThumb(GameEntry g, Bitmap b)
    {
        if (b == null)
        {
            g.Thumb = 0;
        }
        else
        {
            gameThumbs.Images.Add(b);
            g.Thumb = gameThumbs.Images.Count - 1;
        }
        ListViewItem item = FindItem(g);
        if (item != null) item.ImageIndex = g.Thumb;
    }

    private ListViewItem FindItem(GameEntry g)
    {
        foreach (ListViewItem item in gameList.Items)
        {
            if (item.Tag == g) return item;
        }
        return null;
    }

    private bool PassesFilter(GameEntry g)
    {
        string q = gameSearch.Text.Trim();
        if (q.Length > 0 &&
            g.Name.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) < 0 &&
            g.Code.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 &&
            (g.Info == null || g.Info.Title.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0))
            return false;
        switch (gameFilter.SelectedIndex)
        {
            case 1: return !g.HasVideo;
            case 2: return g.HasVideo;
            case 3: return !g.HasCover;
            case 4: return g.HasCover;
        }
        return true;
    }

    private void RefreshGameList()
    {
        string keep = selectedGame != null ? selectedGame.RomPath : null;
        gameList.BeginUpdate();
        gameList.Items.Clear();
        foreach (GameEntry g in games)
        {
            if (!PassesFilter(g)) continue;
            ListViewItem item = new ListViewItem(g.Name);
            item.UseItemStyleForSubItems = false;
            item.Tag = g;
            item.ImageIndex = g.Thumb;
            for (int i = 0; i < 5; i++) item.SubItems.Add("");
            UpdateItem(item, g);
            checkSync = true;
            item.Checked = IsGameChecked(g);
            gameList.Items.Add(item);
            checkSync = false;
        }
        gameList.EndUpdate();
        if (keep != null) SelectGame(keep);

        int withVideo = 0, withCover = 0;
        foreach (GameEntry g in games)
        {
            if (g.HasVideo) withVideo++;
            if (g.HasCover) withCover++;
        }
        gameSummary.Text = scanning || games.Count == 0 ? "" :
            L.F(games.Count == 1 ? "{0} jogo no cartão  ·  {1} com vídeo  ·  {2} com capa" : "{0} jogos no cartão  ·  {1} com vídeo  ·  {2} com capa",
            games.Count, withVideo, withCover);

        string empty = null;
        if (!SdReady) empty = L.T("Escolha o cartão SD no topo da janela para ver os seus jogos.");
        else if (scanning) empty = L.T("Procurando jogos no cartão...");
        else if (games.Count == 0) empty = L.T("Nenhuma ROM (.z64, .n64, .v64) foi encontrada neste cartão.");
        else if (gameList.Items.Count == 0) empty = L.T("Nenhum jogo corresponde à busca ou ao filtro.");
        gameEmpty.Text = empty ?? "";
        gameEmpty.Visible = empty != null;
        if (selectedGame != null && FindItem(selectedGame) == null) ShowGame(null);
        UpdateLibraryButtons();
        UpdateCheckUi();
    }

    private void UpdateItem(ListViewItem item, GameEntry g)
    {
        item.Text = g.Name;
        item.ImageIndex = g.Thumb;
        item.SubItems[1].Text = g.Code;
        SetMark(item.SubItems[2], g.Info != null && g.HasCover);
        SetMark(item.SubItems[3], g.Info != null && g.HasVideo);
        SetMark(item.SubItems[4], g.Info != null && g.HasAudio);
        string folder = Path.GetDirectoryName(g.RelativePath);
        item.SubItems[5].Text = String.IsNullOrEmpty(folder) ? L.T("(raiz)") : folder;
        item.SubItems[5].ForeColor = Theme.Muted;
        item.SubItems[1].ForeColor = Theme.Muted;
        item.ForeColor = g.Info == null ? Theme.Muted : Theme.Text;
        item.ToolTipText = g.Error;
    }

    private static void SetMark(ListViewItem.ListViewSubItem sub, bool ok)
    {
        sub.Text = ok ? "✓" : "—";
        sub.ForeColor = ok ? Theme.Success : Color.FromArgb(185, 190, 198);
    }

    private void SelectGame(string romPath)
    {
        foreach (ListViewItem item in gameList.Items)
        {
            GameEntry g = (GameEntry)item.Tag;
            if (String.Equals(g.RomPath, romPath, StringComparison.OrdinalIgnoreCase))
            {
                item.Selected = true;
                item.Focused = true;
                item.EnsureVisible();
                return;
            }
        }
    }

    private void OnGameSelected()
    {
        GameEntry g = gameList.SelectedItems.Count > 0 ? (GameEntry)gameList.SelectedItems[0].Tag : null;
        if (g == selectedGame && (g == null || playing != null || !g.HasVideo)) { UpdateLibraryButtons(); return; }
        ShowGame(g);
        if (g != null) settings.Set("lib.selected", g.RomPath);
    }

    private void RefreshGame(GameEntry g)
    {
        if (g == null || !games.Contains(g)) return;
        try { GameLibrary.UpdateMedia(g, SdRoot); } catch (Exception) { }
        SetGameThumb(g, MakeGameThumb(g));
        ListViewItem item = FindItem(g);
        if (item != null) UpdateItem(item, g);
        if (g == selectedGame) ShowGame(g);
        UpdateMetaItemFor(g);
        int withVideo = 0, withCover = 0;
        foreach (GameEntry x in games) { if (x.HasVideo) withVideo++; if (x.HasCover) withCover++; }
        gameSummary.Text = L.F(games.Count == 1 ? "{0} jogo no cartão  ·  {1} com vídeo  ·  {2} com capa" : "{0} jogos no cartão  ·  {1} com vídeo  ·  {2} com capa",
            games.Count, withVideo, withCover);
    }

    // ----- Meus jogos: painel do jogo e prévia ------------------------------------

    private void ShowGame(GameEntry g)
    {
        StopPlayer();
        selectedGame = g;
        gPreview.Image = null;
        gPreview.Tag = "";
        gCover.Image = null;
        ClearSlideImage();
        if (coverImage != null) { coverImage.Dispose(); coverImage = null; }
        gPreview.Cursor = Cursors.Default;
        slides.Clear();
        gSlideInfo.Text = "";
        UpdateSlideButtons();

        if (g == null)
        {
            gTitle.Text = L.T("Nenhum jogo selecionado");
            gSub.Text = L.T("Escolha um jogo na lista para ver a capa e o vídeo.");
            gSub.ForeColor = Theme.Muted;
            gRom.Text = gFolder.Text = gCaption.Text = "";
            gCoverState.Text = gVideoState.Text = gAudioState.Text = "";
            gPreview.Tag = "";
            gPreview.Invalidate();
            UpdateLibraryButtons();
            return;
        }

        gTitle.Text = g.Name;
        gRom.Text = "ROM: " + g.RelativePath;
        if (g.Info == null)
        {
            gSub.Text = L.T("Não foi possível ler esta ROM: ") + g.Error;
            gSub.ForeColor = Theme.Error;
            gFolder.Text = gCaption.Text = "";
            gCoverState.Text = gVideoState.Text = gAudioState.Text = "";
            gPreview.Tag = L.T("ROM ilegível");
            gPreview.Invalidate();
            UpdateLibraryButtons();
            return;
        }

        string header = g.Info.Title.Length > 0 ? g.Info.Title : L.T("sem título no header");
        gSub.Text = L.F("Código {0}", g.Info.GameCode) + "  ·  " + header + (g.Info.IsHomebrew ? "  ·  homebrew" : "");
        gSub.ForeColor = Theme.Muted;
        string rel = g.MediaDir;
        try { rel = Sc64.GetRelativePath(SdRoot, g.MediaDir); } catch (Exception) { }
        gFolder.Text = L.T("Pasta no cartão: ") + rel + (Directory.Exists(g.MediaDir) ? "" : L.T("  (será criada)"));

        if (g.HasCover)
        {
            try
            {
                coverImage = N64Pixels.LoadImageCopy(g.CoverPath);
                gCover.Image = coverImage;
                SetState(gCoverState, true, L.T("Capa") + "  " + coverImage.Width + "x" + coverImage.Height);
            }
            catch (Exception)
            {
                SetState(gCoverState, false, L.T("Capa inválida (não abre)"));
                gCoverState.ForeColor = Theme.Error;
            }
        }
        else
        {
            SetState(gCoverState, false, L.T("Sem capa"));
        }
        SetState(gAudioState, g.HasAudio, g.HasAudio ? L.T("Áudio") : L.T("Sem áudio"));

        if (g.HasVideo) SetState(gVideoState, true, L.T("Vídeo"));
        else SetState(gVideoState, false, L.T("Sem vídeo"));
        ShowSlides(g);
        if (slides.Count == 0)
        {
            gPreview.Tag = L.T("Sem vídeo");
            gCaption.Text = L.T("Este jogo ainda não tem vídeo nem capa. Use \"Buscar vídeo local\" ou arraste um vídeo para cá.");
        }
        gPreview.Invalidate();
        UpdateLibraryButtons();
    }

    private static void SetState(Label l, bool ok, string text)
    {
        l.Text = (ok ? "✓  " : "—  ") + text;
        l.ForeColor = ok ? Theme.Success : Theme.Muted;
    }

    private void UpdateLibraryButtons()
    {
        if (gApplyVideo == null) return;
        GameEntry g = selectedGame;
        bool ok = g != null && g.Info != null && !running && SdReady;
        gApplyVideo.Enabled = ok;
        gOnlineVideo.Enabled = ok;
        gRemove.Enabled = ok && CanRemoveSelected(g);
        linkTips.SetToolTip(gRemove, RemoveTip(g));
        gOpenFolder.Enabled = g != null && g.MediaDir != null && Directory.Exists(g.MediaDir);
        UpdateOnlineButton();
        gameRemoveAllButton.Enabled = !running && SdReady && GamesWithVideo().Count > 0;
        gameRescanButton.Enabled = !running;
    }

    // Retorna null se abriu, ou a mensagem de erro.
    private string StartPlayer(string path)
    {
        StopPlayer();
        string locked = releasedDir;
        if (locked != null && path.StartsWith(locked, StringComparison.OrdinalIgnoreCase))
        {
            gPreview.Tag = L.T("Gravando no cartão...");
            return L.T("A mídia deste jogo está sendo gravada agora.");
        }
        try
        {
            playing = BmvVideo.Open(path);
            playFrame = new Bitmap(playing.Width, playing.Height, PixelFormat.Format32bppRgb);
            playing.ReadFrame(0, playFrame);
        }
        catch (Exception ex)
        {
            StopPlayer();
            gPreview.Tag = L.T("Não foi possível abrir o vídeo");
            return L.T("Não foi possível ler o boxart_front.bmv: ") + ex.Message;
        }
        playLast = 0;
        gPreview.Tag = "";
        gPreview.Image = playFrame;
        playClock.Reset();
        playClock.Start();
        playTimer.Start();
        WatchEject();
        return null;
    }

    // ----- Ejetar o cartão com a prévia tocando ------------------------------------
    // A prévia mantém o .bmv aberto. Pedimos ao Windows para avisar quando alguém mandar
    // ejetar o cartão: aí a prévia fecha o arquivo e a remoção segura funciona.

    private const int WM_DEVICECHANGE = 0x0219;
    private const int DBT_DEVICEQUERYREMOVE = 0x8001;
    private const int DBT_DEVICEREMOVECOMPLETE = 0x8004;
    private const int DBT_DEVTYP_HANDLE = 6;

    [StructLayout(LayoutKind.Sequential)]
    private struct DEV_BROADCAST_HANDLE
    {
        public int dbch_size;
        public int dbch_devicetype;
        public int dbch_reserved;
        public IntPtr dbch_handle;
        public IntPtr dbch_hdevnotify;
        public Guid dbch_eventguid;
        public int dbch_nameoffset;
        public byte dbch_data;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DEV_BROADCAST_HDR
    {
        public int dbch_size;
        public int dbch_devicetype;
        public int dbch_reserved;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr RegisterDeviceNotification(IntPtr recipient, ref DEV_BROADCAST_HANDLE filter, int flags);

    [DllImport("user32.dll")]
    private static extern bool UnregisterDeviceNotification(IntPtr handle);

    private void WatchEject()
    {
        UnwatchEject();
        if (playing == null || !IsHandleCreated) return;
        try
        {
            DEV_BROADCAST_HANDLE f = new DEV_BROADCAST_HANDLE();
            f.dbch_size = Marshal.SizeOf(typeof(DEV_BROADCAST_HANDLE));
            f.dbch_devicetype = DBT_DEVTYP_HANDLE;
            f.dbch_handle = playing.FileHandle;
            playNotify = RegisterDeviceNotification(Handle, ref f, 0);
        }
        catch (Exception) { playNotify = IntPtr.Zero; }
    }

    private void UnwatchEject()
    {
        if (playNotify == IntPtr.Zero) return;
        try { UnregisterDeviceNotification(playNotify); } catch (Exception) { }
        playNotify = IntPtr.Zero;
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_DEVICECHANGE && m.LParam != IntPtr.Zero)
        {
            int ev = m.WParam.ToInt32();
            if (ev == DBT_DEVICEQUERYREMOVE || ev == DBT_DEVICEREMOVECOMPLETE)
            {
                DEV_BROADCAST_HDR hdr = (DEV_BROADCAST_HDR)Marshal.PtrToStructure(m.LParam, typeof(DEV_BROADCAST_HDR));
                if (hdr.dbch_devicetype == DBT_DEVTYP_HANDLE && playing != null)
                {
                    StopPlayer();
                    gPreview.Image = null;
                    gPreview.Tag = L.T("Cartão sendo ejetado");
                    gCaption.Text = L.T("A prévia parou para o Windows poder ejetar o cartão.");
                    gPreview.Invalidate();
                    m.Result = new IntPtr(1);
                    return;
                }
            }
        }
        base.WndProc(ref m);
    }

    private string PlayingCaption(GameEntry g)
    {
        if (g == null || !g.HasAudio) return L.T("Prévia como aparece no N64. Este jogo não tem áudio. Clique para pausar.");
        return gSound.Checked
            ? L.T("Prévia como aparece no N64, com som. Clique para pausar.")
            : L.T("Prévia como aparece no N64 (som desligado). Clique para pausar.");
    }

    // Posição atual da prévia, em segundos (o vídeo repete).
    private double VideoSeconds()
    {
        if (playing == null) return 0;
        double length = (double)playing.FrameCount / playing.Fps;
        return (playClock.ElapsedMilliseconds / 1000.0) % length;
    }

    // Decodifica o .wav64 em segundo plano e toca junto com o vídeo.
    private void StartAudio(GameEntry g)
    {
        StopAudio();
        string path = g.AudioPath;
        string locked = releasedDir;
        if (locked != null && path.StartsWith(locked, StringComparison.OrdinalIgnoreCase)) return;
        int gen = audioGeneration;
        Thread t = new Thread(delegate()
        {
            Wav64Pcm pcm = null;
            string error = null;
            try { pcm = Wav64Decoder.Decode(path); }
            catch (Exception ex) { error = ex.Message; }
            try
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    if (gen != audioGeneration || playing == null || selectedGame != g) return;
                    if (pcm == null)
                    {
                        gCaption.Text = L.F("Prévia sem som: não deu para ler o áudio ({0}).", error);
                        return;
                    }
                    previewAudio = new PreviewAudio(pcm);
                    if (playClock.IsRunning) previewAudio.PlayFrom(VideoSeconds());
                });
            }
            catch (Exception) { }
        });
        t.IsBackground = true;
        t.Start();
    }

    private void StopAudio()
    {
        audioGeneration++;
        if (previewAudio != null) { previewAudio.Dispose(); previewAudio = null; }
    }

    private void PlayTick()
    {
        if (playing == null) return;
        int frame = (int)((playClock.ElapsedMilliseconds * playing.Fps / 1000) % playing.FrameCount);
        if (frame == playLast) return;
        // O vídeo voltou ao começo: recomeça o som junto.
        if (frame < playLast && previewAudio != null) previewAudio.PlayFrom(0);
        try
        {
            playing.ReadFrame(frame, playFrame);
            playLast = frame;
            gPreview.Invalidate();
        }
        catch (Exception)
        {
            StopPlayer();
        }
    }

    private void TogglePause()
    {
        if (playing == null) return;
        if (playClock.IsRunning)
        {
            playClock.Stop();
            playTimer.Stop();
            if (previewAudio != null) previewAudio.Stop();
            gCaption.Text = L.T("Pausado. Clique no vídeo para continuar.");
        }
        else
        {
            playClock.Start();
            playTimer.Start();
            if (previewAudio != null) previewAudio.PlayFrom(VideoSeconds());
            gCaption.Text = PlayingCaption(selectedGame);
        }
    }

    private void StopPlayer()
    {
        UnwatchEject();
        StopAudio();
        if (playTimer != null) playTimer.Stop();
        playClock.Reset();
        if (playing != null) { playing.Dispose(); playing = null; }
        if (playFrame != null)
        {
            if (gPreview != null && gPreview.Image == playFrame) gPreview.Image = null;
            playFrame.Dispose();
            playFrame = null;
        }
    }

    // Fecha qualquer arquivo aberto pela prévia dentro de "dir" antes de gravar/apagar.
    private void ReleaseMedia(string dir)
    {
        releasedDir = dir;
        if (playing != null && selectedGame != null && String.Equals(selectedGame.MediaDir, dir, StringComparison.OrdinalIgnoreCase))
        {
            StopPlayer();
            gPreview.Tag = L.T("Gravando no cartão...");
            gPreview.Invalidate();
        }
    }

    // ----- Meus jogos: ações ------------------------------------------------------

    private bool CanEdit(GameEntry g)
    {
        if (g == null || g.Info == null) return false;
        if (running) { Warn(L.T("Espere a tarefa atual terminar (ou cancele-a)."), null); return false; }
        if (!SdReady) { Warn(L.T("O cartão SD não está acessível. Confira o cartão no topo da janela."), sdCombo); return false; }
        return true;
    }

    private void PickVideoFor(GameEntry g)
    {
        if (!CanEdit(g)) return;
        using (OpenFileDialog d = new OpenFileDialog())
        {
            d.Title = L.F("Vídeo para {0}", g.Name);
            d.Filter = Sc64.VideoFilter;
            string last = settings.Get("lib.videodir", "");
            if (Directory.Exists(last)) d.InitialDirectory = last;
            if (d.ShowDialog(this) != DialogResult.OK) return;
            settings.Set("lib.videodir", Path.GetDirectoryName(d.FileName));
            ApplyVideo(g, d.FileName);
        }
    }

    private void ApplyVideo(GameEntry g, string video)
    {
        if (!CanEdit(g)) return;
        if (g.HasVideo && !Confirm(L.F("\"{0}\" já tem vídeo. Substituir pelo novo?", g.Name))) return;
        string dir = g.MediaDir;
        string tmp = NewTempDir();
        RunJob(L.F("Aplicando vídeo em {0}", g.Name), dir, Single(Step.InProcess(L.T("Vídeo: ") + OnlineCatalog.SourceName(video), delegate(JobContext ctx)
        {
            ctx.Prefix = g.Name + "  ·  ";
            PutVideo(ctx, video, dir, tmp);
        })), delegate(bool ok)
        {
            TryDeleteDirectory(tmp);
            releasedDir = null;
            RefreshGame(g);
        });
    }

    // Roda na thread da tarefa: gera boxart_front.bmv e boxart_front.wav64 na pasta temporária.
    // Se o vídeo não tiver áudio (ou o áudio falhar), segue só com o vídeo.
    // Partes da barra de um vídeo: converter o vídeo, o áudio e gravar no cartão (o .bmv tem ~138 MB).
    private const double SmallFrom = 0.36;
    private const double AudioFrom = 0.40;
    private const double CopyFrom = 0.48;

    private void ConvertVideoInto(JobContext ctx, string video, string tmp)
    {
        ctx.Log(L.T("  Vídeo: 320x240, 30 fps, até 30 s..."));
        string bmv = Path.Combine(tmp, GameLibrary.VideoName);
        ConvertBmv(ctx, video, bmv, 0.0, SmallFrom);
        ctx.ThrowIfCancelled();
        ctx.Log(L.T("  Vídeo da lista: 160x120..."));
        ctx.Report(L.T("Criando o vídeo da lista..."), SmallFrom);
        SmallVideo.Make(bmv, Path.Combine(tmp, SmallVideo.Name),
            delegate(double p) { ctx.Report(L.T("Criando o vídeo da lista..."), SmallFrom + (AudioFrom - SmallFrom) * p); },
            delegate { return ctx.Cancelled; });
        ctx.ThrowIfCancelled();
        ctx.Log(L.T("  Áudio: 32000 Hz, estéreo..."));
        ctx.Report(L.T("Convertendo o áudio..."), AudioFrom);
        string wav = Path.Combine(tmp, GameLibrary.AudioName);
        try
        {
            RunProcess(AudioStep(video, wav));
            ctx.Report(L.T("Convertendo o áudio..."), CopyFrom);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            if (ctx.Cancelled) throw new OperationCanceledException();
            try { if (File.Exists(wav)) File.Delete(wav); } catch (Exception) { }
            ctx.Log(L.F("  Aviso: não foi possível tirar o áudio deste vídeo ({0}). O vídeo vai sem som.", ex.Message.Split('\n')[0].Trim()));
        }
    }

    private static readonly Regex DurationLine = new Regex(@"Duration:\s*(\d+):(\d+):(\d+(?:\.\d+)?)");

    // Converte o vídeo para .bmv (mesmo resultado do video_to_bmv.py: 320x240, 30 fps, até 900
    // quadros, RGBA5551 big-endian, repetindo). O ffmpeg entrega os quadros em RGB e a conversão
    // é feita aqui, quadro a quadro, para mostrar o andamento entre "from" e "to".
    private void ConvertBmv(JobContext ctx, string input, string output, double from, double to)
    {
        int w = Sc64.VideoWidth, h = Sc64.VideoHeight, fps = Sc64.Fps, max = Sc64.MaxFrames;
        string filter = "fps=" + fps + ",scale=" + w + ":" + h + ":force_original_aspect_ratio=decrease," +
            "pad=" + w + ":" + h + ":(ow-iw)/2:(oh-ih)/2";
        ProcessStartInfo psi = new ProcessStartInfo();
        psi.FileName = Sc64.Ffmpeg;
        psi.Arguments = "-hide_banner -nostdin -nostats -i " + Sc64.Q(input) + " -vf " + Sc64.Q(filter) +
            " -frames:v " + max + " -pix_fmt rgb24 -f rawvideo -";
        psi.WorkingDirectory = Sc64.WorkDir;
        psi.UseShellExecute = false;
        psi.CreateNoWindow = true;
        psi.RedirectStandardOutput = true;
        psi.RedirectStandardError = true;
        psi.StandardErrorEncoding = Encoding.UTF8;

        Sc64.EnsureParentDirectory(output);
        ctx.Report(L.T("Convertendo o vídeo..."), from);
        Process process;
        try { process = Process.Start(psi); }
        catch (System.ComponentModel.Win32Exception)
        {
            throw new Exception(L.T("Não foi possível iniciar o ffmpeg. Verifique se a pasta tools\\bin está completa."));
        }

        bool ok = false;
        using (process)
        {
            lock (processLock) currentProcess = process;
            double[] duration = new double[1];
            List<string> errors = new List<string>();
            Thread errThread = new Thread(delegate()
            {
                string line;
                try
                {
                while ((line = process.StandardError.ReadLine()) != null)
                {
                    Match m = DurationLine.Match(line);
                    if (m.Success && duration[0] == 0)
                    {
                        duration[0] = Int32.Parse(m.Groups[1].Value) * 3600 + Int32.Parse(m.Groups[2].Value) * 60 +
                            Double.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture);
                    }
                    lock (errors) { errors.Add(line.Trim()); if (errors.Count > 6) errors.RemoveAt(0); }
                }
                }
                catch (Exception) { }
            });
            errThread.IsBackground = true;
            errThread.Start();
            try
            {
                int frames = 0;
                using (FileStream fs = new FileStream(output, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20))
                {
                    byte[] header = new byte[16];
                    Encoding.ASCII.GetBytes("SC64VID").CopyTo(header, 0);
                    header[8] = (byte)w; header[9] = (byte)(w >> 8);
                    header[10] = (byte)h; header[11] = (byte)(h >> 8);
                    header[12] = (byte)fps;
                    header[13] = 1;   // repetir
                    fs.Write(header, 0, 16);

                    byte[] rgb = new byte[w * h * 3];
                    byte[] px = new byte[w * h * 2];
                    Stream src = process.StandardOutput.BaseStream;
                    while (frames < max)
                    {
                        int got = 0;
                        while (got < rgb.Length)
                        {
                            int n = src.Read(rgb, got, rgb.Length - got);
                            if (n <= 0) break;
                            got += n;
                        }
                        if (got == 0) break;
                        if (got != rgb.Length)
                        {
                            if (cancelRequested) break;
                            throw new Exception(L.T("O ffmpeg entregou um quadro incompleto."));
                        }
                        for (int i = 0, o = 0; i < rgb.Length; i += 3, o += 2)
                        {
                            int pixel = ((rgb[i] >> 3) << 11) | ((rgb[i + 1] >> 3) << 6) | ((rgb[i + 2] >> 3) << 1) | 1;
                            px[o] = (byte)(pixel >> 8);
                            px[o + 1] = (byte)pixel;
                        }
                        fs.Write(px, 0, px.Length);
                        frames++;
                        int expected = duration[0] > 0 ? (int)Math.Min(max, Math.Max(1, Math.Round(duration[0] * fps))) : max;
                        double done = Math.Min(1.0, (double)frames / expected);
                        ctx.Report(L.F("Convertendo o vídeo...  {0} de {1} s", Math.Min(frames, expected) / fps, expected / fps),
                            from + (to - from) * done);
                    }
                    src.CopyTo(Stream.Null);
                    process.WaitForExit();
                    errThread.Join(3000);

                    if (cancelRequested) throw new OperationCanceledException();
                    if (process.ExitCode != 0)
                    {
                        string last;
                        lock (errors) last = errors.Count > 0 ? errors[errors.Count - 1] : "";
                        throw new Exception(L.T("O ffmpeg não conseguiu ler este vídeo.") + (last.Length > 0 ? "\n\n" + last : ""));
                    }
                    if (frames == 0) throw new Exception(L.T("O vídeo não tem nenhum quadro."));

                    fs.Position = 14;
                    fs.WriteByte((byte)frames);
                    fs.WriteByte((byte)(frames >> 8));
                }
                ctx.Log(L.F("  {0} quadros ({1} s).", frames, frames / fps));
                ctx.Report(L.T("Convertendo o vídeo..."), to);
                ok = true;
            }
            finally
            {
                lock (processLock) currentProcess = null;
                if (!ok)
                {
                    try { if (!process.HasExited) process.Kill(); } catch (Exception) { }
                    try { if (File.Exists(output)) File.Delete(output); } catch (Exception) { }
                }
            }
        }
    }

    private void ApplyCover(GameEntry g, string image)
    {
        if (g == null || g.MediaDir == null) return;
        ApplyImage(g, image, g.CoverPath);
    }

    // Grava uma imagem do jogo (boxart_front.png, boxart_back.png, gamepak_front.png...) no
    // tamanho que o menu do N64 lê (até 158x158, sem distorcer).
    private void ApplyImage(GameEntry g, string image, string target)
    {
        if (!CanEdit(g)) return;
        bool cover = String.Equals(target, g.CoverPath, StringComparison.OrdinalIgnoreCase);
        string name = Path.GetFileName(target);
        if (cover && g.HasCover && !Confirm(L.F("\"{0}\" já tem capa. Substituir pela nova?", g.Name))) return;
        if (!cover && File.Exists(target) && !Confirm(L.F("\"{0}\" já tem a imagem {1}. Substituir pela nova?", g.Name, name))) return;
        string dir = g.MediaDir;
        string tmp = NewTempDir();
        string png = Path.Combine(tmp, name);
        string args = "-nostdin -y -loglevel error -i " + Sc64.Q(image) +
            " -vf " + Sc64.Q("scale=" + GameLibrary.CoverMax + ":" + GameLibrary.CoverMax + ":force_original_aspect_ratio=decrease") +
            " -frames:v 1 -pix_fmt rgb24 " + Sc64.Q(png);
        string stepName = (cover ? L.T("Capa") : L.T("Imagem")) + " → " + name;
        Step resize = Step.Process(stepName, Sc64.Ffmpeg, args, true);
        List<Step> steps = Single(Step.InProcess(stepName, delegate(JobContext ctx)
        {
            ctx.Prefix = g.Name + "  ·  ";
            ctx.Report(cover ? L.T("Ajustando o tamanho da capa...") : L.T("Ajustando o tamanho da imagem..."), 0.05);
            RunProcess(resize);
            CopyIntoGame(ctx, dir, tmp, false, 0.5, 1.0);
        }));
        RunJob(cover ? L.F("Aplicando capa em {0}", g.Name) : L.F("Aplicando a imagem {0} em {1}", name, g.Name), dir, steps, delegate(bool ok)
        {
            TryDeleteDirectory(tmp);
            releasedDir = null;
            RefreshGame(g);
        });
    }

    // Roda na thread da tarefa: copia o que foi convertido na pasta temporária para o cartão.
    // video = true: o áudio antigo que não foi substituído é apagado (era do vídeo anterior).
    // Cada arquivo é gravado como ".part" e só troca o antigo no fim: se cancelar ou faltar espaço,
    // o que já estava no cartão continua inteiro.
    private void CopyIntoGame(JobContext ctx, string dir, string tmp, bool video, double from, double to)
    {
        ctx.ThrowIfCancelled();
        Invoke((MethodInvoker)delegate { ReleaseMedia(dir); });
        Directory.CreateDirectory(dir);
        string[] files = Directory.GetFiles(tmp);
        long total = 0, copied = 0;
        foreach (string f in files) total += new FileInfo(f).Length;
        string totalText = FormatMb(total);
        byte[] buffer = new byte[1 << 20];
        foreach (string f in files)
        {
            string dst = Path.Combine(dir, Path.GetFileName(f));
            string part = dst + ".part";
            bool ok = false;
            try
            {
                using (FileStream input = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16))
                using (FileStream outp = new FileStream(part, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16))
                {
                    int n;
                    while ((n = input.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        ctx.ThrowIfCancelled();
                        outp.Write(buffer, 0, n);
                        copied += n;
                        ctx.Report(L.F("Gravando no cartão...  {0} de {1}", FormatMb(copied), totalText),
                            from + (to - from) * (total > 0 ? (double)copied / total : 1));
                    }
                    outp.Flush(true);
                }
                if (File.Exists(dst)) File.Delete(dst);
                File.Move(part, dst);
                ok = true;
            }
            finally
            {
                if (!ok) { try { if (File.Exists(part)) File.Delete(part); } catch (Exception) { } }
            }
            ctx.Log(L.T("  Copiado: ") + dst);
        }
        ctx.Report(L.T("Gravando no cartão..."), to);
        if (video)
        {
            foreach (string name in new string[] { GameLibrary.AudioName, SmallVideo.Name })
            {
                if (File.Exists(Path.Combine(tmp, name))) continue;
                string old = Path.Combine(dir, name);
                if (File.Exists(old))
                {
                    File.Delete(old);
                    ctx.Log(L.T("  Apagado (era do vídeo antigo): ") + old);
                }
            }
        }
    }

    private static string FormatMb(long bytes)
    {
        double mb = bytes / (1024.0 * 1024.0);
        return (mb < 10 ? mb.ToString("0.0", CultureInfo.CurrentCulture) : Math.Round(mb).ToString(CultureInfo.CurrentCulture)) + " MB";
    }

    private void RemoveVideo(GameEntry g)
    {
        if (!CanEdit(g) || !(g.HasVideo || g.HasAudio)) return;
        string what = L.F(g.HasVideo && g.HasAudio ? "Apagar o vídeo e o áudio de \"{0}\" do cartão?"
            : g.HasVideo ? "Apagar o vídeo de \"{0}\" do cartão?" : "Apagar o áudio de \"{0}\" do cartão?", g.Name);
        if (!Confirm(what +L.T("\n\nOs arquivos são apagados de vez (cartões SD não têm Lixeira)."))) return;
        DeleteMedia(g, new string[] { g.VideoPath, g.SmallVideoPath, g.AudioPath }, L.F("Vídeo removido de {0}.", g.Name));
    }

    // Apaga a imagem que está na prévia (capa, verso, lateral, cartucho...). Com o vídeo na prévia, apaga a capa.
    private void RemoveCover(GameEntry g)
    {
        string path = ImageToRemove(g);
        if (!CanEdit(g) || path == null) return;
        if (IsMainCover(g, path))
        {
            if (!Confirm(L.F("Apagar a capa de \"{0}\" do cartão?\n\nO arquivo é apagado de vez (cartões SD não têm Lixeira).", g.Name))) return;
            DeleteMedia(g, new string[] { path }, L.F("Capa removida de {0}.", g.Name));
            return;
        }
        string label = SlideLabel(new PreviewSlide { Path = path }) + " (" + Path.GetFileName(path) + ")";
        if (!Confirm(L.F("Apagar a imagem {0} de \"{1}\" do cartão?\n\nO arquivo é apagado de vez (cartões SD não têm Lixeira).", label, g.Name))) return;
        DeleteMedia(g, new string[] { path }, L.F("Imagem {0} removida de {1}.", Path.GetFileName(path), g.Name));
    }

    // ----- Remover os vídeos de todos os jogos (as capas ficam) -----------------------

    private List<GameEntry> GamesWithVideo()
    {
        List<GameEntry> list = new List<GameEntry>();
        foreach (GameEntry g in games)
        {
            if (g.Info != null && g.MediaDir != null && (g.HasVideo || g.HasAudio)) list.Add(g);
        }
        return list;
    }

    private void RemoveAllVideos()
    {
        if (running) { Warn(L.T("Espere a tarefa atual terminar (ou cancele-a)."), null); return; }
        if (!SdReady) { Warn(L.T("O cartão SD não está acessível. Confira o cartão no topo da janela."), sdCombo); return; }
        List<GameEntry> targets = GamesWithVideo();
        if (targets.Count == 0)
        {
            MessageBox.Show(this, L.T("Nenhum jogo do cartão tem vídeo ou áudio."), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        string question = L.F(targets.Count == 1
            ? "Apagar o vídeo e o áudio de {0} jogo do cartão?"
            : "Apagar o vídeo e o áudio de TODOS os {0} jogos do cartão que têm vídeo?", targets.Count) +
            L.T("\n\nAs capas não são apagadas. Os vídeos e áudios são apagados de vez (cartões SD não têm Lixeira).");
        if (MessageBox.Show(this, question, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;

        string metadataRoot = Path.Combine(SdRoot, @"menu\metadata");
        RunJob(L.T("Removendo vídeos"), metadataRoot, Single(Step.InProcess(L.T("Remover vídeos"), delegate(JobContext ctx)
        {
            int n = targets.Count, removed = 0;
            List<string> failed = new List<string>();
            for (int i = 0; i < n; i++)
            {
                ctx.ThrowIfCancelled();
                GameEntry g = targets[i];
                ctx.Report(L.F("Removendo vídeos...  jogo {0} de {1}:  ", i + 1, n) + g.Name, (double)i / n);
                Invoke((MethodInvoker)delegate { ReleaseMedia(g.MediaDir); });
                try
                {
                    foreach (string f in new string[] { g.VideoPath, g.SmallVideoPath, g.AudioPath })
                    {
                        if (f != null && File.Exists(f)) { File.Delete(f); ctx.Log(L.T("Apagado: ") + f); }
                    }
                    removed++;
                }
                catch (Exception ex)
                {
                    failed.Add(g.Name + ": " + ex.Message.Split('\n')[0].Trim());
                    ctx.Log(L.T("  ERRO: ") + g.Name + ": " + ex.Message.Replace("\n", " "));
                }
                finally
                {
                    BeginInvoke((MethodInvoker)delegate { releasedDir = null; RefreshGame(g); });
                }
            }
            ctx.Report(L.T("Removendo vídeos..."), 1);
            ctx.Log(L.F(removed == 1 ? "Vídeo removido de {0} jogo." : "Vídeos removidos de {0} jogos.", removed));
            if (failed.Count > 0)
            {
                throw new Exception(L.F("{0} de {1} jogos ficaram sem vídeo. Não deu certo em:\n\n", removed, n) + String.Join("\n", failed.ToArray()));
            }
        })), delegate(bool ok)
        {
            releasedDir = null;
            foreach (GameEntry g in targets) RefreshGame(g);
        });
    }

    private void DeleteMedia(GameEntry g, string[] files, string done)
    {
        ReleaseMedia(g.MediaDir);
        try
        {
            foreach (string f in files)
            {
                if (File.Exists(f)) { File.Delete(f); EnqueueLog(L.T("Apagado: ") + f); }
            }
            SetStatus(done, Theme.Success);
        }
        catch (Exception ex)
        {
            Warn(L.T("Não foi possível apagar: ") + ex.Message, null);
        }
        releasedDir = null;
        RefreshGame(g);
    }

    // notFound: jogos marcados que não têm vídeo online (aparecem no aviso do fim).
    private void RunBatch(List<KeyValuePair<GameEntry, string>> chosen, List<string> notFound)
    {
        int applied = 0;
        string metadataRoot = Path.Combine(SdRoot, @"menu\metadata");
        RunJob(L.T("Aplicando vídeos"), metadataRoot, Single(Step.InProcess(L.T("Aplicar vídeos"), delegate(JobContext ctx)
        {
            int n = chosen.Count, done = 0;
            List<string> failed = new List<string>();
            for (int i = 0; i < n; i++)
            {
                ctx.ThrowIfCancelled();
                GameEntry g = chosen[i].Key;
                string video = chosen[i].Value;
                ctx.Log("");
                ctx.Log("[" + (i + 1) + "/" + n + "] " + g.Name + "  ←  " + OnlineCatalog.SourceName(video));
                string tmp = NewTempDir();
                ctx.Base = (double)i / n;
                ctx.Span = 1.0 / n;
                ctx.Prefix = L.F("Jogo {0} de {1}:  ", i + 1, n) + g.Name + "  ·  ";
                try
                {
                    PutVideo(ctx, video, g.MediaDir, tmp);
                    done++;
                    applied = done;
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex)
                {
                    if (ctx.Cancelled) throw new OperationCanceledException();
                    string first = ex.Message.Split('\n')[0].Trim();
                    failed.Add(g.Name + ": " + first);
                    ctx.Log(L.T("  ERRO: ") + ex.Message.Replace("\n", " "));
                }
                finally
                {
                    TryDeleteDirectory(tmp);
                    GameEntry refresh = g;
                    BeginInvoke((MethodInvoker)delegate { releasedDir = null; RefreshGame(refresh); });
                }
            }
            ctx.Progress(n, n);
            if (failed.Count > 0)
            {
                throw new Exception(L.F("{0} de {1} vídeos foram aplicados. Não deu certo em:\n\n", done, n) + String.Join("\n", failed.ToArray()));
            }
        })), delegate(bool ok)
        {
            releasedDir = null;
            foreach (KeyValuePair<GameEntry, string> m in chosen) RefreshGame(m.Key);
            if (ok && notFound != null && notFound.Count > 0)
            {
                List<string> shown = notFound.GetRange(0, Math.Min(10, notFound.Count));
                MessageBox.Show(this,
                    L.F("Vídeos aplicados em {0} de {1} jogos marcados.", applied, chosen.Count + notFound.Count) + "\n\n" +
                    L.F(notFound.Count == 1 ? "{0} jogo não tem vídeo online:" : "{0} jogos não têm vídeo online:", notFound.Count) + "\n" +
                    String.Join("\n", shown.ToArray()) + (notFound.Count > shown.Count ? "\n..." : ""),
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        });
    }

    // ----- Descanso de tela --------------------------------------------------------

    private string ShotsDir
    {
        get { return SdReady ? Path.Combine(SdRoot, @"menu\images") : null; }
    }

    private void BuildScreensaverPage()
    {
        screensaverView = NewView("telas");

        TableLayoutPanel header = new TableLayoutPanel();
        header.Dock = DockStyle.Top;
        header.AutoSize = true;
        header.ColumnCount = 1;
        header.Padding = new Padding(0, 0, 0, 10);

        FlowLayoutPanel titleRow = new FlowLayoutPanel();
        titleRow.AutoSize = true;
        titleRow.WrapContents = false;
        titleRow.Margin = new Padding(0);
        Label title = MakeLabel(Theme.Text, Theme.TitleFont, new Padding(0, 0, 12, 0));
        title.Text = L.T("Descanso de tela");
        shotSummary = MakeLabel(Theme.Muted, null, new Padding(0, 9, 0, 0));
        titleRow.Controls.Add(title);
        titleRow.Controls.Add(shotSummary);
        header.Controls.Add(titleRow);

        Label about = MakeLabel(Theme.Muted, null, new Padding(0, 2, 0, 0));
        about.Text = L.T("O firmware mostra as imagens de menu\\images uma depois da outra, na ordem do nome do arquivo. " +
            "Qualquer imagem é ajustada para 640x480.");
        about.MaximumSize = new Size(760, 0);
        header.Controls.Add(about);

        FlowLayoutPanel tools = new FlowLayoutPanel();
        tools.AutoSize = true;
        tools.WrapContents = false;
        tools.Margin = new Padding(0, 8, 0, 0);
        tools.Controls.Add(BuildAllShotsCheck());
        shotAdd = Theme.PrimaryButton(L.T("Adicionar imagens..."));
        shotAdd.Margin = new Padding(0, 0, 8, 0);
        shotAdd.Click += delegate { PickShots(); };
        shotRemove = Theme.SmallButton(L.T("Remover selecionadas"));
        shotRemove.Margin = new Padding(0, 4, 8, 0);
        shotRemove.Click += delegate { RemoveShots(true); };
        shotOpen = Theme.SmallButton(L.T("Abrir pasta"));
        shotOpen.Margin = new Padding(0, 4, 8, 0);
        shotOpen.Click += delegate { OpenInExplorer(ShotsDir); };
        shotRefresh = Theme.SmallButton(L.T("Atualizar"));
        shotRefresh.Margin = new Padding(0, 4, 0, 0);
        shotRefresh.Click += delegate { RescanScreensaver(); };
        tools.Controls.Add(shotAdd);
        tools.Controls.Add(shotRemove);
        tools.Controls.Add(shotOpen);
        tools.Controls.Add(shotRefresh);
        header.Controls.Add(tools);

        shotThumbs = new ImageList();
        shotThumbs.ColorDepth = ColorDepth.Depth32Bit;
        shotThumbs.ImageSize = new Size(160, 120);

        shotList = new ListView();
        shotList.View = View.LargeIcon;
        shotList.LargeImageList = shotThumbs;
        shotList.MultiSelect = true;
        shotList.HideSelection = false;
        shotList.Dock = DockStyle.Fill;
        shotList.BorderStyle = BorderStyle.FixedSingle;
        shotList.AllowDrop = true;
        shotList.SelectedIndexChanged += delegate { ShowShot(); };
        shotList.KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Delete) RemoveShots(false); };
        shotList.ItemActivate += delegate { if (shotList.SelectedItems.Count == 1) OpenInExplorer((string)shotList.SelectedItems[0].Tag); };
        DragEventHandler enter = delegate(object s, DragEventArgs e)
        {
            string[] files = DroppedFiles(e);
            bool any = false;
            if (files != null) foreach (string f in files) if (Sc64.IsImage(f)) any = true;
            e.Effect = any && ShotsDir != null && !running ? DragDropEffects.Copy : DragDropEffects.None;
        };
        DragEventHandler drop = delegate(object s, DragEventArgs e)
        {
            string[] files = DroppedFiles(e);
            if (files != null) AddShots(files);
        };
        shotList.DragEnter += enter;
        shotList.DragDrop += drop;
        WireShotChecks();

        shotEmpty = new Label();
        shotEmpty.Dock = DockStyle.Fill;
        shotEmpty.TextAlign = ContentAlignment.MiddleCenter;
        shotEmpty.BackColor = Color.White;
        shotEmpty.ForeColor = Theme.Muted;
        shotEmpty.BorderStyle = BorderStyle.FixedSingle;
        shotEmpty.AllowDrop = true;
        shotEmpty.DragEnter += enter;
        shotEmpty.DragDrop += drop;
        shotEmpty.Visible = false;

        Panel listHost = new Panel();
        listHost.Dock = DockStyle.Fill;
        listHost.Controls.Add(shotList);
        listHost.Controls.Add(shotEmpty);
        shotEmpty.BringToFront();

        Panel spacer = new Panel();
        spacer.Dock = DockStyle.Right;
        spacer.Width = 14;

        Panel side = new Panel();
        side.Dock = DockStyle.Right;
        side.Width = 376;
        side.BackColor = Color.White;
        side.Padding = new Padding(16, 14, 12, 12);
        TableLayoutPanel s2 = new TableLayoutPanel();
        s2.Dock = DockStyle.Top;
        s2.AutoSize = true;
        s2.ColumnCount = 1;
        side.Controls.Add(s2);
        shotPreview = new PictureBox();
        shotPreview.Size = new Size(340, 255);
        shotPreview.BackColor = Color.Black;
        shotPreview.SizeMode = PictureBoxSizeMode.Zoom;
        shotPreview.Margin = new Padding(0, 0, 0, 8);
        s2.Controls.Add(shotPreview);
        shotName = MakeLabel(Theme.Text, new Font("Segoe UI Semibold", 11f), new Padding(0, 0, 0, 2));
        shotName.MaximumSize = new Size(340, 0);
        s2.Controls.Add(shotName);
        shotInfo = MakeLabel(Theme.Muted, null, new Padding(0, 0, 0, 12));
        shotInfo.MaximumSize = new Size(340, 0);
        s2.Controls.Add(shotInfo);
        Label hint = MakeLabel(Theme.Muted, null, new Padding(0));
        hint.MaximumSize = new Size(340, 0);
        hint.Text = L.T("Dica: arraste imagens (.png, .jpg, .bmp, .webp) para a lista para adicioná-las. " +
            "Para mudar a ordem, renomeie os arquivos (ex.: 01, 02, 03...).");
        s2.Controls.Add(hint);

        screensaverView.Controls.Add(listHost);
        screensaverView.Controls.Add(spacer);
        screensaverView.Controls.Add(side);
        screensaverView.Controls.Add(header);
        ShowShot();
    }

    private void RescanScreensaver()
    {
        if (shotList == null) return;
        int gen = ++shotGeneration;
        shotList.BeginUpdate();
        shotList.Items.Clear();
        shotThumbs.Images.Clear();
        shotThumbs.Images.Add(N64Pixels.Placeholder(160, 120, "...", ThumbBack, Color.FromArgb(110, 116, 128)));

        string dir = ShotsDir;
        List<string> files = new List<string>();
        long bytes = 0;
        if (dir != null && Directory.Exists(dir))
        {
            try
            {
                foreach (string f in Directory.GetFiles(dir))
                {
                    if (!String.Equals(Path.GetExtension(f), ".scimg", StringComparison.OrdinalIgnoreCase)) continue;
                    files.Add(f);
                    try { bytes += new FileInfo(f).Length; } catch (Exception) { }
                }
            }
            catch (Exception) { }
        }
        // O firmware ordena com strcmp (diferencia maiúsculas).
        files.Sort(StringComparer.Ordinal);
        foreach (string f in files)
        {
            ListViewItem item = new ListViewItem(Path.GetFileNameWithoutExtension(f), 0);
            item.Tag = f;
            shotSync = true;
            item.Checked = checkedShots.Contains(f);
            shotList.Items.Add(item);
            shotSync = false;
        }
        shotList.EndUpdate();
        UpdateShotCheckUi();

        if (dir == null)
        {
            shotSummary.Text = "";
            shotEmpty.Text = L.T("Escolha o cartão SD no topo da janela para ver as imagens do descanso de tela.");
        }
        else
        {
            shotSummary.Text = L.F(files.Count == 1 ? "{0} imagem em menu\\images" : "{0} imagens em menu\\images", files.Count) +
                (files.Count > 0 ? "  ·  " + (bytes / (1024.0 * 1024.0)).ToString("0.0") + " MB" : "");
            shotEmpty.Text = L.T("Nenhuma imagem no descanso de tela ainda.\n\nClique em \"Adicionar imagens...\" ou arraste imagens para cá.");
        }
        shotEmpty.Visible = files.Count == 0;
        ShowShot();

        Thread t = new Thread(delegate()
        {
            foreach (string f in files)
            {
                if (gen != shotGeneration) return;
                Bitmap thumb;
                try
                {
                    using (Bitmap full = N64Pixels.ReadScimg(f)) thumb = N64Pixels.Fit(full, 160, 120, ThumbBack);
                }
                catch (Exception)
                {
                    thumb = N64Pixels.Placeholder(160, 120, L.T("inválida"), ThumbBack, Theme.Error);
                }
                string path = f;
                try
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        if (gen != shotGeneration) return;
                        shotThumbs.Images.Add(thumb);
                        int index = shotThumbs.Images.Count - 1;
                        foreach (ListViewItem item in shotList.Items)
                        {
                            if ((string)item.Tag == path) { item.ImageIndex = index; break; }
                        }
                    });
                }
                catch (Exception) { return; }
            }
        });
        t.IsBackground = true;
        t.Priority = ThreadPriority.BelowNormal;
        t.Start();
    }

    private void ShowShot()
    {
        if (shotPreview == null) return;
        shotPreview.Image = null;
        if (shotImage != null) { shotImage.Dispose(); shotImage = null; }
        int n = shotList.SelectedItems.Count;
        if (n == 0)
        {
            shotName.Text = shotList.Items.Count > 0 ? L.T("Nenhuma imagem selecionada") : "";
            shotInfo.Text = shotList.Items.Count > 0 ? L.T("Clique numa imagem para ver em tamanho maior.") : "";
        }
        else if (n > 1)
        {
            shotName.Text = L.F("{0} imagens selecionadas", n);
            shotInfo.Text = L.T("Aperte a tecla Delete para apagá-las do cartão, ou marque as caixas e use \"Remover marcadas\".");
        }
        else
        {
            string path = (string)shotList.SelectedItems[0].Tag;
            shotName.Text = Path.GetFileName(path);
            try
            {
                shotImage = N64Pixels.ReadScimg(path);
                shotPreview.Image = shotImage;
                shotInfo.Text = shotImage.Width + "x" + shotImage.Height + "  ·  " + (new FileInfo(path).Length / 1024) + " KB  ·  " +
                    L.F("posição {0} de {1}", shotList.SelectedIndices[0] + 1, shotList.Items.Count);
            }
            catch (Exception ex)
            {
                shotInfo.Text = L.T("Não foi possível abrir: ") + ex.Message;
            }
        }
        UpdateScreensaverButtons();
    }

    private void UpdateScreensaverButtons()
    {
        if (shotAdd == null) return;
        string dir = ShotsDir;
        shotAdd.Enabled = !running && dir != null;
        UpdateShotRemoveButton();
        shotOpen.Enabled = dir != null && Directory.Exists(dir);
        shotRefresh.Enabled = !running;
    }

    private void PickShots()
    {
        if (ShotsDir == null) { Warn(L.T("Escolha o cartão SD no topo da janela."), sdCombo); return; }
        using (OpenFileDialog d = new OpenFileDialog())
        {
            d.Title = L.T("Imagens para o descanso de tela");
            d.Filter = Sc64.ImageFilter;
            d.Multiselect = true;
            string last = settings.Get("lib.shotdir", "");
            if (Directory.Exists(last)) d.InitialDirectory = last;
            if (d.ShowDialog(this) != DialogResult.OK) return;
            settings.Set("lib.shotdir", Path.GetDirectoryName(d.FileNames[0]));
            AddShots(d.FileNames);
        }
    }

    private void AddShots(string[] input)
    {
        if (running) { Warn(L.T("Espere a tarefa atual terminar (ou cancele-a)."), null); return; }
        string dir = ShotsDir;
        if (dir == null) { Warn(L.T("Escolha o cartão SD no topo da janela."), sdCombo); return; }
        List<string> files = new List<string>();
        foreach (string f in input) if (File.Exists(f) && Sc64.IsImage(f)) files.Add(f);
        if (files.Count == 0) { Warn(L.T("Nenhuma imagem (.png, .jpg, .bmp, .webp) entre os arquivos escolhidos."), null); return; }
        files.Sort(StringComparer.CurrentCultureIgnoreCase);

        int existing = 0;
        foreach (string f in files)
        {
            if (File.Exists(Path.Combine(dir, Path.GetFileNameWithoutExtension(f) + ".scimg"))) existing++;
        }
        if (existing > 0 && !Confirm(L.F(existing == 1
            ? "{0} imagem com o mesmo nome já existe no cartão e será substituída. Continuar?"
            : "{0} imagens com o mesmo nome já existem no cartão e serão substituídas. Continuar?", existing))) return;

        shotPreview.Image = null;
        if (shotImage != null) { shotImage.Dispose(); shotImage = null; }
        RunJob(L.T("Adicionando imagens ao descanso de tela"), dir, Single(Step.InProcess(L.T("Converter imagens"), delegate(JobContext ctx)
        {
            for (int i = 0; i < files.Count; i++)
            {
                ctx.ThrowIfCancelled();
                string dst = Path.Combine(dir, Path.GetFileNameWithoutExtension(files[i]) + ".scimg");
                ctx.Log("[" + (i + 1) + "/" + files.Count + "] " + Path.GetFileName(files[i]) + "  →  " + dst);
                Sc64.WriteScimg(ReadImageRgba(files[i]), dst);
            }
            ctx.Progress(files.Count, files.Count);
        })), delegate(bool ok) { RescanScreensaver(); });
    }

    // checkedFirst: o botão apaga as imagens marcadas (ou, sem nenhuma marcada, as selecionadas);
    // a tecla Delete apaga as selecionadas.
    private void RemoveShots(bool checkedFirst)
    {
        if (running) return;
        List<string> files = checkedFirst ? CheckedShots() : new List<string>();
        bool marked = files.Count > 0;
        if (!marked) foreach (ListViewItem item in shotList.SelectedItems) files.Add((string)item.Tag);
        if (files.Count == 0) return;
        string what = files.Count == 1
            ? L.F("Apagar a imagem \"{0}\" do cartão?", Path.GetFileName(files[0]))
            : L.F(marked ? "Apagar as {0} imagens marcadas do cartão?" : "Apagar as {0} imagens selecionadas do cartão?", files.Count);
        if (!Confirm(what + L.T("\n\nOs arquivos são apagados de vez (cartões SD não têm Lixeira)."))) return;
        shotPreview.Image = null;
        if (shotImage != null) { shotImage.Dispose(); shotImage = null; }
        int removed = 0;
        foreach (string f in files)
        {
            try { File.Delete(f); removed++; checkedShots.Remove(f); EnqueueLog(L.T("Apagado: ") + f); }
            catch (Exception ex) { EnqueueLog(L.F("Não foi possível apagar {0}: {1}", f, ex.Message)); }
        }
        SetStatus(L.F(removed == 1 ? "{0} imagem removida." : "{0} imagens removidas.", removed), removed == files.Count ? Theme.Success : Theme.Error);
        RescanScreensaver();
    }
}
