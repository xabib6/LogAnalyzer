using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

public enum SortBy
{
    CountDesc,
    TotalTimeDesc,
    AverageTimeDesc,
    MaxTimeDesc,
    PathAsc
}

public static class RequestPathAnalyzer
{
    private static readonly Regex PathRegex = new Regex(@"\[RequestPath:(?<path>[^\]]+)\]", RegexOptions.Compiled);
    private static readonly Regex TimeRegex = new Regex(@"(?<time>\d+\.?\d*)ms$", RegexOptions.Compiled);
    private static readonly Regex GuidRegex = new Regex(@"[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}", RegexOptions.Compiled);
    private static readonly Regex NumberInPathRegex = new Regex(@"(?<=/)\d+(?=/|$|\?|#)", RegexOptions.Compiled);

    public static IEnumerable<RequestStat> AnalyzeRequests(IEnumerable<string> lines, SortBy sortBy = SortBy.CountDesc)
    {
        var results = lines
            .Select(ParseLine)
            .Where(x => x != null)
            .Select(x => x!.Value)
            .GroupBy(x => x.NormalizedPath)
            .Select(group =>
            {
                var times = group.Select(x => x.TimeMs).OrderBy(t => t).ToArray();
                var count = times.Length;
                return new RequestStat
                {
                    Path = group.Key,
                    Count = group.Count(),
                    TotalTimeS = Math.Round(group.Sum(x => x.TimeMs) / 1000, 1),
                    AverageTimeMs = Math.Round(group.Average(x => x.TimeMs), 2),
                    MaxTimeMs = Math.Round(group.Max(x => x.TimeMs), 2),
                    MaxTimeTimeSpan = group.MaxBy(x => x.TimeMs).timeSpan,
                    MedianTimeMs = Math.Round(CalculateMedian(times), 4),
                    Percentile99TimeMs = Math.Round(CalculatePercentile(times, 0.99), 4),
                    UniqueOriginalPaths = group.Select(x => x.OriginalPath).Distinct().Count()
                };
            })
            .SortResults(sortBy);

        return results;
    }

    private static IEnumerable<RequestStat> SortResults(this IEnumerable<RequestStat> results, SortBy sortBy)
    {
        return sortBy switch
        {
            SortBy.CountDesc => results.OrderByDescending(x => x.Count).ThenBy(x => x.Path),
            SortBy.TotalTimeDesc => results.OrderByDescending(x => x.TotalTimeS).ThenBy(x => x.Path),
            SortBy.AverageTimeDesc => results.OrderByDescending(x => x.AverageTimeMs).ThenBy(x => x.Path),
            SortBy.MaxTimeDesc => results.OrderByDescending(x => x.MaxTimeMs).ThenBy(x => x.Path),
            SortBy.PathAsc => results.OrderBy(x => x.Path),
            _ => results.OrderByDescending(x => x.Count).ThenBy(x => x.Path)
        };
    }

    private static double CalculatePercentile(double[] values, double percentile)
    {
        if (values.Length == 0)
            return 0;

        var index = (int)Math.Ceiling(percentile * values.Length) - 1;
        index = Math.Max(0, Math.Min(index, values.Length - 1));
        return values[index];
    }

    private static double CalculateMedian(double[] values)
    {
        if (values.Length == 0)
            return 0;

        var middle = values.Length / 2;

        if (values.Length % 2 == 0)
            return (values[middle - 1] + values[middle]) / 2.0;
        else
            return values[middle];
    }

    private static (string OriginalPath, string NormalizedPath, double TimeMs, string timeSpan)? ParseLine(string line)
    {
        var pathMatch = PathRegex.Match(line);
        var timeMatch = TimeRegex.Match(line);

        if (!pathMatch.Success || !timeMatch.Success)
            return null;
        var timeSpan = line.Substring(0, 12);
        var originalPath = pathMatch.Groups["path"].Value;
        var normalizedPath = NormalizePath(originalPath);

        if (!double.TryParse(timeMatch.Groups["time"].Value.Replace(".", ","), out var timeMs))
            return null;

        return (originalPath, normalizedPath, timeMs, timeSpan);
    }

    private static string NormalizePath(string path)
    {
        if (string.IsNullOrEmpty(path))
            return path;

        var normalized = GuidRegex.Replace(path, "{guid}");
        normalized = NumberInPathRegex.Replace(normalized, "{int}");

        return normalized;
    }
}

public class RequestStat
{
    public string Path { get; set; }
    public int Count { get; set; }
    public double TotalTimeS { get; set; }
    public double AverageTimeMs { get; set; }
    public double MedianTimeMs { get; set; }
    public double Percentile99TimeMs { get; set; }
    public double MaxTimeMs { get; set; }
    public int UniqueOriginalPaths { get; set; }
    public string MaxTimeTimeSpan { get; set; }
}