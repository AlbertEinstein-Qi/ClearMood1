using System;
using System.Collections;
using ClearMood.Breathing;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

namespace ClearMood.Mindfulness
{
    [DisallowMultipleComponent, RequireComponent(typeof(PacedBreathingGuide))]
    public sealed class MindfulnessSequence : MonoBehaviour
    {
        [Serializable]
        public sealed class ThoughtSettings
        {
            [TextArea] public string text;
            [FormerlySerializedAs("gazeDuration")]
            [Min(0.1f)] public float displayDuration = 5f;
            [Min(0f)] public float riseSpeed = 0.12f;
            [Min(0.1f)] public float fadeDuration = 4f;
            public Vector2 screenPosition = new Vector2(0.5f, 0.5f);
        }

        [SerializeField] private Transform playerCamera;
        [SerializeField] private Font sourceFont;
        [SerializeField, Min(1f)] private float viewingDistance = 2.5f;
        [SerializeField, Min(0f)] private float interval = 0.75f;
        [SerializeField] private ThoughtSettings[] thoughts =
        {
            new ThoughtSettings { text = "\u6211\u6ce8\u610f\u5230\u6211\u5f88\u5728\u610f\u8fd9\u6b21\u7684\u8868\u73b0", screenPosition = new Vector2(0.5f, 0.5f) },
            new ThoughtSettings { text = "\u6211\u6ce8\u610f\u5230\u81ea\u5df1\u6b63\u5728\u6000\u7591\u81ea\u5df1\u7684\u80fd\u529b", screenPosition = new Vector2(0.32f, 0.55f) },
            new ThoughtSettings { text = "\u6211\u53d1\u73b0\u81ea\u5df1\u6b63\u5728\u62c5\u5fc3\u8fd9\u6b21\u8868\u73b0\u5e26\u6765\u7684\u5f71\u54cd", screenPosition = new Vector2(0.68f, 0.44f) },
            new ThoughtSettings { text = "\u6211\u6ce8\u610f\u5230\u81ea\u5df1\u6b63\u5728\u611f\u5230\u7d27\u5f20", screenPosition = new Vector2(0.37f, 0.38f) },
            new ThoughtSettings { text = "\u6211\u53d1\u73b0\u81ea\u5df1\u6b63\u5728\u56de\u60f3\u54ea\u91cc\u53ef\u4ee5\u505a\u5f97\u66f4\u597d", screenPosition = new Vector2(0.63f, 0.6f) },
            new ThoughtSettings { text = "\u6211\u6ce8\u610f\u5230\u81ea\u5df1\u6b63\u5728\u5bf9\u4e0b\u4e00\u6b65\u611f\u5230\u4e0d\u786e\u5b9a", screenPosition = new Vector2(0.28f, 0.46f) },
            new ThoughtSettings { text = "\u6211\u53d1\u73b0\u81ea\u5df1\u6b63\u5728\u62c5\u5fc3\u522b\u4eba\u4f1a\u600e\u6837\u770b\u6211", screenPosition = new Vector2(0.72f, 0.54f) }
        };
        [SerializeField] private UnityEvent onCompleted = new UnityEvent();

        public bool IsRunning { get; private set; }
        public int CurrentThoughtIndex { get; private set; } = -1;
        public UnityEvent OnCompleted => onCompleted;

        private PacedBreathingGuide breathing;
        private MindfulnessThought[] instances;
        private TMP_FontAsset runtimeFont;
        private Coroutine sequence;

        private void OnEnable()
        {
            breathing = GetComponent<PacedBreathingGuide>();
            breathing.OnCompleted.AddListener(BeginObservation);
            breathing.SampleChanged += OnBreathingSample;
        }

        private void OnDisable()
        {
            breathing.OnCompleted.RemoveListener(BeginObservation);
            breathing.SampleChanged -= OnBreathingSample;
            StopObservation();
        }

        private void OnBreathingSample(BreathingPhase phase, float expansion)
        {
            // StopSession also publishes Idle on leaving the anchor; natural completion starts us afterwards.
            if (IsRunning) StopObservation();
        }

