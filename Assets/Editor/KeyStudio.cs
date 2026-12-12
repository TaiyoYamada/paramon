using System.IO;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

public static class KeyStudio
{
    const int Width = 480;
    const int Height = 192;
    const string Path = "Assets/Game/Presentation/Resources/Keys.png";
    static readonly Color Ink = new Color32(13, 17, 26, 255);
    static readonly (Color Top, Color Bottom)[] Enamel = {
        (new Color32(99,116,137,255), new Color32(44,53,75,255)),
        (new Color32(255,211,57,255), new Color32(255,97,18,255)),
        (new Color32(255,255,251,255), new Color32(221,225,224,255)),
        (new Color32(114,255,225,255), new Color32(30,188,164,255)),
        (new Color32(255,238,93,255), new Color32(255,166,18,255)),
        (new Color32(255,172,147,255), new Color32(255,101,100,255)),
        (new Color32(55,65,80,255), new Color32(35,43,56,255))
    };

    [MenuItem("Paramon/Render keys")]
    public static void Render()
    {
        int width = Width*2;
        int height = Height*Enamel.Length;
        var texture = new Texture2D(width,height,TextureFormat.RGBA32,false);
        var pixels = new Color32[width*height];
        for(int row=0;row<Enamel.Length;row++)
        for(int pressed=0;pressed<2;pressed++)
        for(int y=0;y<Height;y++)
        for(int x=0;x<Width;x++)
        {
            int i = (height-1-row*Height-y)*width+pressed*Width+x;
            pixels[i]=Surface(x+.5f,y+.5f,row,pressed==1);
        }
        texture.SetPixels32(pixels);
        File.WriteAllBytes(Path,texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        NavigationStudio.Render();
        AssetDatabase.ImportAsset(Path);
    }

    // 右上と左下を斜めに落とし、切り口にも丸みを残す。
    static float Distance(float x,float y,float top,float bottom)
    {
        float r=(x<Width/2)==(y<(top+bottom)/2)?33:15;
        float dx=Max(7-x,x-Width+7)+r;
        float dy=Max(top-y,y-bottom)+r;
        float edge = r==15 ? (dx+dy+16)*.7071f : Max(dx,dy);
        float corner=Sqrt(Max(dx,0)*Max(dx,0)+Max(dy,0)*Max(dy,0))+Min(0,Max(dx,dy));
        return Max(corner,edge)-r;
    }

    static Color Surface(float x,float y,int row,bool down)
    {
        float sink=down?13:0;
        float rim=Distance(x,y,6+sink,181);
        float d=Distance(x,y,6+sink,164+sink);
        if(rim>1){
            float shadow=Distance(x,y,14+sink,188);
            return new Color(.025f,.03f,.075f,.44f*Clamp01(1-shadow/6));
        }
        var (top,bottom)=Enamel[row];
        float t=Clamp01((y-sink-11)/153);
        float flank=Min(x,Width-x);
        Color face=Color.Lerp(top,bottom,Pow(t,.8f));
        Color rubber=Color.Lerp(Ink,bottom,.27f);
        if(rim>-5)
            return Color.Lerp(Ink,rubber,Clamp01((-rim-2)/3));
        if(d>-5){
            float glint=Exp(-Pow((flank-40)/13,2));
            float groove=(flank>57 && flank<92 && Repeat(flank+y*.46f,9)<3)?-.10f:0;
            return Color.Lerp(Ink,bottom,.43f+glint*.33f+groove);
        }

        float nx=Distance(x+.5f,y,6+sink,164+sink)-Distance(x-.5f,y,6+sink,164+sink);
        float ny=Distance(x,y+.5f,6+sink,164+sink)-Distance(x,y-.5f,6+sink,164+sink);
        float spec=Clamp01(-ny*.83f-nx*.34f+.17f);
        if(d>-11){
            float reflection=SmoothStep(.03f,.91f,spec);
            return Color.Lerp(Color.Lerp(face,Ink,.32f),Color.white,reflection*.86f);
        }
        float stripe=Min(x-.52f*(Height-y),Width-x-.52f*y);
        if(row==1 && stripe<21 && Repeat(stripe+117,33)<20)
            face=Color.Lerp(face,Color.white,.15f);
        float glitter=Exp(-Pow((x-65-y*.31f)/29,2))*.31f+Exp(-Pow((x-398-y*.21f)/23,2))*.19f;
        float light=Exp(-Pow((d+12)/8,2))*(.19f+.48f*spec+glitter);
        light+=.22f*Pow(1-t,6)+.065f*(1-SmoothStep(0,1,Clamp01((t-.34f+.07f*Sin(x*.014f))/.09f)));
        if(d>-12.7f)light*=.5f;
        face=Color.Lerp(face,Color.white,light);
        if(row==6)face=Color.Lerp(face,Ink,.32f);
        return down ? Color.Lerp(face,Ink,.13f) : face;
    }
}
