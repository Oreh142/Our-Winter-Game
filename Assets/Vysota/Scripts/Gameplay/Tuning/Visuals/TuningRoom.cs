using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;
using static Vysota.CountryMesh;
using V=UnityEngine.Vector3;
using Object=UnityEngine.Object;

namespace Vysota
{
    // A private service bay and camera. Swapping fittings never touches the
    // networked car, its occupants, or the lighting of the playable island.
    internal sealed class TuningRoom : IDisposable
    {
        const int PreviewLayer=28;
        readonly SkyMotorParts stage;
        readonly Camera camera;
        readonly MaterialPropertyBlock fill=new();
        readonly UniversalRenderPipeline.SingleCameraRequest request;
        readonly Transform disk;
        public readonly RenderTexture Photo;
        readonly WorksView.Showroom tractor;
        SkyMotor sample;
        int product=-1;
        Kit viewedKit;
        int renderedKits=-1,renderedTool=-1;
        bool testing;
        float settle,range;
        float angle=132, pitch=17, target=132, targetPitch=17, clock;
        public bool Turning;

        uint renderedStyle;
        public TuningRoom(bool farm=false,bool tractorStyle=false)
        {
            stage=new SkyMotorParts(null,"Bay 54");
            stage.Root.position=new V(700,0,700);
            var m=stage.Draw;
            m.Box(At(0,-.244f,0),At(16,.29f,15),0x35403e,Rough);
            m.Box(At(0,2,3.85f),At(16,7,.25f),0x374f50);
            m.Box(At(0,.428f,3.701f),At(16,1.148f,.11f),0x203235);
            m.Box(At(0,1.049f,3.645f),At(16,.067f,.067f),0xe7aa49);
            for(int i=0;i<21;i++)
                m.Box(At(0,.055f+i*.186f,3.574f),At(4.11f,.173f,.083f),i%2==0?0x344547:0x394d4e,Zinc);
            for(int s=-1;s<=1;s+=2)
            {
                V lamp=At(2.13f*s,1.685f,3.469f);
                m.Box(lamp,At(.261f,4.04f,.248f),0x17272b);
                m.Box(lamp-V.forward*.13f,At(.089f,2.439f,.06f),0xe4ffd2,Grain,.93f);
                m.Box(At(2.49f*s,1.21f,3.423f),At(.26f,2.673f,.276f),0x263534);
                for(int j=0;j<6;j++)
                {
                    m.Beam(At(s*2.351f,.299f+j*.405f,3.265f),At(s*2.626f,.529f+j*.405f,3.265f),.098f,0xde8c37);
                }
                m.Box(At(3.34f*s,.551f,3.111f),At(1.229f,1.257f,.693f),0x722a25,Rough);
                for(int j=0;j<5;j++)
                {
                    m.Box(At(3.34f*s,.163f+j*.21f,2.744f),At(1.104f,.183f,.064f),0xaa3e26);
                    m.Box(At(3.34f*s,.216f+j*.21f,2.697f),At(.366f,.027f,.043f),0x969c91);
                }
                for(int j=0;j<3;j++)
                {
                    V a=At(s*(2.939f+j*.313f),1.24f,3.15f);
                    stage.Round(a,a+V.up*(.307f+.091f*j),.099f,.112f,j==1?0xb5893a:0x223538,8);
                }
            }
            m.Box(At(0,2.531f,3.403f),At(3.968f,.139f,.151f),0x1b2c32);
            m.Box(At(0,2.497f,3.312f),At(3.679f,.069f,.089f),0xffdb92,Grain,.85f);
            stage.Part("Shelves",stage.Root,V.zero);
            stage.Round(V.down*.112f,V.down*.014f,2.982f,2.953f,0x465456,48);
            stage.Round(V.down*.019f,V.down*.005f,2.587f,2.588f,0x263336,48);
            for(int i=0;i<48;i++)
            {
                V a=Circle(i*PI/24),b=Circle((i+.781f)*PI/24);
                m.Face(a*2.935f,b*2.935f,b*2.663f,a*2.663f,i%4==0?0xfb9d35:0x27373a);
                m.Box(a*2.607f,V.one*.037f,0x919181);
            }
            for(int i=0;i<32;i++)
                m.Triangle(V.zero,Ellipse(i),Ellipse(i+1),0x151e24);
            static V Ellipse(int i)=>V.Scale(Circle(i*PI/16),At(1.257f,1,2.145f));
            disk=stage.Part("Turntable",stage.Root,V.zero);

            if(farm||tractorStyle)tractor=new WorksView.Showroom(disk);
            Photo=new RenderTexture(farm?876:552,farm?405:344,24,RenderTextureFormat.ARGB32)
                {filterMode=FilterMode.Point,name="Preview"};
            Photo.Create();
            request=new UniversalRenderPipeline.SingleCameraRequest{destination=Photo};
            camera=new GameObject("Workshop Camera").AddComponent<Camera>();
            camera.enabled=false;
            camera.transform.SetParent(stage.Root,false);
            camera.backgroundColor=new Color(.082f,.144f,.147f);
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.nearClipPlane=.2f;camera.farClipPlane=18;
            camera.allowHDR=false;camera.allowMSAA=false;
            camera.fieldOfView=28;
            camera.aspect=Photo.width/(float)Photo.height;
            camera.cullingMask=1<<PreviewLayer;
            camera.targetTexture=Photo;
            fill.SetVector("_Ambient",new Vector4(.763f,.804f,.828f,0));
            fill.SetVector("_Sun",new Vector4(.91f,.79f,.689f,0));
            Light(stage.Root);
        }

