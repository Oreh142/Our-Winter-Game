using UnityEngine;
using UnityEngine.InputSystem;

namespace Vysota
{
    public sealed partial class FarmGame : MonoBehaviour
    {
        [SerializeField] InputActionAsset controls;
        [SerializeField] UIRootView uiPrefab;
        [SerializeField] FarmScenery scenery;
        internal FarmScenery Scenery => scenery;
        FarmClient client;

        void Awake()
        {
            scenery.Prepare();
            client = new FarmClient(this, controls, uiPrefab);
        }
        void Update() => client?.Tick();
        void OnApplicationQuit() => client?.Close();
        void OnDestroy() => client?.Dispose();
    }
}
