using System;
using System.Linq;
using UnityEngine;

namespace Vysota
{
    static class FieldModelChecks
    {
        static void Require(bool ok,string detail)
        {
            if(!ok)throw new Exception("Field model: "+detail);
        }

        static Transform Model(string name)
        {
            var model=Resources.Load<GameObject>("Field/"+name);
            Require(model,name+" prefab missing");
            foreach(var part in model.GetComponentsInChildren<Renderer>(true))
            {
                var mesh=part is SkinnedMeshRenderer skin?skin.sharedMesh:part.GetComponent<MeshFilter>().sharedMesh;
                Require(mesh && mesh.subMeshCount==part.sharedMaterials.Length,part.name+" slots");
                foreach(var mat in part.sharedMaterials)
                {
                    Require(mat && mat.shader.name=="Vysota/FarmWeave" && mat.IsKeywordEnabled("_PAINTED"),part.name+" material");
                    if(mat.mainTexture)Require(mat.mainTexture.filterMode==FilterMode.Point,mat.name+" filter");
                }
            }
            return model.transform;
        }

        public static void Run()
        {
            var pump=Model("Sprinkler");
            var rotor=pump.Find("Rotor");
            var fill=pump.Find("Fill");
            Require(rotor && rotor.Find("Spray") && !rotor.Find("Spray").gameObject.activeSelf,"spray");
            Require(fill && !fill.gameObject.activeSelf && pump.Find("Glass"),"empty tank");
            Require(Vector3.Dot(pump.forward,Vector3.up)>.999f && rotor.position.y>fill.position.y,"tank axis");
            var worker=Model("Worker");
            var pelvis=worker.Find("Worker/Root/Pelvis");
            Require(pelvis && pelvis.Find("Spine/Chest/Neck/Head"),"spine");
            foreach(var side in new[]{".L",".R"})
            {
                Require(pelvis.Find($"Thigh{side}/Shin{side}/Foot{side}"),"leg "+side);
                Require(pelvis.Find($"Spine/Chest/Clavicle{side}/UpperArm{side}/Forearm{side}/Hand{side}/Grip{side}"),"arm "+side);
            }
            foreach(var name in new[]{"Oilskin","Hood","Satchel"})
            {
                var skin=worker.Find(name).GetComponent<SkinnedMeshRenderer>();
                Require(skin && skin.bones.Length>0 && skin.bones.All(b=>b),name+" bones");
                Require(skin.sharedMaterial.mainTexture,name+" atlas");
            }
            var hand=Model("Hands");
            var grips=hand.GetComponent<Animation>();
            Require(grips && grips.clip && grips.clip.length*grips.clip.frameRate>=189.99f,"hand actions");
            var tools=hand.Find("HandRig/Root/Sleeve/Wrist/Palm/ToolSocket/Tools");
            Require(tools && tools.Find("SeedLip") && tools.Find("Can/Spout") && tools.Find("Sickle/Edge"),"tool sockets");
            Require(hand.Find("Glove").GetComponent<SkinnedMeshRenderer>().bones.Length>=22,"hand rig");
            foreach(var item in new[]{"Can","Wrench","Sickle","Rye","Beet","Moon","Sapling","Forester","Trim1","Trim2","Trim3"})
            {
                var part=tools.Find(item);
                Require(part && !part.gameObject.activeSelf,item+" must start hidden");
            }
            CheckHandMotion(hand.gameObject,grips.clip);
            Model("HandTool");
        }

        static void CheckHandMotion(GameObject prefab,AnimationClip clip)
        {
            var model=UnityEngine.Object.Instantiate(prefab);
            try
            {
                var palm=model.transform.Find("HandRig/Root/Sleeve/Wrist/Palm");
                var socket=palm.Find("ToolSocket");
                var tools=socket.Find("Tools");
                var index=palm.Find("Index.Base/Index.1");
                void Pose(int frame)
                {
                    clip.SampleAnimation(model,(frame-1)/clip.frameRate);
                    Require((socket.position-tools.position).sqrMagnitude<.000001f,"grip drift at frame "+frame);
                }
                foreach(int first in new[]{55,75,95,115,135,155,175})
                {
                    Pose(first);
                    var rest=socket.position;
                    Pose(first+8);
                    Require((socket.position-rest).magnitude>.06f,"missing gesture at frame "+first);
                }
                Pose(164);
                var closed=index.localRotation;
                Pose(168);
                Require(Quaternion.Angle(closed,index.localRotation)>45,"release sapling");
            }
            finally { UnityEngine.Object.DestroyImmediate(model); }
        }
    }
}
