using UnityEngine;

namespace Vysota
{
    // Periodic cellular noise. Store a base lobe and an independent erosion field
    // in one volume. The sky pass advects them at different speeds.
    static class CloudNoise
    {
        public static Texture3D Bake()
        {
            const int n=64,count=6;
            var centers=new Vector3[count*count*count];
            var rng=new System.Random(6719);
            float Offset()=>.1f+.8f*(float)rng.NextDouble();
            for(int i=0;i<centers.Length;i++)centers[i]=new Vector3(Offset(),Offset(),Offset());
            var map=new byte[n*n*n*2];
            int pos=0;
            for(int z=0;z<n;z++)
            for(int y=0;y<n;y++)
            for(int x=0;x<n;x++){
                float u=x*(count/(float)n),v=y*(count/(float)n),w=z*(count/(float)n);
                float distance=2;
                for(int a=(int)w-1;a<=(int)w+1;a++)
                for(int b=(int)v-1;b<=(int)v+1;b++)
                for(int c=(int)u-1;c<=(int)u+1;c++){
                    var center=centers[(c+count)%count+count*((b+count)%count+count*((a+count)%count))];
                    float dx=u-c-center.x,dy=v-b-center.y,dz=w-a-center.z;
                    float sq=dx*dx+dy*dy+dz*dz;
                    if(sq<distance)distance=sq;
                }
                map[pos++]=(byte)(255*Mathf.Clamp01(1-.93f*Mathf.Sqrt(distance)));
                map[pos++]=(byte)rng.Next(256);
            }
            var tex=new Texture3D(n,n,n,TextureFormat.RG16,true){
                name="Нижний ярус облаков",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear
            };
            tex.SetPixelData(map,0);tex.Apply(true,true);return tex;
        }
    }
}
