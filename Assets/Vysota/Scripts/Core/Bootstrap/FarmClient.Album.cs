using System;
using System.Threading.Tasks;
using UnityEngine;
using Vysota.Net;

namespace Vysota
{
    public sealed partial class FarmClient
    {
        int photoRevision;

        // Read the frame before the world advances. Only the managed pixel copy
        // leaves Unity's main thread. Finish synchronously when closing a farm.
        async void SavePhoto(string file,byte[] digest,bool automatic)
        {
            int revision=++photoRevision;
            try
            {
                var photo=visual.IslandPhoto(loaded,art,Trees,Pens);
                byte[] pixels;
                try{pixels=photo.GetRawTextureData();}
                finally{UnityEngine.Object.Destroy(photo);}
                byte[] png=automatic ? await Task.Run(()=>Visuals.EncodePhoto(pixels)) : Visuals.EncodePhoto(pixels);
                if(revision==photoRevision)FarmSave.WritePhoto(file,digest,png);
            }
            catch(Exception e){Debug.LogWarning("Island photo unavailable: "+e.Message);}
        }

        public Texture2D SlotPhoto(int slot)
        {
            if(session!=null)return null;
            var file=FarmSave.SlotPath(slot,saveDirectory);
            try
            {
                var photo=Visuals.DecodePhoto(FarmSave.ReadPhoto(file));
                if(photo)return photo;
            }
            catch(Exception e){Debug.LogWarning("Cannot read island photo: "+e.Message);}

            // Legacy farms have no camera image. Draw the saved island at its
            // own date and time, without joining it, advancing it or writing it.
            try
            {
                var world=FarmSave.Load(file,owner.Scenery.Layout);
                if(LayoutIdentity.Hash(world.Layout)!=LayoutIdentity.Hash(owner.Scenery.Layout))return null;
                return RecreatePhoto(world);
            }
            catch(System.IO.InvalidDataException){return null;}
            catch(Exception e)
            {
                Debug.LogWarning("No photograph for slot "+slot+": "+e.Message);
                return null;
            }
        }

        Texture2D RecreatePhoto(WorldState world)
        {
            try
            {
                BuildScenery(world,false);
                visual.Light(world.Time,false,world.Incursion>0||TrainIncursions.Incoming(world));
                visual.Seasons(world,world.Workers.Count>0?world.Workers[0]:null,0);
                FlightControls.fleet.Tick(world,null,0,0,0);
                TractorControls.TractorView(world,null,0);
                art.Tick(world,0,0,0);
                Trees.Grove(world,0,art);
                return visual.IslandPhoto(world,art,Trees,Pens,forDisplay:true);
            }
            finally
            {
                TractorControls.DisposeTractor();
                BuildScenery(backdrop,true);
                visual.Title();
                visual.Seasons(backdrop,null,0);
                FlightControls.fleet.Tick(backdrop,null,0,0,0);
                art.Tick(backdrop,0,0,0);
                Trees.Grove(backdrop,0,art);
            }
        }
    }
}
