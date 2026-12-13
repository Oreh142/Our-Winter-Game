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
        readonly Texture3D undercast;
        readonly RawImage view;
        RenderTexture target;
        float hurt,phase,trauma,lean,previousYaw,punch;
        readonly System.Collections.Generic.Dictionary<int,Intent> previous=new();
        public float Motion=1;
        public void Impulse(float force)
        {
            trauma=Min(1,trauma+force);
            punch=Max(punch,force);
        }
        public void Impacts(WorldState world,Worker p)
        {
            if(world.Beasts.Count==0){previous.Clear();return;}
            foreach(var b in world.Beasts){
                if(previous.TryGetValue(b.Id,out var old)&&old==Intent.Windup&&b.Intent==Intent.Recover){
                    float range=Farm.Boss(b.Kind)?19:8;
                    float distance=(p.Pos-b.Aim).magnitude;
                    Impulse(Clamp01(1-distance/range)*(Farm.Boss(b.Kind)?.92f:.43f));
                }
                previous[b.Id]=b.Intent;
            }
        }
        Vector3 Shake()
        {
            float now=Time.time;
            trauma=MoveTowards(trauma,0,Time.deltaTime*2.15f);
            punch=MoveTowards(punch,0,Time.deltaTime*4.4f);
            return Motion*trauma*trauma*new Vector3(Sin(97*now)+.72f*Sin(54*now),Cos(83*now),Sin(68*now)*1.53f);
        }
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
            undercast=CloudNoise.Bake();
            Shader.SetGlobalTexture("_Lenticular",undercast);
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
        public void Light(float t,bool title,bool alarm=false)
        {
            Resize();
            var state=new Daylight(t);
            float night=state.Night,dusk=state.Dusk,dawn=state.Dawn;
            var sunRay=state.Source;
            Shader.SetGlobalVector("_ShaftSun",new Vector4(sunRay.x,sunRay.y,sunRay.z,night));
            Shader.SetGlobalFloat("_DuskFactor",state.Warm);
            Shader.SetGlobalFloat("_FirstLight",dawn);
            Shader.SetGlobalFloat("_StationPulse",alarm?.48f+.52f*Cos(Time.time*7.7f):0);
            Shader.SetGlobalVector("_MotorPos",Vector4.zero);
            sky.SetFloat("_Night",night);sky.SetFloat("_Dusk",dusk);
            sky.SetFloat("_Clock",Time.time);
            print.SetFloat("_Menu",title?1:0);
            print.SetFloat("_Hurt",hurt);hurt=MoveTowards(hurt,0,Time.deltaTime*2.1f);
            RenderSettings.fogStartDistance=Lerp(9,5,night);RenderSettings.fogEndDistance=Lerp(130,90,night);
            RenderSettings.fogColor=Color.Lerp(Color.Lerp(new Color(.84f,.806f,.675f),new Color(1,.627f,.423f),dusk),new Color(.21f,.265f,.36f),night);
            RenderSettings.fogColor=Color.Lerp(RenderSettings.fogColor,new Color(1,.776f,.512f),dawn);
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
            hurt=trauma=punch=lean=previousYaw=0;previous.Clear();
            camera.transform.SetPositionAndRotation(new Vector3(-6.7f,3.2f+Sin(Time.time*.16f)*.08f,-9.1f),
                Quaternion.Euler(6.8f,11.5f+Sin(Time.time*.074f)*2.7f,0));
            Light(Daylight.Postcard,true);
        }
        public void Hit(){hurt=1;Impulse(.85f);}
        public void Eye(Worker p,float speed,float swing)
        {
            float dt=Min(.1f,Time.deltaTime);
            phase+=dt*speed*13.6f;
            Vector3 shake=Shake();
            float turn=DeltaAngle(previousYaw,p.Yaw);previousYaw=p.Yaw;
            lean=Lerp(lean,Clamp(-turn/Max(dt,.001f)*.009f,-2.45f,2.45f),1-Exp(-dt*9));
            var tr=camera.transform;
            float down=p.Hp>0?1.64f:.64f;
            float sway=Sin(phase*.5f)*speed;
            float lift=Sin(phase)*.064f*speed+Sin(Time.time*1.68f)*.009f-.081f*punch;
            float action=Sin(swing*PI);
            tr.position=p.Pos+Vector3.up*down+Quaternion.Euler(0,p.Yaw,0)*
                (new Vector3(sway*.059f,lift,action*.063f)+shake*.033f)*Motion;
            var tilt=new Vector3(action*1.85f+hurt*2.9f+.48f*speed*Cos(phase),sway*.46f,
                lean+sway*1.34f+hurt*2.15f+Sin(2*PI*swing)*1.28f);
            tr.rotation=Quaternion.Euler(new Vector3(p.Pitch,p.Yaw,0)+tilt*Motion+shake*1.65f);
            camera.fieldOfView=Lerp(camera.fieldOfView,68+(Max(0,speed-.55f)*14+2.7f*punch)*Motion,1-Exp(-dt*9));
        }
        public void Chase(Worker p,float speed,float bank)
        {
            var shake=Shake();
            var tr=camera.transform;
            var aim=Quaternion.Euler(p.Pitch,p.Yaw,0);
            bool riding=Farm.Riding(p);
            var boom=aim*(p.Ride switch{
                MountKind.Whale=>new Vector3(2.22f,4.15f,-17.45f),
                MountKind.Spark=>new Vector3(.84f,2.55f,-8.74f),
                _=>new Vector3(1.46f,2.69f,-9.48f)
            });
            var dir=Quaternion.Euler(0,p.Yaw,0)*Vector3.forward;
            Shader.SetGlobalVector("_MotorPos",new Vector4(p.Pos.x,p.Pos.y,p.Pos.z,riding?0:1));
            Shader.SetGlobalVector("_MotorFacing",dir);
            float idle=riding?Sin(Time.time*1.66f)*.21f:Sin(Time.time*2.85f)*.087f;
            tr.position=p.Pos+boom+Vector3.up*(1.02f+Motion*idle)+shake*.064f;
            tr.rotation=Quaternion.Euler(new Vector3(p.Pitch+4,p.Yaw,bank*(riding?.47f:.29f)*Motion)+shake*1.4f);
            camera.fieldOfView=Lerp(camera.fieldOfView,62+(speed*.49f+3*punch)*Motion,1-Exp(-Time.deltaTime*6));
        }
        public void Dispose()
        {
            if(camera)camera.targetTexture=null;
            if(target){target.Release();Object.Destroy(target);}
            Object.Destroy(undercast);Object.Destroy(sky);Object.Destroy(print);
        }
    }
}
