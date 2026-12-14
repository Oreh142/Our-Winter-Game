using UnityEngine;
using UnityEngine.Rendering;

namespace Vysota
{
    using static Dye;

    public sealed partial class FarmArt
    {
        Transform guide;
        MeshFilter corners, outline;
        MeshRenderer outlinePaint;
        Material accepted, refused;

        static void CornerMarks(Weave m,int color)
        {
            for(int x=-1;x<=1;x+=2)
            for(int z=-1;z<=1;z+=2)
            {
                m.Box(V(.672f*x,.031f,.507f*z),V(.041f,.016f,.375f),color,241);
                m.Box(V(.485f*x,.031f,.672f*z),V(.334f,.016f,.041f),color,241);
            }
        }

        Material GuidePaint(int hue)
        {
            var result=new Material(fabric) { name="Проект постройки",renderQueue=2980 };
            result.SetFloat("_Opacity",.34f);
            result.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
            result.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            var color=new Color32((byte)(hue>>16),(byte)(hue>>8),(byte)hue,255);
            result.SetColor("_Guide",color);
            return result;
        }

        void SetupPreview()
        {
            accepted=GuidePaint(Pool);
            refused=GuidePaint(Vermilion);
            guide=Node("Разметка",stage);
            corners=Part("Граница грядки",guide,Shape(260,"Подходит",m=>CornerMarks(m,Mist))).GetComponent<MeshFilter>();
            Shape(261,"Занято",m=>CornerMarks(m,Vermilion));
            Shape(262,"Эскиз поливалки",m=>{ Machine(m,false,false); Machine(m,false,true); });
            Shape(263,"Эскиз маяка",m=>{ Machine(m,true,false); Machine(m,true,true); });
            outline=Part("Силуэт",guide,null,default,accepted).GetComponent<MeshFilter>();
            outlinePaint=outline.GetComponent<MeshRenderer>();
            HidePreview();
        }

        public void HidePreview()
        {
            if(guide && guide.gameObject.activeSelf) guide.gameObject.SetActive(false);
        }

        public void Preview(FarmCommand command,bool allowed)
        {
            if(!guide) return;
            if(!guide.gameObject.activeSelf) guide.gameObject.SetActive(true);
            guide.localPosition=WorldQuery.Snap(command.Point);
            var frameMesh=meshes[allowed?260:261];
            if(corners.sharedMesh!=frameMesh) corners.sharedMesh=frameMesh;
            bool machinery=command.Tool==Tool.Beacon || command.Tool==Tool.Sprinkler;
            if(outline.gameObject.activeSelf!=machinery) outline.gameObject.SetActive(machinery);
            if(!machinery) return;
            var model=meshes[command.Tool==Tool.Beacon?263:262];
            if(outline.sharedMesh!=model) outline.sharedMesh=model;
            var paint=allowed?accepted:refused;
            if(outlinePaint.sharedMaterial!=paint) outlinePaint.sharedMaterial=paint;
        }
    }
}
