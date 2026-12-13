using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Vysota
{
    sealed class Visuals
    {
        readonly Camera camera;
        readonly Light sun;
        readonly Material sky,print;
        readonly RawImage view;
        RenderTexture target;
        float hurt,phase;
        public Visuals(Camera cam,Transform canvas)
        {
            // Render an explicit display pass. Layer 5 is full-resolution UI.
            var display=new GameObject("Экран").AddComponent<Camera>();
            display.cullingMask=1<<5;display.depth=20;display.clearFlags=CameraClearFlags.SolidColor;
            display.backgroundColor=Color.black;display.allowMSAA=false;display.allowHDR=false;
            var ui=canvas.GetComponent<Canvas>();
            ui.renderMode=RenderMode.ScreenSpaceCamera;ui.worldCamera=display;ui.planeDistance=10;
            cam.cullingMask&=~(1<<5);
            camera=cam;sun=GameObject.Find("Directional Light").GetComponent<Light>();
            camera.clearFlags=CameraClearFlags.Skybox;

            camera.allowMSAA=false;camera.allowHDR=false;
            camera.nearClipPlane=.035f;camera.farClipPlane=225;
            sun.shadows=LightShadows.None;
            RenderSettings.sun=sun;
            RenderSettings.ambientMode=AmbientMode.Flat;
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;
            RenderSettings.skybox=sky=new Material(Resources.Load<Shader>("Strata"));
            print=new Material(Resources.Load<Shader>("Print"));
            view=new GameObject("Плёнка",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
            view.gameObject.layer=5;
            var t=view.rectTransform;
            t.SetParent(canvas,false);t.anchorMin=Vector2.zero;t.anchorMax=Vector2.one;
            t.offsetMin=t.offsetMax=Vector2.zero;
            view.raycastTarget=false; view.material=print;
            Resize();
        }
        void Resize()
        {
            int h=360, w=Clamp(RoundToInt(h*(float)Screen.width/Max(1,Screen.height)),260,1280);
            if(target&&target.width==w)return;
            if(target){camera.targetTexture=null;target.Release();Object.Destroy(target);}
            target=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32){
                name="Видеосигнал",filterMode=FilterMode.Point,antiAliasing=1,wrapMode=TextureWrapMode.Clamp
            };
            target.Create();camera.targetTexture=target;view.texture=target;
            camera.aspect=w/(float)h;
        }
        static float Ramp(float t,float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,t));
        public void Light(float t,bool title)
        {
            Resize();
            float night=Ramp(t,144,176)*Ramp(t,240,224);
            float dusk=Ramp(t,104,146)*(1-night);
            sky.SetFloat("_Night",night);sky.SetFloat("_Dusk",dusk);
            sky.SetFloat("_Clock",Time.time);
            print.SetFloat("_Menu",title?1:0);
            print.SetFloat("_Hurt",hurt);hurt=MoveTowards(hurt,0,Time.deltaTime*2.1f);
            RenderSettings.fogStartDistance=Lerp(9,5,night);RenderSettings.fogEndDistance=Lerp(130,90,night);
            RenderSettings.fogColor=Color.Lerp(Color.Lerp(new Color(.84f,.806f,.675f),new Color(1,.627f,.423f),dusk),new Color(.21f,.265f,.36f),night);
            var fog=RenderSettings.fogColor.linear;
            Shader.SetGlobalVector("_VysotaHaze",new Vector4(fog.r,fog.g,fog.b,1/(RenderSettings.fogEndDistance-10)));
            RenderSettings.ambientLight=Color.Lerp(new Color(.55f,.575f,.626f),new Color(.26f,.35f,.49f),night);
            sun.color=Color.Lerp(Color.Lerp(new Color(1,.91f,.67f),new Color(1,.635f,.36f),dusk),new Color(.51f,.64f,1),night);
            sun.intensity=Lerp(1.12f,.54f,night);
            sun.transform.rotation=Quaternion.Euler(33-16*dusk,158,0);
        }
        public void Title()
        {
            camera.fieldOfView=56;
            camera.transform.SetPositionAndRotation(new Vector3(-6.7f,3.2f+Sin(Time.time*.16f)*.08f,-9.1f),
                Quaternion.Euler(6.8f,11.5f+Sin(Time.time*.074f)*2.7f,0));
            Light(142,true);
        }
        public void Hit()=>hurt=1;
        public void Eye(Worker p,float speed,float swing)
        {
            phase+=Time.deltaTime*speed*12.8f;
            var tr=camera.transform;
            float down=p.Hp>0?1.64f:.64f;
            tr.position=p.Pos+Vector3.up*(down+Sin(phase)*.034f*speed+Sin(Time.time*1.68f)*.004f);
            tr.rotation=Quaternion.Euler(p.Pitch+Sin(swing*PI)*1.35f+hurt*2.6f,p.Yaw,Sin(phase*.5f)*.64f*speed+hurt*1.6f);
            camera.fieldOfView=Lerp(camera.fieldOfView,68+Max(0,speed-.62f)*9f,Time.deltaTime*8);
        }
        public void Dispose()
        {
            if(camera)camera.targetTexture=null;
            if(target){target.Release();Object.Destroy(target);}
            Object.Destroy(sky);Object.Destroy(print);
        }
    }
}
