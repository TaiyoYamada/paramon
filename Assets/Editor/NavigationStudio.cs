using System.IO;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

public static class NavigationStudio
{
    const int Size = 256;
    const string Path = "Assets/Game/Presentation/Resources/Navigation.png";

    [MenuItem("Paramon/Render navigation")]
    internal static void Render()
    {
        var art = new Texture2D(Size * 4, Size * 2, TextureFormat.RGBA32, false);
        var pixels = new Color32[art.width * art.height];
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                var p = new Vector2((x + .5f) / Size * 2 - 1, (y + .5f) / Size * 2 - 1);
                for (int i = 0; i < 4; i++)
                {
                    pixels[(Size+y)*art.width + i * Size + x] = Glyph(p, i);
                    pixels[y*art.width + i * Size + x] = Emblem(p, i);
                }
            }
        art.SetPixels32(pixels);
        File.WriteAllBytes(Path, art.EncodeToPNG());
        Object.DestroyImmediate(art);
        AssetDatabase.ImportAsset(Path);
    }

    static float Stroke(Vector2 p, float x, float y, float dx, float dy, float radius)
    {
        p -= new Vector2(x, y);
        var v = new Vector2(dx, dy);
        return (p - v * Clamp01(Vector2.Dot(p, v) / v.sqrMagnitude)).magnitude - radius;
    }

    static Color Glyph(Vector2 p, int index)
    {
        float d;
        Color tint = Color.white;
        switch (index)
        {
        case 0:
        case 1:
            var q = new Vector2(Abs(p.x+.53f),Abs(p.y)) - new Vector2(.185f,.164f);
            float speaker = Max(Max(Abs(p.y)-p.x*.69f-.54f,p.x+.037f),-p.x-.51f);
            d = Min(Vector2.Max(q,Vector2.zero).magnitude-.082f,speaker-.05f);
            if (index == 0)
            {
                var focus = p + new Vector2(.22f,0);
                float r = focus.magnitude;
                float arcs = Min(Abs(r-.61f),Abs(r-.92f));
                d = Min(d,Max(arcs,Abs(p.y)-p.x*.88f-.12f)-.070f);
            }
            else
            {
                float cross = Min(Stroke(p,.27f,-.226f,.46f,.452f,.089f),
                                  Stroke(p,.27f,.226f,.46f,-.452f,.089f));
                if (cross < d)
                    tint = new Color32(255,143,107,255);
                d = Min(d,cross);
            }
            break;
        case 2:
            d = Min(Stroke(p,-.72f,0,1.42f,0,.135f),Stroke(new Vector2(p.x,Abs(p.y)),-.72f,0,.55f,.53f,.135f));
            break;
        default:
            var upper = new Vector2(p.x,Abs(p.y));
            d = Min(Stroke(upper,-.12f,0,-.48f,.62f,.16f),Stroke(upper,.63f,0,-.48f,.62f,.16f));
            break;
        }
        tint.a = Clamp01(.5f - d * Size / 2f);
        return tint;
    }

    static Color Emblem(Vector2 p, int index)
    {
        bool down = index >= 2;
        var accent = index % 2 == 0 ? new Color32(255,146,55,255) : new Color32(69,233,204,255);
        Color baseInk = new Color32(9,13,24,255);
        // 六角形の頂点を膨らませ、下端の留め具がボタンを押したときに沈む。
        var q = p + new Vector2(0,down?.045f:-.025f);
        float Hex(Vector2 v) => Max(Abs(v.x),Abs(v.y)*.866025f + Abs(v.x)*.5f)*.78f + .22f*v.magnitude;
        float r = Hex(q);
        float edge = Hex(p + new Vector2(0,.047f));
        if (edge > .849f && r > .849f)
            return new Color(.025f,.031f,.05f,.44f*Clamp01(1-(Hex(p+new Vector2(0,.093f))-.85f)/.078f));
        if (r > .798f)
            return baseInk;
        float spec = Clamp01(.56f + q.y*.66f - q.x*.37f);
        if (r > .762f)
            return Color.Lerp(new Color32(47,53,66,255),new Color32(208,218,228,255),spec);
        if (r > .68f)
        {
            if (Abs(q.x) > .64f && Abs(q.y) < .22f)
                return Color.Lerp(accent,Color.white,spec*.35f);
            return Color.Lerp(baseInk,new Color32(79,91,110,255),spec);
        }
        if (r > .644f)
            return baseInk;
        Color core = Color.Lerp(baseInk,accent,(.12f+.2f*spec) * (down?.56f:1));
        if (Repeat((q.x - q.y*.45f)*8,1)<.33f)
            core = Color.Lerp(core,Color.black,.18f);
        return Color.Lerp(core,baseInk,Clamp01((r-.49f)*5)*.7f);
    }
}
