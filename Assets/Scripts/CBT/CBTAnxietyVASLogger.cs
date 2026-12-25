using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEngine;

namespace ClearMood.CBT
{
    public sealed class CBTAnxietyVASLogger
    {
        [Serializable]
        private sealed class Record
        {
            public string sessionId;
            public string flowVersion;
            public string eventType;
            public string phase;
            public float score;
            public string instrumentVersion;
            public int scaleMin = 1;
            public int scaleMax = 4;
            public string responseLabel;
            public string responseStatus;
            public string utcTimestamp;
            public double monotonicSessionSeconds;
            public double responseTimeSeconds;
        }

        private readonly string sessionId;
        private readonly Stopwatch stopwatch = Stopwatch.StartNew();
        private readonly UTF8Encoding utf8 = new UTF8Encoding(false);
        private bool writeFailureReported;

        public string FilePath { get; }
        public double MonotonicSeconds => stopwatch.Elapsed.TotalSeconds;

        public CBTAnxietyVASLogger(string anonymousSessionId)
        {
            sessionId = anonymousSessionId;
            string directory = Path.Combine(Application.persistentDataPath, "CBTLogs");
            Directory.CreateDirectory(directory);
            FilePath = Path.Combine(
                directory,
                "cbt_anxiety4_" + SanitizeFilePart(sessionId) + ".jsonl");
        }

        public void Log(
            string eventType,
            CBTAnxietyVASPhase phase,
            float score,
            string responseStatus,
            double responseTimeSeconds)
        {
            var record = new Record
            {
                sessionId = sessionId,
                flowVersion = "CBT_ANXIETY4_1.0",
                instrumentVersion = FourPointAnxietyOptions.InstrumentVersion,
                responseLabel = FourPointAnxietyOptions.ResponseLabel(Mathf.RoundToInt(score)),
                eventType = eventType ?? string.Empty,
                phase = phase.ToString(),
                score = score,
                responseStatus = responseStatus ?? string.Empty,
                utcTimestamp = DateTime.UtcNow.ToString("O"),
                monotonicSessionSeconds = MonotonicSeconds,
                responseTimeSeconds = responseTimeSeconds
            };

            try
            {
                File.AppendAllText(
                    FilePath,
                    JsonUtility.ToJson(record) + Environment.NewLine,
                    utf8);
            }
            catch (Exception exception)
            {
                if (writeFailureReported) return;
                writeFailureReported = true;
                UnityEngine.Debug.LogError("CBT VAS log write failed: " + exception.Message);
            }
        }

        private static string SanitizeFilePart(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "anonymous";
            var builder = new StringBuilder(value.Length);
            foreach (char character in value)
            {
                bool allowed = char.IsLetterOrDigit(character) ||
                    character == '-' || character == '_';
                builder.Append(allowed ? character : '_');
            }
            return builder.ToString();
        }
    }
}
