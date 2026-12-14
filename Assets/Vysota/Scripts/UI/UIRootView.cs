using System;
using TMPro;
using UnityEngine;

namespace Vysota
{
    [Serializable]
    public struct ScreenPrefab
    {
        public string Id;
        public GameObject Prefab;
    }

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
        public Sprite Icon(int id) => GameConfig.Active.Theme.Icons[id];

        public StationScreen Open(string id)
        {
            foreach (var screen in screens)
                if (screen.Id == id)
                {
                    var instance = Instantiate(screen.Prefab, transform, false);
                    var page = instance.GetComponent<StationScreen>();
                    if (page.InitialSelection && UnityEngine.EventSystems.EventSystem.current)
                        UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(page.InitialSelection.gameObject);
                    return page;
                }
            throw new InvalidOperationException("Не найден экран " + id);
        }


    }
}
