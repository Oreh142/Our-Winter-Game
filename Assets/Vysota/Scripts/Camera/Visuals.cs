using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Vysota
{
    sealed partial class Visuals
    {
        readonly Camera camera;
        readonly Light sun;
        readonly Material sky,print;
        readonly Texture3D undercast;
        readonly RawImage view;
        RenderTexture target;
        float wake,hurt,phase,trauma,lean,previousYaw,punch;
        float eyeFov;
        int eyeFrame=-2;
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
                    float range=WorldQuery.Boss(b.Kind)?19:8;
                    float distance=(p.Pos-b.Aim).magnitude;
                    Impulse(Clamp01(1-distance/range)*(WorldQuery.Boss(b.Kind)?.92f:.43f));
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
        public Visuals(Camera cam,RawImage surface)
        {
            cam.cullingMask&=~(1<<5);
            camera=cam;sun=GameObject.Find("Directional Light").GetComponent<Light>();
            camera.clearFlags=CameraClearFlags.Skybox;

            camera.allowMSAA=false;camera.allowHDR=false;
            camera.nearClipPlane=GameConfig.Active.Camera.NearClip;camera.farClipPlane=GameConfig.Active.Camera.FarClip;
            sun.shadows=LightShadows.None;
            RenderSettings.sun=sun;
            RenderSettings.ambientMode=AmbientMode.Flat;
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;
            RenderSettings.skybox=sky=new Material(GameConfig.Active.Shaders.Strata);
            undercast=CloudNoise.Bake();
            Shader.SetGlobalTexture("_Lenticular",undercast);
            print=new Material(GameConfig.Active.Shaders.Print);
            view=surface;
            view.material=print;
            Resize();
        }
        void Resize()
        {
            int h=360, w=Clamp(RoundToInt(h*(float)Screen.width/Max(1,Screen.height)),260,1280);
            if(target&&target.width==w)return;
            if(target){camera.targetTexture=null;target.Release();Object.Destroy(target);}
            target=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32){
                name="Video Signal",filterMode=FilterMode.Point,antiAliasing=1,wrapMode=TextureWrapMode.Clamp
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
            Shader.SetGlobalFloat("_ChaseCloud",0);
            sky.SetFloat("_Night",night);sky.SetFloat("_Dusk",dusk);
            sky.SetFloat("_Clock",Time.time);
            print.SetFloat("_Menu",title?1:0);
            wake=title?0:MoveTowards(wake,0,Time.deltaTime*2.4f);
            print.SetVector("_Lost",new Vector4(0,wake,0,0));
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
            camera.fieldOfView=GameConfig.Active.Camera.Title;
            hurt=trauma=punch=lean=previousYaw=0;previous.Clear();
            camera.transform.SetPositionAndRotation(new Vector3(-6.7f,3.2f+Sin(Time.time*.16f)*.08f,-9.1f),
                Quaternion.Euler(6.8f,11.5f+Sin(Time.time*.074f)*2.7f,0));
            Light(Daylight.Postcard,true);
        }
        public void Hit(){hurt=1;Impulse(.85f);}
        public void Eye(Worker p,float speed,HandCamera action=default)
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
            tr.position=p.Pos+Vector3.up*down+Quaternion.Euler(0,p.Yaw,0)*
                (new Vector3(sway*.059f,lift,0)+action.Offset+shake*.033f)*Motion;
            var tilt=action.Tilt+new Vector3(hurt*2.9f+.48f*speed*Cos(phase),sway*.46f,
                lean+sway*1.34f+hurt*2.15f);
            tr.rotation=Quaternion.Euler(new Vector3(p.Pitch,p.Yaw,0)+tilt*Motion+shake*1.65f);
            // Smooth only the locomotion FOV. The clip already contains its own easing.
            if(Time.frameCount-eyeFrame>1)eyeFov=camera.fieldOfView;
            eyeFrame=Time.frameCount;
            eyeFov=Lerp(eyeFov,GameConfig.Active.Camera.OnFoot+(Max(0,speed-.55f)*14+2.7f*punch)*Motion,1-Exp(-dt*9));
            camera.fieldOfView=Clamp(eyeFov+action.Fov*Motion,1,179);
        }
        readonly RaycastHit[] sight=new RaycastHit[16];
        bool followEmote;
        int emoteFrame=-1;
        byte lastEmote;
        float previousPhase;
        public void EmoteCamera(Worker p,CharacterController body,float pace)
        {
            // Show the face at rest. Once moving keep the world aligned with WASD.
            if(Time.frameCount!=emoteFrame+1||lastEmote!=p.Emote||previousPhase>p.EmoteTime)followEmote=false;
            lastEmote=p.Emote;
            previousPhase=p.EmoteTime;
            emoteFrame=Time.frameCount;
            if(pace>.04f)followEmote=true;
            var center=p.Pos+Vector3.up*(followEmote?1.15f:.98f);
            var direction=Quaternion.Euler(0,p.Yaw,0)*(followEmote?
                new Vector3(.28f,.32f,-1):new Vector3(.12f,.135f,1)).normalized;
            float distance=followEmote?3.36f:2.85f;
            int count=Physics.SphereCastNonAlloc(center,.14f,direction,sight,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++)
                if(sight[i].collider!=body)distance=Min(distance,Max(.55f,sight[i].distance-.04f));
            camera.transform.SetPositionAndRotation(center+direction*distance,Quaternion.LookRotation(-direction));
            camera.fieldOfView=Clamp(2*Atan(1.38f/distance)*Rad2Deg,followEmote?62:52,92);
        }
        public void Wake(){wake=1;previousYaw=0;lean=hurt=0;}
        static float Ease(float start,float end,float value)=>SmoothStep(0,1,InverseLerp(start,end,value));
        public void Rail(Worker p,float yaw,float pitch,float speed,Quaternion rotation)
        {
            float t=p.FallTime;
            var tr=camera.transform;
            var shake=Shake();
            if(t<3.7f){
                float slip=Ease(0,.83f,t),turn=Ease(.86f,1.92f,t),spin=Ease(2.32f,3.48f,t);
                float rattle=(.18f+Clamp01(speed/12))*Motion;
                float clock=Time.time;
                var eyes=new Vector3(-.2f,1.46f,-.08f);
                eyes.y+=rattle*(.012f*Sin(34*clock)+.006f*Sin(69*clock))-.31f*turn;
                eyes.z-=.24f*slip;
                var angle=new Vector3(
                    Lerp(pitch,53,slip)-51*turn+46*spin,
                    LerpAngle(yaw,97,slip)-78*turn-45*spin,
                    Motion*(18*slip-49*turn-122*spin));
                var jitter=new Vector3(.48f*Sin(clock*32),.37f*Sin(clock*11),.65f*Sin(clock*9));
                tr.SetPositionAndRotation(p.Pos+rotation*eyes,rotation*Quaternion.Euler(angle+jitter*rattle*(1+3*turn)+shake));
                camera.fieldOfView=GameConfig.Active.Camera.Fall+Motion*(6*slip+9*spin);
            }else{
                // Focus returns slowly. The first view is sideways from the carpet.
                float rise=Ease(8,9.63f,t),look=Ease(9.4f,9.9f,t);
                var eyes=Backrooms.Origin+new Vector3(.12f*rise,Lerp(.17f,1.5f,rise),.32f*rise);
                eyes.y+=.011f*Sin(t*3)*Motion;
                float tilt=Lerp(6,4,rise)+9*Sin(PI*rise)*Motion;
                tr.SetPositionAndRotation(eyes,Quaternion.Euler(Lerp(tilt,pitch,look),DeltaAngle(0,yaw)*look,
                    (-31+Sin(2*t))*(1-rise)*(.45f+.55f*Motion)));
                camera.fieldOfView=Lerp(64,69,rise);
            }
            float black=Ease(2.82f,3.36f,t)-Ease(4.01f,5.03f,t)+Ease(TrainRiders.ReturnTime-.74f,TrainRiders.ReturnTime-.12f,t);
            float blur=Ease(2.39f,3.24f,t)*(1-Ease(4.66f,7.94f,t));
            print.SetVector("_Lost",new Vector4(blur*7,black,1-Ease(4.5f,6.05f,t),Ease(3.72f,4,t)));
        }
        int cargoCar;
        float cargoHold,cargoZoom;
        public void Chase(Worker p,float speed,float bank,SkyMotor motor,float roadLook,bool towed=false)
        {
            var vehicle=motor?.Root;
            var shake=Shake();
            var tr=camera.transform;
            float viewYaw=p.Yaw+roadLook;
            var aim=Quaternion.Euler(p.Pitch,viewYaw,0);
            bool riding=SkyFishing.Riding(p);
            // Keep the delivery in view long enough to check that the tractor is clear.
            if(cargoCar!=p.Car||riding){cargoHold=cargoZoom=0;cargoCar=p.Car;}
            if(towed)cargoHold=Time.time+2.15f;
            cargoZoom=MoveTowards(cargoZoom,towed||Time.time<cargoHold?1:0,Time.deltaTime*(towed?2.85f:1.4f));
            float wide=SmoothStep(0,1,cargoZoom);
            var boom=aim*(p.Ride switch{
                MountKind.Whale=>new Vector3(2.22f,4.15f,-17.45f),
                MountKind.Spark=>new Vector3(.84f,2.55f,-8.74f),
                _=>Vector3.Lerp(new Vector3(p.Passenger?-1.46f:1.46f,2.69f,-9.48f),
                    new Vector3(p.Passenger?-3.45f:3.45f,2.45f,-12.8f),wide)
            });
            var anchor=riding?SkyFleet.MountPosition(p):vehicle?vehicle.position:p.Pos;
            var dir=vehicle?vehicle.forward:Quaternion.Euler(0,p.Yaw,0)*Vector3.forward;
            Shader.SetGlobalVector("_MotorPos",new Vector4(anchor.x,anchor.y,anchor.z,riding?0:1));
            Shader.SetGlobalVector("_MotorFacing",dir);
            if(OnboardView&&vehicle&&!riding)
            {
                MountedCamera(motor.CabinFrame,p.Passenger?motor.PassengerHead:motor.DriverHead);
                Shader.SetGlobalFloat("_ChaseCloud",SmoothStep(0,1,InverseLerp(3,-1,anchor.y)));
                return;
            }
            float idle=riding?Sin(Time.time*1.66f)*.21f:Sin(Time.time*2.85f)*.087f;
            var goal=anchor+boom+Vector3.up*(Lerp(1.02f,-1.65f,wide)+Motion*idle)+shake*.064f;
            // Never put the chase camera through the island while approaching from below.
            if(anchor.y>-.1f&&IslandPlots.IslandAt(goal)>=0)goal.y=Max(.88f,goal.y);
            if(anchor.y<-.1f)goal=FlightSpace.CameraOutside(anchor,goal);
            Shader.SetGlobalFloat("_ChaseCloud",SmoothStep(0,1,InverseLerp(3,-1,Min(goal.y,anchor.y))));
            tr.position=goal;
            tr.rotation=Quaternion.Euler(new Vector3(p.Pitch+4,viewYaw,bank*(riding?.47f:.29f)*Motion)+shake*1.4f);
            camera.fieldOfView=Lerp(camera.fieldOfView,GameConfig.Active.Camera.Flight+(speed*.49f+3*punch)*Motion,1-Exp(-Time.deltaTime*6));
        }
        public void Portrait(BenchSpot bench,float yaw,float pitch,float distance)
        {
            var target=bench.Center+Vector3.up*(bench.Lookout?.91f:1.01f);
            var q=Quaternion.Euler(pitch,yaw,0);
            camera.transform.SetPositionAndRotation(target-q*Vector3.forward*distance,q);
            camera.fieldOfView=GameConfig.Active.Camera.Bench;
        }
        public void SavePhoto(string path)
        {
            // Render the native display pass with just the dithered game image.
            Camera display=view.canvas.worldCamera;
            var old=display.targetTexture;
            var active=RenderTexture.active;
            var copy=RenderTexture.GetTemporary(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);
            var photo=new Texture2D(copy.width,copy.height,TextureFormat.RGB24,false);
            try{
                display.targetTexture=copy;
                Canvas.ForceUpdateCanvases();
                RenderPipeline.SubmitRenderRequest(camera,new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest{destination=camera.targetTexture});
                RenderPipeline.SubmitRenderRequest(display,new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest{destination=copy});
                RenderTexture.active=copy;
                photo.ReadPixels(new Rect(0,0,copy.width,copy.height),0,0);
                photo.Apply();
                System.IO.File.WriteAllBytes(path,photo.EncodeToPNG());
            }finally{
                RenderTexture.active=active;display.targetTexture=old;
                Object.Destroy(photo);RenderTexture.ReleaseTemporary(copy);
            }
        }
        public void Dispose()
        {
            if(album)Object.Destroy(album.gameObject);
            ReleaseSeasons();
            if(camera)camera.targetTexture=null;
            if(target){target.Release();Object.Destroy(target);}
            Object.Destroy(undercast);Object.Destroy(sky);Object.Destroy(print);
        }
    }
}
