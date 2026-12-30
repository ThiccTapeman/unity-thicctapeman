using System;
using UnityEngine;

namespace ThiccTapeman.ColorSystem
{
    /// <summary>
    /// Three output colors at rest; at most four while one slot changes pixel by pixel.
    /// The palette is applied by the camera's Color Palette full-screen pass.
    /// </summary>
    [ExecuteAlways, DisallowMultipleComponent]
    [AddComponentMenu("ThiccTapeman/Colors/Color Manager")]
    public sealed partial class ColorManager : MonoBehaviour
    {
        public enum MaskChannel { Alpha, Luminance, Red }
        [Serializable]
        public struct ColorPair
        {
            [ColorUsage(false)] public Color source;
            [ColorUsage(false)] public Color target;

            public ColorPair(Color source, Color target)
            {
                this.source = source;
                this.target = target;
            }
        }

        [Header("Source -> Target (IDs 0, 1 and 2)")]
        [SerializeField] private ColorPair first = new(Color.black, Color.black);
        [SerializeField] private ColorPair second = new(Color.white, Color.white);
        [SerializeField] private ColorPair third = new(Color.red, Color.red);

        [Header("Pixel Swap")]
        [Tooltip("Seconds to replace all pixels belonging to the chosen pair. Zero swaps immediately.")]
        [SerializeField, Min(0f)] private float swapDuration = 1f;
        [Tooltip("Size of each square transition pixel in camera render-target pixels.")]
        [SerializeField, Min(1)] private int pixelSize = 1;
        [Tooltip("Starts slowly at the screen edges and accelerates inward. 1 is linear; higher values ease in more strongly.")]
        [SerializeField, Range(1f, 5f)] private float easeInPower = 2f;
        [Tooltip("Width of the scattered/masked band behind the inward-moving edge. Larger values make the mask pattern more pronounced.")]
        [SerializeField, Range(0.01f, 0.5f)] private float edgeScatter = 0.15f;
        [SerializeField] private bool useUnscaledTime;

        [Header("Custom Transition Mask (optional)")]
        [Tooltip("Replaces the random pattern inside the inward-moving band. Dark/transparent pixels change first; bright/opaque pixels change last. Leave empty for the original pixel scatter.")]
        [SerializeField] private Sprite transitionMask;
        [SerializeField] private MaskChannel maskChannel = MaskChannel.Alpha;
        [Tooltip("1,1 stretches the sprite across the screen. Larger values repeat it. Uses the sprite's rect, including sprites sliced from a sheet.")]
        [SerializeField] private Vector2 maskTiling = Vector2.one;
        [SerializeField] private Vector2 maskOffset;
        [SerializeField] private bool invertMask;
        [Tooltip("0 keeps random scatter; 1 uses only the sprite pattern. The completed outer area always stays filled.")]
        [SerializeField, Range(0f, 1f)] private float maskStrength = 1f;

        public static ColorManager Instance { get; private set; }
        public static bool IsSwapping => Instance != null && Instance.swappingId >= 0;
        public bool UsesUnscaledTime => useUnscaledTime;
        public static float SwapProgress => Instance != null ? Instance.progress : 0f;
        internal static int SwapVersion => Instance != null ? Instance.seed : 0;

