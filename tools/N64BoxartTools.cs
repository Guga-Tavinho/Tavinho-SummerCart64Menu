using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Collections.Generic;

internal static class N64BoxartTools
{
    private const int Width = 320;
    private const int Height = 240;
    private const int Fps = 30;
    private const int Seconds = 30;
    private const int MaxFrames = Fps * Seconds;
    private const int SampleRate = 32000;
    private const int AudioChannels = 2;
    private const int ScreensaverWidth = 640;
    private const int ScreensaverHeight = 480;

    private static string toolsDir;
    private static bool skipPause;
    private static bool returnToMainMenu;
    private static int preferredWindowWidth;
    private static int preferredWindowHeight;
    private static int preferredBufferWidth;
    private static int preferredBufferHeight;

    private static int Main(string[] args)
    {
        Console.Title = "N64 Boxart/Metadata Tools";
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;
        CaptureConsoleLayout();
        toolsDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

        while (true)
        {
            ClearScreen();
            Header();
            Console.WriteLine("1 - Converter um vídeo (\".mp4\" -> \".bmv\" + \".wav64\")");
            Console.WriteLine("2 - Converter vídeos em massa (\".mp4\" -> \".bmv\" + \".wav64\")");
            Console.WriteLine("3 - Organizar arquivos convertidos na pasta metadata");
            Console.WriteLine("4 - Consultar diretório metadata de uma ROM");
            Console.WriteLine("5 - Converter um vídeo (\".mp4\" -> \".bmv\")");
            Console.WriteLine("6 - Extrair o audio de um vído (\".mp4\" -> \".wav64\")");
            Console.WriteLine("7 - Converter uma imagem (\".png\" -> \".scimg\")");
            Console.WriteLine("8 - Converter imagens em massa (\".png\" -> \".scimg\")");
            Console.WriteLine("9 - Redimensionar uma imagem \".png\" (640x480)");
            Console.WriteLine("0 - Sair");
            Console.WriteLine();

            string option = AskMenuOption("Escolha uma opção");
            Console.WriteLine();

            try
            {
                skipPause = false;
                returnToMainMenu = false;
                if (option == "1") ConvertSingleVideoAndAudio();
                else if (option == "2") BatchConvert();
                else if (option == "3") OrganizeMetadata();
                else if (option == "4") ShowMetadataPath();
                else if (option == "5") ConvertOnlyBmv();
                else if (option == "6") ConvertOnlyAudio();
                else if (option == "7") ConvertSingleScreensaverImage();
                else if (option == "8") BatchConvertScreensaverImages();
                else if (option == "9") ResizeSinglePngImage();
                else if (option == "0") return 0;
                else Console.WriteLine("Opção inválida.");
            }
            catch (Exception ex)
            {
                if (!returnToMainMenu)
                {
                    Console.WriteLine();
                    Console.WriteLine("Erro: " + ex.Message);
                }
            }

            if (!skipPause && !returnToMainMenu)
            {
                Pause();
            }
        }
    }

    private static void Header()
    {
        Console.WriteLine("==============================================");
        Console.WriteLine("Multi Tools SummerCart64");
        Console.WriteLine("Firmware by: Tavinho.games");
        Console.WriteLine("==============================================");
        Console.WriteLine();
    }

    private static void ClearScreen()
    {
        try
        {
            Console.Clear();
        }
        catch (IOException)
        {
            Console.WriteLine();
        }
    }

    private static bool MaybeShowTutorial(string title, params string[] lines)
    {
        if (!AskYesNo("Deseja ver uma explicação desta opção antes de continuar?", false))
        {
            Console.WriteLine();
            return true;
        }

        Console.WriteLine();
        Console.WriteLine(title);
        Console.WriteLine(new string('-', title.Length));
        foreach (string line in lines)
        {
            Console.WriteLine(line);
        }
        Console.WriteLine();
        Console.WriteLine("1 - Informar os caminhos e continuar");
        Console.WriteLine("0 - Voltar ao menu principal");
        Console.WriteLine();
        string option = AskMenuOption("Escolha uma opção", "1");
        if (option == "0")
        {
            skipPause = true;
            returnToMainMenu = true;
            return false;
        }
        if (option != "1")
        {
            Console.WriteLine("Opção inválida. Voltando ao menu principal.");
            skipPause = true;
            returnToMainMenu = true;
            return false;
        }

        ClearScreen();
        Header();
        return true;
    }

