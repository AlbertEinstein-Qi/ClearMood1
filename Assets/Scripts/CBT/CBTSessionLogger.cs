using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEngine;

namespace ClearMood.CBT
{
    public sealed class CBTSessionLogger
    {
        [Serializable]
        private sealed class Record
        {
            public string sessionId;
            public string flowVersion;
            public string experimentMode;
            public string eventType;
            public string stage;
            public string optionId;
            public string branchId;
            public string responseStatus;
            public string presentedSupport;
            public string supportReason;
            public string utcTimestamp;
            public double monotonicSessionSeconds;
            public double effectiveSessionSeconds;
            public double pausedSeconds;
            public double reactionTimeSeconds;
            public long decisionUtcUnixMilliseconds;
            public double decisionMonotonicSeconds;
        }

        private readonly string sessionId;
        private readonly string flowVersion;
        private readonly string experimentMode;
        private readonly Stopwatch stopwatch;
        private readonly UTF8Encoding utf8 = new UTF8Encoding(false);
        private bool writeFailureReported;

        public string FilePath { get; }
        public double MonotonicSeconds => stopwatch.Elapsed.TotalSeconds;

        public CBTSessionLogger(
            string anonymousSessionId,
            string version,
            CBTExperimentMode mode)
        {
            sessionId = anonymousSessionId;
            flowVersion = version;
            experimentMode = mode.ToString();
            stopwatch = Stopwatch.StartNew();

            string directory = Path.Combine(Application.persistentDataPath, "CBTLogs");
            Directory.CreateDirectory(directory);
            FilePath = Path.Combine(directory, "cbt_" + SanitizeFilePart(sessionId) + ".jsonl");
        }

        public void Log(
            string eventType,
            CBTStage stage,
            double effectiveSeconds,
            double pausedSeconds,
            string optionId = "",
            string branchId = "",
            string responseStatus = "",
            CBTSupportLevel presentedSupport = CBTSupportLevel.Standard,
            string supportReason = "",
            double reactionTimeSeconds = -1d,
            long decisionUtcUnixMilliseconds = 0,
            double decisionMonotonicSeconds = 0d)
        {
            var record = new Record
            {
                sessionId = sessionId,
                flowVersion = flowVersion,
                experimentMode = experimentMode,
                eventType = eventType ?? string.Empty,
                stage = stage.ToString(),
                optionId = optionId ?? string.Empty,
                branchId = branchId ?? string.Empty,
                responseStatus = responseStatus ?? string.Empty,
                presentedSupport = presentedSupport.ToString(),
                supportReason = supportReason ?? string.Empty,
                utcTimestamp = DateTime.UtcNow.ToString("O"),
                monotonicSessionSeconds = MonotonicSeconds,
                effectiveSessionSeconds = effectiveSeconds,
                pausedSeconds = pausedSeconds,
                reactionTimeSeconds = reactionTimeSeconds,
                decisionUtcUnixMilliseconds = decisionUtcUnixMilliseconds,
                decisionMonotonicSeconds = decisionMonotonicSeconds
            };

            try
            {
                File.AppendAllText(FilePath, JsonUtility.ToJson(record) + Environment.NewLine, utf8);
            }
            catch (Exception exception)
            {
                if (writeFailureReported) return;
                writeFailureReported = true;
                UnityEngine.Debug.LogError("CBT log write failed: " + exception.Message);
            }
        }

        private static string SanitizeFilePart(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "anonymous";
            var builder = new StringBuilder(value.Length);
            foreach (char character in value)
            {
                bool allowed = char.IsLetterOrDigit(character) || character == '-' || character == '_';
                builder.Append(allowed ? character : '_');
            }
            return builder.ToString();
        }
    }
}
