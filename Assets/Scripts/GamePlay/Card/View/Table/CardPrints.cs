using System.Collections.Generic;
using UnityEngine;
using Attr = E_CardAttributeEnum;
using OnPlace = E_PlaceSkillEnum;
using OnFlip = E_FlipSkillEnum;

namespace SpiderCard.Table
{
    public partial class TablePainter
    {
        public int Sheet;
        private static readonly int Layout = Shader.PropertyToID("_Layout");
        // The deal's short suit codes predate this sheet. These map actual CardDef suits.
        private static readonly int[] SuitToPrint = { 2, 3, 1, 4 };
        private static readonly Color[] Pigments =
        {
            new(.50f,.013f,.026f), new(.46f,.059f,.014f),
            new(.009f,.013f,.017f), new(.008f,.038f,.115f)
        };
        private static readonly Color Bronze = new(.245f,.069f,.017f);
        private static readonly Color Teal = new(.004f,.091f,.101f);
        private static readonly Color GoldLine = new(.45f,.258f,.07f,.76f);
        protected static readonly int Die = Shader.PropertyToID("_Die");
        // Row-major order in Stamps.png. Corner marks share the same relief as the rank.
        protected enum Stamp { Copy, Recycle, SuperRecycle, AddDrag, Deal, Poison, Destroy, Container, Sunk, Spider, Wild }

        protected void Seal(Vector2 center, int type, Color dye, Stamp stamp, float angle=0, float scale=1)
        {
            _mat.SetFloat(Die,(int)stamp);
            float width = CardHeaderLayout.SealWidth;
            Quad(7,center,width*scale,(type > 0 ? CardHeaderLayout.RibbonHeight : width)*scale,dye,angle,5,type);
        }
        private void Printed(Texture2D texture, float x, float y, float size, Color color, float angle=0)
        {
            _mat.SetTexture(Ink,texture);
            Quad(10,new Vector2(x,y),size,size,color,angle);
        }
        private readonly Texture2D _randomRank = Load(Prints+"Rank/random");
        private readonly Texture2D _randomSuit = Load(Prints+"Suit/random");

        private Texture2D RankGlyph(int value) =>
            value == CardHelper.RandomValue ? _randomRank : value >= 0 ? _ranks[value] : null;
        private Texture2D SuitGlyph(int value) =>
            value == CardHelper.RandomValue ? _randomSuit : _suits[SuitToPrint[value]];

