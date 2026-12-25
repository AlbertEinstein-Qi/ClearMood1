using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace ClearMood.Breathing
{
    [DisallowMultipleComponent, RequireComponent(typeof(PacedBreathingGuide))]
    public sealed class BreathingSphereView : MonoBehaviour
    {
        [SerializeField] private Transform playerCamera;
        [SerializeField] private Material sphereMaterial;
        [SerializeField] private TMP_FontAsset promptFont;
        [SerializeField] private Font promptSourceFont;
        [SerializeField] private Color sphereColor = new Color32(120, 158, 107, 255);
        [SerializeField, Range(0f, 1f)] private float minimumColorDepth = 0.35f;
        [SerializeField, Min(0.05f)] private float minimumDiameter = 0.35f;
        [SerializeField, Min(0.05f)] private float maximumDiameter = 0.7f;
        [SerializeField, Min(1f)] private float distanceFromPlayer = 2f;
        [SerializeField] private float heightOffset = -0.1f;

        private PacedBreathingGuide guide;
        private GameObject visualRoot;
        private Transform sphere;
        private TextMeshPro prompt;
        private Material runtimeMaterial;
        private TMP_FontAsset runtimePromptFont;

        private void OnEnable()
        {
            guide = GetComponent<PacedBreathingGuide>();
            guide.SampleChanged += RenderSample;
            if (guide.IsRunning) RenderSample(guide.Phase, guide.Expansion);
        }

        private void RenderSample(BreathingPhase phase, float expansion)
        {
            if (phase == BreathingPhase.Idle)
            {
                if (visualRoot != null) visualRoot.SetActive(false);
                return;
            }
            if (playerCamera == null && Camera.main != null) playerCamera = Camera.main.transform;
            if (visualRoot == null && !CreateVisuals()) return;
            if (!visualRoot.activeSelf)
            {
                // Keep the ball in the world after placement instead of attaching it to the head.
                Vector3 forward = playerCamera != null ? playerCamera.forward : transform.forward;
                forward = Vector3.ProjectOnPlane(forward, Vector3.up);
                if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
                Vector3 eyePosition = playerCamera != null ? playerCamera.position : transform.position;
                float distance = distanceFromPlayer;
                Camera viewCamera = playerCamera != null ? playerCamera.GetComponent<Camera>() : null;
                if (viewCamera != null && !viewCamera.orthographic)
                {
                    // Fit both the largest sphere and the prompt in narrow vertical views.
                    float verticalExtent = maximumDiameter * 0.5f + 0.375f + Mathf.Abs(heightOffset);
                    distance = Mathf.Max(distance, verticalExtent * Mathf.Abs(viewCamera.projectionMatrix.m11) / 0.75f);
                }
                visualRoot.transform.position = eyePosition + forward.normalized * distance + Vector3.up * heightOffset;
                visualRoot.SetActive(true);
            }
            sphere.localScale = Vector3.one * Mathf.Lerp(minimumDiameter, maximumDiameter, expansion);
            float depth = Mathf.Lerp(minimumColorDepth, 1f, Mathf.Clamp01(expansion));
            Color breathingColor = Color.Lerp(Color.white, sphereColor, depth);
            if (runtimeMaterial.HasProperty("_BaseColor")) runtimeMaterial.SetColor("_BaseColor", breathingColor);
            if (runtimeMaterial.HasProperty("_Color")) runtimeMaterial.SetColor("_Color", breathingColor);
            if (runtimeMaterial.HasProperty("_EmissionColor")) runtimeMaterial.SetColor("_EmissionColor", Color.black);
            string text = phase == BreathingPhase.Inhale ? "吸气" : "呼气";
            if (prompt.text != text) prompt.text = text;
            if (playerCamera != null) prompt.transform.rotation = playerCamera.rotation;
        }

        private bool CreateVisuals()
        {
            if (sphereMaterial == null)
            {
                Debug.LogError("Assign Sphere Material to BreathingSphereView before starting.", this);
                enabled = false;
                return false;
            }
            visualRoot = new GameObject("Breathing Visuals");
            visualRoot.transform.SetParent(transform, false);
            visualRoot.SetActive(false);
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Breathing Sphere";
            ball.transform.SetParent(visualRoot.transform, false);
            sphere = ball.transform;
            var collider = ball.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            // The scene's sage material uses URP Unlit, which makes a sphere look like a flat disc.
            // Use the lit variant so its shading reveals the volume while retaining the sage color.
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
            runtimeMaterial = litShader != null ? new Material(litShader) : new Material(sphereMaterial);
            if (runtimeMaterial.HasProperty("_BaseColor")) runtimeMaterial.SetColor("_BaseColor", sphereColor);
            if (runtimeMaterial.HasProperty("_Color")) runtimeMaterial.SetColor("_Color", sphereColor);
            runtimeMaterial.EnableKeyword("_EMISSION");
            if (runtimeMaterial.HasProperty("_EmissionColor")) runtimeMaterial.SetColor("_EmissionColor", Color.black);
            if (runtimeMaterial.HasProperty("_Smoothness")) runtimeMaterial.SetFloat("_Smoothness", 0.7f);
            var renderer = ball.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = runtimeMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            prompt = new GameObject("Breathing Prompt").AddComponent<TextMeshPro>();
            prompt.transform.SetParent(visualRoot.transform, false);
            prompt.transform.localPosition = new Vector3(0f, -maximumDiameter * 0.5f - 0.2f, 0f);
            if (promptSourceFont != null)
            {
                runtimePromptFont = TMP_FontAsset.CreateFontAsset(promptSourceFont);
                if (runtimePromptFont != null)
                {
                    runtimePromptFont.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                    runtimePromptFont.TryAddCharacters("吸气呼气", out _);
                    prompt.font = runtimePromptFont;
                }
            }
            else if (promptFont != null)
            {
                prompt.font = promptFont;
            }
            prompt.fontSize = 1.5f;
            prompt.alignment = TextAlignmentOptions.Center;
            prompt.color = Color.white;
            prompt.enableWordWrapping = false;
            prompt.raycastTarget = false;
            prompt.rectTransform.sizeDelta = new Vector2(2f, 0.35f);
            return true;
        }

        private void OnDisable()
        {
            if (guide != null) guide.SampleChanged -= RenderSample;
            if (visualRoot != null) visualRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            if (runtimeMaterial != null) Destroy(runtimeMaterial);
            if (visualRoot != null) Destroy(visualRoot);
            if (runtimePromptFont != null)
            {
                foreach (Texture2D texture in runtimePromptFont.atlasTextures)
                    if (texture != null) Destroy(texture);
                if (runtimePromptFont.material != null) Destroy(runtimePromptFont.material);
                Destroy(runtimePromptFont);
            }
        }

        private void OnValidate()
        {
            minimumDiameter = Mathf.Max(0.05f, minimumDiameter);
            maximumDiameter = Mathf.Max(minimumDiameter, maximumDiameter);
            distanceFromPlayer = Mathf.Max(1f, distanceFromPlayer);
            minimumColorDepth = Mathf.Clamp01(minimumColorDepth);
        }
    }
}
