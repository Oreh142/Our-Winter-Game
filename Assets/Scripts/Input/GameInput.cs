using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.UI;

namespace Vysota
{
    public enum ControlContext { Character, UI, Vehicle }
    public enum Control
    {
        Pause, Inventory, Hatchery, Garage, Atlas, Ledger, HideHUD, Photo, Left, Right, Forward, Back, Sprint, Jump, Interact, Board, Companion, AlternateSeat, CastLine, Tow, PlantTree, Remove, Primary, Secondary, Look, Scroll, Slot1, Slot2, Slot3, Slot4, Slot5, Descend, BailOut, Boost, SlideLeft, SlideRight, MousePosition, Slot6, Slot7, Slot8, Slot9
    }

    public sealed class GameInput : IDisposable
    {
        readonly InputActionAsset actions;
        readonly InputAction[] bound = new InputAction[Enum.GetValues(typeof(Control)).Length];
        InputActionMap active;
        InputSystemUIInputModule uiModule;
        ControlContext currentContext;
        public GameInput(InputActionAsset source)
        {
            if (!source) throw new ArgumentNullException(nameof(source));
            actions = UnityEngine.Object.Instantiate(source);
            actions.Disable();
            SetContext(ControlContext.UI);
        }

        public void AttachUI(InputSystemUIInputModule module)
        {
            uiModule = module;
            uiModule.enabled = false;
            uiModule.actionsAsset = actions;
            uiModule.enabled = currentContext == ControlContext.UI;
        }

#if VYSOTA_QA
        public void UseReviewDevices(Keyboard keyboard,Mouse mouse)
        {
            actions.devices=new InputDevice[]{keyboard,mouse};
        }
#endif

        public void SetContext(ControlContext context)
        {
            if (active != null && context == currentContext) return;
            var next = actions.FindActionMap(context.ToString(), true);
            if (uiModule && uiModule.enabled) uiModule.enabled = false;
            active?.Disable();
            currentContext = context;
            active = next;
            active.Enable();
            foreach (Control control in Enum.GetValues(typeof(Control)))
                bound[(int)control] = active.FindAction(control.ToString());
            if (uiModule && context == ControlContext.UI) uiModule.enabled = true;
        }

        public bool Pressed(Control action) => bound[(int)action]?.WasPressedThisFrame() == true;
        public bool Released(Control action) => bound[(int)action]?.WasReleasedThisFrame() == true;
        public bool Held(Control control)
        {
            var action = bound[(int)control];
            if (action == null) return false;
            if (action.IsPressed()) return true;
            // A guest can enter another seat while a bound button is already down.
            // Query the new map's held controls without synthesizing a press edge.
            foreach (var binding in action.controls)
                if (binding is ButtonControl button && button.isPressed) return true;
            return false;
        }
        public Vector2 Vector(Control action) => bound[(int)action]?.ReadValue<Vector2>() ?? Vector2.zero;
        public bool SlotPressed(int index) => (uint)index<9 &&
            Pressed(index<5?(Control)((int)Control.Slot1+index):(Control)((int)Control.Slot6+index-5));

        public void Dispose()
        {
            if (uiModule) uiModule.enabled = false;
            actions.Disable();
            UnityEngine.Object.Destroy(actions);
        }
    }
}
