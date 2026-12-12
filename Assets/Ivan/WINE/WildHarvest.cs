using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using static SunpressWinery.CellarShapes;

namespace SunpressWinery
{
    public sealed partial class Sunpress
    {
        const string Spark="FD645A";
        const int Domino=1,Magnet=2,Spring=4;
        int gifts;
        bool Gift(int id)=>(gifts&id)!=0;
        int GiftCount=>(Gift(Domino)?1:0)+(Gift(Magnet)?1:0)+(Gift(Spring)?1:0);
        bool CanChoose=>fulfilled>GiftCount && gifts!=7;
        bool choosing;
        float giftUntil;
        readonly string[] giftNames={"Wild vines","Lodestone","Spring boots"};
        readonly string[] giftEffects={"Any bunch can chain","Pull spills & reach farther","Bounce for a mega stomp"};

        void OfferGift()
        {
            if(!CanChoose)return;
            choosing=true;giftUntil=Time.time+14;Chime(3);
        }
        void SelectGift(int id)
        {
            if(!CanChoose || Gift(id))return;
            gifts|=id;choosing=false;
            Chime(4);Burst(eye.transform.position+eye.transform.forward*1.35f,Brass,15,.55f);
            Notify(giftNames[id==Domino?0:id==Magnet?1:2]+" unlocked");
            SaveRun();
        }
        void GiftInput(Keyboard keys)
        {
            if(!CanChoose || inside || driving || action==Action.Buy)return;
            if(keys.hKey.wasPressedThisFrame){if(choosing)choosing=false;else OfferGift();}
            if(!choosing)return;
            if(Time.time>giftUntil){choosing=false;return;}
            if(keys.digit1Key.wasPressedThisFrame)SelectGift(Domino);
            else if(keys.digit2Key.wasPressedThisFrame)SelectGift(Magnet);
            else if(keys.digit3Key.wasPressedThisFrame)SelectGift(Spring);
        }
        void GiftCard(float width,float height)
        {
            if(!CanChoose || inside || driving || action==Action.Buy)return;
            if(!choosing)
            {
                Panel(new Rect(17,220,192,29),Ink);
                GUI.Label(new Rect(28,220,174,29),"H    Choose a family gift",caption);return;
            }
            float x=width*.5f-333,y=height-205;
            Paper(new Rect(x,y,666,103));
            GUI.Label(new Rect(x+18,y+6,630,28),"A gift from home    ·    Choose one",serif);
            for(int i=0;i<3;i++)
            {
                bool got=Gift(1<<i);
                float left=x+15+i*215;
                Panel(new Rect(left,y+40,207,48),got?new Color(.44f,.45f,.37f):Burgundy);
                GUI.Label(new Rect(left,y+41,207,22),(i+1)+"    "+giftNames[i],center);
                GUI.Label(new Rect(left+9,y+62,197,24),got?"Already yours":giftEffects[i],caption);
            }
        }

        // All links draw from the live field. A full basket leaves the other bunches intact.
        int TakeFruit(int index,int limit)
        {
            var b=berries[index];
            int taken=Mathf.Min(limit,b.stock);
            if(taken<=0)return 0;
            b.stock-=taken;
            float scale=b.stock==0?0:Mathf.Lerp(.70f,1,(float)b.stock/b.mature);
            fruitBatches[b.batch].matrices[b.slot]=b.Matrix*Matrix4x4.Scale(Vector3.one*scale);
            if(b.stock==0)
            {
                if(b.shade==3 && vintage && pickLevel>0)SunGrape(b.pos);
                b.respawn=Time.time+65;ripening.Add(index);
            }
            return taken;
        }
        bool SparkReady=>run.harvested>=100;
        int chainLinks,chainAmount;
        float chainUntil;
        bool cascading;
        IEnumerator Cascade(Vector3 origin)
        {
            cascading=true;chainLinks=chainAmount=0;
            int links=Gift(Domino)?9:4;
            int power=Mathf.Max(6,PickPower[pickLevel]);
            for(int step=0;step<links;step++)
            {
                yield return new WaitForSeconds(.115f-step*.005f);
                if(!playing || !basketHeld || inside || climbing || HandlingFreight || carrying || cargoCount>=Capacity)break;
                float closest=Gift(Domino)?17:10;
                int first=-1;
                for(int i=0;i<berries.Count;i+=6)
                {
                    float d=(berries[i].pos-origin).sqrMagnitude;
                    if(d>=closest || (berries[i].pos-body.position).sqrMagnitude>100)continue;
                    for(int j=i;j<i+6;j++)if(berries[j].stock>0){first=i;closest=d;break;}
                }
                if(first<0)break;
                int got=0,limit=Mathf.Min(power,Capacity-cargoCount);
                for(int j=first;j<first+6 && got<limit;j++)got+=TakeFruit(j,limit-got);
                if(got==0)break;
                Vector3 p=berries[first].pos;
                origin=p;chainLinks++;chainAmount+=got;chainUntil=Time.time+.95f;
                cargoCount+=got;run.harvested+=got;SyncGrapes();
                FlyGrapes(p,basket,CargoSpot(Visible(cargoCount,Capacity)-1),got);
                Sound(0,.68f,1.08f+step*.11f);Burst(p,step%2==0?Spark:Brass,7,.68f);
                FloatNumber(p,"+"+got.ToString("N0"),Gold);
                if(cargoCount==Capacity){Chime(0);Notify("Full basket!");break;}
            }
            cascading=false;
        }
        void DrawChain(float w,float h)
        {
            if(Time.time>=chainUntil)return;
            float x=w*.5f-109,y=h*.5f-134-(1-Mathf.Clamp01((chainUntil-Time.time)*3))*12;
            Panel(new Rect(x,y,218,36),Burgundy);
            GUI.Label(new Rect(x,y,218,36),"Cascade  ×"+chainLinks+"     +"+chainAmount.ToString("N0"),center);
            Panel(new Rect(x,y+33,218*Mathf.Clamp01((chainUntil-Time.time)/.95f),3),Gold);
        }
        void PullSpills(float dt)
        {
            if(!Gift(Magnet) || !basketHeld || carrying || HandlingFreight || inside || cargoCount>=Capacity)return;
            for(int i=floorItems.Count-1;i>=0 && cargoCount<Capacity;i--)
            {
                var item=floorItems[i];
                if(item.kind!=PropKind.Grape || Time.time<item.attractAfter)continue;
                var pos=item.transform.position;
                if((pos-body.position).sqrMagnitude>12 || OverVat(pos))continue;
                var delta=basket.position-pos;
                if(delta.sqrMagnitude<.55f || (pos-body.position).sqrMagnitude<.95f)
                {
                    aimedItem=item;RecoverItem();continue;
                }
                item.mass.linearVelocity=Vector3.MoveTowards(item.mass.linearVelocity,delta.normalized*7,dt*40);
            }
        }
    }
}