        void Light(Transform root)
        {
            foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                r.gameObject.layer=PreviewLayer;
                if(r.sharedMaterial.HasProperty("_Sun"))r.SetPropertyBlock(fill);
            }
        }

        public void Fit(uint style)
        {
            if(sample!=null&&sample.Fittings==style)return;
            sample?.Dispose();
            sample=new SkyMotor(stage.Root,style);
            Light(sample.Root);
        }

        public void FitStyle(FarmWorks works,uint style)
        {
            tractor.Fit(0,0,works,0,false);
            tractor.Style(style);
            settle=.74f;
        }

        public void FitTractor(int selection,int installed,FarmWorks a,Kit upgrade=0,bool preview=false)
        {
            if(selection==product&&viewedKit==upgrade&&testing==preview&&renderedKits==a.Kits&&renderedTool==installed&&renderedStyle==a.Livery.Installed)return;
            if(selection!=product||viewedKit!=upgrade)
            {
                float yaw=selection switch
                {
                    Machinery.Tractor=>126, Machinery.Cart=>72, (int)Implement.Header=>131,
                    (int)Implement.Plough=>57, _=>46
                };
                if(upgrade==Kit.Bin)yaw=42;
                if(upgrade==Kit.Motor)yaw=118;
                if(upgrade is Kit.AutoFeed or Kit.Deep)yaw=59;
                View(yaw,selection==Machinery.Cart||upgrade==Kit.Motor?16:12);
                if(product<0){angle=target;pitch=targetPitch;}
                product=selection;
            }
            viewedKit=upgrade;testing=preview;renderedKits=a.Kits;renderedTool=installed;
            tractor.Fit(selection,installed,a,upgrade,preview);
            tractor.Style(renderedStyle=a.Livery.Installed);
            settle=1.27f;
        }

        public void View(float yaw,float incline)
        {
            Turning=false;
            settle=.74f;
            target=yaw;
            targetPitch=incline;
        }

        public void Drag(float dx,float dy)
        {
            Turning=false;
            settle=.74f;
            target-=dx;
            targetPitch=Clamp(targetPitch-dy,6,35);
        }

        public void Tick(float dt)
        {
            if(!camera||sample==null&&tractor==null)return;
            if(tractor!=null)
            {
                if(Turning||tractor.Moving)settle=.74f;
                if(settle<=0&&Photo.IsCreated())return;
                settle-=dt;
            }
            clock+=dt;
            if(Turning)target+=dt*27;
            float blend=1-Exp(-14*dt);
            angle=LerpAngle(angle,target,blend);
            pitch=Lerp(pitch,targetPitch,blend);
            var rot=Quaternion.Euler(0,angle,0);
            disk.localRotation=rot;
            if(tractor!=null)tractor.Tick(dt);
            else
            {
                sample.Root.localRotation=rot;
                sample.Tick(clock,0,false);
            }
            var tilt=Quaternion.Euler(pitch,0,0);
            if(tractor!=null)
            {
                float d=tractor.Framing(stage.Root.position+V.up*1.22f,tilt,camera.fieldOfView,camera.aspect);
                range=Max(d,Lerp(range,d,blend));
                camera.transform.localPosition=V.up*1.22f+tilt*(V.back*range);
            }
            else camera.transform.localPosition=V.up*.996f+tilt*(V.back*7.57f);
            camera.transform.localRotation=tilt;
            RenderPipeline.SubmitRenderRequest(camera,request);
        }

        public void Dispose()
        {
            if(camera)camera.targetTexture=null;
            tractor?.Dispose();
            sample?.Dispose();
            stage.Dispose();
            if(Photo){Photo.Release();Object.Destroy(Photo);}
        }
    }
}
