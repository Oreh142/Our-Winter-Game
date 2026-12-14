using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Vysota
{
    public enum ControlContext { OnFoot, Flight, Tractor, Rescue, Bench, Rail, Well, Menu }
    public enum Control
    {
        Pause, Inventory, Hatchery, Garage, Atlas, Ledger, HideHUD, Photo, Left, Right, Forward, Back, Sprint, Jump, Interact, Board, Companion, AlternateSeat, CastLine, Tow, PlantTree, Remove, Primary, Secondary, Look, Scroll, Slot1, Slot2, Slot3, Slot4, Slot5, Descend, BailOut, Boost, SlideLeft, SlideRight, Point
    }

    public sealed class GameInput : IDisposable
    {
        readonly InputActionAsset actions;
        readonly InputActionMap global;
        readonly InputAction[] bound = new InputAction[Enum.GetValues(typeof(Control)).Length];
        InputActionMap active;
        ControlContext currentContext;
        public GameInput(InputActionAsset source)
        {
            if (!source) throw new ArgumentNullException(nameof(source));
            actions = UnityEngine.Object.Instantiate(source);
            actions.Disable();
            global = actions.FindActionMap("Global", true);
            global.Enable();
            SetContext(ControlContext.Menu);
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
            currentContext = context;
            var next = actions.FindActionMap(context.ToString(), true);
            active?.Disable();
            active = next;
            active.Enable();
            foreach (Control control in Enum.GetValues(typeof(Control)))
            {
                string name = control.ToString();
                bound[(int)control] = active.FindAction(name) ?? global.FindAction(name);
            }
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
        public bool SlotPressed(int index) => Pressed((Control)((int)Control.Slot1 + index));

        public void Dispose()
        {
            actions.Disable();
            UnityEngine.Object.Destroy(actions);
        }
    }
}
