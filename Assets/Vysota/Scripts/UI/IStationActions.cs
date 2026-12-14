using UnityEngine;
using Vysota.Net;

namespace Vysota
{
    public interface IStationActions
    {
        GameInput Inputs { get; }
        Session Play { get; }
        Mode Mode { get; }
        Camera View { get; }
        float Motion { get; }
        float Sensitivity { get; }
        float Music { get; }
        float Effects { get; }
        float TractorSpeed { get; }
        float AirSpeed { get; }
        int Destination { get; }
        int FocusFish { get; }
        bool ShowFlightKeys { get; }
        bool VoiceOn { get; }
        string VoiceStatus { get; }
        System.DateTime? SlotDate(int slot);
        void OpenSlot(Mode mode, int slot);
        void Join(Mode mode, string address);
        void Click();
        void CancelJoin();
        void Resume();
        void End(bool save = true);
        void Quit();
        void Select(Tool tool);
        void Craft(Tool tool);
        void Companion(MountKind kind, bool train);
        void Sell();
        void Setting(int index, float value);
        void Navigate(int island);
        void OpenPhotos();
        void Skin(bool fan);
        void ToggleVoice();
        void BeginPenTool(MountKind kind);
        void StartTable(int type);
        void ResetPenTool();
        void ResetTableTool();
        void ResetSproutTool();
        void SelectCell(int index, int shortcut = -1);
    }
}
