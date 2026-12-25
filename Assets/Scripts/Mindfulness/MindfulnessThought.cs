using System;
using System.Collections;
using TMPro;
using UnityEngine;

namespace ClearMood.Mindfulness
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TextMeshPro))]
    public sealed class MindfulnessThought : MonoBehaviour
    {
        public enum ThoughtState { Hidden, Waiting, Releasing, Released }

        [SerializeField, TextArea] private string thoughtText = "I failed.";
        [SerializeField, Min(0.1f)] private float displayDuration = 5f;
        [SerializeField, Min(0f)] private float riseSpeed = 0.12f;
        [SerializeField, Min(0.1f)] private float fadeDuration = 4f;

        public ThoughtState State { get; private set; }
        public float DisplayProgress { get; private set; }
        public event Action<MindfulnessThought> Released;

        private TextMeshPro label;
        private Coroutine presentation;
        private Vector3 restingPosition;
        private float startingAlpha;

        private void Awake()
        {
            label = GetComponent<TextMeshPro>();
            startingAlpha = label.alpha;
            Hide();
        }

        private void OnDisable()
        {
            Hide();
        }

        public void Configure(
            string text,
            float displaySeconds,
            float metersPerSecond,
            float fadeSeconds)
        {
            thoughtText = text;
            displayDuration = Mathf.Max(0.1f, displaySeconds);
            riseSpeed = Mathf.Max(0f, metersPerSecond);
            fadeDuration = Mathf.Max(0.1f, fadeSeconds);
        }

        public void Present(Vector3 position, Quaternion rotation)
        {
            Hide();
            transform.SetPositionAndRotation(position, rotation);
            restingPosition = position;
            label.text = thoughtText;
            label.alpha = startingAlpha;
            State = ThoughtState.Waiting;
            presentation = StartCoroutine(DisplayAndRelease());
        }

        public void Hide()
        {
            if (presentation != null) StopCoroutine(presentation);
            presentation = null;
            State = ThoughtState.Hidden;
            DisplayProgress = 0f;
            if (label != null) label.alpha = 0f;
        }

        private IEnumerator DisplayAndRelease()
        {
            float displayed = 0f;
            while (displayed < displayDuration)
            {
                yield return null;
                displayed = Mathf.Min(displayDuration, displayed + Time.deltaTime);
                DisplayProgress = Mathf.Clamp01(displayed / displayDuration);
            }

            State = ThoughtState.Releasing;
            float elapsed = 0f;
            float duration = Mathf.Max(0.1f, fadeDuration);
            float speed = Mathf.Max(0f, riseSpeed);
            while (elapsed < duration)
            {
                yield return null;
                elapsed = Mathf.Min(duration, elapsed + Time.deltaTime);
                transform.position = restingPosition + Vector3.up * (speed * elapsed);
                label.alpha = startingAlpha *
                    (1f - Mathf.SmoothStep(0f, 1f, elapsed / duration));
            }

            label.alpha = 0f;
            State = ThoughtState.Released;
            presentation = null;
            Released?.Invoke(this);
        }
    }
}
