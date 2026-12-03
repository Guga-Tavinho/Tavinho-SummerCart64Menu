using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
#if GUI
using System.Windows.Forms;
#endif

// Executável único: extrai o payload.zip embutido para %LOCALAPPDATA% e abre
// a ferramenta. Compilado sem GUI abre o menu de console (N64BoxartTools.exe);
// compilado com /define:GUI abre a interface gráfica (N64BoxartToolsGui.exe).
internal static class MultiToolsSummerCart64Standalone
{
#if GUI
    private const string AppName = "N64BoxartToolsGui.exe";
#else
    private const string AppName = "N64BoxartTools.exe";
#endif

    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            string exePath = Assembly.GetExecutingAssembly().Location;
            FileInfo exeInfo = new FileInfo(exePath);
            string stamp = exeInfo.Length.ToString("x") + "_" + exeInfo.LastWriteTimeUtc.Ticks.ToString("x");
            string extractRoot = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MultiToolsSummerCart64",
                stamp
            );

            string appExe = Path.Combine(extractRoot, "tools", AppName);
            if (!File.Exists(appExe))
            {
                if (Directory.Exists(extractRoot))
                {
                    Directory.Delete(extractRoot, true);
                }
                Directory.CreateDirectory(extractRoot);
                ExtractPayload(extractRoot);
                RemoveOldExtractions(extractRoot);
            }

            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = appExe;
            psi.WorkingDirectory = extractRoot;
            psi.UseShellExecute = false;

            using (Process process = Process.Start(psi))
            {
#if GUI
                return 0;
#else
                process.WaitForExit();
                return process.ExitCode;
#endif
            }
        }
        catch (Exception ex)
        {
#if GUI
            MessageBox.Show("Erro ao iniciar o Multi Tools SummerCart64:\n\n" + ex.Message,
                "Multi Tools SummerCart64", MessageBoxButtons.OK, MessageBoxIcon.Error);
#else
            Console.Error.WriteLine("Erro ao iniciar o Multi Tools SummerCart64:");
            Console.Error.WriteLine(ex.Message);
            Console.Error.WriteLine();
            Console.Error.WriteLine("Pressione ENTER para sair...");
            Console.ReadLine();
#endif
            return 1;
        }
    }

    // Cada versão do executável extrai ~240 MB numa pasta própria. Ao extrair uma
    // versão nova, apaga as antigas (pastas "<tamanho>_<data>" em hexadecimal).
    // Pastas em uso por outra janela aberta falham ao apagar e ficam para depois.
    private static void RemoveOldExtractions(string currentRoot)
    {
        try
        {
            string parent = Path.GetDirectoryName(currentRoot);
            foreach (string dir in Directory.GetDirectories(parent))
            {
                if (String.Equals(dir, currentRoot, StringComparison.OrdinalIgnoreCase)) continue;
                if (!System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(dir), "^[0-9a-f]+_[0-9a-f]+$")) continue;
                try { Directory.Delete(dir, true); } catch (Exception) { }
            }
        }
        catch (Exception) { }
    }

    private static void ExtractPayload(string extractRoot)
    {
        Assembly assembly = Assembly.GetExecutingAssembly();
        string payloadName = null;
        foreach (string name in assembly.GetManifestResourceNames())
        {
            if (name.EndsWith("payload.zip", StringComparison.OrdinalIgnoreCase))
            {
                payloadName = name;
                break;
            }
        }

        if (payloadName == null)
        {
            throw new FileNotFoundException("payload.zip nao foi encontrado dentro do executavel.");
        }

        string payloadPath = Path.Combine(extractRoot, "payload.zip");
        using (Stream input = assembly.GetManifestResourceStream(payloadName))
        using (FileStream output = File.Create(payloadPath))
        {
            input.CopyTo(output);
        }

        ZipFile.ExtractToDirectory(payloadPath, extractRoot);
        File.Delete(payloadPath);
    }
}
