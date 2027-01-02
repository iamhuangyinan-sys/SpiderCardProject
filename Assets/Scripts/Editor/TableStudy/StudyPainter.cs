using UnityEngine;
using UnityEditor;
using static SpiderCard.Editor.Study.StudyDeal;
namespace SpiderCard.Editor.Study
{
    internal sealed partial class StudyPainter : SpiderCard.Table.TablePainter
    {
        private readonly Texture2D _map, _coins, _deck, _menu, _level;
        internal StudyPainter()
        {
            // 编辑器样板直接按牌号绘制，不经过实战的绑定流程。
            for (int suit = 1; suit <= 4; suit++)
                for (int rank = 2; rank <= 10; rank++)
                    LoadPips(suit,rank);
            const string icons = "Assets/ArtRes/Icon/";
            Texture2D IconAsset(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(icons+name+".png");
            _map = IconAsset("MapIcon");
            _coins = IconAsset("CoinItem");
            _deck = IconAsset("BuildIcon");
            _menu = IconAsset("MenuIcon");
            _level = IconAsset("LevelIcon");
        }

        private void Bar(float x, float y, float w, float h, float a, float angle=0)
        {
            Color tint = Brass;
            tint.a = a;
            Quad(5,new Vector2(x,y),w,h,tint,angle);
        }
        private void Header()
        {
            Icon(_level,117,80,27,Brass);
            Icon(_ranks[4],153,80,28,Ivory);
            Bar(189,80,1,24,.47f);
            Icon(_coins,231,80,34,Brass);
            Icon(_ranks[8],263,80,27,Ivory);
            Icon(_ranks[6],280,80,27,Ivory);
            Icon(_suits[1],375,80,20,Ivory);
            Icon(_suits[2],404,80,20,new Color(.99f,.23f,.14f));
            Icon(_suits[3],433,80,20,new Color(.99f,.23f,.14f));
            Icon(_suits[4],462,80,20,Ivory);
            for (int i = -1; i <= 1; i += 2)
            {
                Bar(720+i*141,80,140,1,.58f);
                Bar(720+i*68,80,7,7,.87f,Mathf.PI/4);
            }
            Icon(_ranks[2],687,80,36,Ivory);
            Bar(720,80,1.7f,26,.95f,.38f);
            Icon(_ranks[8],753,80,36,Ivory);
            Icon(_deck,1171,80,32,Ivory);
            Icon(_map,1244,80,32,Ivory);
            Icon(_menu,1317,80,36,Ivory);
            Bar(720,119,1250,1,.29f);
            Bar(235,451,1,602,.37f);
        }
        private void Board(StudyDeal deal, float time)
        {
            Quad(0,new Vector2(Width,Height)*.5f,Width,Height,Color.white);
            Header();
            Vector2 half = new(0,H*.5f);
            int highlight = deal.Highlight;
            for (int col = 0; col < SlotCount; col++)
            {
                var pile = deal.Slots[col];
                if (pile.Count == 0)
                {
                    Color tint = Brass;
                    tint.a = .52f;
                    Quad(3,First(col)+half,W,H,tint,0,4);
                    if (col >= Columns)
                    {
                        tint.a = .30f;
                        Icon(_deck,First(col).x, First(col).y+half.y,36,tint);
                    }
                }
                for (int row = 0; row < pile.Count; ++row)
                {
                    int id = pile[row];
                    Vector2 at = deal.Position(col,row)+half;
                    bool last = row == pile.Count - 1;
                    bool flip = last && col == deal.Flipping;
                    float t = flip ? Mathf.SmoothStep(0,1,deal.Flip) : 1;
                    float facing = Mathf.Max(.015f,Mathf.Abs(Mathf.Cos(t*Mathf.PI)));
                    float arc = flip ? Mathf.Sin(t*Mathf.PI) : 0;
                    float hover = col == deal.Hot && row >= deal.HotRow ? deal.Hover : 0;
                    float settle = col == deal.Impact ? deal.Landing : 0;
                    at.y += 1.65f*Mathf.Sin((1-settle)*9)*settle*settle - 4*hover - 9*arc;
                    if (col == deal.Blocked)
                        at.x += Mathf.Sin(deal.Recoil*10)*deal.Recoil*3.6f;
                    Card(flip && t < .5f ? 0 : id,at,arc*.46f+hover*.13f,arc-.09f*hover,
                        0,0,facing,state: EffectOf(id,hover*.25f));
                }
                if (col == highlight)
                {
                    Vector2 pos = deal.Position(col,pile.Count,deal.Held.Count) + half;
                    Quad(3,pos,W+6,H+6,Brass,0,4);
                    Bar(pos.x,pos.y+H*.5f+12,32,2,.89f);
                }
            }
            for (int i = 4; i >= 0; --i) Card(0,new Vector2(143+i*.6f,664+i*2.3f));

            if (Dust)
            {
                for (int i = 0; i < 26; ++i)
                {
                    float phase = time*(.51f+.06f*(i%5))+i*7.1f;
                    float x = 58+(i*131)%834 + 18*Mathf.Sin(phase*.39f);
                    float y = 50+(i*227)%696 + 19*Mathf.Cos(phase*.29f);
                    var tint = Brass;
                    tint.a = .085f+.079f*Mathf.Sin(phase);
                    float size = 4+i%6;
                    Quad(6,new Vector2(x,y),size,size,tint);
                }
            }
            if (deal.ForbiddenPocket >= 0) Denied(First(deal.ForbiddenPocket)+half);
            if (deal.Source >= 0) Hand(deal);
            if (Dust && deal.Landing > 0)
            {
                Vector2 origin = deal.Position(deal.Impact,deal.Slots[deal.Impact].Count-1) + new Vector2(0,H);
                float t = 1 - deal.Landing;
                for (int i = -3; i <= 3; ++i)
                {
                    if (i == 0) continue;
                    var pos = origin + new Vector2(Mathf.Sign(i)*(64+t*(23+Mathf.Sin(i*7.4f)*19)),
                        -(58+Mathf.Cos(i*2.72f+.42f)*43)*t + 55*t*t - 2);
                    var c = Brass;
                    c.a = .49f * deal.Landing;
                    float size = 6+2*Mathf.Sin(i*4.8f);
                    Quad(6,pos,size,size,c);
                }
            }
        }

        private void Hand(StudyDeal deal)
        {
            float z = deal.Lift, angle = -.068f * deal.Roll * z;
            float s = Mathf.Sin(angle), c = Mathf.Cos(angle);
            Vector2 x = new(c,s), y = new(-s,c);
            // Preserve the original grab point under tilt and scale, including long runs.
            float scale = 1 + .037f*z;
            Vector2 first = deal.Anchor + deal.Grab - scale*(x*deal.Grab.x + y*(deal.Grab.y-H*.5f));
            float stride = deal.Stride * scale;
            float span = (deal.Held.Count-1)*stride;
            Shadow(first+y*(span*.5f),W*scale,H*scale+span,angle,z);
            for (int i = 0; i < deal.Held.Count; ++i)
                Card(deal.Held[i],first + y*(i*stride),z,deal.Roll,deal.Pitch,angle,1,false,EffectOf(deal.Held[i],z));
        }

        internal void Render(RenderTexture target, StudyDeal deal, float time)
        {
            using var drawing = new Drawing(target);
            Setup(time);
            if (Sheet == 0) Board(deal,time);
            else if (Sheet == 3) PoisonComparison();
            else if (Sheet == 4) GildingComparison();
            else if (Sheet == 5) CourtSheet();
            else if (Sheet == 6) FinishSheet();
            else SpecialSheet();
        }
    }
}
