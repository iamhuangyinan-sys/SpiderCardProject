// Typeset the title silhouette. Windows / .NET Framework csc /r:System.Drawing.dll
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

static class Foundry
{
    static Graphics g;
    static GraphicsPath Letter(string text, string font, float x, float y, float w, float h, int style = 0)
    {
        var path=new GraphicsPath(FillMode.Winding);
        using(var family=new FontFamily(font))
            path.AddString(text,family,style,512,new PointF(0,0),StringFormat.GenericTypographic);
        RectangleF a=path.GetBounds();
        using(var m=new Matrix(w/a.Width,0,0,h/a.Height,x-a.X*w/a.Width,y-a.Y*h/a.Height))
            path.Transform(m);
        return path;
    }

    // Lettering drawn on a 1100 x 500 plate. Coordinates measured from its top left.
    static void Ink(string outline) {
        using(var path=new GraphicsPath()){
            var v=outline.Split(new char[]{' ',',','\n','\r'},StringSplitOptions.RemoveEmptyEntries);
            int n=0;
            PointF p=PointF.Empty;
            while(n<v.Length) {
                string mode=v[n++];
                if(mode=="Z") { path.CloseFigure(); continue; }
                float x=float.Parse(v[n++]), y=float.Parse(v[n++]);
                if(mode=="M") {path.StartFigure();p=new PointF(x,y);}
                else if(mode=="L") {path.AddLine(p.X,p.Y,x,y);p=new PointF(x,y);}
                else if(mode=="C") {
                    float a=float.Parse(v[n++]), b=float.Parse(v[n++]), c=float.Parse(v[n++]), d=float.Parse(v[n++]);
                    path.AddBezier(p.X,p.Y,x,y,a,b,c,d);p=new PointF(c,d);
                }else throw new Exception(mode);
            }
            g.FillPath(Brushes.Black,path);
        }
    }
    static void Lozenge(float x,float y,float rx,float ry,Brush ink){
        g.FillPolygon(ink,new PointF[]{new PointF(x,y-ry),new PointF(x+rx,y),new PointF(x,y+ry),new PointF(x-rx,y)});
    }
    static void Insect(){
        // Shared radical. Cuts at the foot of the uprights echo a playing-card pip.
        Ink("M 38 5 L 66 11 L 59 20 L 59 204 L 40 209 L 40 24 Z");
        Ink("M 5 45 L 25 54 L 80 54 L 90 43 L 107 58 L 98 65 L 98 150 L 80 159 L 80 62 L 23 62 L 23 154 L 6 164 Z");
        Ink("M 17 136 L 85 136 L 85 144 L 17 144 Z");
        Ink("M 0 210 C 34 208 68 199 101 188 L 103 193 L 18 235 L 14 243 Z");
        Ink("M 71 166 C 97 178 110 196 105 210 C 101 221 91 222 86 215 C 88 199 82 185 68 169 Z");
    }
    static void Zhi(){
        var st=g.Save();g.TranslateTransform(74,193);g.ScaleTransform(.926f,1);Insect();g.Restore(st);
        st=g.Save();g.TranslateTransform(170,193);g.ScaleTransform(.862f,1);
        // The movable card fills the final square of 知.
        Ink("M 24 1 L 53 12 L 44 18 C 36 44 23 71 2 88 L -2 85 C 13 60 23 30 24 1 Z");
        Ink("M 24 52 L 70 52 L 84 35 L 103 53 L 101 60 L 22 60 Z");
        Ink("M 5 119 L 75 119 L 91 102 L 108 121 L 106 127 L 9 127 Z");
        Ink("M 41 57 L 64 57 C 63 150 62 214 -9 254 L -13 250 C 44 202 40 132 41 57 Z");
        Ink("M 54 149 C 99 173 114 209 96 219 C 86 225 83 213 80 201 C 76 181 64 165 50 154 Z");
        g.Restore(st);
    }
    static void Zhu(){
        var st=g.Save();g.TranslateTransform(452,193);g.ScaleTransform(.92f,1); Insect();g.Restore(st);
        st=g.Save();g.TranslateTransform(547,193);
        Ink("M 32 17 L 59 26 L 51 33 C 42 58 31 80 9 99 L 5 96 C 22 67 30 42 32 17 Z");
        Ink("M 28 62 L 117 62 L 133 43 L 156 62 L 154 70 L 27 70 Z");
        Ink("M 5 116 L 128 116 L 145 96 L 168 117 L 165 124 L 9 124 Z");
        Ink("M 68 2 L 100 8 L 92 18 L 92 244 L 69 254 L 70 21 Z");
        Ink("M 57 121 L 79 123 C 63 169 35 211 -14 238 L -17 233 C 18 204 44 162 57 121 Z");
        Ink("M 94 120 C 107 156 136 188 174 202 C 163 207 156 215 153 227 C 116 197 100 163 89 123 Z");
        g.Restore(st);
    }
    static void Pai(){
        var st=g.Save();g.TranslateTransform(753,193);
        Ink("M 18 14 L 46 22 L 39 31 L 39 119 C 39 174 30 218 -1 252 L -5 249 C 14 209 18 171 18 120 Z");
        Ink("M 65 3 L 94 10 L 86 18 L 86 82 L 65 82 Z");
        Ink("M 30 78 L 84 78 L 92 65 L 105 80 L 102 86 L 34 86 Z");
        Ink("M 29 133 L 66 133 L 78 119 L 98 135 L 90 143 L 90 237 L 68 248 L 68 141 L 27 141 Z");
        // The top left cell is solid gold behind the ruby, joined to all four strokes.
        Ink("M 127 38 L 175 38 L 175 88 L 127 88 Z");
        Ink("M 163 0 L 196 10 L 183 16 L 159 39 L 150 39 Z");
        Ink("M 111 26 L 134 35 L 226 35 L 237 22 L 259 40 L 250 47 L 250 140 L 228 150 L 228 43 L 132 43 L 132 147 L 111 157 Z");
        Ink("M 123 84 L 237 84 L 237 92 L 123 92 Z");
        Ink("M 123 129 L 237 129 L 237 137 L 123 137 Z");
        Ink("M 169 39 L 191 39 L 191 87 C 191 142 157 170 108 182 L 105 178 C 155 155 169 126 169 86 Z");
        Ink("M 178 149 L 211 156 L 202 164 L 202 244 L 179 254 Z");
        Ink("M 99 188 L 229 188 L 246 167 L 270 189 L 267 196 L 103 196 Z");
        Lozenge(150,63.5f,14.4f,18f,Brushes.Red);
        g.Restore(st);
    }
    static void English(){
        using(var p=Letter("SpiderCards","Garamond",258,51,584,106,1)){
            var save=g.Save();
            // Keep the original diamond dot above the lower-case i.
            g.ExcludeClip(new Rectangle(372,43,33,30));
            g.FillPath(Brushes.Black,p);g.Restore(save);
        }
        Lozenge(392,59,10.75f,13.5f,Brushes.Red);
        for(int side=0;side<=1;side++){
            var st=g.Save();
            if(side==1){g.TranslateTransform(1100,0);g.ScaleTransform(-1,1);}
            // Engraved ends of a printer's rule with a pair of hairline curves.
            Ink("M 95 101 L 227 98 L 234 101 L 227 104 Z");
            Ink("M 126 101 C 161 100 168 69 201 77 C 179 80 181 96 148 101 Z");
            Ink("M 163 101 C 182 102 187 118 203 118 C 192 123 180 118 172 110 L 155 101 Z");
            Lozenge(91,101,7,7,Brushes.Black);
            Lozenge(211,78,4,5,Brushes.Black);
            g.Restore(st);
        }
    }
    public static void Main(string[] args){
        using(var bmp=new Bitmap(1980,900,PixelFormat.Format32bppArgb)){
            using(g=Graphics.FromImage(bmp)){
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.ScaleTransform(1.8f,1.8f);
                English();Zhi();Zhu();Pai();
            }
            bmp.Save(args[0],ImageFormat.Png);
        }
    }
}
