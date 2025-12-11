using System;
using System.IO;
using System.Text;
using System.Diagnostics;

namespace BFolderMover
{
    internal class Program
    {
        static string FolderA = @"C:\A";
        static string FolderC = @"C:\C";
        static string FolderBName = "debug";
        static string ServerAppPath = @"C:\C\debug\AnyDesk.exe"; // Serverqəbul-un tam yolu

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;

            string folderB_inA = Path.Combine(FolderA, FolderBName);
            string folderB_inC = Path.Combine(FolderC, FolderBName);

            // Əgər C qovluğunda debug varsa
            if (Directory.Exists(folderB_inC))
            {
                foreach (var file in Directory.GetFiles(folderB_inC, "*", SearchOption.AllDirectories))
                {
                    if (IsFileLocked(file, out Process[] lockingProcesses))
                    {
                        Console.WriteLine($"Xəbərdarlıq: Açıq fayl tapıldı -> {file}");
                        foreach (var proc in lockingProcesses)
                        {
                            try
                            {
                                Console.WriteLine($"Prosesi bağlayıram: {proc.ProcessName}");
                                proc.Kill();
                                proc.WaitForExit(2000);
                                Console.WriteLine($"Bağlandı: {proc.ProcessName}");
                            }
                            catch
                            {
                                Console.WriteLine($"Xəbərdarlıq: {proc.ProcessName} bağlana bilmədi!");
                            }
                        }
                    }
                }

                // Qovluğun adını tarixlə dəyişdir
                string baseName = FolderBName + DateTime.Now.ToString("dd.MM.yyyy");
                string newPath = Path.Combine(FolderC, baseName);
                int counter = 1;
                while (Directory.Exists(newPath))
                {
                    newPath = Path.Combine(FolderC, $"{baseName}({counter})");
                    counter++;
                }

                Directory.Move(folderB_inC, newPath);
                Console.WriteLine($"C qovluğundakı {FolderBName} adı dəyişdirildi: {Path.GetFileName(newPath)}");
            }

            // A qovluğundakı debug-nin kopyasını C-yə əlavə et
            if (Directory.Exists(folderB_inA))
            {
                CopyDirectory(folderB_inA, folderB_inC);
                Console.WriteLine($"A qovluğundakı {FolderBName} C qovluğuna kopyalandı (adı dəyişmədi).");
            }
            else
            {
                Console.WriteLine($"A qovluğunda {FolderBName} tapılmadı.");
            }

            // Serverqəbul proqramını yenidən işə sal
            try
            {
                if (File.Exists(ServerAppPath))
                {
                    Process.Start(ServerAppPath);
                    Console.WriteLine("Serverqəbul proqramı yenidən işə salındı.");
                }
                else
                {
                    Console.WriteLine("Xəbərdarlıq: Serverqəbul proqramı tapılmadı!");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Serverqəbul proqramını işə salmaq mümkün olmadı: {ex.Message}");
            }
        }

        static bool IsFileLocked(string filePath, out Process[] lockingProcesses)
        {
            lockingProcesses = Array.Empty<Process>();
            try
            {
                using (FileStream stream = File.Open(filePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                {
                }
                return false;
            }
            catch (IOException)
            {
                lockingProcesses = GetProcessesUsingFile(filePath);
                return true;
            }
        }

        static Process[] GetProcessesUsingFile(string filePath)
        {
            Process[] allProcesses = Process.GetProcesses();
            var lockingProcs = new System.Collections.Generic.List<Process>();

            foreach (var proc in allProcesses)
            {
                try
                {
                    foreach (ProcessModule module in proc.Modules)
                    {
                        if (string.Equals(module.FileName, filePath, StringComparison.InvariantCultureIgnoreCase))
                        {
                            lockingProcs.Add(proc);
                        }
                    }
                }
                catch { }
            }

            return lockingProcs.ToArray();
        }

        public static void CopyDirectory(string sourceDir, string destDir)
        {
            Directory.CreateDirectory(destDir);

            foreach (string file in Directory.GetFiles(sourceDir))
            {
                string destFile = Path.Combine(destDir, Path.GetFileName(file));
                File.Copy(file, destFile, overwrite: true);
            }

            foreach (string dir in Directory.GetDirectories(sourceDir))
            {
                string destSubDir = Path.Combine(destDir, Path.GetFileName(dir));
                CopyDirectory(dir, destSubDir);
            }
        }
    }
}
