#ifndef VYSOTA_SEA
#define VYSOTA_SEA
TEXTURE3D(_Lenticular); SAMPLER(sampler_Lenticular);
float _FirstLight, _StationPulse, _ChaseCloud;
float2 Cell(float3 p)
{
    return SAMPLE_TEXTURE3D_LOD(_Lenticular,sampler_Lenticular,p,0).rg;
}
float Cloud(float3 p)
{
    float3 q=p*float3(.0069,.0097,.0069);
    float2 broad=Cell(q);
    float2 ripple=Cell(q.zxy*2.42+.23);
    float crown=broad.x*.88+ripple.x*.31+.07*ripple.y;
    float ceiling=-14.+crown*10.8;
    float erosion=Cell(q*6.7+float3(0,0,_Time.y*.002)).x;
    return saturate((ceiling-p.y)*.25+(erosion-.5)*.48)
         *saturate(1.43-abs(p.y+12.)*.092);
}
// Integrate optical depth between a pair of horizontal planes. Geometry below
// the island uses the same volume and clips the integral at its own surface.
float3 Sea(float3 backing,float3 ray,float farDist,float2 pixel)
{
    const float top=-1.7, bottom=-27.;
    float eye=_WorldSpaceCameraPos.y;
    // Clip the slab against the forward ray, including views from inside
    // or below the clouds. No optical depth may accumulate behind the eye.
    float start=0, end=min(farDist,324.);
    if(abs(ray.y)<.0001){
        if(eye>top||eye<bottom)return backing;
    }else{
        float2 crossings=(float2(top,bottom)-eye)/ray.y;
        start=max(0.,min(crossings.x,crossings.y));
        end=min(end,max(crossings.x,crossings.y));
    }
    if(end<=start)return backing;
    float3 sun=_ShaftSun.xyz;
    float dawn=_FirstLight;
    float night=_ShaftSun.w;
    float warm=_DuskFactor;
    float glow=pow(saturate(dot(ray,sun)),6.);
    float3 lit=lerp(lerp(float3(1.,.93,.78),float3(1.23,.59,.32),warm),float3(1.38,.84,.46),dawn);
    float3 shade=lerp(float3(.25,.31,.385),float3(.36,.135,.154),warm);
    lit=lerp(lit,float3(.145,.223,.353),night);
    shade=lerp(shade,float3(.017,.023,.058),night);
    float jitter=frac(52.982*frac(dot(floor(pixel),float2(.06711056,.00583715))));
    float dt=min(6.2,(end-start)/28);
    float transmission=1;
    float3 sum=0;
    float3 drift=float3(.29,0,.105)*_Time.y;
    [loop] for(int i=0;i<28;i++){
        float d=start+(i+.27+jitter*.57)*dt;
        float3 p=_WorldSpaceCameraPos+ray*d+drift;
        float rho=Cloud(p);
        [branch] if(rho>.002){
            float tau=Cloud(p+sun*3.7)*1.8+Cloud(p+sun*9.2)*1.27+Cloud(p+sun*17)*.79;
            float rim=exp2(-tau);
            float height=saturate((p.y+16.)/14.);
            float light=saturate(.12+.39*height+rim*(.6+glow*.4)-rho*.25);
            float3 color=lerp(shade,lit,light);
            color+=lit*(glow*.52+.08)*rim*(1.-rho);
            // Leave a clear pocket around a nearby vehicle. The advancing
            // curtain of cloud fades in behind the rider, even on the long boom.
            float pocket=lerp(1.,smoothstep(18.,29.,d),_ChaseCloud);
            float alpha=1.-exp2(-rho*dt*.57*pocket);
            sum+=transmission*alpha*color;
            transmission*=1.-alpha;
            if(transmission<.014)break;
        }
    }
    float aerial=smoothstep(52.,285.,start);
    return lerp(sum+backing*transmission,backing,aerial);
}
#endif
