using System;
using System.Collections.Generic;
using UnityEngine;
using Attr = E_CardAttributeEnum;

namespace SpiderCard.Table
{
    // Shared print geometry for the live table and the editor's close-up proof sheets.
    public partial class TablePainter : IDisposable
    {
        protected const float Width = 1440, Height = 810, W = 140, H = 190;
        private const string Root = "GamePlay/Card/Table/";
        private const string Prints = "GamePlay/Card/";
        private static readonly string[] Ranks = { "none", "A","2","3","4","5","6","7","8","9","10","J","Q","K" };
        private static readonly string[] Suits = { "", "Spades", "Hearts", "Diamonds", "Clubs" };
        protected static readonly Color Brass = new(.94f,.674f,.32f,1);
        protected static readonly Color Ivory = new(.99f,.917f,.71f,1);
        protected readonly Material _mat;
        private readonly Dictionary<int,Texture2D> _pips = new();
        protected readonly Texture2D[] _ranks = new Texture2D[14], _suits = new Texture2D[5];
        protected static readonly int Ink = Shader.PropertyToID("_Ink"), Index = Shader.PropertyToID("_Index"),
            Symbol = Shader.PropertyToID("_Symbol"), Style = Shader.PropertyToID("_Style"),
            Motion = Shader.PropertyToID("_Motion"), Box = Shader.PropertyToID("_Box"),
            Tint = Shader.PropertyToID("_Tint"), Layer = Shader.PropertyToID("_Layer");
        public float Gloss = 1;
        public bool Dust = true;
        public bool Gilding = true;
        private static readonly int GoldEdge = Shader.PropertyToID("_Gilding");

        private static Texture2D Load(string name)
        {
            var tex = Resources.Load<Texture2D>(name);
            return tex != null ? tex : throw new InvalidOperationException(name);
        }

        // 和牌面绑定同步准备点阵。不要在印刷到共享 RT 的途中加载资源，
        // 否则随后的牌可能在不同的纹理采样状态下印入缓存。
        internal void PreparePips(IReadOnlyList<int> suits, IReadOnlyList<int> ranks)
        {
            if (suits.Count == 0 || ranks.Count == 0 || suits[0] < 0 || ranks[0] is < 2 or > 10) return;
            LoadPips(SuitToPrint[suits[0]], ranks[0]);
        }

        protected void LoadPips(int suit, int rank)
        {
            int id = suit * 100 + rank;
            if (!_pips.ContainsKey(id))
                _pips.Add(id, Load(Prints+"Image/card"+Suits[suit]+Ranks[rank]));
        }

        public TablePainter()
        {
            for (int i = 0; i < Ranks.Length; i++) _ranks[i] = Load(Prints + "Rank/" + Ranks[i]);
            for (int i = 1; i <= 4; i++) _suits[i] = Load(Prints + "Suit/" + Suits[i].ToLowerInvariant());
            for (int i=1; i<=4; ++i) _courts[i] = Load(Root + "Court" + Suits[i]);
            var source = Resources.Load<Material>(Root + "TableStudy");
            _mat = new Material(source) { hideFlags = HideFlags.HideAndDontSave };
        }
        public void Dispose()
        {
            if (_eyeInk)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(_eyeInk);
                else UnityEngine.Object.DestroyImmediate(_eyeInk);
            }
            if (Application.isPlaying) UnityEngine.Object.Destroy(_mat);
            else UnityEngine.Object.DestroyImmediate(_mat);
        }

        private static void Vertex(Vector2 pos, float u, float v)
        {
            GL.MultiTexCoord2(0,u,v);
            GL.MultiTexCoord2(1,pos.x/Width,pos.y/Height);
            GL.Vertex3(pos.x,pos.y,0);
        }
        protected void Quad(int layer, Vector2 center, float w, float h, Color color, float angle=0,
                          float margin=0, float blur=0)
        {
            _mat.SetInt(Layer, layer);
            _mat.SetColor(Tint,color);
            _mat.SetVector(Box,new Vector4(w,h,blur,0));
            if (!_mat.SetPass(0)) return;
            GL.Begin(GL.QUADS);
            EmitQuad(center,w,h,angle,margin);
            GL.End();
        }