        protected void DrawSpecial(CardDef def, IReadOnlyList<int> suits, IReadOnlyList<int> ranks,
            List<Attr> attributes, Vector2 at, float lightLift=0, float exposed=190)
        {
            // 空列表也是有效明牌。索引 0 用于无点数的印记，不能充当点数或花色。
            int rank = ranks.Count > 0 ? ranks[0] : 0, suit = suits.Count > 0 ? suits[0] : -1;
            bool wild = rank == CardRankConst.Wild;
            bool suitedRank = rank > 0 && suit >= 0;
            int plate = suitedRank ? 1 : rank == CardRankConst.Ignore ? 2 : def.placeSkill switch
            {
                OnPlace.Copy => 3,
                OnPlace.Recycle => 4,
                OnPlace.SuperRecycle => 5,
                _ => -1  // 无对应主图，只压浅色水印。
            };
            Color ink = wild || suit < 0 ? Bronze : Pigments[suit];
            Stamp? skill = def.placeSkill switch
            {
                OnPlace.Copy => Stamp.Copy,
                OnPlace.Recycle => Stamp.Recycle,
                OnPlace.SuperRecycle => Stamp.SuperRecycle,
                _ => null
            };
            _mat.SetVector(Layout,new Vector4(plate,ink.r,ink.g,ink.b));
            var state = new Vector4(
                attributes.Contains(Attr.Poison) ? .62f+.38f*lightLift : 0,
                attributes.Contains(Attr.Destroy) ? 1 : 0,
                attributes.Contains(Attr.Container) ? 1 : 0,
                attributes.Contains(Attr.Sunk) ? 1 : 0);
            Card(suitedRank ? SuitToPrint[suit]*100+rank : 101,at,state:state,lightLift:lightLift);
            _mat.SetVector(Layout,Vector4.zero);

            float x = at.x - W*.5f, y = at.y - H*.5f;
            // Two independent lists, never paired into a single sequence of suit/rank tuples.
            Texture2D mark = RankGlyph(rank);
            int ribbons = (skill.HasValue ? 1 : 0) + (def.flipSkill != OnFlip.None ? 1 : 0);
            bool enhanced = def.placeSkill == OnPlace.SuperRecycle;
            var header = new CardHeaderLayout(ranks.Count,suits.Count,ribbons,attributes.Count,enhanced);
            bool line = header.SingleLine(exposed);
            float scale = Mathf.Min(1,exposed/header.Height);
            float middle = y+exposed*.5f;
            float glyph = line ? Mathf.Min(1,exposed/34) : scale;
            float rowY = line ? middle : y+CardHeaderLayout.RankY*scale;
            float leftScale = header.LeftScale;
            float rankX = x+(line ? 20 : 19*leftScale);
            if (mark == null)
            {
                _mat.SetFloat(Die,(int)(wild ? Stamp.Wild : Stamp.Spider));
                Quad(8,new Vector2(rankX,rowY),23*glyph,23*glyph,ink);
            }
            else Printed(mark,rankX,rowY,(rank == 0 ? 21*leftScale : line ? 28 : 30*leftScale)*glyph,ink);

            // The card's two independent lists keep their display order in both layouts.
            for (int i=1; i<ranks.Count; i++)
            {
                float extraX = line ? 42.5f+(i-1)*17 : (43+(i-1)*18)*leftScale;
                Printed(RankGlyph(ranks[i]),x+extraX,rowY,(line ? 17 : 18*leftScale)*glyph,ink);
                if (!line && i>1)
                    Quad(5,new Vector2(x+extraX-9*leftScale,rowY),1.55f*glyph,1.55f*glyph,GoldLine,.7854f);
            }
            float suitX = line ? x+51+17*Mathf.Max(0,ranks.Count-1) : x+19*leftScale;
            float suitY = line ? middle : y+CardHeaderLayout.SuitY*scale;
            if (suits.Count > 0)
            {
                Printed(SuitGlyph(suit),suitX,suitY,(line ? 18 : 20*leftScale)*glyph,ink);
                for (int i=1; i<suits.Count; i++)
                {
                    float extraX = line ? suitX+17+(i-1)*15 : x+(43+(i-1)*19)*leftScale;
                    var dye = suits[i] == CardHelper.RandomValue ? Bronze : Pigments[suits[i]];
                    Printed(SuitGlyph(suits[i]),extraX,suitY,(line ? 15 : 15*leftScale)*glyph,dye);
                }
            }
            else Quad(5,new Vector2(suitX,line ? middle : y+43*scale),12*glyph,1.8f*glyph,Bronze);
            if (line) Quad(5,new Vector2(suitX-13,middle),1,16*glyph,GoldLine);
            else if (ranks.Count > 1 || suits.Count > 1)
                Quad(5,new Vector2(x+32*leftScale,y+32*scale),.85f,39*scale,GoldLine);

            if (!wild)
            {
                if (mark == null) Quad(8,new Vector2(x+123,y+173),22,22,ink,Mathf.PI);
                else Printed(mark,x+123,y+173,rank == 0 ? 17 : 24,ink,Mathf.PI);
                if (suits.Count > 0) Printed(SuitGlyph(suit),x+123,y+152,15,ink,Mathf.PI);
                else Quad(5,new Vector2(x+123,y+152),10,1.65f,Bronze);
            }

            // Fold badges into the same strip as the indices when there is enough width.
            float sealScale = line ? Mathf.Min(.82f,exposed/(enhanced ? 42 : 38)) : scale;
            Vector2 Badge(int index)
            {
                if (line) return new Vector2(x+123-23*index,middle-(enhanced && index==0 ? 2*sealScale : 0));
                return new Vector2(x+120-27*(index/header.BadgeRows),y+header.BadgeY(index,index<ribbons)*scale);
            }
            int slot = 0;
            if (skill.HasValue)
            {
                var pos = Badge(slot++);
                if (enhanced) Seal(pos+new Vector2(0,4*sealScale),1,Bronze,skill.Value,scale:sealScale);
                Seal(pos,1,enhanced ? Pigments[0] : Bronze,skill.Value,scale:sealScale);
            }
            if (def.flipSkill != OnFlip.None)
                Seal(Badge(slot++),2,Teal,def.flipSkill==OnFlip.AddDrag ? Stamp.AddDrag : Stamp.Deal,scale:sealScale);
            foreach (Attr attr in attributes)
            {
                (Stamp key, Color color) = attr switch
                {
                    Attr.Poison => (Stamp.Poison,PoisonDye),
                    Attr.Container => (Stamp.Container,new Color(.007f,.149f,.082f)),
                    Attr.Sunk => (Stamp.Sunk,new Color(.02f,.039f,.10f)),
                    _ => (Stamp.Destroy,new Color(.39f,.016f,.011f))
                };
                Seal(Badge(slot++),0,color,key,scale:sealScale);
            }
        }

        internal const float Extent = 1.30f;

