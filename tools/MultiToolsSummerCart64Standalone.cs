using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;

internal static class MultiToolsSummerCart64Standalone
{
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

            string appExe = Path.Combine(extractRoot, "tools", "N64BoxartTools.exe");
            if (!File.Exists(appExe))
            {
                if (Directory.Exists(extractRoot))
                {
                    Directory.Delete(extractRoot, true);
                }
                Directory.CreateDirectory(extractRoot);
                ExtractPayload(extractRoot);
            }

            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = appExe;
            psi.WorkingDirectory = extractRoot;
            psi.UseShellExecute = false;

            using (Process process = Process.Start(psi))
            {
                process.WaitForExit();
                return process.ExitCode;
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Erro ao iniciar o Multi Tools SummerCart64:");
            Console.Error.WriteLine(ex.Message);
            Console.Error.WriteLine();
            Console.Error.WriteLine("Pressione ENTER para sair...");
            Console.ReadLine();
            return 1;
        }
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
