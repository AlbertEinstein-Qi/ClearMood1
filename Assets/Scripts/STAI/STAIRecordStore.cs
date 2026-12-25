using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace ClearMood.STAI
{
    [Serializable]
    public sealed class STAIAnswer
    {
        public string itemId;
        public string scale;
        public int order;
        public bool reverseScored;
        public int rawResponse;
        public int scoredValue = -1;
        public string responseLabel = "";
        public string firstPresentedUtc = "";
        public double firstPresentedSessionSeconds = -1;
        public string firstResponseUtc = "";
        public double firstResponseSeconds = -1;
        public string lastResponseUtc = "";
        public double lastResponseSessionSeconds = -1;
        public int changeCount;
    }

    [Serializable]
    public sealed class STAIResult
    {
        public string schemaVersion = "STAI_UI_1.2";
        public string sessionId;
        public string attemptId;
        public string phase = "POST_VAS1";
        public string form;
        public string instrumentVersion;
        public string sourceReference;
        public string startedUtc;
        public string endedUtc = "";
        public double startedSessionSeconds;
        public double endedSessionSeconds = -1;
        public double polarElapsedSeconds = -1;
        public float precedingVAS1 = -1f;
        public float precedingVAS = -1f;
        public string precedingVASPhase;
        public string precedingRatingInstrument = "VAS_1_100_LEGACY";
        public string relatedCBTSessionId;
        public string status = "in_progress";
        public bool hasValidScores;
        public int stateScore = -1;
        public int traitScore = -1;
        public int missingCount;
        public STAIAnswer[] answers;

        public bool CalculateScores()
        {
            int states = 0, traits = 0, stateTotal = 0, traitTotal = 0;
            missingCount = 0;
            foreach (STAIAnswer answer in answers)
            {
                if (answer.rawResponse < 1 || answer.rawResponse > 4)
                { missingCount++; answer.scoredValue = -1; continue; }
                answer.scoredValue = STAIBankData.ScoreItem(answer.rawResponse, answer.reverseScored);
                if (answer.scale == STAIScale.State.ToString()) { states++; stateTotal += answer.scoredValue; }
                else if (answer.scale == STAIScale.Trait.ToString()) { traits++; traitTotal += answer.scoredValue; }
                else { missingCount++; }
            }
            hasValidScores = missingCount == 0 && states == 20 &&
                (form == STAIForm.State20.ToString() ? traits == 0 : traits == 20);
            stateScore = hasValidScores ? stateTotal : -1;
            traitScore = hasValidScores && traits == 20 ? traitTotal : -1;
            return hasValidScores;
        }
    }

    // This clock spans attempts in the same player process, including pauses.
    public static class STAISessionClock
    {
        private static readonly Stopwatch Clock = Stopwatch.StartNew();
        public static double Seconds => Clock.Elapsed.TotalSeconds;
        public static string Utc => DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
    }

    public sealed class STAIRecordStore
    {
        [Serializable]
        private sealed class EventRecord
        {
            public string sessionId;
            public string attemptId;
            public string phase;
            public string type;
            public string utc;
            public double sessionSeconds;
            public string itemId;
            public int response;
        }

        private readonly STAIResult result;
        private readonly string stem;
        private readonly bool compactExport;
        private static readonly Encoding Utf8 = new UTF8Encoding(false);
        public string ResultPath => compactExport ? CsvPath : stem + ".json";
        public string EventPath => stem + ".jsonl";
        public string CsvPath => stem + ".csv";

        public static string DefaultDirectory
        {
            get
            {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
                return @"D:\AA-My_research_project\PolarBridge\exports";
#else
                return Path.Combine(Application.persistentDataPath, "STAIRecords");
#endif
            }
        }

        public STAIRecordStore(STAIResult record, string directory = null)
        {
            result = record;
            compactExport = directory == null;
            directory = directory ?? DefaultDirectory;
            Directory.CreateDirectory(directory);
            string prefix = record.phase == "BASELINE_0" ? "STAI-0" : record.phase == "POST_VAS1" ? "STAI-pre"
                : record.phase == "POST_VAS3" ? "STAI-post" : "stai_" + SafePart(record.phase);
            if (compactExport)
            {
                string participantId;
                if (!global::VASPolarBridgeLogger.TryGetActiveParticipant(out participantId))
                    participantId = SafePart(record.sessionId);
                stem = Path.Combine(directory, prefix + "-" + SafePart(participantId));
            }
            else
            {
                stem = Path.Combine(
                    directory,
                    prefix + "_" + SafePart(record.sessionId) + "_" + record.attemptId);
            }
        }

        public void Save(string eventType, string itemId = "", int response = 0)
        {
            if (!compactExport)
            {
                File.AppendAllText(EventPath, JsonUtility.ToJson(new EventRecord
                {
                    sessionId = result.sessionId, attemptId = result.attemptId, phase = result.phase, type = eventType,
                    utc = STAISessionClock.Utc, sessionSeconds = STAISessionClock.Seconds,
                    itemId = itemId, response = response
                }) + Environment.NewLine, Utf8);
                WriteSnapshot(ResultPath, JsonUtility.ToJson(result, true));
            }

            // 正式实验只在完整提交后生成一张最终 CSV，不再输出 JSON/JSONL 和过程快照。
            if (compactExport && result.status != "completed") return;

            var csv = new StringBuilder();
            csv.AppendLine("session_id,attempt_id,phase,form,instrument_version,status,item_id,scale,order,raw_response,response_label,reverse_scored,scored_value,state_score,trait_score,missing_count,first_response_s,last_response_utc,preceding_vas_phase,preceding_vas,related_cbt_session_id,started_utc,ended_utc,polar_elapsed_s,preceding_rating_instrument");
            foreach (STAIAnswer answer in result.answers)
            {
                string[] fields =
                {
                    result.sessionId, result.attemptId, result.phase, result.form, result.instrumentVersion,
                    result.status, answer.itemId, answer.scale, answer.order.ToString(),
                    answer.rawResponse == 0 ? "" : answer.rawResponse.ToString(), answer.responseLabel,
                    answer.reverseScored ? "1" : "0", answer.scoredValue < 0 ? "" : answer.scoredValue.ToString(),
                    result.stateScore < 0 ? "" : result.stateScore.ToString(),
                    result.traitScore < 0 ? "" : result.traitScore.ToString(), result.missingCount.ToString(),
                    answer.firstResponseSeconds < 0 ? "" : answer.firstResponseSeconds.ToString("F6", CultureInfo.InvariantCulture),
                    answer.lastResponseUtc, result.precedingVASPhase,
                    result.precedingVAS < 0 ? "" : result.precedingVAS.ToString("F3", CultureInfo.InvariantCulture),
                    result.relatedCBTSessionId,
                    result.startedUtc,
                    result.endedUtc,
                    result.polarElapsedSeconds < 0
                        ? ""
                        : result.polarElapsedSeconds.ToString("F3", CultureInfo.InvariantCulture),
                    result.precedingRatingInstrument
                };
                for (int i = 0; i < fields.Length; i++) fields[i] = CsvEscape(fields[i]);
                csv.AppendLine(string.Join(",", fields));
            }
            WriteSnapshot(CsvPath, csv.ToString());
        }

        private static void WriteSnapshot(string path, string content)
        {
            string temporary = path + ".tmp";
            File.WriteAllText(temporary, content, Utf8);
            if (File.Exists(path)) File.Replace(temporary, path, null);
            else File.Move(temporary, path);
        }

        private static string CsvEscape(string value)
        {
            return "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";
        }

        private static string SafePart(string value)
        {
            var text = new StringBuilder();
            foreach (char c in value ?? "anonymous")
                text.Append(char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : '_');
            return text.ToString();
        }
    }
}
