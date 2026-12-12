#ifndef PARAMON_PULSE_LIGHT_INCLUDED
#define PARAMON_PULSE_LIGHT_INCLUDED

float4 _ParamonPulseA, _ParamonPulseB;
half4 _ParamonLightA, _ParamonLightB;

half ParamonPulseAttenuation(float3 worldPosition, float4 pulse, out half3 direction)
{
    float3 offset = pulse.xyz - worldPosition;
    float distanceSquared = dot(offset, offset);
    direction = offset * rsqrt(max(.0001, distanceSquared));
    // 近くで白飛びさせず、2mで周囲の光に溶け込ませる。
    half falloff = saturate(1 - distanceSquared * .25);
    return .66 * pulse.w * falloff / (1 + min(distanceSquared, 4) * 4);
}

#endif
