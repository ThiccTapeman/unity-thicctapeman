using UnityEngine;

namespace ThiccTapeman.SceneSystem
{
    public class SceneSwitch : MonoBehaviour
    {
        public void SwitchScene(string name)
        {
            SceneTransition.GetInstance().TransitionToScene(name);
        }
    }
}