        private static void EmitQuad(Vector2 center, float w, float h, float angle, float margin)
        {
            float s = Mathf.Sin(angle), c = Mathf.Cos(angle);
            Vector2 x = new Vector2(c,s) * (w*.5f+margin);
            Vector2 y = new Vector2(-s,c) * (h*.5f+margin);
            float u = margin/w, v = margin/h;
            Vertex(center-x-y,-u,-v);
            Vertex(center+x-y,1+u,-v);
            Vertex(center+x+y,1+u,1+v);
            Vertex(center-x+y,-u,1+v);
        }
        protected void Icon(Texture2D tex, float x, float y, float w, Color tint)
        {
            _mat.SetTexture(Ink,tex);
            Quad(4,new Vector2(x,y),w,w,tint);
        }
        protected void Shadow(Vector2 center, float w, float h, float angle, float height)
        {
            float spread = 7.5f + height*15;
            Vector2 off = new Vector2(3.3f,5.5f) + new Vector2(18,26)*height;
            Quad(2,center+off,w,h,new Color(.0008f,.002f,.0016f,.63f-height*.12f),
                angle,spread*1.7f,spread);
        }
        protected void Card(int id, Vector2 at, float lift=0, float roll=0, float pitch=0,
                          float angle=0, float flip=1, bool ownShadow=true, Vector4 state=default, float? lightLift=null)
        {
            int rank = id > 0 ? id%100 : 0, suit = id > 0 ? id/100 : 0;
            float w = Mathf.Max(3,W*(1 + .037f*lift) * flip), h = H*(1 + .037f*lift);
            if (ownShadow) Shadow(at,w,h,angle,lightLift.HasValue ? lightLift.Value*.32f : lift);
            Quad(2,at+new Vector2(.5f,.5f),w+1.8f,h+1.8f,new Color(.006f,.0045f,.0025f,.53f-.16f*lift),
                angle,7,3.5f);
            if (rank > 0)
            {
                _mat.SetTexture(Symbol,_suits[suit]);
                _mat.SetTexture(Index,_ranks[rank]);
                if (rank == 1 || rank > 10)
                {
                    _mat.SetTexture(Court,_courts[suit]);
                    _mat.SetVector(CourtFit,PrintFits[suit-1,rank == 1 ? 3 : 13-rank]);
                }
                else _mat.SetTexture(Ink,_pips[id]);
            }
            _mat.SetVector(Style,new Vector4(rank, suit == 2 || suit == 3 ? 1 : 0, Gloss, suit));
            _mat.SetVector(Motion,new Vector4(lightLift ?? lift,roll,pitch,0));
            _mat.SetVector(State,Effects ? state : Vector4.zero);
            Quad(1,at,w,h,Color.white,angle,4);
            if (state.x > 0 && Sheet == 0)
            {
                Vector2 badge = at + Rotate(new Vector2(w*.353f,-h*.39f),angle);
                AttributeSeal(badge,Attr.Poison,PoisonDye,angle);
            }
            if (Effects && (state.x > 0 || state.y > 0)) EdgeParticles(at,w,h,angle,state);
        }

        // Always restore the active target and colour space, including in the Game view.
        protected readonly struct Drawing : IDisposable
        {
            private readonly RenderTexture _old;
            private readonly bool _srgb;

            public Drawing(RenderTexture target)
            {
                _old = RenderTexture.active;
                _srgb = GL.sRGBWrite;
                GL.PushMatrix();
                RenderTexture.active = target;
                GL.sRGBWrite = target.sRGB;
                GL.Clear(false,true,Color.clear);
                GL.LoadPixelMatrix(0,Width,Height,0);
            }

            public void Dispose()
            {
                GL.PopMatrix();
                RenderTexture.active = _old;
                GL.sRGBWrite = _srgb;
            }
        }

        protected void Setup(float time)
        {
            _seconds = time;
            _mat.SetFloat(StudyTime,time);
            _mat.SetFloat(Wear,Patina);
            _mat.SetFloat(LightAngle,Sheet == 6 ? Rake : 0);
            _mat.SetFloat(GoldEdge,Gilding ? 1 : 0);
        }

        private static readonly int Court = Shader.PropertyToID("_Court");
        private static readonly int CourtFit = Shader.PropertyToID("_CourtFit");
        private readonly Texture2D[] _courts = new Texture2D[5];

