using System;
using System.Collections.Generic;
using UnityEngine;

namespace ThiccTapeman.Utils
{
    public class FunctionUpdater
    {
        private class MonoBehaviourHook : MonoBehaviour
        {
            public FunctionUpdater updater;

            private void Update()
            {
                updater?.Update();
            }

            private void OnDestroy()
            {
                if (updater == null) return;
                updater.active = false;
                updaterList.Remove(updater);
            }
        }

        private static readonly List<FunctionUpdater> updaterList = new List<FunctionUpdater>();

        // ---------------------------------------------------- //
        // Functions to create the function updater             //
        // ---------------------------------------------------- //
        #region Create
        public static FunctionUpdater Create(Action updateFunc)
        {
            return Create(updateFunc, "");
        }

        public static FunctionUpdater Create(Action updateFunc, string functionName)
        {
            if (updateFunc == null) throw new ArgumentNullException(nameof(updateFunc));

            return Create(() =>
            {
                updateFunc();
                return false;
            }, functionName);
        }

        public static FunctionUpdater Create(Func<bool> updateFunc)
        {
            return Create(updateFunc, "", true, false);
        }

        public static FunctionUpdater Create(Func<bool> updateFunc, string functionName)
        {
            return Create(updateFunc, functionName, true, false);
        }

        public static FunctionUpdater Create(Func<bool> updateFunc, string functionName, bool active)
        {
            return Create(updateFunc, functionName, active, false);
        }

        /// <summary>Runs a callback each frame until it returns true or you stop it.</summary>
        /// <param name="updateFunc">Return true to remove this updater.</param>
        /// <param name="functionName">The name used when stopping updates.</param>
        /// <param name="active">If false, wait for Resume.</param>
        /// <param name="stopAllWithSameName">Stop existing callbacks with this name first.</param>
        /// <returns>The updater so you can pause, resume or destroy it.</returns>
        public static FunctionUpdater Create(Func<bool> updateFunc, string functionName, bool active, bool stopAllWithSameName)
        {
            if (updateFunc == null) throw new ArgumentNullException(nameof(updateFunc));

            if (stopAllWithSameName)
            {
                StopAllUpdatersWithName(functionName);
            }

            GameObject gameObject = new GameObject("FunctionUpdater Object " + functionName, typeof(MonoBehaviourHook));
            FunctionUpdater functionUpdater = new FunctionUpdater(gameObject, updateFunc, functionName, active);
            gameObject.GetComponent<MonoBehaviourHook>().updater = functionUpdater;

            updaterList.Add(functionUpdater);
            return functionUpdater;
        }
        #endregion

        // ---------------------------------------------------- //
        // Functions to remove the function updater             //
        // ---------------------------------------------------- //
        #region Remove
        public static void DestroyUpdater(FunctionUpdater funcUpdater)
        {
            funcUpdater?.DestroySelf();
        }
        #endregion

        // ---------------------------------------------------- //
        // Functions to remove by name                          //
        // ---------------------------------------------------- //
        #region Stop
        public static void StopUpdaterWithName(string functionName)
        {
            for (int i = 0; i < updaterList.Count; i++)
            {
                if (updaterList[i].functionName == functionName)
                {
                    updaterList[i].DestroySelf();
                    return;
                }
            }
        }

        public static void StopAllUpdatersWithName(string functionName)
        {
            for (int i = updaterList.Count - 1; i >= 0; i--)
            {
                if (updaterList[i].functionName == functionName)
                {
                    updaterList[i].DestroySelf();
                }
            }
        }
        #endregion

        // ---------------------------------------------------- //
        // The FunctionUpdater class                            //
        // ---------------------------------------------------- //
        #region SelfClass
        private GameObject gameObject;
        private readonly string functionName;
        private bool active;
        private readonly Func<bool> updateFunc;

        public FunctionUpdater(GameObject gameObject, Func<bool> updateFunc, string functionName, bool active)
        {
            this.gameObject = gameObject;
            this.updateFunc = updateFunc;
            this.functionName = functionName;
            this.active = active;
        }

        public void Pause()
        {
            active = false;
        }

        public void Resume()
        {
            if (gameObject != null) active = true;
        }

        private void Update()
        {
            if (!active) return;
            if (updateFunc())
            {
                DestroySelf();
            }
        }

        public void DestroySelf()
        {
            active = false;
            updaterList.Remove(this);
            if (gameObject != null)
            {
                UnityEngine.Object.Destroy(gameObject);
                gameObject = null;
            }
        }
        #endregion
    }
}
