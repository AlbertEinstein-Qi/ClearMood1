using System;

namespace ClearMood.CBT
{
    public enum CBTExperimentMode
    {
        Fixed,
        Adaptive
    }

    public enum CBTSupportLevel
    {
        Standard,
        Enhanced
    }

    public enum CBTStage
    {
        None,
        Transition,
        IdentifyThought,
        FactAndInterpretation,
        ReviewEvidence,
        BalancedThought,
        SmallAction,
        Completed,
        Cancelled
    }

    public enum CBTAnxietyVASPhase
    {
        None,
        PreCBT,
        PostCBT
    }

    [Serializable]
    public struct CBTSupportDecision
    {
        public long decisionUtcUnixMilliseconds;
        public double decisionMonotonicSeconds;
        public bool isValid;
        public CBTSupportLevel supportLevel;
        public string reason;

        public CBTSupportDecision(
            long utcUnixMilliseconds,
            double monotonicSeconds,
            bool valid,
            CBTSupportLevel level,
            string decisionReason)
        {
            decisionUtcUnixMilliseconds = utcUnixMilliseconds;
            decisionMonotonicSeconds = monotonicSeconds;
            isValid = valid;
            supportLevel = level;
            reason = decisionReason;
        }
    }

    public struct CBTPresentationPage
    {
        public string text;
        public UnityEngine.AudioClip audio;

        public CBTPresentationPage(string pageText, UnityEngine.AudioClip pageAudio)
        {
            text = pageText;
            audio = pageAudio;
        }
    }
}