    private static void ConvertSingleVideoAndAudio()
    {
        Header();
        if (!MaybeShowTutorial(
            "Converter 1 vídeo para boxart_front.bmv + boxart_front.wav64",
            "Use esta opção quando você quer preparar o vídeo de apenas um jogo.",
            "Ela gera dois arquivos:",
            "  - boxart_front.bmv: vídeo que o firmware exibe referente ao jogo.",
            "  - boxart_front.wav64: áudio que o firmware toca referente ao vídeo do jogo.",
            "O vídeo será convertido sempre em 320x240, 30 fps e 30 segundos."
        )) return;
        string input = AskExistingFile("Caminho do vídeo", @"C:\Users\Guga\Videos\Mario Kart 64.mp4");
        string defaultOutputDir = Path.GetDirectoryName(input);
        string outputDir = AskDirectory("Diretório de saída", defaultOutputDir, true, @"C:\Users\Guga\Downloads\metadata_convertido\Mario Kart 64");
        string baseName = Ask("Nome base dos arquivos", "boxart_front", "boxart_front");

        string bmvPath = Path.Combine(outputDir, baseName + ".bmv");
        string wav64Path = Path.Combine(outputDir, baseName + ".wav64");

        RunVideoToBmv(input, bmvPath);
        RunAudioToWav64(input, wav64Path);
    }

    private static void BatchConvert()
    {
        Header();
        if (!MaybeShowTutorial(
            "Converter vídeos em massa",
            "Use esta opção quando você tem uma pasta com vários vídeos .mp4.",
            "O programa percorre a pasta escolhida e gera um .bmv e, se você quiser, um .wav64 para cada vídeo.",
            "Quando a opção de subpastas está ativada, a estrutura original das pastas é preservada na saída.",
            "Padrão usado em todos os vídeos: 320x240, 30 fps e 30 segundos."
        )) return;
        string inputDir = AskDirectory("Pasta dos vídeos", null, false, @"C:\Users\Guga\Downloads\jdownload\n64\n64\videos");
        string outputDir = AskDirectory("Pasta de saída", Path.Combine(inputDir, "metadata_convertido"), true, @"C:\Users\Guga\Downloads\jdownload\n64\n64\metadata_convertido");
        bool recurse = AskYesNo("Procurar em subpastas?", true);
        bool includeAudio = AskYesNo("Gerar áudio .wav64 também?", true);
        bool skipExisting = AskYesNo("Pular arquivos que já existem?", true);

        string script = Script("batch_convert_boxart_videos.ps1");
        string arguments =
            "-NoProfile -ExecutionPolicy Bypass -File " + Q(script) +
            " -InputDir " + Q(inputDir) +
            " -OutputDir " + Q(outputDir) +
            " -Width " + Width +
            " -Height " + Height +
            " -Fps " + Fps +
            " -Seconds " + Seconds +
            " -SampleRate " + SampleRate +
            " -Pattern " + Q("*.mp4");

        if (recurse) arguments += " -Recurse";
        if (!includeAudio) arguments += " -NoAudio";
        if (skipExisting) arguments += " -SkipExisting";

        Run("powershell.exe", arguments);
    }

    private static void OrganizeMetadata()
    {
        Header();
        if (!MaybeShowTutorial(
            "Organizar arquivos convertidos na pasta metadata",
            "Use esta opção depois de converter os vídeos em massa.",
            "Ela compara o nome dos arquivos convertidos com os nomes das ROMs, lê o código interno de cada ROM",
            "e copia os arquivos para a pasta correta do metadata.",
            "Exemplo de destino:",
            @"  F:\menu\metadata\N\G\E\E\boxart_front.bmv",
            "Este script copia os arquivos; ele não recorta."
        )) return;
        string convertedDir = AskDirectory("Pasta com .bmv/.wav64 convertidos", null, false, @"C:\Users\Guga\Downloads\jdownload\n64\n64\metadata_convertido");
        string romDir = AskDirectory("Pasta das ROMs", null, false, @"C:\Users\Guga\Downloads\jdownload\n64\n64");
        string outputMetadataDir = Ask("Pasta metadata final", @"F:\menu\metadata", @"F:\menu\metadata");
        bool recurse = AskYesNo("Procurar em subpastas?", true);
        bool skipExisting = AskYesNo("Nao sobrescrever arquivos existentes?", false);
        bool dryRun = AskYesNo("Simular sem copiar?", false);

        string script = Script("organize_converted_metadata.ps1");
        string arguments =
            "-NoProfile -ExecutionPolicy Bypass -File " + Q(script) +
            " " + Q(convertedDir) +
            " " + Q(romDir) +
            " " + Q(outputMetadataDir);

        if (recurse) arguments += " -Recurse";
        if (skipExisting) arguments += " -SkipExisting";
        if (dryRun) arguments += " -DryRun";

        Run("powershell.exe", arguments);
    }

