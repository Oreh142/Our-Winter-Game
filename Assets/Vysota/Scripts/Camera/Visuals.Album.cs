using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;
using V=UnityEngine.Vector3;

namespace Vysota
{
    sealed partial class Visuals
    {
        // A square print in the deck and a wide photograph on the back of the card
        // share one exposure. Keep the farm inside the central square.
        const int AlbumWidth=768,AlbumHeight=432;
        Camera album;
        readonly List<GameObject> hidden=new();

        void FrameFarm(WorldState world)
        {
            var settings=GameConfig.Active.Camera;
            var rotation=Quaternion.Euler(settings.AlbumPitch,settings.AlbumYaw,0);
            static bool Cultivated(Site site)=>site.Kind is SiteKind.Plot or SiteKind.Tilled or SiteKind.Sprinkler or SiteKind.Beacon;
            var area=new Bounds(new V(0,1,1),new V(16,2,14));
            foreach(var building in world.Works.Buildings)area.Encapsulate(building.Pos);
            foreach(var pen in world.Nursery.Pens)area.Encapsulate(pen.Pos);
            foreach(var site in world.Sites)
                if(Cultivated(site))
                    area.Encapsulate(site.Pos);
            V focus=area.center;
            var inverse=Quaternion.Inverse(rotation);
            float slope=Tan(settings.AlbumFov*Deg2Rad*.5f);
            float distance=settings.AlbumDistance;
            void Include(V point,float margin)
            {
                V p=inverse*(point-focus);
                distance=Max(distance,Max(Abs(p.x)+margin,(Abs(p.y)+margin)/.84f)/slope-p.z);
            }
            Include(new V(0,2,1),8);
            foreach(var building in world.Works.Buildings)Include(building.Pos,5);
            foreach(var pen in world.Nursery.Pens)Include(pen.Pos,4);
            foreach(var site in world.Sites)
                if(Cultivated(site))
                    Include(site.Pos,2);
            album.transform.SetPositionAndRotation(focus-rotation*V.forward*distance,rotation);
            album.fieldOfView=settings.AlbumFov;
            album.aspect=(float)AlbumWidth/AlbumHeight;
        }

        void Hide(Transform item)
        {
            if(!item||!item.gameObject.activeSelf)return;
            hidden.Add(item.gameObject);
            item.gameObject.SetActive(false);
        }

        internal Texture2D IslandPhoto(WorldState world,FarmArt art,GroveSession trees,FishPens pens,bool forDisplay=false)
        {
            if(!album)
            {
                album=new GameObject("Island photograph").AddComponent<Camera>();
                album.enabled=false;
                album.allowMSAA=album.allowHDR=false;
                album.clearFlags=CameraClearFlags.Skybox;
                album.nearClipPlane=.3f;
                album.farClipPlane=GameConfig.Active.Camera.FarClip;
                album.cullingMask=camera.cullingMask&~(1<<28);
            }
            FrameFarm(world);
            var active=RenderTexture.active;
            var haze=Shader.GetGlobalVector("_VysotaHaze");
            var surface=RenderTexture.GetTemporary(AlbumWidth,AlbumHeight,24,RenderTextureFormat.ARGB32);
            Texture2D photo=null;
            try
            {
                album.targetTexture=surface;
                // The album uses a separate exterior camera, even during a cockpit save.
                if(hiddenOccupantPart)hiddenOccupantPart.gameObject.SetActive(true);
                art.HideOverlays(Hide);
                Hide(trees?.SeedMarker);
                Hide(pens?.PenMarker);
                // Distant farms are photographed above the ground haze.
                Shader.SetGlobalVector("_VysotaHaze",new Vector4(haze.x,haze.y,haze.z,haze.w*.32f));
                RenderPipeline.SubmitRenderRequest(album,new UniversalRenderPipeline.SingleCameraRequest{destination=surface});
                RenderTexture.active=surface;
                photo=new Texture2D(AlbumWidth,AlbumHeight,TextureFormat.RGB24,false);
                photo.ReadPixels(new Rect(0,0,AlbumWidth,AlbumHeight),0,0,false);
                if(forDisplay)photo.Apply(false,true);
                return photo;
            }
            catch
            {
                if(photo)Object.Destroy(photo);
                throw;
            }
            finally
            {
                if(hiddenOccupantPart)hiddenOccupantPart.gameObject.SetActive(false);
                RenderTexture.active=active;
                album.targetTexture=null;
                RenderTexture.ReleaseTemporary(surface);
                Shader.SetGlobalVector("_VysotaHaze",haze);
                foreach(var item in hidden)if(item)item.SetActive(true);
                hidden.Clear();
            }
        }

        internal static byte[] EncodePhoto(byte[] rgb)=>
            ImageConversion.EncodeArrayToPNG(rgb,GraphicsFormat.R8G8B8_UNorm,AlbumWidth,AlbumHeight);

        internal static Texture2D DecodePhoto(byte[] png)
        {
            if(png==null||png.Length<24)return null;
            int Dimension(int offset)=>png[offset]<<24|png[offset+1]<<16|png[offset+2]<<8|png[offset+3];
            if(Dimension(0)!=unchecked((int)0x89504e47)||Dimension(16)!=AlbumWidth||Dimension(20)!=AlbumHeight)return null;
            var texture=new Texture2D(2,2,TextureFormat.RGB24,false);
            bool loaded=false;
            try
            {
                loaded=texture.LoadImage(png,true);
                return loaded?texture:null;
            }
            finally{if(!loaded)Object.Destroy(texture);}
        }
    }
}
