#ifndef PARAMON_VISTA_INCLUDED
#define PARAMON_VISTA_INCLUDED

sampler2D _ParamonVista;
float _ParamonOutdoor;

float2 VistaUV(float3 view)
{
    return float2(.5 + atan2(view.x,view.z) / (2. * UNITY_PI),
                  saturate(1./3. + asin(clamp(view.y,-1,1)) * (4. / UNITY_PI)));
}

half3 VistaReflection(float3 direction, half mip)
{
    return tex2Dlod(_ParamonVista, float4(VistaUV(direction), 0, mip)).rgb;
}
#endif
