// unity command script eval --project-path . --file docs/TableStudy/BakeCursor.cs
// 指针使用左上角为原点的像素坐标。箭身向右偏转 30 度，中脊分出两个切面。
using UnityEngine;
using UnityEditor;
using System.IO;
using static UnityEngine.Mathf;

Color C(int hex) => new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255);
float Glint(float n) => Exp(-n*n);
Color Gold(float level)
{
    if (level<.22f) return Color.Lerp(C(0x36180b),C(0x935025),level/.22f);
    if (level<.52f) return Color.Lerp(C(0x935025),C(0xe4a446),(level-.22f)/.30f);
    if (level<.82f) return Color.Lerp(C(0xe4a446),C(0xffe2a2),(level-.52f)/.30f);
    return Color.Lerp(C(0xffe2a2),C(0xfffbe2),(level-.82f)/.18f);
}
float Profile(float u,float v)
{
    float a=Abs(u);
    float edge=(.515f*v-a+.48f*Glint(v/2.4f))*.889f;
    float wing=(20.5f+.07f*a+.028f*a*a-v)*.87f;
    return Min(edge,wing);
}
Color Carve(float x,float y)
{
    float u=.8660254f*x-.5f*y,v=.5f*x+.8660254f*y;
    float d=Profile(u,v);
    if(d<0)
    {
        float ds=Profile(u+.16f,v-1.65f);
        return new Color(.049f,.016f,.003f,.24f*Glint(Max(-ds,0)/1.32f)+.32f*Glint(d/.68f));
    }
    float w=Max(1,v);
    if(d<Min(.91f-.28f*SmoothStep(0,1,InverseLerp(21,26,v)),w*.133f))return C(0x2c180d);
    float band=Glint((v+u*.32f-8)/6f)+.7f*Glint((v+u*.45f-23)/4.7f);
    float left=.32f+.24f*band+.12f*Glint(v/7f);
    float right=.72f+.27f*band+.10f*Glint(v/4f);
    float facet=u<0?left:right;
    float polish=.22f*Glint(u/.50f);
    return Gold(facet+polish);
}
// 在透明边缘按覆盖率平均颜色，避免产生黑边。
Texture2D Render(int size)
{
    int samples=size==32?16:2;
    var tex=new Texture2D(size,size,TextureFormat.RGBA32,false);
    var pixels=new Color32[size*size];
    for (int y=0;y<size;y++)for(int x=0;x<size;x++)
    {
        Color sum=Color.clear;
        for(int i=0;i<samples;i++)for(int j=0;j<samples;j++)
        {
            var c=Carve((x+(i+.5f)/samples)*32/size,(y+(j+.5f)/samples)*32/size);
            sum+=new Color(c.r*c.a,c.g*c.a,c.b*c.a,c.a);
        }
        if(sum.a>0)pixels[(size-y-1)*size+x]=new Color(sum.r/sum.a,sum.g/sum.a,sum.b/sum.a,sum.a/(samples*samples));
    }
    tex.SetPixels32(pixels);
    tex.Apply(false,false);
    return tex;
}

const string path="Assets/ArtRes/cursor.png";
if(EditorApplication.isCompiling || EditorApplication.isUpdating) return "editor busy";
if(AssetDatabase.GetAssetPath(PlayerSettings.defaultCursor)!=path ||
   PlayerSettings.cursorHotspot!=Vector2.zero) return "check player cursor settings";
var cursor=Render(32);
try
{
    File.WriteAllBytes(path,cursor.EncodeToPNG());
}
finally { Object.DestroyImmediate(cursor); }
AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
var active=PlayerSettings.defaultCursor;
var importer=(TextureImporter)AssetImporter.GetAtPath(path);
if(importer.textureType!=TextureImporterType.Cursor || !active.isReadable ||
   active.format!=TextureFormat.RGBA32 || active.width!=32 || active.height!=32 ||
   active.mipmapCount!=1 || active.GetPixel(0,31).a<.5f)
    return "check cursor import settings and tip";
if(Application.isPlaying) Cursor.SetCursor(active,PlayerSettings.cursorHotspot,CursorMode.Auto);
return "cursor="+AssetDatabase.GetAssetPath(active)+" tip="+active.GetPixel(0,31)+" format="+active.format+
    " hotspot="+PlayerSettings.cursorHotspot+" playing="+Application.isPlaying;
