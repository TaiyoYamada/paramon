using UnityEngine;

namespace Paramon
{
internal static class SurfaceNoise
{
    // キャラクターの撮影とゲーム内で同じ微細な起伏を使う。Rは広い斑、Gは繊維、Bは細粒、Aは鱗の起伏。
    internal static readonly Texture2D Texture = Create();
    static Texture2D Create()
    {
        var noise = new Texture2D(256, 256, TextureFormat.RGBA32, true);
        var random = new System.Random(972);
        var cells = new Vector2[16, 16];
        var jitter = new System.Random(532);
        for (int row = 0; row < 16; row++)
            for (int column = 0; column < 16; column++)
                cells[row, column] = new Vector2(.08f + .84f * (float)jitter.NextDouble(),
                                                 .08f + .84f * (float)jitter.NextDouble());
        var pixels = new Color32[256 * 256];
        for (int y = 0; y < 256; y++)
            for (int x = 0; x < 256; x++)
            {
                float u = x / 256f, v = y / 256f;
                float Tile(int columns, int rows, int offset)
                {
                    float px = u * columns + offset, py = v * rows + offset;
                    float near =
                        Mathf.Lerp(Mathf.PerlinNoise(px, py), Mathf.PerlinNoise(px - columns, py), u);
                    float far = Mathf.Lerp(Mathf.PerlinNoise(px, py - rows),
                                           Mathf.PerlinNoise(px - columns, py - rows), u);
                    return Mathf.Lerp(near, far, v);
                }

                float shape = .65f * Tile(7, 7, 0) + .35f * Tile(15, 13, 18);
                float fibers = .6f * Tile(51, 92, 37) + .4f * Tile(91, 53, 113);
                float grains = .58f * Tile(128, 128, 70) + .42f * (float)random.NextDouble();
                // 周囲の核までの距離が等しくなる所を溝にする。隣のタイルでも同じ核を参照する。
                float first = 4, second = 4;
                for (int row = y / 16 - 1; row <= y / 16 + 1; row++)
                    for (int column = x / 16 - 1; column <= x / 16 + 1; column++)
                    {
                        Vector2 offset =
                            cells[row & 15, column & 15] + new Vector2(column - u * 16, row - v * 16);
                        float d = offset.sqrMagnitude;
                        second = Mathf.Min(second, Mathf.Max(d, first));
                        first = Mathf.Min(first, d);
                    }
                float groove = Mathf.Clamp01((Mathf.Sqrt(second) - Mathf.Sqrt(first)) * 3.8f);
                float shell = (.86f - .28f * first) * groove;
                pixels[y * 256 + x] = new Color32((byte)(shape * 255), (byte)(fibers * 255),
                                                  (byte)(grains * 255), (byte)(shell * 255));
            }
        noise.SetPixels32(pixels);
        noise.Apply(true, true);
        noise.anisoLevel = 4;
        return noise;
    }
}
}
