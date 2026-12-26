// First run node docs/TableStudy/Categories.cjs, then pass this file to unity command script eval.
// Only the nine category sprites are printed. Existing sprite GUIDs and import settings stay intact.
using System.IO;
using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;

bool install = true;
if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorUtility.scriptCompilationFailed)
    return "Editor busy";
string[] keys = { "Hearts","Spades","Spider","Diamonds","Clubs","MutipleSuit","MutipleRank","Skill","Random" };
string asset = "Assets/Resources/GamePlay/CardBuild/Illustrated/cardBuild";
string folder = "Library/CategoryPlates/";
string[] files = keys.Select(k => asset + k + ".png").ToArray();
foreach (var path in files)
    if (!AssetDatabase.LoadAssetAtPath<Sprite>(path)) throw new System.IO.FileNotFoundException(path);
var source = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/GamePlay/Card/Table/TableStudy.mat");
if (!source || !source.shader.isSupported || ShaderUtil.ShaderHasError(source.shader)) return "Missing print shader";

const int w=560, h=760;
var ink = new Texture2D(2,2,TextureFormat.RGBA32,true);
var paper = new Texture2D(w,h,TextureFormat.RGBA32,true);
var proof = new Texture2D(3*(w/4+16),3*(h/4+16),TextureFormat.RGBA32,false);
var mat = new Material(source);
var rt = RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32);
var previous=RenderTexture.active;
var srgb=GL.sRGBWrite;
var outputs = new List<byte[]>();
void Corner(float x,float y){
    GL.MultiTexCoord2(0,x,y);
    GL.MultiTexCoord2(1,.5f+(x-.5f)*140/1440,.5f+(y-.5f)*190/810);
    GL.Vertex3(x,y,0);
}
GL.PushMatrix();
try {
    proof.SetPixels32(Enumerable.Repeat(new Color32(18,55,39,255),proof.width*proof.height).ToArray());
    // Supply a complete ink plate to the print pass. Layout 1 omits all gameplay
    // indices. Undo its header reservation, so the artwork sits at the paper centre.
    mat.SetInt("_Layer",1);
    mat.SetVector("_Box",new Vector4(140,190,0,0));
    mat.SetVector("_Layout",new Vector4(1,0,0,0));
    mat.SetVector("_CourtFit",new Vector4(.5f,.5f+.086f*190/200,200f/140*1.14f/.91f,0));
    mat.SetFloat("_Patina",1);
    mat.SetFloat("_Gilding",1);
    mat.SetVector("_State",Vector4.zero);
    mat.SetVector("_Motion",Vector4.zero);
    for (int i=0;i<keys.Length;i++){
        if (!ImageConversion.LoadImage(ink,File.ReadAllBytes(folder+keys[i]+".png"))) throw new System.IO.InvalidDataException(keys[i]);
        ink.wrapMode=TextureWrapMode.Clamp;
        ink.filterMode=FilterMode.Trilinear;
        mat.SetTexture("_Court",ink);
        mat.SetVector("_Style",new Vector4(1,0,1,i+1));
        RenderTexture.active=rt;
        GL.sRGBWrite=rt.sRGB;
        GL.LoadPixelMatrix(0,1,1,0);
        GL.Clear(false,true,Color.clear);
        if (!mat.SetPass(0)) throw new System.InvalidOperationException("No print pass");
        GL.Begin(GL.QUADS);
        Corner(0,0);Corner(1,0);Corner(1,1);Corner(0,1);
        GL.End();
        paper.ReadPixels(new Rect(0,0,w,h),0,0,false);
        paper.Apply(true);
        if(paper.GetPixel(w/2,h/2).a<.95f || paper.GetPixel(0,0).a>.1f)throw new System.IO.InvalidDataException("Bad coverage "+keys[i]);
        var png=paper.EncodeToPNG();
        outputs.Add(png);
        File.WriteAllBytes(folder+"Cover"+keys[i]+".png",png);
        proof.SetPixels32(8+i%3*(w/4+16),8+(2-i/3)*(h/4+16),w/4,h/4,paper.GetPixels32(2));
    }
    proof.Apply();
    File.WriteAllBytes(folder+"Proof.png",proof.EncodeToPNG());
} finally {
    GL.PopMatrix();
    GL.sRGBWrite=srgb;
    RenderTexture.active=previous;
    RenderTexture.ReleaseTemporary(rt);
    Object.DestroyImmediate(mat);
    Object.DestroyImmediate(ink);
    Object.DestroyImmediate(paper);
    Object.DestroyImmediate(proof);
}
if(!install)return "Preview ready "+outputs.Count;
int changed=0;
for(int i=0;i<files.Length;i++){
    string path=files[i];
    if(!File.ReadAllBytes(path).SequenceEqual(outputs[i])){
        File.WriteAllBytes(path,outputs[i]);
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        changed++;
    }
    var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
    if(!sprite || sprite.rect.size!=new Vector2(w,h))throw new System.IO.InvalidDataException(path);
}
return "Updated "+changed+" / verified "+files.Length+" category sprites";
