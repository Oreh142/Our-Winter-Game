#ifndef VYSOTA_FOG
#define VYSOTA_FOG
float4 _VysotaHaze;
float4 _ShaftSun; // xyz direction toward source, w night
float4 _MotorPos, _MotorFacing;
float _DuskFactor;
#include "CloudSea.hlsl"

float LanternFog(float3 p,float3 top)
{
    float3 v=top-p;
    float r=.16+clamp(v.y,0,4)*.59;
    float beam=saturate(1-dot(v.xz,v.xz)/(r*r))*saturate(v.y*6)*saturate(1-v.y*.225);
    return beam*beam*.21+.039/(dot(v,v)+.077);
}
// Integrate single scattering along the visible part of a camera ray. The surface
// itself terminates the march so walls and foreground silhouettes occlude shafts.
float3 ScatterAir(float3 dir,float lengthWS,float2 pixel)
{
    float limit=min(lengthWS,53.);
    float jitter=frac(52.982*frac(dot(floor(pixel),float2(.06711056,.00583715))));
    const int steps=16;
    float stride=limit/steps;
    float night=_ShaftSun.w;
    float3 sun=_ShaftSun.xyz;
    float shafts=0, local=0;
    float halo=pow(saturate(dot(dir,sun)),11.);
    [loop] for(int n=0;n<steps;n++)
    {
        float u=(n+.15+jitter*.7)/steps;
        float d=limit*u*u;
        float ds=stride*2*u;
        float3 p=_WorldSpaceCameraPos+dir*d;
        // Project drifting gaps between clouds onto a plane above the field.
        float2 q=p.xz-sun.xz*(p.y-25)/max(.16,sun.y);
        q+=float2(_Time.y*.46,.11*_Time.y);
        float wave=sin(q.x*.36+q.y*.074)+.58*sin(q.x*.81-q.y*.068)+.46*cos(q.y*.19);
        float column=smoothstep(.51,1.22,wave)*saturate(1.24-abs(p.y-7)*.059);
        shafts+=column*ds*(1-d*.013);
        [branch] if(night>.01||_DuskFactor>.12)
        {
            if(p.y<4.6&&p.y>-.24&&abs(p.x)<12&&p.z<22&&p.z> -5)
            {
                float a=LanternFog(p,float3(-4.14,1.87,1.20))+LanternFog(p,float3(8.50,2.43,-.15))
                    +LanternFog(float3(abs(p.x),p.yz),float3(3.72,3.79,17.14));
                local+=a*ds;
            }
            if(_MotorPos.w>.5)
            {
                float3 v=p-_MotorPos.xyz;
                float f=dot(v,_MotorFacing.xyz)-2;
                float lateral=abs(dot(v.xz,float2(_MotorFacing.z,-_MotorFacing.x)))-.6;
                float h=v.y-.65+f*.1;
                float r=.23+.20*clamp(f,0.,13.);
                float cone=saturate(1-(lateral*lateral+h*h)/(r*r));
                local+=cone*cone*saturate(f*5)*saturate(1-f/13)*ds*.092;
            }
        }
    }
    float3 rayColor=lerp(lerp(float3(1,.82,.5),float3(1,.51,.19),_DuskFactor),float3(.26,.53,1),night);
    rayColor=lerp(rayColor,float3(1,.66,.25),_FirstLight);
    float3 direct=rayColor*shafts*(.0024+.012*halo)*(.86+.38*_DuskFactor-.48*night);
    return direct+float3(1,.52,.14)*local*(night+.33*_DuskFactor);
}
float3 AerialPerspective(float3 rgb,float4 pos)
{
    float z=LinearEyeDepth(pos.z,_ZBufferParams);
    float density=saturate((z-10)*_VysotaHaze.w);
    float3 surface=ComputeWorldSpacePosition(pos.xy/_ScaledScreenParams.xy,pos.z,UNITY_MATRIX_I_VP);
    float3 ray=surface-_WorldSpaceCameraPos;
    float len=max(.0001,length(ray));
    float3 shaded=lerp(rgb,_VysotaHaze.rgb,density*density*.86);
    if(min(surface.y,_WorldSpaceCameraPos.y)< -1.7)shaded=Sea(shaded,ray/len,len,pos.xy);
    float3 lamp=surface-float3(0,1.75,16.6);
    shaded+=float3(.85,.042,.006)*_StationPulse*saturate(1-dot(lamp,lamp)*.086);
    return shaded+ScatterAir(ray/len,len,pos.xy);
}
#endif
