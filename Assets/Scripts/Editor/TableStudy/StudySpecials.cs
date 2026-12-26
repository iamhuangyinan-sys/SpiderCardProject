using UnityEngine;
using System.Collections.Generic;
using static SpiderCard.Editor.Study.StudyDeal;
using Attr = E_CardAttributeEnum;
using OnPlace = E_PlaceSkillEnum;
using OnFlip = E_FlipSkillEnum;

namespace SpiderCard.Editor.Study
{
    internal sealed partial class StudyPainter
    {
        internal bool Aligned;
        private static readonly int[] Spade = { 2 };
        private static readonly int[] Both = { 0,2 };
        private static readonly int[] All = { 0,1,2,3 };
        private static readonly int[] Covers = { 113,210,101,411,212 };
        private static readonly int[] NoSuit = { };
        private static readonly int[] Wild = { CardRankConst.Wild };

        // Static and resolved random examples, plus one dense layout stress test.
        private static readonly CardDef[] Plates =
        {
            CardDef.Create(Spade,new[]{5,6,7}),
            CardDef.Create(Both,new[]{1}),
            CardDef.Create(Both,new[]{5,7}),
            CardDef.Create(All,new[]{CardRankConst.Ignore}),
            CardDef.Create(All,new[]{1,2,3,4,5}, attributes:new[]{Attr.Poison}, flipSkill:OnFlip.AddDrag),
            CardDef.Create(NoSuit,Wild,OnPlace.Copy),
            CardDef.Create(NoSuit,Wild,OnPlace.Recycle),
            CardDef.Create(NoSuit,Wild,OnPlace.SuperRecycle),
            CardDef.Create(new[]{0},new[]{12},attributes:new[]{Attr.Destroy},flipSkill:OnFlip.ForceDeal),
            CardDef.Create(new[]{3},new[]{13},attributes:new[]{Attr.Container,Attr.Sunk})
        };
        private void Special(int n, Vector2 at)
        {
            var def = Plates[n];
            // Switch only the displayed primary combination. The underlying sets stay intact.
            var suits = Aligned ? CardDisplayHelper.PromoteSuit(def.suits,Spade) : def.suits;
            var ranks = Aligned ? CardDisplayHelper.PromoteRank(def.ranks,n == 4 ? 6 : 8) : def.ranks;
            DrawSpecial(def,suits,ranks,def.attributes,at);
        }

        private void SpecialSheet()
        {
            Quad(0,new Vector2(Width,Height)*.5f,Width,Height,Color.white);
            // 900 x 506.25 drawing coordinates. Each physical card remains 140 x 190.
            GL.LoadPixelMatrix(0,900,506.25f,0);
            for(int i=0; i<5; i++)
            {
                float x = 110+170*i;
                if(Sheet == 1)
                {
                    Special(i,new Vector2(x,140));
                    Special(i+5,new Vector2(x,366));
                }
                else
                {
                    Card(0,new Vector2(x,147));
                    Special(i,new Vector2(x,182));
                    Special(i+5,new Vector2(x,247));
                    Card(Covers[i],new Vector2(x,312));
                }
            }
        }
    }
}
