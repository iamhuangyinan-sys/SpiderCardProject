using System.Collections.Generic;
using UnityEngine;
using Attr = E_CardAttributeEnum;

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
        // 牌面印刷用线性墨色，悬停图标使用同一墨色的 sRGB 值。
        internal static Color SuitInk(int suit) => CardSuitConst.IsStandard(suit) ? Pigments[suit] : Bronze;

        private static readonly Color Teal = new(.004f,.091f,.101f);
        private static readonly Color GoldLine = new(.45f,.258f,.07f,.76f);
        protected static readonly int Die = Shader.PropertyToID("_Die");
        private readonly CardPrintCatalog _prints = CardResManager.Instance.PrintCatalog;

        protected void AttributeSeal(Vector2 center, Attr attribute, Color dye, float angle=0)
        {
            if (_prints.Attribute(attribute) is int stamp) Seal(center,0,dye,stamp,angle);
        }

        private void Seal(Vector2 center, int type, Color dye, int stamp, float angle=0)
        {
            _mat.SetFloat(Die,stamp);
            float width = CardHeaderLayout.SealWidth;
            Quad(7,center,width,type > 0 ? CardHeaderLayout.RibbonHeight : width,dye,angle,5,type);
        }
        private void Printed(Texture2D texture, float x, float y, float size, Color color, float angle=0)
        {
            _mat.SetTexture(Ink,texture);
            Quad(10,new Vector2(x,y),size,size,color,angle);
        }
        private readonly Texture2D _randomRank = Load(Prints+"Rank/random");
        private readonly Texture2D _transformGlyph = Load(Prints+"Rank/T");
        private readonly Texture2D _randomSuit = Load(Prints+"Suit/random");
        private readonly Texture2D _deskTokens = Load(Root+"DeskTokens");

        // 主点数、副点数和倒角共用印模。每次画蜘蛛或箭头都要重新选模，避免沿用上一枚印记。
        private void PrintRank(int value, float x, float y, float size, Color ink, float angle=0)
        {
            if (value is CardRankConst.Wild or CardRankConst.Ignore)
            {
                _mat.SetFloat(Die,value == CardRankConst.Wild ? _prints.WildStamp : _prints.SpiderStamp);
                Quad(8,new Vector2(x,y),size,size,ink,angle);
                return;
            }

            var texture = value switch
            {
                CardHelper.RandomValue => _randomRank,
                CardRankConst.Transform => _transformGlyph,
                _ => _ranks[value]
            };
            if (value == CardRankConst.Transform) size *= CardFaceHelper.TransformHatScale;
            Printed(texture,x,y,size,ink,angle);
        }

        private Texture2D SuitGlyph(int value) => value switch
        {
            CardHelper.RandomValue => _randomSuit,
            CardSuitConst.Transform => _transformGlyph,
            _ => _suits[SuitToPrint[value]]
        };

        protected void DrawSpecial(CardDef def, IReadOnlyList<int> suits, IReadOnlyList<int> ranks,
            List<Attr> attributes, Vector2 at, float lightLift=0)
        {
            // 空列表也是有效明牌。索引 0 用于无点数的印记，不能充当点数或花色。
            int rank = ranks.Count > 0 ? ranks[0] : 0, suit = suits.Count > 0 ? suits[0] : -1;
            bool wild = rank == CardRankConst.Wild;
            bool suitedRank = rank > 0 && suit >= 0;
            var place = _prints.Place(def.placeSkill);
            var flip = _prints.Flip(def.flipSkill);
            int plate = suitedRank ? 1 : rank == CardRankConst.Ignore ? _prints.SpiderPlate :
                place.Plate ?? flip.Plate ?? -1;
            Color ink = SuitInk(suit);
            _mat.SetVector(Layout,new Vector4(plate,ink.r,ink.g,ink.b));
            var state = new Vector4(
                attributes.Contains(Attr.Poison) ? .62f+.38f*lightLift : 0,
                attributes.Contains(Attr.Destroy) ? 1 : 0,
                attributes.Contains(Attr.Container) ? 1 : 0,
                attributes.Contains(Attr.Sunk) ? 1 : 0);
            Card(suitedRank ? SuitToPrint[suit]*100+rank : 101,at,state:state,lightLift:lightLift);
            _mat.SetVector(Layout,Vector4.zero);

            float x = at.x - W*.5f, y = at.y - H*.5f;
            // 点数和花色各占一行。叠放只改变遮挡，始终沿用完整牌面的主副值和印章位置。
            bool stamped = wild || rank == CardRankConst.Ignore;
            Color rankInk = wild ? Bronze : ink;
            var (ribbons, stamps, enhanced) = _prints.Header(def,attributes,filterHidden:false);
            var header = new CardHeaderLayout(ranks.Count,suits.Count,ribbons,stamps,enhanced);
            float rowY = y+CardHeaderLayout.RankY;
            float leftScale = header.LeftScale;
            float mainX = x+19*leftScale;
            float rankSize = stamped ? 23 : (rank == 0 ? 21 : 30)*leftScale;
            PrintRank(rank,mainX,rowY,rankSize,rankInk);

            for (int i=1; i<ranks.Count; i++)
            {
                float extraX = x+(43+(i-1)*18)*leftScale;
                PrintRank(ranks[i],extraX,rowY,18*leftScale,
                    ranks[i] == CardRankConst.Wild ? Bronze : ink);
                if (i>1)
                    Quad(5,new Vector2(extraX-9*leftScale,rowY),1.55f,1.55f,GoldLine,.7854f);
            }
            float suitY = y+CardHeaderLayout.SuitY;
            if (suits.Count > 0)
            {
                Printed(SuitGlyph(suit),mainX,suitY,20*leftScale,ink);
                for (int i=1; i<suits.Count; i++)
                {
                    float extraX = x+(43+(i-1)*19)*leftScale;
                    var dye = SuitInk(suits[i]);
                    Printed(SuitGlyph(suits[i]),extraX,suitY,15*leftScale,dye);
                }
            }
            else Quad(5,new Vector2(mainX,y+43),12,1.8f,Bronze);
            if (ranks.Count > 1 || suits.Count > 1)
                Quad(5,new Vector2(x+32*leftScale,y+32),.85f,39,GoldLine);

            if (!wild || suits.Count > 0)
            {
                PrintRank(rank,x+123,y+173,stamped ? 22 : rank == 0 ? 17 : 24,rankInk,Mathf.PI);
                if (suits.Count > 0) Printed(SuitGlyph(suit),x+123,y+152,15,ink,Mathf.PI);
                else Quad(5,new Vector2(x+123,y+152),10,1.65f,Bronze);
            }

            Vector2 Badge(int index) =>
                new(x+120-27*(index/header.BadgeRows),y+header.BadgeY(index,index<ribbons));
            int slot = 0;
            if (place.Stamp is int skill)
            {
                var pos = Badge(slot++);
                if (enhanced) Seal(pos+new Vector2(0,4),1,Bronze,skill);
                Seal(pos,1,enhanced ? Pigments[0] : Bronze,skill);
            }
            if (flip.Stamp is int flipStamp)
                Seal(Badge(slot++),2,Teal,flipStamp);
            foreach (Attr attr in attributes)
            {
                if (_prints.Attribute(attr) is not int stamp) continue;
                Color color = attr switch
                {
                    Attr.Poison => PoisonDye,
                    Attr.Container => new Color(.007f,.149f,.082f),
                    Attr.Sunk => new Color(.02f,.039f,.10f),
                    Attr.Destroy => new Color(.39f,.016f,.011f),
                    _ => Bronze
                };
                Seal(Badge(slot++),0,color,stamp);
            }
        }

        internal const float Extent = 1.30f;
        // 印刷坐标向下，牌面材质的 UV 向上。两层共用圆心和金边半径。
        internal static readonly Vector2 PileEyeCenter = new(44,-68);
        internal const float PileEyeRadius = 30.5f;

        internal static bool CanPrint(CardDef def, IReadOnlyList<int> suits, IReadOnlyList<int> ranks)
        {
            if (!def.IsValid || ranks == null || suits == null) return false;
            for (int i=0; i<suits.Count; i++)
                if (suits[i] is not (CardHelper.RandomValue or CardSuitConst.Transform) &&
                    (suits[i] < 0 || suits[i] >= SuitToPrint.Length)) return false;
            for (int i=0; i<ranks.Count; i++)
                if (ranks[i] is not (>= 1 and <= 13 or CardHelper.RandomValue or
                    CardRankConst.Wild or CardRankConst.Ignore or CardRankConst.Transform)) return false;
            return true;
        }

        internal void DrawStock(RenderTexture target, Vector2 viewport, int count, float lift, float eyeLight)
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
            // 与牌背共用印刷层，圆钮外沿留出悬停柔光和落影的空间。
            _mat.SetTexture(Ink,_deskTokens);
            Quad(13,at+PileEyeCenter,94,96,Color.white,blur:eyeLight);
            Quad(12,at+new Vector2(0,58),88,37,Color.white);
        }

        internal void DrawSlot(RenderTexture target,bool pocket)
        {
            using var drawing = new Drawing(target);
            GL.LoadPixelMatrix(-W*Extent/2,W*Extent/2,H*Extent/2,-H*Extent/2);
            Quad(11,Vector2.zero,W,H,Color.white,blur:pocket ? 1 : 0);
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

        internal void DrawLive(RenderTexture target, Vector2 viewport, CardDef def, IReadOnlyList<int> suits,
            IReadOnlyList<int> ranks, List<Attr> attributes, float lift)
        {
            using var drawing = new Drawing(target);
            Setup(Time.unscaledTime);
            var at = new Vector2(viewport.x*Width,(1-viewport.y)*Height);
            GL.LoadPixelMatrix(at.x-W*Extent/2,at.x+W*Extent/2,at.y+H*Extent/2,at.y-H*Extent/2);
            if (!def.IsValid) Card(0,at,lightLift:lift);
            else if (ranks.Count == 1 && suits.Count == 1 && ranks[0] > 0 && suits[0] >= 0 &&
                     !def.HasSkill && def.flipSkill == E_FlipSkillEnum.None && attributes.Count == 0)
                Card(SuitToPrint[suits[0]]*100+ranks[0],at,lightLift:lift);
            else DrawSpecial(def,suits,ranks,attributes,at,lift);
        }
    }
}
