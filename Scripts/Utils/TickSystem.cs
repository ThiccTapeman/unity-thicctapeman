using System;
using UnityEngine;

namespace ThiccTapeman.Utils
{
    public class TickSystem
    {
        public static TickSystem instance;

        public class OnTickEventArgs : EventArgs
        {
            public int tick;
        }

        public event EventHandler<OnTickEventArgs> OnTick;

        private const float TICK_TIMER_MAX = .01f;

        private GameObject tickSystemGameObject;
        private int tick;

        /// <summary>Creates a new clock if the previous scene destroyed its tick object.</summary>
        public static TickSystem GetInstance()
        {
            if (instance != null && instance.tickSystemGameObject != null) return instance;

            instance = new TickSystem();
            instance.tickSystemGameObject = new GameObject("TickSystem");
            instance.tickSystemGameObject.AddComponent<TickSystemObject>();
            return instance;
        }

        public static int GetTick()
        {
            return GetInstance().tick;
        }

        private class TickSystemObject : MonoBehaviour
        {
            private float tickTimer;

            private void Update()
            {
                if (instance == null || instance.tickSystemGameObject != gameObject) return;

                tickTimer += Time.deltaTime;
                if (tickTimer < TICK_TIMER_MAX) return;

                tickTimer -= TICK_TIMER_MAX;
                instance.tick++;
                instance.OnTick?.Invoke(this, new OnTickEventArgs { tick = instance.tick });
            }

            private void OnDestroy()
            {
                if (instance != null && instance.tickSystemGameObject == gameObject) instance = null;
            }
        }
    }
}