        private static readonly int EnabledId = Shader.PropertyToID("_JamPaletteEnabled");
        private static readonly int Source0Id = Shader.PropertyToID("_JamSource0");
        private static readonly int Source1Id = Shader.PropertyToID("_JamSource1");
        private static readonly int Source2Id = Shader.PropertyToID("_JamSource2");
        private static readonly int Target0Id = Shader.PropertyToID("_JamTarget0");
        private static readonly int Target1Id = Shader.PropertyToID("_JamTarget1");
        private static readonly int Target2Id = Shader.PropertyToID("_JamTarget2");
        private static readonly int IncomingId = Shader.PropertyToID("_JamIncoming");
        private static readonly int SwappingId = Shader.PropertyToID("_JamSwappingId");
        private static readonly int SecondIncomingId = Shader.PropertyToID("_JamSecondIncoming");
        private static readonly int SecondSwappingId = Shader.PropertyToID("_JamSecondSwappingId");
        private static readonly int ProgressId = Shader.PropertyToID("_JamSwapProgress");
        private static readonly int PixelSizeId = Shader.PropertyToID("_JamPixelSize");
        private static readonly int EdgeScatterId = Shader.PropertyToID("_JamEdgeScatter");
        private static readonly int SeedId = Shader.PropertyToID("_JamSwapSeed");
        private static readonly int MaskEnabledId = Shader.PropertyToID("_JamMaskEnabled");
        private static readonly int MaskTextureId = Shader.PropertyToID("_JamTransitionMask");
        private static readonly int MaskUvXId = Shader.PropertyToID("_JamMaskUvX");
        private static readonly int MaskUvYId = Shader.PropertyToID("_JamMaskUvY");
        private static readonly int MaskBoundsId = Shader.PropertyToID("_JamMaskBounds");
        private static readonly int MaskTilingId = Shader.PropertyToID("_JamMaskTilingOffset");
        private static readonly int MaskSettingsId = Shader.PropertyToID("_JamMaskSettings");
        private static readonly int MaskTexelSizeId = Shader.PropertyToID("_JamMaskTexelSize");

        private Sprite cachedMask;
        private Texture cachedMaskSource;
        private Texture maskTexture;
        private Vector4 maskUvX, maskUvY, maskBounds;

        private Color currentFirst;
        private Color currentSecond;
        private Color currentThird;
        private Color incoming;
        private int swappingId = -1;
        private Color secondIncoming;
        private int secondSwappingId = -1;
        private int seed;
        private float elapsed;
        private float duration;
        private float progress;

        private void OnEnable()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("Only one ColorManager can control the camera palette. Disabling the duplicate.", this);
                enabled = false;
                return;
            }

