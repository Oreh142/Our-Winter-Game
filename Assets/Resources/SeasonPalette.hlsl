#ifndef VYSOTA_SEASON_PALETTE
#define VYSOTA_SEASON_PALETTE
float4 _VysotaSeasons; // winter, spring, summer, autumn

float FrostSpeck(float2 cell)
{
    float3 q=frac(cell.xyx*float3(.1031,.1030,.0973));
    q+=dot(q,q.yzx+33.33);
    return frac((q.x+q.y)*q.z);
}

// Stable pigment in world space. Melting exposes different patches in a
// predictable order on each client and doesn't depend on camera position.
float FrostPatch(float2 p)
{
    float2 q=p*.82;
    float2 cell=floor(q),f=frac(q);
    f=f*f*(3-2*f);
    return lerp(lerp(FrostSpeck(cell),FrostSpeck(cell+float2(1,0)),f.x),
                lerp(FrostSpeck(cell+float2(0,1)),FrostSpeck(cell+1),f.x),f.y);
}

float3 SeasonalSoil(float3 soil,float2 world,float grain)
{
    float4 w=_VysotaSeasons;
    float2 stamp=floor(world*8);
    float fleck=FrostSpeck(stamp+19.1);
    float cloud=FrostPatch(stamp*.125);
    float remote=smoothstep(35,47,length(world));
    // The baked page holds worn earth as well as contact shadows. Preserve
    // both so a snowy track still leads to the house, platform and pump.
    float3 dry=sqrt(max(soil,0));
    float value=dot(dry,float3(.29,.56,.15));
    float track=smoothstep(.064,.133,dry.r-dry.g)*smoothstep(.425,.68,dry.b/max(.045,dry.g));
    track*=1-.72*remote;
    float strength=(1-track*.89)*(1-.59*remote);
    float3 vernal=lerp(float3(.23,.469,.196),float3(.66,.804,.253),cloud);
    float3 midsummer=lerp(float3(.327,.465,.124),float3(.737,.705,.198),cloud);
    float3 russet=lerp(float3(.537,.29,.122),float3(.885,.596,.183),cloud);
    float shade=saturate(.155+value*1.88);
    float3 meadow=dry;
    meadow+=strength*(w.y*.86*(vernal*shade-dry)+w.z*.51*(midsummer*shade-dry)+
                       w.w*.831*(russet*shade-dry));
    float3 earth=meadow*meadow*grain;
    float breakup=.46*cloud+.33*fleck+.21*track;
    float settled=smoothstep(.58*breakup,.35+.58*breakup,w.x);
    // Ochre, moss, slate, bog and violet all show through thinner snow on
    // outlying plots. Darker patches remain beneath the trees and rock faces.
    float cover=settled*(.977-.52*track-.168*remote);
    float3 baseSnow=lerp(float3(.629,.718,.821),float3(.883,.906,.94),value);
    float3 snow=baseSnow*(.935+.11*cloud+.065*fleck)*(.62+.38*shade);
    snow+=remote*float3(.13,.12,.146)*(dry-value);
    float glint=step(.972,fleck)*(.11+.09*cloud);
    return lerp(earth,snow*snow*(.59+.41*grain)+glint,cover);
}

float3 SeasonalPlants(float3 tint,float3 p,float upward)
{
    float4 w=_VysotaSeasons;
    float shade=dot(tint,float3(.33,.56,.11));
    float canopy=smoothstep(.63,1.83,p.y);
    float pine=canopy*(1-smoothstep(.36,.47,tint.g))*smoothstep(.012,.079,tint.g-tint.r);
    float patch=FrostSpeck(floor(p.xz*.34));
    float3 bud=lerp(float3(.405,.697,.205),float3(.72,.83,.34),patch);
    float3 mature=lerp(float3(.226,.509,.208),float3(.542,.663,.201),patch);
    float3 ember=lerp(float3(.715,.217,.075),float3(.986,.674,.151),patch);
    float3 dormant=lerp(float3(.646,.571,.446),float3(.251,.31,.34),canopy);
    float3 pigment=w.x*dormant+w.y*bud+w.z*mature+w.w*ember;
    float preserve=smoothstep(36,48,length(p.xz))*.39;
    float3 leaves=lerp(tint,pigment*clamp(.31+shade*1.25,.45,1.32),(.9-preserve)*(1-.89*pine));
    leaves=lerp(leaves,float3(.293,.378,.37),pine*w.x*.62);
    return leaves;
}

float3 SeasonDeposit(float3 baseTint,float3 p,float up,float mat,float grain,float glow)
{
    if(_VysotaSeasons.x<=0||glow>.18||p.y<.19)return baseTint;
    float2 stamp=floor((p.xz+float2(.257,.339)*p.y)*13);
    float flake=FrostSpeck(stamp);
    float patch=FrostPatch(stamp/13);
    float thickness=_VysotaSeasons.x-(.25*flake+.35*patch);
    float ice=smoothstep(.0,.36,thickness);
    float load=smoothstep(.25,.68,up+patch*.18);
    if(mat==5)
    {
        // Shelves of white sit above darker boughs, with a few flakes in
        // crevices along their sides and pale tips on taller dried grasses.
        float fringe=up+patch*.51+flake*.22;
        load=max(load,smoothstep(.075,.62,fringe));
        load=lerp(.49,load,smoothstep(.33,1.23,p.y));
    }
    else if(mat==2||mat==3)
    {
        load=max(load,smoothstep(.16,.63,up));
    }
    float3 frost=lerp(float3(.39,.487,.592),float3(.729,.787,.841),saturate(up));
    frost*=.66+.23*grain+.135*patch+.054*flake;
    return lerp(baseTint,frost,ice*load*.98);
}
#endif
