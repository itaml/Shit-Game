using UnityEngine;
using static SunpressWinery.CellarShapes;

namespace SunpressWinery
{
    public sealed partial class Sunpress
    {
        // Space-filling spiral layers share the same mesh as the field.
        // Count stays bounded even when a press holds hundreds of thousands of berries.
        const int MoundLimit=480;
        readonly Matrix4x4[][] mound={new Matrix4x4[MoundLimit/3],new Matrix4x4[MoundLimit/3],new Matrix4x4[MoundLimit/3]};
        readonly Vector3[] offsets=new Vector3[MoundLimit];
        Vector3 moundHit,pourOrigin;
        float hitAt=-10,pourAt=-10,hitStrength;
        int arriving;
        void MakeMound()
        {
            for(int i=0;i<MoundLimit;i++)
            {
                int layer=i/96;
                float angle=i*2.399963f,radius=.94f*Mathf.Sqrt((i%96+.5f)/96)*(1-layer*.059f);
                offsets[i]=V(radius*Mathf.Cos(angle),layer*.147f+.04f*Mathf.Sin(7.5f*i),radius*Mathf.Sin(angle));
            }
        }
        void PulsePile(Vector3 hit,int force)
        {
            hitAt=Time.time;moundHit=hit-vat;hitStrength=.066f*force;
        }
        float PileHeight=>.59f*Mathf.Clamp01((float)(rawCount-(kingInVat?kingStock:0))/VatCapacity);
        int MoundCount(int amount)=>Mathf.Clamp(Mathf.CeilToInt((float)amount/VatCapacity*MoundLimit),0,Mathf.Min(amount,MoundLimit));
        void PourPile(int count)
        {
            pourOrigin=basket.position;pourAt=Time.time;arriving=MoundCount(rawCount)-MoundCount(rawCount-count);
        }
        void DrawMound()
        {
            int amount=kingInVat?Mathf.Max(0,rawCount-kingStock):rawCount;
            int samples=MoundCount(amount);
            if(samples<=0)return;
            float age=Time.time-hitAt,pouringFor=Time.time-pourAt;
            float ground=juiceSurface+.085f;
            for(int i=0;i<samples;i++)
            {
                Vector3 p=offsets[i];
                float ripple=0;
                p.x*=VatScale;p.z*=VatScale;
                if(age<1.1f)
                {
                    float d=Vector2.Distance(new Vector2(moundHit.x,moundHit.z),new Vector2(p.x,p.z));
                    float t=Mathf.Clamp01((age-d*.102f)*2.1f);
                    ripple=hitStrength*Mathf.Sin(t*Mathf.PI)*(1-.32f*d);
                    Vector3 away=V(p.x-moundHit.x,0,p.z-moundHit.z);
                    float kickOut=ripple*Mathf.Max(0,1.1f-d)*.75f;
                    p=Vector3.ClampMagnitude(new Vector3(p.x,0,p.z)+away.normalized*kickOut,.95f*VatScale)+Vector3.up*p.y;
                    ripple*=Mathf.SmoothStep(-.43f,.75f,Mathf.Min(1,d*1.65f));
                }
                p.y=ground+p.y*(1-.18f*juice/VatCapacity)+ripple;
                Vector3 world=vat+p;
                float size=(.19f+.017f*Mathf.Sin(i*2.7f))*VatScale;
                if(pouringFor<.8f && i>=samples-arriving)
                {
                    float t=Mathf.Clamp01((pouringFor-(i%23)*.012f)*2.05f);
                    world=Vector3.Lerp(pourOrigin,world,t)+Vector3.up*(1.12f*Mathf.Sin(t*Mathf.PI));
                    size*=Mathf.Clamp01(t*6);
                }
                mound[i%3][i/3]=Matrix4x4.TRS(world,Quaternion.identity,V(size,size*(1+ripple),size));
            }
            for(int i=0;i<3;i++)
            {
                int number=(samples+2-i)/3;if(number==0)continue;
                Graphics.RenderMeshInstanced(new RenderParams(g.Paint(skins[i])){shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off},g.Fruit,0,mound[i],number);
            }
        }
    }
}
