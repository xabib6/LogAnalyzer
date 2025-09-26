using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;

public static class LogFileReader
{
    public static IEnumerable<string> ReadLogFilesFromZip(string zipFilePath)
    {
        var lines = new List<string>();
        var processedArchives = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        ReadZipRecursive(zipFilePath, lines, processedArchives);
        return lines;
    }

    private static void ReadZipRecursive(string zipFilePath, List<string> lines, HashSet<string> processedArchives)
    {
        if (processedArchives.Contains(zipFilePath))
            return;

        processedArchives.Add(zipFilePath);

        try
        {
            using (var archive = ZipFile.OpenRead(zipFilePath))
            {
                foreach (var entry in archive.Entries)
                {
                    if (entry.FullName.EndsWith("/") || string.IsNullOrEmpty(entry.Name))
                        continue;

                    if (Path.GetExtension(entry.Name).Equals(".zip", StringComparison.OrdinalIgnoreCase))
                    {
                        ProcessNestedZip(entry, lines, processedArchives);
                    }
                    else if (Path.GetExtension(entry.Name).Equals(".log", StringComparison.OrdinalIgnoreCase))
                    {
                        ProcessLogFile(entry, lines);
                    }
                }
            }
        }
        catch (Exception) { }
    }

    private static void ProcessNestedZip(ZipArchiveEntry zipEntry, List<string> lines, HashSet<string> processedArchives)
    {
        try
        {
            string tempFilePath = Path.GetTempFileName();
            try
            {
                zipEntry.ExtractToFile(tempFilePath, overwrite: true);
                ReadZipRecursive(tempFilePath, lines, processedArchives);
            }
            finally
            {
                if (File.Exists(tempFilePath))
                    File.Delete(tempFilePath);
            }
        }
        catch (Exception) { }
    }

    private static void ProcessLogFile(ZipArchiveEntry logEntry, List<string> lines)
    {
        try
        {
            using (var stream = logEntry.Open())
            using (var reader = new StreamReader(stream))
            {
                string? line;
                while ((line = reader.ReadLine()) != null)
                {
                   // if (line.Contains("eventshub") || !line.Contains("Request finished"))
                   //     continue;
                    lines.Add(line);
                }
            }
        }
        catch (Exception) { }
    }
}