using System.Collections.Generic;
using UnityEngine;

namespace ThiccTapeman.Mask
{
    [RequireComponent(typeof(Collider2D))]
    public class IsInLight : MonoBehaviour, ILightMaskTarget
    {
        private static readonly List<IsInLight> ActiveSensors = new List<IsInLight>();
        public Collider2D targetCollider;

        private readonly HashSet<int> activeLights = new HashSet<int>();
        [SerializeField] private bool isLitDebug;

        public bool IsLit => activeLights.Count > 0;

        private void OnEnable()
        {
            if (targetCollider == null)
            {
                targetCollider = GetComponent<Collider2D>();
            }
            if (!ActiveSensors.Contains(this))
            {
                ActiveSensors.Add(this);
            }
        }

        private void OnDisable()
        {
            ActiveSensors.Remove(this);
            activeLights.Clear();
            isLitDebug = false;
        }

        public static IReadOnlyList<IsInLight> GetActiveSensors()
        {
            return ActiveSensors;
        }

        public void SetLightState(int lightId, bool inLight)
        {
            if (inLight)
            {
                activeLights.Add(lightId);
            }
            else
            {
                activeLights.Remove(lightId);
            }

            isLitDebug = IsLit;
        }

        public void ClearLightState()
        {
            activeLights.Clear();
            isLitDebug = false;
        }
    }
}
