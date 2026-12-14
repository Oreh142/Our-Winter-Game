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
            Require(grips && !grips.playAutomatically,"hand actions must be sampled manually");
            var view=hand.Find("HandRig/CameraBase/CTRL.Camera");
            Require(view && view.Find("CTRL.Impact/CameraLens"),"camera tracks");
            var tools=view.Find("CTRL.Impact/Root/Sleeve/Wrist/Palm/ToolSocket/Tools");
            Require(tools && tools.Find("SeedLip") && tools.Find("Can/Spout") && tools.Find("Sickle/Edge"),"tool sockets");
            Require(hand.Find("Glove").GetComponent<SkinnedMeshRenderer>().bones.Length>=22,"hand rig");
            foreach(var item in new[]{"Can","Wrench","Sickle","Rye","Beet","Moon","Sapling","Forester","Trim1","Trim2","Trim3"})
            {
                var part=tools.Find(item);
                Require(part && !part.gameObject.activeSelf,item+" must start hidden");
            }
            CheckHandMotion(hand.gameObject,grips);
            Model("HandTool");
        }

        static void CheckHandMotion(GameObject prefab,Animation actions)
        {
            var model=UnityEngine.Object.Instantiate(prefab);
            try
            {
                var view=model.transform.Find("HandRig/CameraBase/CTRL.Camera");
                var impact=view.Find("CTRL.Impact");
                var lens=impact.Find("CameraLens");
                var palm=impact.Find("Root/Sleeve/Wrist/Palm");
                var socket=palm.Find("ToolSocket");
                var tools=socket.Find("Tools");
                var index=palm.Find("Index.Base/Index.1");
                void Pose(AnimationClip clip,float progress)
                {
                    clip.SampleAnimation(model,progress*clip.length);
                    Require((socket.position-tools.position).sqrMagnitude<.000001f,"grip drift in "+clip.name);
                }
                bool Neutral(Transform t)=>t.localPosition.sqrMagnitude<1e-10f &&
                    Quaternion.Angle(t.localRotation,Quaternion.identity)<.01f;
                var names=new[]{"Reap","Fasten","Water","Scatter","Chop","Plant","Sweep"};
                Require(actions.GetClipCount()==names.Length,"unexpected hand actions");
                foreach(string name in names)
                {
                    var clip=actions.GetClip("HandRig|"+name);
                    Require(clip && clip.legacy && clip.length>0 && !clip.isLooping,"hand action "+name);
                    Pose(clip,0);
                    var rest=socket.position;
                    Require(Neutral(view) && Neutral(impact) && Neutral(lens),"camera start "+name);
                    // A fixed lens or a deliberately quiet action is valid. Check the exported channels.
                    var curves=UnityEditor.AnimationUtility.GetCurveBindings(clip);
                    foreach(var node in new[]{view,impact,lens})
                    {
                        var path=UnityEditor.AnimationUtility.CalculateTransformPath(node,model.transform);
                        Require(curves.Any(c=>c.path==path),"missing "+node.name+" channel in "+name);
                    }
                    Pose(clip,.5f);
                    Require((socket.position-rest).magnitude>.06f,"missing gesture in "+name);
                    Pose(clip,1);
                    Require(Neutral(view) && Neutral(impact) && Neutral(lens),"camera end "+name);
                    Pose(clip,0);
                    Require(Vector3.Distance(socket.position,rest)<.00001f,"reset "+name);
                }
                var plant=actions.GetClip("HandRig|Plant");
                Pose(plant,.55f);
                var closed=index.localRotation;
                Pose(plant,.82f);
                Require(Quaternion.Angle(closed,index.localRotation)>45,"release sapling");
            }
            finally { UnityEngine.Object.DestroyImmediate(model); }
        }
    }
}
