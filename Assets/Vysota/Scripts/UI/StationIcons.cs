using UnityEngine;

namespace Vysota
{
    public sealed partial class StationUI
    {
        internal Sprite Stamp(int id) => rootView.Icon(id);

        public void Dispose()
        {
            Menus.Reset();
            TuningScreen.DisposeTuning();
            Office.CloseBay();
            if (rootView) Object.Destroy(rootView.gameObject);
        }
    }
}
