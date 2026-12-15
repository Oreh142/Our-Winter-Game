using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;

namespace Vysota
{
    public sealed class GameInput : IDisposable
    {
        readonly InputActionAsset actions;
        readonly float cursorSpeed;
        readonly InputAction[] bound = new InputAction[Enum.GetValues(typeof(Control)).Length];
        InputActionMap active;
        InputSystemUIInputModule uiModule;
        ControlContext currentContext;
        Mouse virtualMouse, lastMouse;
        bool menuPointer;
        int switchedFrame;
        public bool UsingGamepad { get; private set; }
        public bool CursorActive { get; private set; }
        public GameInput(InputActionAsset source, float cursorSpeed)
        {
            if (!source) throw new ArgumentNullException(nameof(source));
            this.cursorSpeed = cursorSpeed;
            actions = UnityEngine.Object.Instantiate(source);
            actions.Disable();
            SetContext(ControlContext.UI);
            InputSystem.onAfterUpdate += UpdateCursor;
        }

        public void AttachUI(InputSystemUIInputModule module)
        {
            uiModule = module;
            uiModule.enabled = false;
            uiModule.actionsAsset = actions;
            uiModule.enabled = currentContext == ControlContext.UI;
        }

#if VYSOTA_QA
        public void UseReviewDevices(params InputDevice[] devices)
        {
            actions.devices = devices;
        }
#endif

        public void SetContext(ControlContext context)
        {
            if (active != null && context == currentContext) return;
            var next = actions.FindActionMap(context.ToString(), true);
            if (uiModule && uiModule.enabled) uiModule.enabled = false;
            if (active != null)
            {
                active.actionTriggered -= TrackDevice;
                active.Disable();
            }
            currentContext = context;
            switchedFrame = Time.frameCount;
            active = next;
            active.actionTriggered += TrackDevice;
            active.Enable();
            foreach (Control control in Enum.GetValues(typeof(Control)))
                bound[(int)control] = active.FindAction(control.ToString());
            if (uiModule && context == ControlContext.UI) uiModule.enabled = true;
        }

        public int BeltKey()
        {
            for(int i=0;i<=(int)Control.Belt9-(int)Control.Belt1;i++)
                if(Pressed(Control.Belt1+i))return i;
            return -1;
        }

        public bool Pressed(Control action) => bound[(int)action]?.WasPressedThisFrame() == true;
        public bool Performed(Control action) => bound[(int)action]?.WasPerformedThisFrame() == true;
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

        public Vector2 PointerPosition => CursorActive ? virtualMouse.position.ReadValue() :
            lastMouse != null && lastMouse.added ? lastMouse.position.ReadValue() : Vector(Control.MousePosition);

        public Vector2 CameraDelta(float mouseLimit, float sensitivity, float stickSpeed, float dt) =>
            (Application.isFocused ? Vector2.ClampMagnitude(Vector(Control.Look), mouseLimit) * sensitivity : Vector2.zero) +
            Vector(Control.StickLook) * (stickSpeed * dt);

        public string Label(Control action) => action switch
        {
            Control.Interact => UsingGamepad ? "X" : "E",
            Control.Jump => UsingGamepad ? "A" : Loc.Get("Input.Space"),
            Control.Descend => UsingGamepad ? "B" : "Ctrl",
            Control.Sprint => UsingGamepad ? "LB" : "Shift",
            Control.Primary => UsingGamepad ? "RT" : Loc.Get("Input.LeftButton"),
            Control.Secondary or Control.Remove => UsingGamepad ? "LT" : Loc.Get("Input.RightButton"),
            Control.Inventory => UsingGamepad ? "Y" : "Tab",
            Control.Planner => UsingGamepad ? "RB" : "B",
            Control.Office => UsingGamepad ? "View" : "F",
            Control.Lower => UsingGamepad ? "D-pad <" : "R",
            Control.Cycle => UsingGamepad ? "D-pad >" : "G",
            Control.Rotate => UsingGamepad ? "X" : "R",
            Control.Unload => UsingGamepad ? "D-pad ^" : "U",
            Control.Emotes => UsingGamepad ? "B" : "G",
            Control.Horn => UsingGamepad ? "LS" : "H",
            Control.ChangeView => UsingGamepad ? "RS" : "V",
            Control.Wagon => UsingGamepad ? "D-pad v" : "T",
            Control.Pause => UsingGamepad ? "Menu" : "Esc",
            _ => action.ToString()
        };

        public void SetMenuPointer(bool enabled)
        {
            if (menuPointer == enabled) return;
            menuPointer = enabled;
            if (!enabled) StopCursor();
        }

        void TrackDevice(InputAction.CallbackContext change)
        {
            if (!change.performed || change.control.device == virtualMouse) return;
            if (change.control.device is Gamepad)
                UsingGamepad = true;
            else if (change.control.device is Keyboard || change.control.device is Mouse)
            {
                if (change.control.device is Mouse mouse)
                {
                    // Enabling a map reports the old mouse position again. It
                    // must not steal focus from the pad that opened a sheet.
                    if (UsingGamepad && (change.action.name=="MousePosition" || change.action.name=="Point") &&
                        (Time.frameCount<=switchedFrame+1 || mouse.delta.ReadValue().sqrMagnitude<.01f)) return;
                    lastMouse = mouse;
                }
                UsingGamepad = false;
            }
        }

        void UpdateCursor()
        {
            if (InputState.currentUpdateType != InputUpdateType.Dynamic || !menuPointer || currentContext != ControlContext.UI) return;
            var stick = Vector(Control.CursorMove);
            if (!UsingGamepad)
            {
                if (CursorActive) StopCursor();
                return;
            }
            bool click = bound[(int)Control.CursorClick].IsPressed();
            bool alternate = bound[(int)Control.CursorAlternate].IsPressed();
            if (!CursorActive && stick == Vector2.zero && !click && !alternate) return;
            if (virtualMouse == null)
            {
                virtualMouse = (Mouse)InputSystem.AddDevice("VirtualMouse");
                if (actions.devices.HasValue)
                {
                    var devices = new System.Collections.Generic.List<InputDevice>(actions.devices.Value) { virtualMouse };
                    actions.devices = devices.ToArray();
                }
            }
            var before = CursorActive ? virtualMouse.position.ReadValue() : new Vector2(Screen.width * .5f, Screen.height * .5f);
            CursorActive = true;
            var position = before + stick * (Screen.height * cursorSpeed * Mathf.Min(Time.unscaledDeltaTime, .05f));
            position.x = Mathf.Clamp(position.x, 0, Screen.width - 1);
            position.y = Mathf.Clamp(position.y, 0, Screen.height - 1);
            var state = new MouseState { position = position, delta = position - before };
            InputState.Change(virtualMouse, state.WithButton(MouseButton.Left, click).WithButton(MouseButton.Right, alternate));
        }

        void StopCursor()
        {
            CursorActive = false;
            if (virtualMouse != null)
                InputState.Change(virtualMouse, new MouseState { position = virtualMouse.position.ReadValue() });
        }

        public void Dispose()
        {
            InputSystem.onAfterUpdate -= UpdateCursor;
            if (active != null) active.actionTriggered -= TrackDevice;
            if (uiModule) uiModule.enabled = false;
            actions.Disable();
            if (virtualMouse != null) InputSystem.RemoveDevice(virtualMouse);
            UnityEngine.Object.Destroy(actions);
        }
    }
}
