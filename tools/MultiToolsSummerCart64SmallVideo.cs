// Vídeo da lista (boxart_front_small.bmv): cópia 160x120 do boxart_front.bmv.
//
// Na lista de jogos o firmware mostra o vídeo reduzido (uns 146x110), mas lia o quadro inteiro de
// 320x240 do cartão: uns 38 ms por quadro, o que deixava o vídeo e o menu com lag. Com a cópia
// pequena cada quadro tem um quarto dos dados. A tela de detalhes do jogo continua usando o
// boxart_front.bmv grande. Firmwares antigos ignoram o arquivo pequeno.
//
// É criado automaticamente sempre que um vídeo vai para o cartão (vídeo local ou online).

using System;
using System.IO;
using System.Text;

internal static class SmallVideo
{
    public const string Name = "boxart_front_small.bmv";

    // Grava em "output" o vídeo com metade da largura e da altura (cada pixel é a média de 2x2).
    // Devolve false sem gravar nada quando o vídeo já é pequeno (até 160 de largura).
    public static bool Make(string input, string output, Action<double> progress, Func<bool> cancelled)
    {
        using (FileStream src = new FileStream(input, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 20))
        {
            byte[] h = new byte[16];
            if (ReadFull(src, h, 16) < 16 || Encoding.ASCII.GetString(h, 0, 7) != "SC64VID" || h[7] != 0)
                throw new Exception(L.T("Não é um vídeo .bmv válido."));
            int w = h[8] | (h[9] << 8), ht = h[10] | (h[11] << 8);
            int frames = h[14] | (h[15] << 8);
            if (w <= 160 || ht < 2 || w > 640 || ht > 480) return false;
            int frameSize = w * ht * 2;
            long available = (src.Length - 16) / frameSize;
            if (available < frames) frames = (int)available;
            if (frames <= 0) throw new Exception(L.T("O .bmv não tem quadros (arquivo incompleto)."));

            int sw = w / 2, sh = ht / 2;
            byte[] head = (byte[])h.Clone();
            head[8] = (byte)sw; head[9] = (byte)(sw >> 8);
            head[10] = (byte)sh; head[11] = (byte)(sh >> 8);
            head[14] = (byte)frames; head[15] = (byte)(frames >> 8);

            byte[] frame = new byte[frameSize];
            byte[] small = new byte[sw * sh * 2];
            bool ok = false;
            try
            {
                using (FileStream dst = new FileStream(output, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20))
                {
                    dst.Write(head, 0, 16);
                    for (int f = 0; f < frames; f++)
                    {
                        if (cancelled != null && cancelled()) throw new OperationCanceledException();
                        if (ReadFull(src, frame, frameSize) < frameSize) throw new EndOfStreamException();
                        Shrink(frame, w, small, sw, sh);
                        dst.Write(small, 0, small.Length);
                        if (progress != null && (f & 31) == 0) progress((double)f / frames);
                    }
                    dst.Flush(true);
                }
                ok = true;
            }
            finally
            {
                if (!ok) { try { if (File.Exists(output)) File.Delete(output); } catch (Exception) { } }
            }
            if (progress != null) progress(1.0);
            return true;
        }
    }

    // RGBA5551 big-endian: média de cada bloco 2x2, com arredondamento.
    private static void Shrink(byte[] src, int w, byte[] dst, int sw, int sh)
    {
        int stride = w * 2, o = 0;
        for (int y = 0; y < sh; y++)
        {
            int row = y * 2 * stride;
            for (int x = 0; x < sw; x++, o += 2)
            {
                int i = row + x * 4;
                int a = (src[i] << 8) | src[i + 1];
                int b = (src[i + 2] << 8) | src[i + 3];
                int c = (src[i + stride] << 8) | src[i + stride + 1];
                int d = (src[i + stride + 2] << 8) | src[i + stride + 3];
                int r = (((a >> 11) & 31) + ((b >> 11) & 31) + ((c >> 11) & 31) + ((d >> 11) & 31) + 2) >> 2;
                int g = (((a >> 6) & 31) + ((b >> 6) & 31) + ((c >> 6) & 31) + ((d >> 6) & 31) + 2) >> 2;
                int bl = (((a >> 1) & 31) + ((b >> 1) & 31) + ((c >> 1) & 31) + ((d >> 1) & 31) + 2) >> 2;
                int p = (r << 11) | (g << 6) | (bl << 1) | 1;
                dst[o] = (byte)(p >> 8);
                dst[o + 1] = (byte)p;
            }
        }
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
