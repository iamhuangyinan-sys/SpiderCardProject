// Run with Unity CLI: unity command script eval --project-path ... --file docs/TableStudy/BakeMenuRelief.cs
// Render the original outlines in DrawWordmark.cs to Library/Atmosphere/Artwork/Wordmark.png
// before running this file. The earlier logo2 and pin artwork stays untouched.
using UnityEngine;
using UnityEditor;
using System.IO;
if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return "busy";
const string root = "Assets/ArtRes/Img/BeginPanel/";
const string wordmark = root+"Wordmark.png";
var staged="Library/Atmosphere/Artwork/Wordmark.png";
if(File.Exists(staged)) File.Copy(staged, wordmark, true);
AssetDatabase.ImportAsset(wordmark,ImportAssetOptions.ForceSynchronousImport);
var art=(TextureImporter)AssetImporter.GetAtPath(wordmark);
art.textureType=TextureImporterType.Sprite;
art.spriteImportMode=SpriteImportMode.Single;
art.spritePixelsPerUnit=100;
art.npotScale=TextureImporterNPOTScale.None;
art.alphaIsTransparency=true;
art.mipmapEnabled=false;
art.maxTextureSize=2048;
art.wrapMode=TextureWrapMode.Clamp;
var importerSettings=new TextureImporterSettings();
art.ReadTextureSettings(importerSettings);
importerSettings.spriteMeshType=SpriteMeshType.FullRect;
art.SetTextureSettings(importerSettings);
art.SaveAndReimport();
var msg="";
void Bake(string source, string output,float displayWidth)
{
    var input = new Texture2D(2,2,TextureFormat.RGBA32,false,true);
    if(!input.LoadImage(File.ReadAllBytes(root + source + ".png")))throw new System.Exception(source);
    int w=input.width,h=input.height;
    var pixels=input.GetPixels32();
    Object.DestroyImmediate(input);
    var packed = new Color32[w*h];
    float scale = displayWidth / w;

    // Distance in menu units. A forward/backward chamfer pass on each side of
    // a boundary encodes the outside cut, the letter faces and the red lozenges.
    float[] field = new float[w*h], temp = new float[w*h];
    bool[] inside = new bool[w*h];
    void Sweep(int start,int end,int step,int dy)
    {
        for(int i=start;i!=end;i+=step){
            int x=i%w;
            bool a=step>0?x>0:x<w-1,b=step>0?x<w-1:x>0;
            float d=field[i];
            if(a)d=Mathf.Min(d,field[i-step]+1);
            if(i+dy>=0 && i+dy<field.Length){
                d=Mathf.Min(d,field[i+dy]+1);
                if(a)d=Mathf.Min(d,field[i+dy-step]+1.414214f);
                if(b)d=Mathf.Min(d,field[i+dy+step]+1.414214f);
            }
            field[i]=d;
        }
    }
    for(int channel=0;channel<3;channel++){
        for(int i=0;i<pixels.Length;i++){
            var p=pixels[i];
            inside[i]=p.a>=144 && (channel==0 || (channel==1 ? p.g<127 : (p.r>p.g+70 && p.r>p.b+60)));
        }
        for(int i=0;i<field.Length;i++){
            bool edge=(i%w!=0 && inside[i-1]!=inside[i]) || (i%w<w-1 && inside[i+1]!=inside[i]) ||
                      (i>=w && inside[i-w]!=inside[i]) || (i<field.Length-w && inside[i+w]!=inside[i]);
            field[i]=edge?.5f:64f;
        }
        Sweep(0,field.Length,1,-w);
        Sweep(field.Length-1,-1,-1,w);
        for(int i=0;i<field.Length;i++)field[i]*=inside[i]?scale:-scale;
        // Remove single-texel jaggies before differentiating the height in the shader.
        for(int pass=0;pass<3;pass++){
            for(int i=0;i<field.Length;i++)temp[i]=(i%w==0 || i%w==w-1)?field[i]:(field[i-1]+2*field[i]+field[i+1])*.25f;
            for(int i=w;i<field.Length-w;i++)field[i]=(temp[i-w]+2*temp[i]+temp[i+w])*.25f;
        }
        for(int i=0;i<field.Length;i++){
            byte v=(byte)Mathf.RoundToInt(Mathf.Clamp01(.5f+field[i]/48f)*255f);
            var c=packed[i];
            if(channel==0)c.r=v;
            if(channel==1)c.g=v;
            if(channel==2)c.b=v;
            c.a=255;
            packed[i]=c;
        }
    }
    string path=root+output+".png";
    var tex=new Texture2D(w,h,TextureFormat.RGB24,false,true);
    tex.SetPixels32(packed);tex.Apply();
    File.WriteAllBytes(path,tex.EncodeToPNG());
    Object.DestroyImmediate(tex);
    AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
    var imp=(TextureImporter)AssetImporter.GetAtPath(path);
    imp.textureType=TextureImporterType.Default;
    imp.sRGBTexture=false;imp.mipmapEnabled=true;
    imp.textureCompression=TextureImporterCompression.Uncompressed;
    imp.npotScale=TextureImporterNPOTScale.None;
    imp.filterMode=FilterMode.Trilinear;imp.wrapMode=TextureWrapMode.Clamp;
    imp.maxTextureSize=2048;
    imp.SaveAndReimport();
    var data=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    msg+=data.name+" "+data.width+"x"+data.height+" ";
}
Bake("Wordmark","LetterRelief",1100);
return msg;