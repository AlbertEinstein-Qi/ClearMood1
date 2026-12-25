using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// 将四次 VAS 确认值写入当前 PolarBridge 记录，并使用同一横坐标秒数。
/// PolarBridge 运行后会创建 polar_active_session.csv 作为进程间同步文件。
/// </summary>
public static class VASPolarBridgeLogger
{
    private const string ExportDirectory =
        @"D:\AA-My_research_project\PolarBridge\exports";
    private const string ActiveSessionFileName = "polar_active_session.csv";
    private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);
    private static bool missingSessionWarningReported;

    // Keep ordinal ratings separate from legacy 1-100 files and their analysis scripts.
    public static bool RecordFourPoint(string stage, int value, string sessionId, double responseSeconds)
    {
        if (value < 1 || value > 4 || string.IsNullOrWhiteSpace(sessionId)) return false;
        string timestamp = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        double monotonicSeconds = Time.realtimeSinceStartupAsDouble;
        bool linked = TryReadActiveSession(out string runId, out long startedAt,
            out _, out string participantId);
        double elapsed = linked
            ? Math.Max(0d, (DateTimeOffset.Parse(timestamp, CultureInfo.InvariantCulture)
                .ToUnixTimeMilliseconds() - startedAt) / 1000d) : -1d;
        var safeSession = new StringBuilder();
        foreach (char c in sessionId)
            safeSession.Append(char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : '_');
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        string directory = ExportDirectory;
#else
        string directory = Path.Combine(Application.persistentDataPath, "AnxietyRatings");
#endif
        string path = Path.Combine(directory, "Anxiety4-" + safeSession + ".csv");
        try
        {
            Directory.CreateDirectory(directory);
            bool needsHeader = !File.Exists(path) || new FileInfo(path).Length == 0;
            using (var stream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.Read))
            using (var writer = new StreamWriter(stream, Utf8NoBom))
            {
                if (needsHeader)
                    writer.WriteLine("session_id,run_id,participant_id,stage,instrument_version,scale_min,scale_max,response_value,response_label,response_status,response_time_s,recorded_at,monotonic_app_s,polar_elapsed_s");
                writer.WriteLine(string.Join(",",
                    EscapeCsv(sessionId), EscapeCsv(runId), EscapeCsv(participantId), EscapeCsv(stage),
                    ClearMood.FourPointAnxietyOptions.InstrumentVersion, "1", "4",
                    value.ToString(CultureInfo.InvariantCulture),
                    EscapeCsv(ClearMood.FourPointAnxietyOptions.ResponseLabel(value)), "confirmed",
                    Math.Max(0d, responseSeconds).ToString("F6", CultureInfo.InvariantCulture),
                    timestamp, monotonicSeconds.ToString("F6", CultureInfo.InvariantCulture),
                    elapsed.ToString("F3", CultureInfo.InvariantCulture)));
            }
            Debug.Log(stage + " four-point anxiety rating saved: " + path);
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError("Four-point anxiety rating could not be saved: " + exception.Message);
            return false;
        }
    }

    public static void Record(string stage, float rawValue)
    {
        int value = Mathf.Clamp(Mathf.RoundToInt(rawValue), 1, 100);
        long utcMilliseconds = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        string recordedAt = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);

        Directory.CreateDirectory(ExportDirectory);
        if (TryReadActiveSession(
            out string runId,
            out long startedAtUtcMilliseconds,
            out string vasCsvPath,
            out _))
        {
            double elapsedSeconds = Math.Max(
                0d,
                (utcMilliseconds - startedAtUtcMilliseconds) / 1000d);
            AppendRecord(
                vasCsvPath,
                runId,
                stage,
                value,
                elapsedSeconds,
                recordedAt);
            Debug.Log(
                $"{stage} VAS={value}，Polar 横坐标={elapsedSeconds:F3}s，已保存：{vasCsvPath}");
            return;
        }

        // PolarBridge 没有运行时仍保留分数，但 elapsed_s=-1 表示无法与曲线对齐。
        string unmatchedPath = Path.Combine(
            ExportDirectory,
            "polar_vas_unmatched.csv");
        AppendRecord(
            unmatchedPath,
            "NO_ACTIVE_POLAR_SESSION",
            stage,
            value,
            -1d,
            recordedAt);
        if (!missingSessionWarningReported)
        {
            missingSessionWarningReported = true;
            Debug.LogWarning(
                "未找到正在运行的 PolarBridge 记录。VAS 已保存到 polar_vas_unmatched.csv，" +
                "但无法对应 RR/RMSSD 横坐标。请先运行 PolarBridge/main.py。" );
        }
    }

    public static bool TryGetActiveParticipant(out string participantId)
    {
        return TryReadActiveSession(out _, out _, out _, out participantId);
    }

    public static double GetPolarElapsedSeconds(string utcTimestamp)
    {
        if (!TryReadActiveSession(
            out _, out long startedAtUtcMilliseconds, out _, out _))
            return -1d;
        if (!DateTimeOffset.TryParse(
            utcTimestamp,
            CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind,
            out DateTimeOffset timestamp))
            return -1d;
        return Math.Max(
            0d,
            (timestamp.ToUnixTimeMilliseconds() - startedAtUtcMilliseconds) / 1000d);
    }

    private static bool TryReadActiveSession(
        out string runId,
        out long startedAtUtcMilliseconds,
        out string vasCsvPath,
        out string participantId)
    {
        runId = string.Empty;
        startedAtUtcMilliseconds = 0L;
        vasCsvPath = string.Empty;
        participantId = string.Empty;
        string sessionPath = Path.Combine(ExportDirectory, ActiveSessionFileName);

        try
        {
            if (!File.Exists(sessionPath)) return false;
            string[] lines = File.ReadAllLines(sessionPath, Encoding.UTF8);
            if (lines.Length < 2) return false;

            string[] fields = lines[1].Split(new[] { ',' }, 4);
            if (fields.Length != 4) return false;
            runId = fields[0].Trim();
            vasCsvPath = fields[2].Trim();
            participantId = fields[3].Trim();
            return !string.IsNullOrWhiteSpace(runId) &&
                long.TryParse(
                    fields[1].Trim(),
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out startedAtUtcMilliseconds) &&
                !string.IsNullOrWhiteSpace(vasCsvPath) &&
                !string.IsNullOrWhiteSpace(participantId);
        }
        catch (Exception exception)
        {
            Debug.LogError("读取 Polar 活动记录失败：" + exception.Message);
            return false;
        }
    }

    private static void AppendRecord(
        string path,
        string runId,
        string stage,
        int value,
        double elapsedSeconds,
        string recordedAt)
    {
        try
        {
            bool needsHeader = !File.Exists(path) || new FileInfo(path).Length == 0;
            using (var stream = new FileStream(
                path,
                FileMode.Append,
                FileAccess.Write,
                FileShare.ReadWrite))
            using (var writer = new StreamWriter(stream, Utf8NoBom))
            {
                if (needsHeader)
                    writer.WriteLine("run_id,stage,vas_value,elapsed_s,recorded_at");
                writer.WriteLine(string.Join(
                    ",",
                    EscapeCsv(runId),
                    EscapeCsv(stage),
                    value.ToString(CultureInfo.InvariantCulture),
                    elapsedSeconds.ToString("F3", CultureInfo.InvariantCulture),
                    EscapeCsv(recordedAt)));
            }
        }
        catch (Exception exception)
        {
            Debug.LogError("VAS 导出失败：" + exception.Message);
        }
    }

    private static string EscapeCsv(string value)
    {
        string safeValue = value ?? string.Empty;
        if (!safeValue.Contains(",") &&
            !safeValue.Contains("\"") &&
            !safeValue.Contains("\n") &&
            !safeValue.Contains("\r"))
            return safeValue;
        return "\"" + safeValue.Replace("\"", "\"\"") + "\"";
    }
}