    private static void ShowMetadataPath()
    {
        Header();
        if (!MaybeShowTutorial(
            "Consultar diretório metadata de uma ROM",
            "Use esta opção quando você quer saber exatamente onde colocar os arquivos de metadata de uma ROM.",
            "O programa lê o header da ROM, mostra o código interno do jogo e monta o caminho esperado.",
            "Exemplo:",
            @"  Código NGEE -> F:\menu\metadata\N\G\E\E",
            "Ela não copia arquivos; serve apenas para consulta."
        )) return;
        string romPath = AskExistingFile("Caminho da ROM", @"C:\Users\Guga\Downloads\jdownload\n64\n64\roms\Mario Kart 64.z64");
        string metadataRoot = Ask("Raiz do metadata", @"F:\menu\metadata", @"F:\menu\metadata");

        string script = Script("show_rom_metadata_path.ps1");
        string arguments =
            "-NoProfile -ExecutionPolicy Bypass -File " + Q(script) +
            " " + Q(romPath) +
            " -MetadataRoot " + Q(metadataRoot);

        Run("powershell.exe", arguments);
    }

    private static void ConvertOnlyBmv()
    {
        Header();
        if (!MaybeShowTutorial(
            "Converter somente vídeo para .bmv",
            "Use esta opção quando você quer gerar apenas o vídeo, sem extrair áudio.",
            "O arquivo .bmv é o formato de vídeo usado pelo firmware.",
            "Padrão usado: 320x240, 30 fps e 30 segundos.",
            "Esta opção usa as ferramentas portáteis incluídas no pacote."
        )) return;
        string input = AskExistingFile("Caminho do vídeo", @"C:\Users\Guga\Videos\Mario Kart 64.mp4");
        string output = Ask("Arquivo .bmv de saída", Path.Combine(Path.GetDirectoryName(input), "boxart_front.bmv"), @"C:\Users\Guga\Downloads\metadata_convertido\boxart_front.bmv");
        EnsureParentDirectory(output);
        RunVideoToBmv(input, output);
    }

    private static void ConvertOnlyAudio()
    {
        Header();
        if (!MaybeShowTutorial(
            "Converter somente áudio para .wav64",
            "Use esta opção quando você já tem o .bmv e quer gerar apenas o áudio do vídeo.",
            "O arquivo .wav64 é o formato de áudio usado pelo libdragon.",
            "Esta opção extrai o áudio com ffmpeg e grava no formato WAV64 usado pelo firmware.",
            "O áudio é gerado em WAV64 VADPCM versão 6, igual ao script original, para evitar engasgos no N64.",
            "O pacote portátil já inclui o audioconv64 correto; o usuário não precisa abrir Docker ou Dev Container."
        )) return;
        string input = AskExistingFile("Caminho do vídeo", @"C:\Users\Guga\Videos\Mario Kart 64.mp4");
        string output = Ask("Arquivo .wav64 de saída", Path.Combine(Path.GetDirectoryName(input), "boxart_front.wav64"), @"C:\Users\Guga\Downloads\metadata_convertido\boxart_front.wav64");
        EnsureParentDirectory(output);
        RunAudioToWav64(input, output);
    }

    private static void BatchConvertScreensaverImages()
    {
        Header();
        if (!MaybeShowTutorial(
            "Converter imagens do descanso de tela em massa para .scimg",
            "Use esta opção para preparar as imagens do descanso de tela do menu.",
            "Ela converte várias imagens de uma pasta para o formato .scimg.",
            "O arquivo .scimg já fica pré-tratado em RGBA16 para o Nintendo 64 carregar com mais estabilidade.",
            "Padrão usado em todas as imagens: 640x480.",
            "Depois da conversão, coloque os arquivos na pasta:",
            @"  F:\menu\images"
        )) return;

        string inputDir = AskDirectory("Pasta das imagens", null, false, @"C:\Users\Guga\Pictures\screensaver");
        string outputDir = AskDirectory("Pasta de saída .scimg", @"F:\menu\images", true, @"F:\menu\images");
        bool recurse = AskYesNo("Procurar em subpastas?", false);

        ConvertScreensaverImages(inputDir, outputDir, "*.png", recurse);
    }