            Instance = this;
            InvalidateMask();
            ResetPalette();
            ApplyShaderState();
        }

        private void OnValidate() => InvalidateMask();

        private void InvalidateMask()
        {
            cachedMask = null;
            cachedMaskSource = null;
            maskTexture = null;
        }

        private void OnDisable()
        {
            if (Instance != this) return;

            swappingId = -1;
            secondSwappingId = -1;
            Instance = null;
            Shader.SetGlobalFloat(EnabledId, 0f);
            ClearScreenTransition();
        }

        private void Update()
        {
            if (Instance != this) return;

            if (!Application.isPlaying)
                ResetPalette();
            else if (swappingId >= 0)
                AdvanceSwap(useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime);

            if (Application.isPlaying) AdvanceScreenTransition(Time.unscaledDeltaTime);

            ApplyShaderState();
        }

        /// <summary>
        /// Starts a swap on pair 0, 1 or 2. Returns false for an invalid ID/color, a missing
        /// manager, edit mode, or ANY request during a swap (including the same pair).
        /// Runtime colors are separate from the authored Inspector targets.
        /// </summary>
        public static bool Swap(int id, Color newColor)
        {
            if (id < 0 || id > 2 || Instance == null || !Instance.isActiveAndEnabled
                || !Application.isPlaying || IsSwapping || !IsFinite(newColor))
                return false;

            var manager = Instance;
            manager.incoming = OpaqueColor(newColor);
            if (manager.incoming == manager.GetCurrentColor(id))
                return true;

            manager.BeginSwap(id);
            return true;
        }

        /// <summary>
        /// Exchanges the current target colors of two pairs in one synchronized transition.
        /// IDs are 0, 1 and 2; without arguments, exchanges First and Second.
        /// Uses the same busy lock and duration as Swap; authored sources/targets stay unchanged.
        /// </summary>
        public static bool SwapPairs(int firstId = 0, int secondId = 1)
        {
            if (firstId < 0 || firstId > 2 || secondId < 0 || secondId > 2
                || Instance == null || !Instance.isActiveAndEnabled || !Application.isPlaying || IsSwapping)
                return false;

            var manager = Instance;
            Color firstColor = manager.GetCurrentColor(firstId);
            Color secondColor = manager.GetCurrentColor(secondId);
            if (firstId == secondId || firstColor == secondColor) return true;

            // Snapshot both destinations before changing either slot.
            manager.incoming = secondColor;
            manager.secondIncoming = firstColor;
            manager.secondSwappingId = secondId;
            manager.BeginSwap(firstId);
            return true;
        }

        private void BeginSwap(int id)
        {
            swappingId = id;
            elapsed = 0f;
            progress = 0f;
            duration = float.IsNaN(swapDuration) || float.IsInfinity(swapDuration)
                ? 0f : Mathf.Max(0f, swapDuration);
            seed = unchecked(seed + 1);

            if (duration == 0f)
                CompleteSwap();

            ApplyShaderState();
        }

        /// <summary>
        /// Reads pair 0, 1 or 2's opaque, 8-bit target color. By default it stays at the
        /// old color until completion. A lower switchProgress follows the incoming
        /// color earlier in that pair's swap. False means no active manager or an invalid ID.
        /// </summary>
        public static bool TryGetCurrentColor(int id, out Color color, float switchProgress = 1f)
        {
            color = default;
            if (id < 0 || id > 2 || Instance == null || !Instance.isActiveAndEnabled) return false;

            color = Instance.GetCurrentColor(id);
            if (Instance.swappingId == id && Instance.progress >= Mathf.Clamp01(switchProgress))
                color = Instance.incoming;
            else if (Instance.secondSwappingId == id && Instance.progress >= Mathf.Clamp01(switchProgress))
                color = Instance.secondIncoming;
            return true;
        }

        private Color GetCurrentColor(int id) => id == 0 ? currentFirst : id == 1 ? currentSecond : currentThird;

        private void ResetPalette()
        {
            currentFirst = OpaqueColor(first.target);
            currentSecond = OpaqueColor(second.target);
            currentThird = OpaqueColor(third.target);
            incoming = currentFirst;
            swappingId = -1;
            secondSwappingId = -1;
            progress = 0f;
        }

        /// <summary>Immediately restores authored targets, including cancelling a palette swap.</summary>
        public void ResetToDefaults()
        {
            ResetPalette();
            ApplyShaderState();
        }

        private void AdvanceSwap(float deltaTime)
        {
            elapsed += Mathf.Max(0f, deltaTime);
            progress = Mathf.Clamp01(elapsed / duration);
            if (progress >= 1f) CompleteSwap();
        }

        private void CompleteSwap()
        {
            SetCurrentColor(swappingId, incoming);
            SetCurrentColor(secondSwappingId, secondIncoming);
            swappingId = -1;
            secondSwappingId = -1;
            progress = 1f;
        }

        private void SetCurrentColor(int id, Color color)
        {
            if (id == 0) currentFirst = color;
            else if (id == 1) currentSecond = color;
            else if (id == 2) currentThird = color;
        }

        private void ApplyShaderState()
        {
            ApplyScreenTransitionState();
            UpdateMask();
            Shader.SetGlobalFloat(MaskEnabledId, maskTexture != null ? 1f : 0f);
            Shader.SetGlobalTexture(MaskTextureId, maskTexture != null ? maskTexture : Texture2D.whiteTexture);
            Shader.SetGlobalVector(MaskUvXId, maskUvX);
            Shader.SetGlobalVector(MaskUvYId, maskUvY);
            Shader.SetGlobalVector(MaskBoundsId, maskBounds);
            Shader.SetGlobalVector(MaskTexelSizeId, maskTexture != null
                ? new Vector4(1f / maskTexture.width, 1f / maskTexture.height, 0f, 0f) : Vector4.zero);
            Shader.SetGlobalVector(MaskTilingId, new Vector4(maskTiling.x, maskTiling.y, maskOffset.x, maskOffset.y));
            Shader.SetGlobalVector(MaskSettingsId, new Vector4((int)maskChannel, invertMask ? 1f : 0f,
                Mathf.Clamp01(maskStrength), 0f));
            Shader.SetGlobalVector(Source0Id, RenderColor(first.source));
            Shader.SetGlobalVector(Source1Id, RenderColor(second.source));
            Shader.SetGlobalVector(Source2Id, RenderColor(third.source));
            Shader.SetGlobalVector(Target0Id, RenderColor(currentFirst));
            Shader.SetGlobalVector(Target1Id, RenderColor(currentSecond));
            Shader.SetGlobalVector(Target2Id, RenderColor(currentThird));
            Shader.SetGlobalVector(IncomingId, RenderColor(incoming));
            Shader.SetGlobalInt(SwappingId, swappingId);
            Shader.SetGlobalVector(SecondIncomingId, RenderColor(secondIncoming));
            Shader.SetGlobalInt(SecondSwappingId, secondSwappingId);
            // Ease the spatial reveal, while SwapProgress remains elapsed-time progress.
            Shader.SetGlobalFloat(ProgressId, Mathf.Pow(progress, Mathf.Max(1f, easeInPower)));
            Shader.SetGlobalFloat(PixelSizeId, Mathf.Max(1, pixelSize));
            Shader.SetGlobalFloat(EdgeScatterId, Mathf.Clamp(edgeScatter, 0.01f, 0.5f));
            Shader.SetGlobalInt(SeedId, seed);
            Shader.SetGlobalFloat(EnabledId, 1f);
        }

        private void UpdateMask()
        {
            if (cachedMask == transitionMask && (transitionMask == null || cachedMaskSource == transitionMask.texture)) return;
            cachedMask = transitionMask;
            cachedMaskSource = transitionMask != null ? transitionMask.texture : null;
            maskTexture = null;
            if (transitionMask == null) return;
            if (transitionMask.packed && transitionMask.packingMode == SpritePackingMode.Tight)
            {
                Debug.LogWarning("ColorManager transition masks need rectangular atlas packing. Disable Tight Packing on the sprite atlas, or use an unpacked sprite. Falling back to pixel scatter.", this);
                return;
            }

            // Derive an affine mapping from the sprite's vertices/UVs. This handles
            // sheet rects, transparent trimming, pivots, and rectangular atlas rotation.
            var vertices = transitionMask.vertices;
            var uvs = transitionMask.uv;
            Vector2 size = transitionMask.rect.size;
            if (vertices.Length < 3 || size.x <= 0f || size.y <= 0f) return;
            Vector2 p0 = Vector2.Scale(vertices[0] * transitionMask.pixelsPerUnit + transitionMask.pivot,
                new Vector2(1f / size.x, 1f / size.y));
            for (int i = 1; i < vertices.Length - 1; i++)
            {
                Vector2 a = Vector2.Scale((vertices[i] - vertices[0]) * transitionMask.pixelsPerUnit,
                    new Vector2(1f / size.x, 1f / size.y));
                Vector2 b = Vector2.Scale((vertices[i + 1] - vertices[0]) * transitionMask.pixelsPerUnit,
                    new Vector2(1f / size.x, 1f / size.y));
                float determinant = a.x * b.y - a.y * b.x;
                if (Mathf.Abs(determinant) < 0.000001f) continue;
                Vector2 ua = uvs[i] - uvs[0], ub = uvs[i + 1] - uvs[0];
                Vector2 x = (ua * b.y - ub * a.y) / determinant;
                Vector2 y = (ub * a.x - ua * b.x) / determinant;
                maskUvX = new Vector4(x.x, y.x, uvs[0].x - x.x * p0.x - y.x * p0.y, 0f);
                maskUvY = new Vector4(x.y, y.y, uvs[0].y - x.y * p0.x - y.y * p0.y, 0f);
                Vector2 minimum = uvs[0], maximum = uvs[0];
                foreach (Vector2 uv in uvs)
                {
                    minimum = Vector2.Min(minimum, uv);
                    maximum = Vector2.Max(maximum, uv);
                }
                maskBounds = new Vector4(minimum.x, minimum.y, maximum.x, maximum.y);
                maskTexture = transitionMask.texture;
                return;
            }
        }

        private static Color OpaqueColor(Color color)
        {
            // One opaque, non-HDR, 8-bit swatch per slot. Alpha cannot introduce blends.
            Color result = (Color32)color;
            result.a = 1f;
            return result;
        }

        private static Vector4 RenderColor(Color color)
        {
            color = OpaqueColor(color);
            return QualitySettings.activeColorSpace == ColorSpace.Linear ? color.linear : color;
        }

        private static bool IsFinite(Color color)
        {
            return !float.IsNaN(color.r) && !float.IsInfinity(color.r)
                && !float.IsNaN(color.g) && !float.IsInfinity(color.g)
                && !float.IsNaN(color.b) && !float.IsInfinity(color.b);
        }
    }
}
