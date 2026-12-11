using System;
using System.IO;

namespace TemplateTweaker
{
    public static class Program
    {
        public static void Main()
        {
            var sourceFolders = new[] 
            {
                "CommonProjectTemplates/OpenSilverApplication.Browser",
                "CommonProjectTemplates/OpenSilverApplication.Simulator",
                "CommonProjectTemplates/OpenSilverApplication.MauiHybrid",
                "CommonProjectTemplates/OpenSilverApplication.Photino"
                // Add more sources if needed...
            };

            // List all the template folders that should receive the "common" content:
            var destinationFolders = new[]
            {
                "C#/OpenSilverApplication",
                "F#/OpenSilverApplication",
                "VB/OpenSilverApplication"
                // Add more destinations if needed...
            };

            foreach (var sourceFolder in sourceFolders)
            {
                if (!Directory.Exists(sourceFolder))
                {
                    Console.WriteLine($"[WARN] Source folder not found: {sourceFolder}");
                    continue;
                }

                // We'll copy the entire directory named sourceFolder into each destination.
                var subfolderName = Path.GetFileName(sourceFolder);

                foreach (var destFolder in destinationFolders)
                {
                    if (!Directory.Exists(destFolder))
                    {
                        Console.WriteLine($"[WARN] Destination folder not found: {destFolder}");
                        continue;
                    }

                    var finalPath = Path.Combine(destFolder, subfolderName);

                    // 1) Remove any existing folder to avoid stale files
                    if (Directory.Exists(finalPath))
                    {
                        Console.WriteLine($"Removing existing folder: {finalPath}");
                        Directory.Delete(finalPath, recursive: true);
                    }

                    // 2) Copy the folder
                    Console.WriteLine($"Copying '{sourceFolder}' into '{destFolder}'...");
                    DirectoryCopy(sourceFolder, finalPath);
                }
            }

            Console.WriteLine("All done!");
        }

        /// <summary>
        /// Recursively copies a directory (all subdirs/files) to a new location.
        /// </summary>
        private static void DirectoryCopy(string sourceDir, string destDir)
        {
            // Create destination directory
            Directory.CreateDirectory(destDir);

            // Copy all files in the current level
            foreach (var file in Directory.GetFiles(sourceDir))
            {
                var fileName = Path.GetFileName(file);
                var destFile = Path.Combine(destDir, fileName);
                File.Copy(file, destFile, overwrite: true);

                // File.Copy keeps the source timestamp, which can be older than the existing .nupkg;
                // GenerateNuspec would then consider the package up to date and skip repacking.
                File.SetLastWriteTimeUtc(destFile, DateTime.UtcNow);
            }

            // Copy all subdirectories (recursively)
            foreach (var subDir in Directory.GetDirectories(sourceDir))
            {
                var subDirName = Path.GetFileName(subDir);
                var destSubDir = Path.Combine(destDir, subDirName);
                DirectoryCopy(subDir, destSubDir);
            }
        }
    }
}
