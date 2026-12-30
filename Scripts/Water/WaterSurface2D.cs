using UnityEngine;

namespace ThiccTapeman.Water
{
    [RequireComponent(typeof(Collider2D))]
    public class WaterSurface2D : MonoBehaviour
    {
        [Header("Renderer")]
        [SerializeField] private SpriteRenderer spriteRenderer;

        [Header("Ripple Settings")]
        [SerializeField] private LayerMask rippleLayers = ~0;
        [SerializeField] private int maxRipples = 12;
        [SerializeField] private float minEnterSpeed = 1.5f;
        [SerializeField] private float rippleStrengthScale = 0.06f;
        [SerializeField] private float maxRippleStrength = 1.0f;
        [SerializeField] private float minRippleInterval = 0.05f;
        [SerializeField] private Vector2 rippleOffset;
        [SerializeField] private bool acceptTriggers = true;
        [SerializeField] private bool acceptCollisions = true;

        private MaterialPropertyBlock block;
        private Vector4[] ripples;
        private int rippleIndex;
        private int rippleCount;
        private float lastRippleTime = float.NegativeInfinity;

        private static readonly int RipplesId = Shader.PropertyToID("_Ripples");
        private static readonly int RippleCountId = Shader.PropertyToID("_RippleCount");

        private void Awake()
        {
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }

            block = new MaterialPropertyBlock();
            ResizeRippleBuffer();
            ApplyRippleBuffer();
        }

        private void OnValidate()
        {
            maxRipples = Mathf.Clamp(maxRipples, 1, 16);
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }
        }

        /// <summary>Adds a ripple once the minimum interval has elapsed.</summary>
        /// <param name="worldPosition">Where the ripple starts in world space.</param>
        /// <param name="strength">Clamped between zero and maxRippleStrength.</param>
        public void AddRipple(Vector2 worldPosition, float strength)
        {
            if (spriteRenderer == null) return;
            if (Time.time - lastRippleTime < minRippleInterval) return;

            if (ripples == null || ripples.Length != maxRipples)
            {
                ResizeRippleBuffer();
            }

            float clampedStrength = Mathf.Clamp(strength, 0f, maxRippleStrength);
            ripples[rippleIndex] = new Vector4(worldPosition.x, worldPosition.y, clampedStrength, Time.time);
            rippleIndex = (rippleIndex + 1) % maxRipples;
            rippleCount = Mathf.Min(rippleCount + 1, maxRipples);
            lastRippleTime = Time.time;
            ApplyRippleBuffer();
        }

        private void ResizeRippleBuffer()
        {
            maxRipples = Mathf.Clamp(maxRipples, 1, 16);
            ripples = new Vector4[maxRipples];
            rippleIndex = 0;
            rippleCount = 0;
        }

        private void ApplyRippleBuffer()
        {
            if (spriteRenderer == null || block == null) return;
            spriteRenderer.GetPropertyBlock(block);
            block.SetFloat(RippleCountId, rippleCount);
            block.SetVectorArray(RipplesId, ripples);
            spriteRenderer.SetPropertyBlock(block);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!acceptTriggers) return;
            if (!IsInLayerMask(other.gameObject.layer, rippleLayers)) return;

            float speed = 0f;
            Rigidbody2D rb = other.attachedRigidbody;
            if (rb != null)
            {
                speed = rb.linearVelocity.magnitude;
            }

            if (speed < minEnterSpeed) return;
            Vector2 point = GetClosestPoint(other);
            AddRipple(point + rippleOffset, speed * rippleStrengthScale);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (!acceptCollisions) return;
            if (!IsInLayerMask(collision.gameObject.layer, rippleLayers)) return;

            float speed = collision.relativeVelocity.magnitude;
            if (speed < minEnterSpeed) return;
            Vector2 point = collision.contactCount > 0 ? collision.GetContact(0).point : (Vector2)transform.position;
            AddRipple(point + rippleOffset, speed * rippleStrengthScale);
        }

        private Vector2 GetClosestPoint(Collider2D other)
        {
            Vector3 reference = spriteRenderer != null ? spriteRenderer.bounds.center : transform.position;
            return other.ClosestPoint(reference);
        }

        private static bool IsInLayerMask(int layer, LayerMask mask)
        {
            return (mask.value & (1 << layer)) != 0;
        }
    }
}