    private static void ConvertSingleScreensaverImage()
    {
        Header();
        if (!MaybeShowTutorial(
            "Converter 1 imagem do descanso de tela para .scimg",
            "Use esta opção para preparar apenas uma imagem do descanso de tela.",
            "A imagem de entrada precisa estar em .png.",
            "O arquivo .scimg já fica pré-tratado em RGBA16 para o Nintendo 64 carregar com mais estabilidade.",
            "Padrão usado na imagem: 640x480.",
            "Depois da conversão, coloque o arquivo na pasta:",
            @"  F:\menu\images"
        )) return;

        string input = AskExistingPngFile("Caminho da imagem .png", @"C:\Users\Guga\Pictures\screensaver\imagem1.png");
        string outputDir = AskDirectory("Pasta de saída .scimg", @"F:\menu\images", true, @"F:\menu\images");
        string output = Path.Combine(outputDir, Path.GetFileNameWithoutExtension(input) + ".scimg");
        EnsureParentDirectory(output);

        Console.WriteLine();
        Console.WriteLine("Convertendo imagem para .scimg...");
        ConvertImageToScimg(input, output);
        Console.WriteLine("Gerado: " + output);
    }

    private static void ResizeSinglePngImage()
    {
        Header();
        if (!MaybeShowTutorial(
            "Redimensionar uma imagem .png para 640x480",
            "Use esta opção quando você quer apenas ajustar uma imagem .png para 640x480.",
            "A imagem mantém a proporção original e recebe bordas se necessário.",
            "Isso é útil para redimensionar uma imagem .png para o tamanho 640x480, deixando-a compatível para usar como plano de fundo no seu EverDrive."
        )) return;

        string input = AskExistingPngFile("Caminho da imagem .png", @"C:\Users\Guga\Pictures\screensaver\imagem1.png");
        string outputDir = AskDirectory("Pasta de saída .png", Path.Combine(Path.GetDirectoryName(input), "640x480"), true, @"C:\Users\Guga\Pictures\screensaver_640x480");
        string output = Path.Combine(outputDir, Path.GetFileNameWithoutExtension(input) + ".png");
        EnsureParentDirectory(output);

        Console.WriteLine();
        Console.WriteLine("Redimensionando imagem para 640x480...");
        ResizePngImage(input, output, ScreensaverWidth, ScreensaverHeight);
        Console.WriteLine("Gerado: " + output);
    }

    private static void ConvertScreensaverImages(string inputDir, string outputDir, string pattern, bool recurse)
    {
        Directory.CreateDirectory(outputDir);

        string[] patterns = pattern.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
        List<string> files = new List<string>();
        SearchOption searchOption = recurse ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;

        foreach (string item in patterns)
        {
            string trimmed = item.Trim();
            if (trimmed.Length == 0) continue;

            foreach (string file in Directory.GetFiles(inputDir, trimmed, searchOption))
            {
                if (!files.Contains(file))
                {
                    files.Add(file);
                }
            }
        }

        files.Sort(StringComparer.OrdinalIgnoreCase);

        if (files.Count == 0)
        {
            Console.WriteLine("Nenhuma imagem encontrada em: " + inputDir);
            return;
        }

        Console.WriteLine();
        Console.WriteLine("Convertendo " + files.Count + " imagem(ns) para .scimg...");

        for (int i = 0; i < files.Count; i++)
        {
            string file = files[i];
            string relative = recurse ? GetRelativePath(inputDir, file) : Path.GetFileName(file);
            string output = Path.Combine(outputDir, Path.ChangeExtension(relative, ".scimg"));
            EnsureParentDirectory(output);

            Console.WriteLine("[" + (i + 1) + "/" + files.Count + "] " + file);
            ConvertImageToScimg(file, output);
            Console.WriteLine("  Gerado: " + output);
        }

        Console.WriteLine();
        Console.WriteLine("Concluído: " + files.Count + " imagem(ns) convertida(s).");
        Console.WriteLine("Saída: " + outputDir);
    }

