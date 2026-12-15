using UnityEngine;
using Object = UnityEngine.Object;

namespace Vysota
{
    using static Dye;

    public sealed partial class FarmArt
    {
        Puppet MakeSite(Site s)
        {
            if(s.Kind==SiteKind.Workbench)return MakeTable(s);
            bool plot=s.Kind is SiteKind.Plot or SiteKind.Tilled;
            bool beacon=s.Kind==SiteKind.Beacon;
            var size=plot?V(1.37f,.29f,1.37f):beacon?V(.81f,2.15f,.81f):V(.92f,.93f,.92f);
            var v=Entity(s.Kind.ToString(),s.Id,s.Pos,size);
            if(!plot)
            {
                v.root.localRotation=Quaternion.Euler(0,s.Id*131,0);
                Footprint(v.root,.656f);
            }
            v.resource=s.Kind;
            v.born=frame>1 ? clock : clock-1;
            if(s.Kind==SiteKind.Sprinkler)
            {
                v.body=Node("Base",v.root);
                var model=Object.Instantiate(pumpModel,v.body,false).transform;
                v.head=model.Find("Rotor");
                v.spray=v.head.Find("Spray");
                v.waterLevel=model.Find("Fill");
                return v;
            }
            v.body=Part("Base",v.root,null);
            v.skin=v.body.GetComponent<MeshFilter>();
            if(plot)
            {
                v.head=Part("Shoots",v.root,null,Up(.117f));
                v.sprout=v.head.GetComponent<MeshFilter>();
            }
            if(beacon)
            {
                v.skin.sharedMesh=Shape(66,"Support",m=>Beacon(m,false));
                v.head=Part("Spinner",v.root,Shape(67,"Spinner",m=>Beacon(m,true)));
            }
            return v;
        }

        void Tend(Puppet v,Site site)
        {
            if(site.Kind is SiteKind.Workbench or SiteKind.Sprinkler or SiteKind.Beacon)
                if(v.root.position!=site.Pos)v.root.position=site.Pos;
            if(site.Kind==SiteKind.Workbench){AnimateTable(v,site);return;}
            if(site.Kind==SiteKind.Tilled)
            {
                if(v.status!=6)
                {
                    if(v.resource==SiteKind.Plot)Collect(v);
                    v.resource=SiteKind.Tilled;
                    v.status=6;v.variant=-1;
                    v.sprout.sharedMesh=null;
                    v.hit.size=V(1.38f,.24f,1.38f);
                    v.hit.center=Up(.12f);
                }
                MatchSoil(v,site);
            }
            else if(site.Kind==SiteKind.Plot)
            {
                if(v.resource==SiteKind.Tilled)Assemble(site);
                v.resource=SiteKind.Plot;
                int status=(int)site.Crop*2+(site.Watered?1:0);
                int variant=(int)site.Crop*2+(site.Growth>=1?1:0);
                if(status!=v.status || variant!=v.variant) UpdateBed(v,site,status,variant);
                MatchSoil(v,site);
                float scale=(.22f+site.Growth*.78f)*(1+v.impulse*.145f*S(17*v.impulse));
                v.head.localScale=V(.612f+scale*.388f,scale,.612f+scale*.388f);
                v.head.localRotation=Quaternion.Euler(0,site.Id*83,Mathf.Sin(clock*2.9f+v.phase)*2.8f);
                // Update the picking height in steps so the broadphase stays quiet.
                float height=.33f+Mathf.Floor(site.Growth*5f)*.15f;
                if(Mathf.Abs(v.hit.size.y-height)>.01f)
                {
                    v.hit.size=V(1.37f,height,1.37f);
                    v.hit.center=Up(height*.5f);
                }
            }
            else if(site.Kind==SiteKind.Stump || site.Kind==SiteKind.Scrap)
            {
                int state=(site.Kind==SiteKind.Stump?2:0)+(site.Cooldown>0?1:0);
                if(v.status!=state) UpdateResource(v,state);
            }
            else if(site.Kind==SiteKind.Sprinkler)AnimateTank(v,site);
            else if(site.Kind==SiteKind.Beacon)
            {
                v.head.localRotation=Quaternion.Euler(0,clock*62+v.phase*8,0);
                if(site.Cooldown>v.recovery+.08f && frame>1)
                {
                    effects.Flurry(v.root.position+Up(1.81f),Mote.Spark,5,.9f,1.1f);
                    effects.Ripple(v.root.position,2.4f,Mote.AmberRing,.36f);
                }
                v.recovery=site.Cooldown;
            }
            v.impulse=Mathf.MoveTowards(v.impulse,0,Time.deltaTime*2.2f);
            if(clock-v.born<.63f)
            {
                bool machinery=site.Kind==SiteKind.Beacon || site.Kind==SiteKind.Sprinkler;
                float arrival=Mathf.Clamp01((clock-v.born)/(machinery?.57f:.29f));
                float lift=Mathf.Sin(arrival*Mathf.PI)*.075f;
                float spring=1-Mathf.Pow(1-arrival,3)*Mathf.Cos(8.2f*arrival);
                v.body.localScale=V(1+lift,.06f+.94f*spring,1+lift);
                if(site.Kind==SiteKind.Beacon) v.head.localScale=v.body.localScale;
            }
        }

        void UpdateResource(Puppet v,int state)
        {
            if(v.status!=-1 && (state&1)!=0)
            {
                effects.Flurry(v.root.position+Up(.35f),state>=2?Mote.Chip:Mote.Scrap,8,1.85f,2.9f);
                effects.Flurry(v.root.position+Up(.41f),state>=2?Mote.Leaf:Mote.Spark,5,2.4f,2.2f);
            }
            v.status=state;
            v.skin.sharedMesh=Shape(54+state,"Supplies",m=>Salvage(m,state>=2,(state&1)!=0));
        }

        void UpdateBed(Puppet v,Site s,int status,int variant)
        {
            if(v.status!=-1 && v.status!=status && s.Watered)
            {
                effects.Flurry(s.Pos+Up(.234f),Mote.Drop,10,1.37f,1.68f);
                v.impulse=1;
            }
            if(v.variant!=-1 && v.variant!=variant && s.Growth>=1)
            {
                effects.Flurry(s.Pos+Up(.714f),Mote.Pollen,6,1.1f,1.48f);
                v.impulse=1;
            }
            v.status=status; v.variant=variant;
            v.sprout.sharedMesh=Shape(40+variant,"Crop",m=>CropModel(m,s.Crop,s.Growth>=1));
        }
    }
}
