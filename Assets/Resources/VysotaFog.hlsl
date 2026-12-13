// The farming scene is assembled at runtime. Keep haze independent of build-time fog variant stripping.
float4 _VysotaHaze;
float3 AerialPerspective(float3 rgb, float4 pos)
{
    float z = LinearEyeDepth(pos.z, _ZBufferParams);
    float density = saturate((z - 10) * _VysotaHaze.w);
    return lerp(rgb, _VysotaHaze.rgb, density * density * .86);
}