using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vysota
{
    // A prefab supplies its controller next to its MechanicView. It never owns a Unity Update.
    public interface IInteractionMode : IZoneMode
    {
        ControlContext Context { get; }
        bool Inventory { get; }
        void Enter(FarmClient client,Worker player);
        void Sync(FarmClient client,Worker player);
        void Input(FarmClient client,Worker player,float dt,bool play);
        void Draw(FarmClient client,Worker player);
        string Hint(FarmClient client,Worker player);
        void Exit(FarmClient client,Worker player);
    }

    public abstract class InteractionMode : MonoBehaviour,IInteractionMode
    {
        public virtual ControlContext Context => ControlContext.Character;
        public virtual bool Inventory => false;
        public virtual void Enter(FarmClient client,Worker player) {}
        public virtual void Sync(FarmClient client,Worker player) {}
        public virtual void Input(FarmClient client,Worker player,float dt,bool play)
        {
            if(play&&client.Inputs.Pressed(Control.Interact))client.Play.Do(FarmObject.Input(player));
        }
        public virtual void Draw(FarmClient client,Worker player) {}
        public virtual string Hint(FarmClient client,Worker player) => client.Inputs.Label(Control.Interact)+Loc.Get("Input.Finish");
        public virtual void Exit(FarmClient client,Worker player) {}
    }

    internal sealed partial class InteractionController
    {
        readonly Dictionary<Access,IInteractionMode> transport=new();
        internal void Register(Access access,IInteractionMode mode) => transport.Add(access,mode);
        internal IInteractionMode Mode { get; private set; }
        internal bool CapturesPause => Mode?.Context==ControlContext.UI;
        uint revision;
        WorldState bound;

        internal void Reset()
        {
            Cancel();
            Mode?.Exit(client,null);
            Mode=null;revision=0;
            if(bound!=null)bound.Visibility=null;
            bound=null;
        }

        internal void AfterInput(WorldState world,Worker player)
        {
            if(revision!=player.ActivityRevision)Sync(world,player);
        }

        internal void Sync(WorldState world,Worker player)
        {
            if(bound!=world)
            {
                if(bound!=null)bound.Visibility=null;
                bound=world;
                world.Visibility=client.level.Visible;
            }
            if(revision!=player.ActivityRevision)
            {
                Cancel();
                Mode?.Exit(client,player);
                Mode=null;
                consumed=true;
                revision=player.ActivityRevision;
                if(player.Activity!=0)
                {
                    if(transport.TryGetValue(player.Activity,out var driver))Mode=driver;
                    else Mode=client.level.Views[player.OwnerId].GetComponent<IInteractionMode>()
                        ??throw new InvalidOperationException("Missing interaction controller for "+player.OwnerId);
                    client.body.enabled=false;
                    client.art.HidePreview();
                    client.walk=client.swing=0;
                    Mode.Enter(client,player);
                }
                else if(!RescueLines.Guided(player))client.Teleport(player);
                client.uiRefresh=0;
            }
            else Mode?.Sync(client,player);
        }
    }
}
