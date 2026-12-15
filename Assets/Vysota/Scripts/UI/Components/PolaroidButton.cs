using LitMotion;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Vysota
{
    // Only the stationary button participates in raycasts. The print moves independently.
    public sealed class PolaroidButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        ISelectHandler, IDeselectHandler, IPointerDownHandler, IPointerUpHandler
    {
        public Button Click;
        public RectTransform Face;
        public RawImage Photo;
        public Image Shade;
        public TMP_Text Caption;
        internal Vector2 Position => ((RectTransform)transform).anchoredPosition;
        internal float Tilt { get; private set; }
        MotionHandle motion;
        Button pin;
        Vector2 fixedCorner;
        float lift;
        bool selected, pressed, flying;

        internal void Place(Vector2 at, float tilt, Button left, Button right, Button back)
        {
            ((RectTransform)transform).anchoredPosition = at;
            Tilt = tilt;
            Click.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit, selectOnLeft = left, selectOnRight = right,
                selectOnUp = back ? back : left, selectOnDown = back ? back : right
            };
            Pose(0);
        }

        // Pin the print by this corner while hovering. The cross is a stationary
        // sibling of the moving face and receives its own clicks and navigation.
        internal void Pin(Button button, bool visible)
        {
            pin = visible ? button : null;
            button.gameObject.SetActive(visible);
            var nav = Click.navigation;
            nav.selectOnUp = visible ? button : nav.selectOnDown;
            Click.navigation = nav;
            if (visible)
            {
                var rect = (RectTransform)button.transform;
                fixedCorner = new Vector2(Face.rect.width * .5f - 23, Face.rect.height * .5f - 23);
                rect.anchoredPosition = Quaternion.Euler(0, 0, Tilt) * fixedCorner;
                nav.selectOnDown = Click;
                nav.selectOnUp = Click;
                button.navigation = nav;
            }
            Pose(lift);
        }

        public void OnPointerEnter(PointerEventData data)
        {
            if (Click.IsInteractable() && !flying) Click.Select();
        }

        public void OnPointerExit(PointerEventData data)
        {
            var events = EventSystem.current;
            if (events && events.currentSelectedGameObject == gameObject && !flying && Click.IsInteractable())
                events.SetSelectedGameObject(null);
        }

        public void OnSelect(BaseEventData data)
        {
            selected = true;
            transform.SetAsLastSibling();
            Animate();
        }

        public void OnDeselect(BaseEventData data)
        {
            selected = pressed = false;
            Animate();
        }

        public void OnPointerDown(PointerEventData data) { pressed = true; Animate(); }
        public void OnPointerUp(PointerEventData data) { pressed = false; Animate(); }

        void Animate()
        {
            if (flying || !isActiveAndEnabled) return;
            motion.TryCancel();
            var cfg = GameConfig.Active.Menu;
            motion = LMotion.Create(lift, selected ? pressed ? .74f : 1f : 0f, selected ? cfg.Hover : cfg.Release)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale).WithEase(Ease.OutCubic).Bind(Pose);
        }

        void Pose(float value)
        {
            lift = value;
            var cfg = GameConfig.Active.Menu;
            float zoom = Mathf.Lerp(1, pin ? 1 + (cfg.Zoom - 1) * .3f : cfg.Zoom, value);
            Face.localScale = Vector3.one * zoom;
            Face.localRotation = Quaternion.Euler(0, 0, Tilt * (1 - value));
            Face.anchoredPosition = pin
                ? ((RectTransform)pin.transform).anchoredPosition - (Vector2)(Face.localRotation * (fixedCorner * zoom))
                : Vector2.up * (cfg.Lift * value);
            Shade.rectTransform.anchoredPosition = new Vector2(3, -6 - value * 11);
            Shade.color = new Color(.05f, .07f, .1f, .48f + value * .2f);
            Caption.color = Color.Lerp(StationUI.Ink, StationUI.C(0xad4127), value);
        }

        internal void Fly(bool active)
        {
            motion.TryCancel();
            flying = active;
            if (pin) pin.gameObject.SetActive(!active);
            if (active) transform.SetAsLastSibling();
            else Pose(1);
        }

        void OnDisable()
        {
            motion.TryCancel();
            pressed = selected = false;
            if (!flying && Face) Pose(0);
        }
    }
}
