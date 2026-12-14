using UnityEngine;
using TMPro;

namespace Vysota
{
    [CreateAssetMenu(menuName = "Vysota/Client/UITheme")]
    public sealed class UITheme : ScriptableObject
    {
        public Sprite Timber, Enamel, Copper, Parchment, Pocket;
        public TMP_FontAsset Body, Display;
        public Sprite[] Icons;
        public Color Ink = new Color32(23,33,32,255);
        public Color Paper = new Color32(255,235,195,255);
        public Color Rust = new Color32(196,84,48,255);
        public Color Amber = new Color32(246,192,105,255);
        public Color Sky = new Color32(121,222,199,255);
        public Color Muted = new Color32(196,198,173,255);
    }
}
