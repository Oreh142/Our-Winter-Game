using UnityEngine;
using V=UnityEngine.Vector3;
using static Vysota.CountryMesh;
using static UnityEngine.Mathf;

namespace Vysota
{
    public sealed partial class WorksView
    {
        readonly Transform[] rowGuides=new Transform[18];
        void DrawRows(WorldState w,Worker local)
        {
            int n=0;
            var a=w.Works;
            if(local!=null&&local.Tractor&&a.Assist&&a.Tool!=Implement.None&&
                Fieldwork.Guide(w,local.Pos,local.Yaw,out var yaw,out float error))
            {
                var direction=Quaternion.Euler(0,yaw,0);
                var across=direction*V.right;
                var forward=direction*V.forward;
                if(a.Tool==Implement.Plough)
                {
                    int available=Fieldwork.FreeBeds(w);
                    if(available>0)
                    {
                        var line=new Fieldwork.Furrow(yaw,a.Width);
                        int first=CeilToInt(line.Along(Fieldwork.Hitch(local.Pos,local.Yaw,a.Tool)));
                        for(int j=first;j<first+9&&n<available;j++)
                        for(int i=0;i<a.Width&&n<available;i++)
                        {
                            var cell=line.Cell(local.Pos,j,i);
                            if(Fieldwork.OpenForPlough(w,cell))Mark(n++,cell,direction);
                        }
                    }
                }
                else foreach(var bed in w.Sites)
                {
                    if(n==rowGuides.Length)break;
                    if(!Fieldwork.NeedsPass(bed,a))continue;
                    var d=bed.Pos-local.Pos;
                    var along=V.Dot(d,forward);
                    if(along< -3.1f||along>10.5f||Abs(V.Dot(d,across)-error)>Fieldwork.RowWidth*a.Width*.48f)continue;
                    Mark(n++,bed.Pos,direction);
                }
            }
            for(;n<rowGuides.Length;n++)Show(rowGuides[n],false);
        }

        void Mark(int n,V point,Quaternion direction)
        {
            var mark=rowGuides[n];
            if(!mark)mark=rowGuides[n]=Art("Next furrow",root,V.zero,()=>
            {
                // A flat two-tone chevron stays legible on both snow and soil.
                void Arrow(float height,float half,float tip,float thickness,int color,float glow)
                {
                    V a=At(-half,height,tip-half*.67f);
                    V b=At(0,height,tip),c=At(half,height,a.z);
                    V edge=V.back*thickness;
                    m.Face(a+edge,a,b,b+edge,color,Grain,glow);
                    m.Face(b+edge,b,c,c+edge,color,Grain,glow);
                }
                Arrow(.159f,.61f,.433f,.471f,0x13383b,0);
                Arrow(.166f,.5f,.333f,.271f,0x35d4b2,.16f);
            });
            Show(mark,true);
            mark.SetPositionAndRotation(point,direction);
        }
    }
}
