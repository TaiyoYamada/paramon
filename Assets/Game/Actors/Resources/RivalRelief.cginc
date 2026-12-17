// RGBA は順に機械の切削、鱗、羽・葉脈、水紋のレリーフ。
// 三方向の投影を混ぜる。関節に固定した座標なので、回転しても刻印は流れない。
sampler2D _RivalRelief;

void RivalRelief(float3 position, half3 normal, half finish,
                 inout half paint, inout half polish, inout float height)
{
    // 頂点色の下位3ビットは、面ごとに同じ値。衣装・目・発光部は対象外。
    half family = fmod(floor(finish * 255.0 + .5), 8.0);
    UNITY_BRANCH
    if (family > .5 && family < 4.5 && finish < .375)
    {
        half3 weights = normal * normal;
        weights *= weights;
        weights /= max(.001, weights.x + weights.y + weights.z);
        float3 p = position * 1.52;
        half4 carved = tex2D(_RivalRelief, p.zy) * weights.x
                     + tex2D(_RivalRelief, p.xz) * weights.y
                     + tex2D(_RivalRelief, p.xy) * weights.z;
        half4 mask = saturate(1.0 - abs(family - half4(1, 2, 3, 4)));
        half incision = dot(carved, mask) - .5;
        half glaze = mask.w;
        half valley = max(0, -incision);
        paint *= 1 + (.69 - .21 * glaze) * incision - .33 * valley;
        polish += (.32 + glaze * .29) * incision;
        height += dot(mask, half4(.0037, .0055, .0034, .0022)) * incision;
    }
}