        // Ink center within the square, then scale relative to the card width.
        // Match the printed heights without stretching faces or clipping the crown.
        // Rows follow Suits (spades, hearts, diamonds, clubs), columns K, Q, J, A.
        private static readonly Vector3[,] PrintFits =
        {
            { new(.500f,.498f,1.09f), new(.491f,.498f,1.10f), new(.504f,.492f,1.018f), new(.483f,.497f,.862f) },
            { new(.498f,.498f,1.09f), new(.498f,.498f,1.09f), new(.502f,.500f,1.015f), new(.477f,.541f,.841f) },
            { new(.493f,.490f,1.11f), new(.506f,.492f,1.10f), new(.496f,.486f,1.07f), new(.478f,.499f,.893f) },
            { new(.502f,.499f,1.09f), new(.501f,.498f,1.09f), new(.500f,.480f,1.045f), new(.469f,.494f,.857f) }
        };

        public bool Effects = true;
        protected float _seconds;
        private static readonly int State = Shader.PropertyToID("_State");
        private static readonly int StudyTime = Shader.PropertyToID("_StudyTime");
        protected static readonly Color PoisonDye = new(.028f,.145f,.021f);
        protected static Vector2 Rotate(Vector2 point, float angle)
        {
            float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
            return new Vector2(point.x*c-point.y*s,point.x*s+point.y*c);
        }

        // 用浮点纹理坐标携带颜色和图层，保留微弱光晕的精度和原来的透明叠画顺序。
        private static void ParticleQuad(int layer, Vector2 center, float w, float h, Color color, float angle=0)
        {
            GL.MultiTexCoord3(2,color.r,color.g,color.b);
            GL.MultiTexCoord2(3,color.a,layer);
            EmitQuad(center,w,h,angle,0);
        }

        // Phase offsets are deterministic, so testing at the same time reproduces a frame.
        // Emit directly in paper coordinates. Cards lower in a stack occlude these quads.
        private void EdgeParticles(Vector2 center, float w, float h, float angle, Vector4 state)
        {
            _mat.SetInt(Layer,16); // TableStudy 在这一批中从顶点读取图层 5、6、9。
            if (!_mat.SetPass(0)) return;
            GL.Begin(GL.QUADS);
            if (state.x > 0)
            {
                float lift = Mathf.Clamp01((state.x-.62f)/.38f);
                int count = lift > .15f ? 14 : 8;
                for (int i=0;i<count;i++)
                {
                    float seed = i*2.39996f;
                    float t = Mathf.Repeat(_seconds*(.29f+.06f*Mathf.Sin(seed))+i*.618034f,1);
                    float a = Mathf.Sin(t*Mathf.PI);
                    float direction = i%3 == 0 ? -1 : 1;
                    float offset = (.429f+.046f*Mathf.Cos(seed)+(.07f+.09f*lift)*t)*direction;
                    float height = (direction > 0 ? -.16f : .457f) + .115f*Mathf.Sin(seed) - t*(.26f+.06f*lift);
                    Vector2 pos = center + Rotate(new Vector2(w*offset,h*height),angle);
                    float size = (4.1f+2.38f*Mathf.Cos(1.74f*seed))*(.37f+.74f*a);
                    ParticleQuad(6,pos,size*4.6f,size*4.6f,new Color(.19f,.79f,.038f,.17f*a));
                    ParticleQuad(9,pos,size,size,new Color(1,1,1,.92f*a));
                }
            }
            if (state.y > 0)
            {
                // Lift small flecks from the scorched left edge, clear of the index and the next column.
                for (int i=0;i<8;i++)
                {
                    float seed = i*2.39996f;
                    float t = Mathf.Repeat(_seconds*(.56f+.082f*Mathf.Sin(seed))+i*.618034f,1);
                    float a = Mathf.Sin(t*Mathf.PI);
                    float sway = Mathf.Sin(seed+5.4f*t);
                    float x = -.5f*w + (i%3 == 0 ? 6 : 1) - (11+4*Mathf.Sin(seed))*t + 2*sway;
                    float y = h*(.46f-.055f*i) - (54+16*Mathf.Cos(seed))*t;
                    var pos = center + Rotate(new Vector2(x,y),angle);
                    float length = (2.7f+1.15f*Mathf.Cos(seed))*(.72f+.52f*a);
                    ParticleQuad(6,pos,14,16,new Color(1,.15f,.012f,.62f*a));
                    ParticleQuad(5,pos,1.55f,length,new Color(1,.65f-.4f*t,.055f,Mathf.Min(1,1.5f*a)),angle-.25f+.48f*sway);
                }
            }
            GL.End();
        }

        public float Patina = 1;
        public float Rake = -.43f;
        private static readonly int Wear = Shader.PropertyToID("_Patina");
        private static readonly int LightAngle = Shader.PropertyToID("_Rake");
    }
}
