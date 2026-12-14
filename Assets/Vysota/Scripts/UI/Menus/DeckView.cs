using UnityEngine;
using UnityEngine.UI;

namespace Vysota
{
    public abstract class DeckView : StationScreen
    {
        public PolaroidButton[] Cards;
        public override Selectable InitialSelection => Cards[0].Click;

        internal void Arrange()
        {
            for (int i = 0; i < Cards.Length; i++)
            {
                float offset = i - (Cards.Length - 1) * .5f;
                float height = this is TitleView ? -69 : -41;
                float spacing = this is TitleView ? 236 : 256;
                var position = new Vector2(offset * spacing, height - 16 * offset * offset);
                var left = Cards[(i + Cards.Length - 1) % Cards.Length].Click;
                var right = Cards[(i + 1) % Cards.Length].Click;
                Cards[i].Place(position, -offset * 6f, left, right, Close);
            }
            if (!Close) return;
            Close.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit, selectOnUp = Cards[0].Click,
                selectOnDown = Cards[0].Click
            };
        }
    }
}