    private static void ConvertImageToScimg(string input, string output)
    {
        byte[] rgba = ReadImageRgba(input, ScreensaverWidth, ScreensaverHeight);
        int expectedSize = ScreensaverWidth * ScreensaverHeight * 4;

        if (rgba.Length != expectedSize)
        {
            throw new Exception("Saída inesperada do ffmpeg: " + rgba.Length + " bytes, esperado " + expectedSize + ".");
        }

        byte[] pixels = new byte[ScreensaverWidth * ScreensaverHeight * 2];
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

        using (FileStream fs = File.Create(output))
        {
            byte[] header = new byte[16];
            header[0] = (byte)'S';
            header[1] = (byte)'C';
            header[2] = (byte)'I';
            header[3] = (byte)'M';
            WriteBe16(header, 4, ScreensaverWidth);
            WriteBe16(header, 6, ScreensaverHeight);
            WriteBe16(header, 8, 1);
            WriteBe16(header, 10, 0);
            WriteBe32(header, 12, pixels.Length);
            fs.Write(header, 0, header.Length);
            fs.Write(pixels, 0, pixels.Length);
        }
    }

    private static void ResizePngImage(string input, string output, int width, int height)
    {
        string ffmpeg = GetFfmpegPath();
        string vf = "scale=" + width + ":" + height + ":force_original_aspect_ratio=decrease," +
            "pad=" + width + ":" + height + ":(ow-iw)/2:(oh-ih)/2";

        string arguments =
            "-nostdin -y -loglevel error -i " + Q(input) +
            " -vf " + Q(vf) +
            " -frames:v 1 " + Q(output);

        Run(ffmpeg, arguments);
    }

    private static byte[] ReadImageRgba(string input, int width, int height)
    {
        string ffmpeg = GetFfmpegPath();

        string vf = "scale=" + width + ":" + height + ":force_original_aspect_ratio=decrease," +
            "pad=" + width + ":" + height + ":(ow-iw)/2:(oh-ih)/2";

        ProcessStartInfo psi = new ProcessStartInfo();
        psi.FileName = ffmpeg;
        psi.Arguments =
            "-nostdin -y -loglevel error -i " + Q(input) +
            " -vf " + Q(vf) +
            " -frames:v 1 -f rawvideo -pix_fmt rgba -";
        psi.WorkingDirectory = Directory.GetParent(toolsDir).FullName;
        psi.UseShellExecute = false;
        psi.CreateNoWindow = true;
        psi.RedirectStandardOutput = true;
        psi.RedirectStandardError = true;

        using (Process process = Process.Start(psi))
        using (MemoryStream output = new MemoryStream())
        {
            process.StandardOutput.BaseStream.CopyTo(output);
            string error = process.StandardError.ReadToEnd();
            process.WaitForExit();

            if (process.ExitCode != 0)
            {
                throw new Exception("ffmpeg falhou ao converter imagem: " + input + Environment.NewLine + error);
            }

            return output.ToArray();
        }
    }

