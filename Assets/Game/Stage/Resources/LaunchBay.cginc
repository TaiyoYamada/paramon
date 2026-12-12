float2 LaunchBayUV(float3 ray)
{
    // Blender の縦画角38度、16:9のカメラで焼いた背景を空と床で共有する。
    float3 forward = normalize(float3(0, .965 - 1.31, 5.82));
    float3 up = float3(0,forward.z,-forward.y);
    float2 view = float2(ray.x * 9./16., dot(ray,up));
    return saturate(.5 + view / (max(.1,dot(ray,forward)) * .688655));
}
