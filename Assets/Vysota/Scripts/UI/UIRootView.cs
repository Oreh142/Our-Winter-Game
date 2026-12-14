using System;
using UnityEngine;

namespace Vysota
{
    public sealed class UIRootView : MonoBehaviour
    {
        [SerializeField] ScreenPrefab[] screens;
        public UnityEngine.UI.RawImage WorldSurface;
        public Camera DisplayCamera;
        void Awake()
        {
            DisplayCamera.transform.SetParent(null, false);
            DisplayCamera.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            DisplayCamera.transform.localScale = Vector3.one;
        }

        void OnDestroy()
        {
            if (DisplayCamera) Destroy(DisplayCamera.gameObject);
        }

        public RectTransform Canvas => (RectTransform)transform;
        public Sprite Icon(int id) => GameConfig.Active.ItemIcons[id];

        internal StationScreen Create(string id)
        {
            foreach (var screen in screens)
                if (screen.Id == id)
                {
                    var instance = Instantiate(screen.Prefab, transform, false);
                    return instance.GetComponent<StationScreen>();
                }
            throw new InvalidOperationException("Screen not found - " + id);
        }

        public StationScreen Open(string id)
        {
            var page = Create(id);
            if (page.InitialSelection && UnityEngine.EventSystems.EventSystem.current)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(page.InitialSelection.gameObject);
            return page;
        }
    }
}