        internal static bool CanPrint(CardDef def, IReadOnlyList<int> suits, IReadOnlyList<int> ranks)
        {
            if (!def.IsValid || ranks == null || suits == null) return false;
            for (int i=0; i<suits.Count; i++)
                if (suits[i] != CardHelper.RandomValue && (suits[i] < 0 || suits[i] >= SuitToPrint.Length)) return false;
            if (ranks.Count == 1 && ranks[0] == CardRankConst.Wild) return suits.Count == 0;
            if (ranks.Count == 1 && ranks[0] == CardRankConst.Ignore) return true;
            for (int i=0; i<ranks.Count; i++)
                if (ranks[i] != CardHelper.RandomValue && (ranks[i] < 1 || ranks[i] > 13)) return false;
            return true;
        }

        internal void DrawStock(RenderTexture target, Vector2 viewport, int count, float lift)
        {
            using var drawing = new Drawing(target);
            Setup(Time.unscaledTime);
            var at = new Vector2(viewport.x*Width,(1-viewport.y)*Height);
            GL.LoadPixelMatrix(at.x-W*Extent/2,at.x+W*Extent/2,at.y+H*Extent/2,at.y-H*Extent/2);
            if (count == 0) Quad(11,at,W,H,Color.white,blur:2);
            else
            {
                // A stack of alternating light and dark cut edges. The top card keeps its true size.
                int slices = Mathf.Min(11,Mathf.CeilToInt(Mathf.Sqrt(count)*1.52f));
                Shadow(at+Vector2.up*3,W,H,0,.21f+lift*.24f);
                for (int i=slices;i>0;i--)
                    Quad(14,at+new Vector2(.19f*i,i*.96f),W,H,Color.white,blur:(i%2==0 ? .9f : .12f));
                Card(0,at,ownShadow:false,lightLift:lift);
            }
            Quad(12,at+new Vector2(0,58),88,37,Color.white);
        }

        internal void DrawSlot(RenderTexture target,bool pocket)
        {
            using var drawing = new Drawing(target);
            GL.LoadPixelMatrix(-W*Extent/2,W*Extent/2,H*Extent/2,-H*Extent/2);
            Quad(11,Vector2.zero,W,H,Color.white,blur:pocket ? 1 : 0);
        }

        internal void DrawInfo(RenderTexture target)
        {
            using var drawing = new Drawing(target);
            GL.LoadPixelMatrix(-24,24,24,-24);
            Quad(13,Vector2.zero,48,48,Color.white);
        }

        internal void DrawFelt(RenderTexture target,float divider)
        {
            using var drawing = new Drawing(target);
            Quad(0,new Vector2(Width,Height)*.5f,Width,Height,Color.white);
            if (divider <= 0) return;
            float x=divider*Width;
            Quad(5,new Vector2(x+.52f,453),2.6f,637,new Color(0,.003f,.001f,.67f));
            Quad(15,new Vector2(x,453),1.57f,637,Color.white);
            foreach (int y in new[]{131,775})
            {
                Quad(15,new Vector2(x,y),6.3f,6.3f,Color.white,Mathf.PI*.25f);
                Quad(5,new Vector2(x,y),2.25f,2.25f,new Color(.012f,.026f,.018f),Mathf.PI*.25f);
            }
        }

        // 叠牌只改变可见区域。长列放不下两行时，仅调整左上角标，保留原画、纸纹和倒置角标。
        private static readonly CardHeaderLayout PlainHeader = new(1,1,0,0,false);
        // 着色器按缩放、点数 Y、花色 X、花色 Y 依次读取，坐标相对于整张牌。
        private static Vector4 PlainCornerFit(float exposed, int rank)
        {
            if (exposed >= PlainHeader.Height) return default;
            if (PlainHeader.SingleLine(exposed))
            {
                float y = Mathf.Min(15.5f,exposed*.5f)/H;
                return new Vector4(Mathf.Min(.9f,exposed/34),y,(rank == 10 ? 46 : 40.5f)/W,y);
            }
            float scale = exposed/PlainHeader.Height;
            return new Vector4(scale,.106f*scale,.14f,.249f*scale);
        }

        internal void DrawLive(RenderTexture target, Vector2 viewport, CardDef def, IReadOnlyList<int> suits,
            IReadOnlyList<int> ranks, List<Attr> attributes, float lift, float exposed)
        {
            using var drawing = new Drawing(target);
            Setup(Time.unscaledTime);
            var at = new Vector2(viewport.x*Width,(1-viewport.y)*Height);
            GL.LoadPixelMatrix(at.x-W*Extent/2,at.x+W*Extent/2,at.y+H*Extent/2,at.y-H*Extent/2);
            if (!def.IsValid) Card(0,at,lightLift:lift);
            else if (ranks.Count == 1 && suits.Count == 1 && ranks[0] > 0 && suits[0] >= 0 &&
                     !def.HasSkill && def.flipSkill == E_FlipSkillEnum.None && attributes.Count == 0)
                Card(SuitToPrint[suits[0]]*100+ranks[0],at,lightLift:lift,cornerFit:PlainCornerFit(exposed,ranks[0]));
            else DrawSpecial(def,suits,ranks,attributes,at,lift,exposed);
        }
    }
}