    private static string GetFfmpegPath()
    {
        string ffmpeg = Path.Combine(toolsDir, "bin", "ffmpeg.exe");
        if (File.Exists(ffmpeg))
        {
            return ffmpeg;
        }
        return "ffmpeg.exe";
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

    private static string GetRelativePath(string root, string path)
    {
        Uri rootUri = new Uri(AppendDirectorySeparatorChar(Path.GetFullPath(root)));
        Uri pathUri = new Uri(Path.GetFullPath(path));
        string relative = Uri.UnescapeDataString(rootUri.MakeRelativeUri(pathUri).ToString());
        return relative.Replace('/', Path.DirectorySeparatorChar);
    }

    private static string AppendDirectorySeparatorChar(string path)
    {
        if (!path.EndsWith(Path.DirectorySeparatorChar.ToString()) &&
            !path.EndsWith(Path.AltDirectorySeparatorChar.ToString()))
        {
            return path + Path.DirectorySeparatorChar;
        }
        return path;
    }

    private static void RunVideoToBmv(string input, string output)
    {
        EnsureParentDirectory(output);
        string converter = Path.Combine(toolsDir, "video_to_bmv.exe");
        if (File.Exists(converter))
        {
            string exeArguments =
                Q(input) + " " +
                Q(output) +
                " --width " + Width +
                " --height " + Height +
                " --fps " + Fps +
                " --max-frames " + MaxFrames;

            Run(converter, exeArguments);
            return;
        }

        string script = Script("video_to_bmv.py");
        string arguments =
            Q(script) + " " +
            Q(input) + " " +
            Q(output) +
            " --width " + Width +
            " --height " + Height +
            " --fps " + Fps +
            " --max-frames " + MaxFrames;

        Run("python", arguments);
    }

    private static void RunAudioToWav64(string input, string output)
    {
        EnsureParentDirectory(output);
        string script = Script("video_audio_to_wav64.ps1");
        string arguments =
            "-NoProfile -ExecutionPolicy Bypass -File " + Q(script) +
            " -InputVideo " + Q(input) +
            " -OutputWav64 " + Q(output) +
            " -SampleRate " + SampleRate +
            " -Channels " + AudioChannels;

        Run("powershell.exe", arguments);
    }

    private static int Run(string fileName, string arguments)
    {
        RestoreConsole();

        Console.WriteLine();
        Console.WriteLine("Executando:");
        Console.WriteLine("  " + Path.GetFileName(fileName));
        Console.WriteLine();

        ProcessStartInfo psi = new ProcessStartInfo();
        psi.FileName = fileName;
        psi.Arguments = arguments;
        psi.WorkingDirectory = Directory.GetParent(toolsDir).FullName;
        psi.UseShellExecute = false;
        psi.CreateNoWindow = true;
        psi.RedirectStandardOutput = true;
        psi.RedirectStandardError = true;
        psi.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";

        try
        {
            using (Process process = Process.Start(psi))
            {
                AutoResetEvent outputDone = new AutoResetEvent(false);
                AutoResetEvent errorDone = new AutoResetEvent(false);

                process.OutputDataReceived += delegate(object sender, DataReceivedEventArgs e)
                {
                    if (e.Data == null)
                    {
                        outputDone.Set();
                    }
                    else
                    {
                        Console.WriteLine(e.Data);
                    }
                };

                process.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs e)
                {
                    if (e.Data == null)
                    {
                        errorDone.Set();
                    }
                    else
                    {
                        Console.Error.WriteLine(e.Data);
                    }
                };

                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                process.WaitForExit();
                outputDone.WaitOne();
                errorDone.WaitOne();

                if (process.ExitCode != 0)
                {
                    throw new Exception("Comando terminou com erro: " + process.ExitCode);
                }
                return process.ExitCode;
            }
        }
        finally
        {
            RestoreConsole();
        }
    }

    private static void RestoreConsole()
    {
        Console.Title = "Multi Tools SummerCart64";
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;
        Console.ResetColor();
        RestoreConsoleLayout();
    }

    private static void CaptureConsoleLayout()
    {
        try
        {
            preferredWindowWidth = Console.WindowWidth;
            preferredWindowHeight = Console.WindowHeight;
            preferredBufferWidth = Console.BufferWidth;
            preferredBufferHeight = Console.BufferHeight;
        }
        catch (IOException)
        {
            preferredWindowWidth = 0;
            preferredWindowHeight = 0;
            preferredBufferWidth = 0;
            preferredBufferHeight = 0;
        }
    }

    private static void RestoreConsoleLayout()
    {
        if (preferredWindowWidth <= 0 || preferredWindowHeight <= 0 ||
            preferredBufferWidth <= 0 || preferredBufferHeight <= 0)
        {
            return;
        }

        try
        {
            int bufferWidth = Math.Max(preferredBufferWidth, preferredWindowWidth);
            int bufferHeight = Math.Max(preferredBufferHeight, preferredWindowHeight);

            if (Console.BufferWidth != bufferWidth || Console.BufferHeight != bufferHeight)
            {
                Console.SetBufferSize(bufferWidth, bufferHeight);
            }

            if (Console.WindowWidth != preferredWindowWidth || Console.WindowHeight != preferredWindowHeight)
            {
                Console.SetWindowSize(preferredWindowWidth, preferredWindowHeight);
            }
        }
        catch (Exception)
        {
            // Some console hosts refuse resizing while redirected or maximized.
        }
    }

