#if VYSOTA_QA
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using Vysota.Net;

namespace Vysota
{
    public sealed partial class FarmClient
    {
        IEnumerator ControlsTest()
        {
            var module = ui.Canvas.GetComponentInChildren<InputSystemUIInputModule>();
            bool Only(ControlContext context)
            {
                foreach (var map in module.actionsAsset.actionMaps)
                    if (map.enabled != (map.name == context.ToString())) return false;
                return module.enabled == (context == ControlContext.UI);
            }

            if (!Only(ControlContext.UI))
            {
                Debug.LogError("QA title should own the UI map");
                Application.Quit(14);
                yield break;
            }

            Begin(Mode.Solo, true, false);
            var p = session.Me;
            yield return Until(() => Only(ControlContext.Character), "character input map");
            yield return new WaitForSecondsRealtime(.2f);
            var pos = p.Pos;
            int slot = p.Pack.ActiveSlot;
            yield return Tap(Key.Tab);
            yield return Until(() => ui.Blocked && Only(ControlContext.UI), "inventory input map");
            Hold(Key.W, Key.Space, Key.Digit3);
            yield return new WaitForSecondsRealtime(.2f);
            Hold();
            if (p.Pos != pos || p.Pack.ActiveSlot != slot)
            {
                Debug.LogError("QA gameplay input reached the character through the inventory");
                Application.Quit(14);
                yield break;
            }
            yield return Tap(Key.Tab);
            yield return Until(() => !ui.Blocked && Only(ControlContext.Character), "close inventory");

            var tractor = session.World.Tractor;
            StandAt(tractor.Pos + new Vector3(2.39f, 0, -2.024f), -49.6f, 9);
            yield return new WaitForSecondsRealtime(.3f);
            yield return Tap(Key.E);
            yield return Until(() => p.Tractor && Only(ControlContext.Vehicle), "board tractor");
            yield return Tap(Key.Escape);
            yield return Until(() => p.Tractor && ui.Blocked && Only(ControlContext.UI), "pause in tractor");
            yield return Tap(Key.Enter);
            yield return Until(() => p.Tractor && !ui.Blocked && Only(ControlContext.Vehicle), "submit pause close and resume tractor input");
            yield return new WaitForSecondsRealtime(.3f);
            yield return Tap(Key.E);
            yield return Until(() => !p.Tractor && Only(ControlContext.Character), "exit tractor");

            Select(Tool.WateringCan);
            StandAt(WorldQuery.Well + Vector3.back * 2.85f, 0, 7);
            yield return new WaitForSecondsRealtime(.3f);
            yield return Tap(Key.E);
            yield return Until(() => p.WellId != 0 && Only(ControlContext.UI), "well input map");
            yield return Tap(Key.Tab);
            Hold(Key.D);
            yield return Until(() => p.Depth > 0 && !ui.Blocked, "turn winch without opening inventory");
            Hold();
            yield return new WaitForSecondsRealtime(.3f);
            yield return Tap(Key.Escape);
            yield return Until(() => p.WellId == 0 && Only(ControlContext.Character), "cancel winch");
            End(false);
            yield return null;
            if (!Only(ControlContext.UI))
            {
                Debug.LogError("QA returning to title did not restore the UI map");
                Application.Quit(14);
                yield break;
            }
            Debug.Log("QA input maps complete: character, inventory, tractor, pause, winch and title");
            Application.Quit();
   