        [ContextMenu("Begin Observation (Play Mode)")]
        public void BeginObservation()
        {
            if (!Application.isPlaying || !isActiveAndEnabled || IsRunning || breathing.IsRunning) return;
            if (playerCamera == null && Camera.main != null) playerCamera = Camera.main.transform;
            if (playerCamera == null || sourceFont == null || thoughts == null ||
                thoughts.Length < 3 || thoughts.Length > 8)
            {
                Debug.LogError(
                    "Mindfulness needs a player camera, a Chinese-capable source font, and 3 to 8 thoughts.",
                    this);
                return;
            }

            if (instances == null && !BuildThoughts()) return;
            IsRunning = true;
            sequence = StartCoroutine(RunSequence());
        }

        private bool BuildThoughts()
        {
            string characters = "";
            foreach (var item in thoughts)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.text))
                {
                    Debug.LogError("Each mindfulness thought needs text.", this);
                    return false;
                }
                characters += item.text;
            }

            if (runtimeFont == null) runtimeFont = TMP_FontAsset.CreateFontAsset(sourceFont);
            string missing;
            if (runtimeFont == null || !runtimeFont.TryAddCharacters(characters, out missing))
            {
                Debug.LogError("The assigned font cannot render all mindfulness characters.", this);
                return false;
            }

            instances = new MindfulnessThought[thoughts.Length];
            for (int i = 0; i < thoughts.Length; i++)
            {
                var go = new GameObject("Mindfulness Thought " + (i + 1));
                go.transform.SetParent(transform, false);

                var label = go.AddComponent<TextMeshPro>();
                label.font = runtimeFont;
                label.fontSize = 3f;
                label.enableAutoSizing = false;
                label.enableWordWrapping = true;
                label.alignment = TextAlignmentOptions.Center;
                label.color = Color.white;
                label.raycastTarget = false;
                label.rectTransform.sizeDelta = new Vector2(4f, 1f);

                var thought = go.AddComponent<MindfulnessThought>();
                var settings = thoughts[i];
                thought.Configure(
                    settings.text,
                    settings.displayDuration,
                    settings.riseSpeed,
                    settings.fadeDuration);
                instances[i] = thought;
            }
            return true;
        }

        private IEnumerator RunSequence()
        {
            foreach (MindfulnessThought thought in instances)
                if (thought != null) thought.Hide();

            for (int i = 0; i < instances.Length; i++)
            {
                CurrentThoughtIndex = i;
                for (int other = 0; other < instances.Length; other++)
                    if (other != i && instances[other] != null)
                        instances[other].Hide();

                float distance = viewingDistance;
                var camera = playerCamera.GetComponent<Camera>();
                if (camera != null && !camera.orthographic)
                {
                    float height =
                        0.5f + thoughts[i].riseSpeed * thoughts[i].fadeDuration + 0.2f;
                    distance = Mathf.Max(
                        distance,
                        height * Mathf.Abs(camera.projectionMatrix.m11) / 0.75f,
                        2f * Mathf.Abs(camera.projectionMatrix.m00) / 0.8f);
                }

                Vector2 screenPosition = thoughts[i].screenPosition;
                screenPosition.x = Mathf.Clamp(screenPosition.x, 0.2f, 0.8f);
                screenPosition.y = Mathf.Clamp(screenPosition.y, 0.25f, 0.7f);
                Vector3 position = camera != null
                    ? camera.ViewportToWorldPoint(
                        new Vector3(screenPosition.x, screenPosition.y, distance))
                    : playerCamera.position + playerCamera.forward * distance;

                instances[i].Present(position, playerCamera.rotation);
                while (instances[i].State != MindfulnessThought.ThoughtState.Released)
                    yield return null;

                if (i + 1 < instances.Length)
                    yield return new WaitForSeconds(interval);
            }

            IsRunning = false;
            sequence = null;
            onCompleted.Invoke();
        }

        public void StopObservation()
        {
            if (sequence != null) StopCoroutine(sequence);
            sequence = null;
            IsRunning = false;
            CurrentThoughtIndex = -1;
            if (instances != null)
                foreach (var thought in instances)
                    if (thought != null) thought.Hide();
        }

        private void OnDestroy()
        {
            if (runtimeFont == null) return;
            foreach (var texture in runtimeFont.atlasTextures)
                if (texture != null) Destroy(texture);
            if (runtimeFont.material != null) Destroy(runtimeFont.material);
            Destroy(runtimeFont);
        }
    }
}
