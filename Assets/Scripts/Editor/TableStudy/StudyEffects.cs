using UnityEngine;
using static SpiderCard.Editor.Study.StudyDeal;

namespace SpiderCard.Editor.Study
{
    internal sealed partial class StudyPainter
    {
        private static Vector4 EffectOf(int id, float lift) => id == PoisonedQueen
            ? new Vector4(.62f + .38f*lift,0,0,0) : Vector4.zero;

        private void Denied(Vector2 center)
        {
            var red = new Color(.87f,.055f,.017f,.92f);
            Quad(3,center,W+6,H+6,red,0,4);
            var mark = center + new Vector2(-96,0);
            _mat.SetFloat(Die,-1);
            Quad(7,mark,43,43,new Color(.35f,.009f,.006f),0,2);
            Quad(5,mark,24,3.4f,Ivory,.7854f);
            Quad(5,mark,24,3.4f,Ivory,-.7854f);
        }

        private void FinishSheet()
        {
            Quad(0,new Vector2(Width,Height)*.5f,Width,Height,Color.white);
            GL.LoadPixelMatrix(0,512,288,0);
            Special(4,new Vector2(92,144));
            Special(7,new Vector2(256,144));
            Special(8,new Vector2(420,144));
        }

        private void GildingComparison()
        {
            Quad(0,new Vector2(Width,Height)*.5f,Width,Height,Color.white);
            GL.LoadPixelMatrix(0,528,297,0);
            Card(105,new Vector2(99,148.5f));
            Card(203,new Vector2(264,148.5f));
            Card(210,new Vector2(429,148.5f));
        }

        private void PoisonComparison()
        {
            Quad(0,new Vector2(Width,Height)*.5f,Width,Height,Color.white);
            GL.LoadPixelMatrix(0,560,315,0);
            Card(PoisonedQueen,new Vector2(101,157));
            for (int i=1;i<=2;i++)
            {
                float z = i-1;
                float angle = -.045f*z;
                var center = new Vector2(101+i*179,157-8*z);
                Card(PoisonedQueen,center,z,.18f*z,.04f*z,angle,state:EffectOf(PoisonedQueen,z));
                AttributeSeal(center+Rotate(new Vector2(50,-74)*(1+.037f*z),angle),E_CardAttributeEnum.Poison,PoisonDye,angle);
            }
        }
    }
}
