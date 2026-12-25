using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace ClearMood.Breathing
{
    public enum BreathingPhase { Idle, Inhale, Exhale }

    [DisallowMultipleComponent]
    public sealed class PacedBreathingGuide : MonoBehaviour
    {
        [Header("Timing (seconds)")]
        [SerializeField, Range(60f, 90f)] private float sessionDuration = 80f;
        [SerializeField, Min(0.5f)] private float inhaleSeconds = 4f;
        [SerializeField, Min(0.5f)] private float exhaleSeconds = 6f;
        [SerializeField] private bool useUnscaledTime;
        [SerializeField] private UnityEvent onCompleted = new UnityEvent();

        public bool IsRunning { get; private set; }
        public float ElapsedSeconds { get; private set; }
        public BreathingPhase Phase { get; private set; }
        public float Expansion { get; private set; }
        public UnityEvent OnCompleted => onCompleted;
        public event Action<BreathingPhase, float> SampleChanged;
        private Coroutine session;

        // Call on Unity's main thread. A new rhythm takes effect at the next full cycle.
        public void SetRhythm(float inhale, float exhale)
        {
            if (!ValidDuration(inhale) || !ValidDuration(exhale))
                throw new ArgumentOutOfRangeException(nameof(inhale), "Durations must be finite and between 0.5 and 30 seconds.");
            inhaleSeconds = inhale;
            exhaleSeconds = exhale;
        }

        [ContextMenu("Start Breathing Session")]
        public void StartSession()
        {
            if (!Application.isPlaying || !isActiveAndEnabled || IsRunning)
                return;
            IsRunning = true;
            ElapsedSeconds = 0f;
            session = StartCoroutine(RunSession());
        }

        [ContextMenu("Stop Breathing Session")]
        public void StopSession()
        {
            if (session != null)
                StopCoroutine(session);
            session = null;
            IsRunning = false;
            Publish(BreathingPhase.Idle, 0f);
        }

        private IEnumerator RunSession()
        {
            float duration = Mathf.Clamp(sessionDuration, 60f, 90f);
            float cycleStart = 0f;
            while (cycleStart < duration)
            {
                float inhale = Mathf.Clamp(inhaleSeconds, 0.5f, 30f);
                float exhale = Mathf.Clamp(exhaleSeconds, 0.5f, 30f);
                float cycleLength = Mathf.Min(inhale + exhale, duration - cycleStart);
                // Fit the last complete pair to the remaining budget, preserving its ratio.
                float inhaleLength = cycleLength * inhale / (inhale + exhale);
                float exhaleLength = cycleLength - inhaleLength;
                float cycleEnd = cycleStart + cycleLength;
                while (ElapsedSeconds < cycleEnd)
                {
                    float time = ElapsedSeconds - cycleStart;
                    bool breathingIn = time < inhaleLength;
                    float progress = breathingIn ? time / inhaleLength : (time - inhaleLength) / exhaleLength;
                    float smooth = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress));
                    Publish(breathingIn ? BreathingPhase.Inhale : BreathingPhase.Exhale,
                        breathingIn ? smooth : 1f - smooth);
                    yield return null;
                    ElapsedSeconds = Mathf.Min(duration, ElapsedSeconds +
                        (useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime));
                }
                cycleStart = cycleEnd;
            }
            session = null;
            IsRunning = false;
            Publish(BreathingPhase.Idle, 0f);
            onCompleted.Invoke();
        }

        private void Publish(BreathingPhase phase, float expansion)
        {
            Phase = phase;
            Expansion = expansion;
            SampleChanged?.Invoke(phase, expansion);
        }

        private void OnDisable() => StopSession();

        private void OnValidate()
        {
            sessionDuration = float.IsNaN(sessionDuration) ? 80f : Mathf.Clamp(sessionDuration, 60f, 90f);
            if (!ValidDuration(inhaleSeconds)) inhaleSeconds = 4f;
            if (!ValidDuration(exhaleSeconds)) exhaleSeconds = 6f;
        }

        private static bool ValidDuration(float value) => !float.IsNaN(value) && value >= 0.5f && value <= 30f;
    }
}
