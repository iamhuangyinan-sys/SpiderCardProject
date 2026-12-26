using UnityEngine;
using static SpiderCard.Editor.Study.StudyDeal;

namespace SpiderCard.Editor.Study
{
    internal sealed partial class StudyPainter
    {
        private static readonly int[] CourtRanks = { 1, 11, 12, 13 };
        internal int CourtFilter;

        private void CourtSheet()
        {
            Quad(0,new Vector2(Width,Height)*.5f,Width,Height,Color.white);
            if (CourtFilter > 0)
            {
                GL.LoadPixelMatrix(0,704,396,0);
                for (int i=0; i<4; ++i)
                {
                    int suit = CourtFilter <= 4 ? i+1 : CourtFilter-4;
                    int rank = CourtFilter <= 4 ? CourtRanks[CourtFilter-1] : CourtRanks[i];
                    Card(suit*100+rank,new Vector2(103+166*i,198));
                }
                return;
            }
            for (int suit=1; suit<=4; ++suit)
            {
                float x = suit%2 == 1 ? 380 : 1060;
                float y = suit < 3 ? 253 : 588;
                Icon(_suits[suit],x,y-131,23,Brass);
                for (int side=-1; side<=1; side+=2)
                {
                    Bar(x+side*108,y-130.5f,148,1,.54f);
                    Bar(x+side*25,y-131,5,5,.92f,Mathf.PI*.25f);
                }
                for (int i=0; i<4; ++i)
                    Card(suit*100+CourtRanks[i],new Vector2(x+(i-1.5f)*161,y));
            }
        }
    }
}