    private static string Script(string name)
    {
        string path = Path.Combine(toolsDir, name);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("Script não encontrado", path);
        }
        return path;
    }

    private static string Ask(string label)
    {
        return Ask(label, null, null);
    }

    private static string AskMenuOption(string label)
    {
        return AskMenuOption(label, null);
    }

    private static string AskMenuOption(string label, string defaultValue)
    {
        if (!String.IsNullOrEmpty(defaultValue))
        {
            Console.Write(label + " [" + defaultValue + "]: ");
        }
        else
        {
            Console.Write(label + ": ");
        }

        string value = Console.ReadLine();
        if (String.IsNullOrWhiteSpace(value))
        {
            value = defaultValue;
        }

        if (String.IsNullOrWhiteSpace(value))
        {
            throw new Exception("Valor obrigatório não informado: " + label);
        }

        return value.Trim();
    }

    private static string Ask(string label, string defaultValue)
    {
        return Ask(label, defaultValue, null);
    }

    private static string Ask(string label, string defaultValue, string example)
    {
        if (!String.IsNullOrEmpty(example))
        {
            Console.WriteLine(label + ":");
            Console.WriteLine("  Exemplo: " + example);
            if (!String.IsNullOrEmpty(defaultValue))
            {
                Console.WriteLine("  Padrão sugerido: " + defaultValue);
            }
            Console.WriteLine("  Digite 0 para voltar ao menu principal.");
            Console.Write("  Valor: ");
        }
        else
        {
            Console.WriteLine(label + ":");
            if (!String.IsNullOrEmpty(defaultValue))
            {
                Console.WriteLine("  Padrão sugerido: " + defaultValue);
            }
            Console.WriteLine("  Digite 0 para voltar ao menu principal.");
            Console.Write("  Valor: ");
        }

        string value = Console.ReadLine();
        if (value != null && value.Trim() == "0")
        {
            returnToMainMenu = true;
            skipPause = true;
            throw new OperationCanceledException("Voltando ao menu principal.");
        }

        if (String.IsNullOrWhiteSpace(value))
        {
            value = defaultValue;
        }

        if (String.IsNullOrWhiteSpace(value))
        {
            throw new Exception("Valor obrigatório não informado: " + label);
        }

        return value.Trim('"').Trim();
    }

    private static string AskExistingFile(string label)
    {
        return AskExistingFile(label, null);
    }

    private static string AskExistingFile(string label, string example)
    {
        while (true)
        {
            string path = Ask(label, null, example);
            if (File.Exists(path))
            {
                return Path.GetFullPath(path);
            }
            Console.WriteLine("Arquivo não encontrado: " + path);
        }
    }

    private static string AskExistingPngFile(string label, string example)
    {
        while (true)
        {
            string path = AskExistingFile(label, example);
            if (String.Equals(Path.GetExtension(path), ".png", StringComparison.OrdinalIgnoreCase))
            {
                return path;
            }
            Console.WriteLine("Formato inválido. Use uma imagem .png.");
        }
    }

    private static string AskDirectory(string label, string defaultValue, bool createIfMissing)
    {
        return AskDirectory(label, defaultValue, createIfMissing, null);
    }

    private static string AskDirectory(string label, string defaultValue, bool createIfMissing, string example)
    {
        while (true)
        {
            string path = Ask(label, defaultValue, example);
            if (Directory.Exists(path))
            {
                return Path.GetFullPath(path);
            }
            if (createIfMissing)
            {
                Directory.CreateDirectory(path);
                return Path.GetFullPath(path);
            }
            Console.WriteLine("Pasta não encontrada: " + path);
        }
    }

    private static bool AskYesNo(string label, bool defaultValue)
    {
        string suffix = defaultValue ? "S/n" : "s/N";
        Console.Write(label + " [" + suffix + "]: ");
        string value = Console.ReadLine();
        if (String.IsNullOrWhiteSpace(value))
        {
            return defaultValue;
        }
        value = value.Trim().ToLowerInvariant();
        return value == "s" || value == "sim" || value == "y" || value == "yes";
    }

    private static string Q(string value)
    {
        return "\"" + value.Replace("\"", "\\\"") + "\"";
    }

    private static void EnsureParentDirectory(string path)
    {
        string parent = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!String.IsNullOrEmpty(parent) && !Directory.Exists(parent))
        {
            Directory.CreateDirectory(parent);
        }
    }

    private static void Pause()
    {
        Console.WriteLine();
        Console.WriteLine("Pressione ENTER para continuar...");
        Console.ReadLine();
    }
}
