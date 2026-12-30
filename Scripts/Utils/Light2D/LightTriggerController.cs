using System;
using UnityEngine;

namespace ThiccTapeman.Utils.Light2D
{
    public class LightTriggerController : MonoBehaviour
    {
        [SerializeField] private Component targetLight;
        [SerializeField] private bool startOn = true;
        [SerializeField] private bool toggleIntensity = true;
        [SerializeField] private float offIntensity = 0f;

        private Type light2DType;
        private float baseIntensity = 1f;
        private bool baseIntensityCached;

        private void Awake()
        {
            if (targetLight == null)
            {
                targetLight = GetComponent<Light>();
                if (targetLight == null)
                {
                    targetLight = GetComponentByTypeName(GetLight2DType());
                }
            }

            CacheBaseIntensity();
        }

        private void OnEnable()
        {
            Trigger(startOn);
        }

        public void Trigger(bool enabled)
        {
            if (targetLight == null) return;

            if (toggleIntensity)
            {
                CacheBaseIntensity();
                SetIntensity(enabled ? baseIntensity : offIntensity);
            }

            if (targetLight is Behaviour behaviour)
            {
                behaviour.enabled = enabled;
            }
        }

        private void CacheBaseIntensity()
        {
            if (baseIntensityCached || targetLight == null) return;
            if (TryGetIntensity(out float intensity))
            {
                baseIntensity = intensity;
                baseIntensityCached = true;
            }
        }

        private bool TryGetIntensity(out float intensity)
        {
            intensity = 1f;
            if (targetLight == null) return false;
            var prop = targetLight.GetType().GetProperty("intensity");
            if (prop == null) return false;
            object value = prop.GetValue(targetLight);
            if (value is float f)
            {
                intensity = f;
                return true;
            }
            return false;
        }

        private void SetIntensity(float value)
        {
            var prop = targetLight.GetType().GetProperty("intensity");
            if (prop == null) return;
            prop.SetValue(targetLight, value);
        }

        private Component GetComponentByTypeName(Type type)
        {
            if (type == null) return null;
            return GetComponent(type);
        }

        private Type GetLight2DType()
        {
            if (light2DType != null)
            {
                return light2DType;
            }

            light2DType = Type.GetType("UnityEngine.Rendering.Universal.Light2D, Unity.RenderPipelines.Universal.Runtime")
                          ?? Type.GetType("UnityEngine.Experimental.Rendering.Universal.Light2D, Unity.RenderPipelines.Universal.Runtime");
            return light2DType;
        }
    }
}
