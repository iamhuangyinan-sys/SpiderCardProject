using UnityEngine;
using UnityEditor;
using System.IO;
var root="Assets/Resources/GamePlay/Card/Table/";
const int N=768;
var t=new Texture2D(N,N,TextureFormat.RGBA32,false,true);
float[] field = new float[N*N];
float[] mottles = new float[N*N];
var bytes=new Color32[N*N];
// Tile a pebbled hide on a periodic lattice. The difference of the two closest
// distances puts a fine crease between irregular raised grains.
float Cell(float x,float y,int nx,int ny) {
    float p=x*nx,q=y*ny;
    int ix=Mathf.FloorToInt(p),iy=Mathf.FloorToInt(q);
    float first=100,second=100;
    for(int j=iy-1;j<=iy+1;j++)for(int i=ix-1;i<=ix+1;i++) {
        uint r=(uint)(((i+nx)%nx)+197*((j+ny)%ny)+1031);
        unchecked { r ^= r<<13; r ^= r>>17; r ^= r<<5; r *= 1597334677u; }
        float dx=i+.08f+(r&65535)*.00001282f-p,dy=j+.08f+(r>>16)*.00001282f-q;
        float d=dx*dx+dy*dy;
        if(d<first){second=first;first=d;}else if(d<second)second=d;
    }
    float z=Mathf.Sqrt(second)-Mathf.Sqrt(first);
    return Mathf.Sqrt(z/(z+.128f));
}
float Per(float x,float y,int n){
    float u=x*n,v=y*n;
    float a=Mathf.PerlinNoise(u+2,v+17),b=Mathf.PerlinNoise(u+2-n,v+17);
    float c=Mathf.PerlinNoise(u+2,v+17-n),d=Mathf.PerlinNoise(u+2-n,v+17-n);
    return Mathf.Lerp(Mathf.Lerp(a,b,x),Mathf.Lerp(c,d,x),y);
}
for(int j=0;j<N;j++) for(int i=0;i<N;i++) {
    int id=j*N+i; float x=(float)i/N,y=(float)j/N;
    float u=x+.008f*Per(x,y,24)+.005f*Per(x,y,75)+.0016f*Per(x,y,214);
    float v=y+.009f*Per(y,x,19)+.005f*Per(y,x,66)+.002f*Per(y,x,197);
    float a=Cell(u,v,38,51),b=Cell(v,u,113,87);
    float grain=Per(x,y,291), fibers=Per(u,v,103);
    field[id]=Mathf.Clamp01(.52f*a+.26f*b+.25f*grain+.17f*fibers-.23f);
    mottles[id]=Mathf.Clamp01(.54f*Per(x,y,5)+.27f*Per(y,x,16)+.19f*Per(x,y,49));
}
float At(int i,int j)=>field[((j+N)%N)*N+((i+N)%N)];
for(int j=0;j<N;j++) for(int i=0;i<N;i++) {
    int id=j*N+i;
    float dx=At(i+1,j)-At(i-1,j),dy=At(i,j+1)-At(i,j-1);
    bytes[id]=new Color(field[id],Mathf.Clamp01(.5f+dx*1.12f),Mathf.Clamp01(.5f+dy*1.12f),mottles[id]);
}
t.SetPixels32(bytes);t.Apply();
File.WriteAllBytes(root+"Grain.png",t.EncodeToPNG());
UnityEngine.Object.DestroyImmediate(t);
File.Copy("Library/Stamps.png",root+"Stamps.png",true);
foreach(string name in new[]{"Grain","Stamps"}){
   string path=root+name+".png";
   AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);
   var imp=(TextureImporter)AssetImporter.GetAtPath(path);
   // Stamps 保留与技能、属性表 Icon 对应的多精灵切片。
   if(name=="Grain") imp.textureType=TextureImporterType.Default;
   imp.npotScale=TextureImporterNPOTScale.None;
   imp.textureCompression=TextureImporterCompression.Uncompressed;
   imp.sRGBTexture=false;imp.alphaIsTransparency=false;imp.mipmapEnabled=true;
   imp.filterMode=FilterMode.Trilinear;
   imp.wrapMode=name=="Grain" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
   imp.SaveAndReimport();
}
return "OK grain micro-relief & stamp atlas";
