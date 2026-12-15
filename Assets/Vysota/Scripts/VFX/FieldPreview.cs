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
        GameObject pumpGuide;
        MeshRenderer[] pumpParts;
        readonly MaterialPropertyBlock previewTint=new MaterialPropertyBlock();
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
            var result=new Material(fabric) { name="Building Preview",renderQueue=2980 };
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
            guide=Node("Placement Guide",stage);
            corners=Part("Plot Boundary",guide,Shape(260,"Available",m=>CornerMarks(m,Mist))).GetComponent<MeshFilter>();
            Shape(261,"Occupied",m=>CornerMarks(m,Vermilion));
            pumpGuide=Object.Instantiate(pumpModel,guide,false);
            pumpParts=pumpGuide.GetComponentsInChildren<MeshRenderer>();
            foreach(var part in pumpParts)
            {
                var slots=part.sharedMaterials;
                for(int i=0;i<slots.Length;i++)slots[i]=accepted;
                part.sharedMaterials=slots;
            }
            var beacon=Shape(263,"Beacon Preview",m=>{ Beacon(m,false); Beacon(m,true); });
            outline=Part("Silhouette",guide,beacon,default,accepted).GetComponent<MeshFilter>();
            outlinePaint=outline.GetComponent<MeshRenderer>();
            HidePreview();
        }

        public void PreviewStructure(BuildingKind kind,Vector3 pos,int turn,bool allowed)
        {
            Works.Plan(kind,pos,turn,allowed,allowed?accepted:refused);
        }

        internal void HideOverlays(System.Action<Transform> hide)
        {
            hide(wrist);
            hide(guide);
            Works.HideOverlays(hide);
        }

        public void HidePreview()
        {
            if(guide && guide.gameObject.activeSelf) guide.gameObject.SetActive(false);
        }

        public void Preview(UseRequest command,bool allowed)
        {
            if(!guide) return;
            if(!guide.gameObject.activeSelf) guide.gameObject.SetActive(true);
            guide.localPosition=WorldQuery.Snap(command.point)+(command.siteId!=0?Up(.176f):Vector3.zero);
            var frameMesh=meshes[allowed?260:261];
            if(corners.sharedMesh!=frameMesh) corners.sharedMesh=frameMesh;
            bool beacon=command.tool==Tool.Beacon, pump=command.tool==Tool.Sprinkler;
            if(beacon&&outline.sharedMesh!=meshes[263])outline.sharedMesh=meshes[263];
            if(outline.gameObject.activeSelf!=beacon) outline.gameObject.SetActive(beacon);
            if(pumpGuide.activeSelf!=pump) pumpGuide.SetActive(pump);
            var paint=allowed?accepted:refused;
            if((beacon || pump) && outlinePaint.sharedMaterial!=paint)
            {
                outlinePaint.sharedMaterial=paint;
                previewTint.SetColor("_Guide",paint.GetColor("_Guide"));
                foreach(var part in pumpParts)part.SetPropertyBlock(previewTint);
            }
        }
    }
}
