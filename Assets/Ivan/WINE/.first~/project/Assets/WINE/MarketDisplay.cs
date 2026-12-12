using System.Collections;
using UnityEngine;
using static SunpressWinery.CellarShapes;

namespace SunpressWinery
{
    public sealed partial class Sunpress
    {
        const string Brass="F7B637", Pine="194A41", Honey="FFE6A2", Red="D75538";
        readonly Transform[] samples=new Transform[4];
        readonly MeshRenderer[] priceTags=new MeshRenderer[4], rims=new MeshRenderer[4];
        readonly MeshRenderer[,] steps=new MeshRenderer[4,4];
        readonly int[] displayed={-1,-1,-1,-1};
        Transform saleArrow;
        Vector3 SalePad=>counter+V(0,.12f,.25f);
        static readonly string[] Categories={"CARRY","PICK","CRUSH","FILL"};
        static readonly string[] FillRates={"1 bottle","6 / 5 s","6 / 3 s","60 / 23 s","60 / 10 s"};

        Transform Disc(Transform parent,Vector3 at,float diameter,float height,string paint)
            =>g.Part(parent,"Turned detail",g.Drum,at,V(diameter,height,diameter),paint);
        void Rod(Transform parent,Vector3 a,Vector3 b,float width,string paint)
        {
            var bar=Board(parent,"Detail",(a+b)*.5f,V(width,(b-a).magnitude,width),paint);
            bar.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
        }
        void Arrow(Transform parent,Vector3 at,float length,string paint)
        {
            var tip=at+Vector3.left*length*.5f;
            Rod(parent,tip,at+Vector3.right*length*.5f,length*.15f,paint);
            foreach(int s in new[]{-1,1})Rod(parent,tip,tip+V(.34f,s*.31f,0)*length,length*.15f,paint);
        }
        void CoinPile(Transform parent,Vector3 at)
        {
            for(int i=0;i<5;i++)Disc(parent,at+Vector3.up*i*.05f,.24f,.048f,i%2==0?Brass:Honey);
            Disc(parent,at+V(.115f,.095f,.128f),.245f,.043f,Brass).localRotation=R(83,0,0);
        }
        void DisplayBottle(Transform parent,Vector3 pos,float scale)
        {
            var t=g.Part(parent,"Vintage",packedGlass,pos,Vector3.one*scale,"66264B");
            Disc(t,V(0,.17f,0),.18f,.15f,Cream);
            Disc(t,V(0,.438f,0),.081f,.094f,Red);
            Disc(t,V(0,.17f,.092f),.068f,.011f,Red).localRotation=R(90,0,0);
        }

        void Market()
        {
            packedGlass=g.Lathe("Cellar bottle",10,new[]{0f,.024f,.28f,.33f,.36f,.46f,.48f},new[]{.075f,.086f,.086f,.066f,.032f,.032f,.04f});
            Box(counter,V(5.82f,.15f,1.26f),Oak);
            Box(counter+V(0,-.52f,0),V(5.68f,.94f,1.10f),Pine);
            g.Solid(counter+V(0,-.47f,0),V(5.82f,1,1.26f));
            for(int i=0;i<19;i++)
            {
                string color=i%2==0?"CF5B39":Cream;
                g.Stamp(g.Box,counter+V((i-9)*.32f,2.07f,0),V(.32f,.11f,1.92f),color,R(9,0,0));
                Box(counter+V((i-9)*.32f,1.81f,.94f),V(.32f,.25f,.065f),color);
                g.Stamp(g.Drum,counter+V((i-9)*.32f,1.69f,.94f),V(.32f,.065f,.24f),color,R(90,0,0));
            }
            foreach(int side in new[]{-1,1})
            {
                Post(counter+V(side*2.83f,-1,-.40f),3.12f,.15f,Timber);
                Box(counter+V(side*1.72f,.68f,-.48f),V(2.26f,1.32f,.11f),Pine);
                Box(counter+V(side*1.72f,1.37f,-.47f),V(2.28f,.065f,.18f),Oak);
            }
            // The centre bay shows the transaction in the same direction as the customer's view.
            Box(counter+V(0,.80f,-.46f),V(1.24f,1.57f,.16f),Brass);
            Box(counter+V(0,.80f,-.36f),V(1.15f,1.48f,.05f),"74353C");
            var sign=g.Group(transform,"Bottle for coins",counter+V(0,1.07f,-.21f));
            DisplayBottle(sign,V(.36f,-.235f,0),1);
            Arrow(sign,V(.08f,0,0),.29f,Cream);
            CoinPile(sign,V(-.36f,-.14f,0));
            g.Sign("$",sign.position+V(-.245f,-.045f,.166f),.19f,180,new Color(.07f,.022f,.005f));
            Disc(transform,SalePad,.70f,.084f,Brass);
            Disc(transform,SalePad+Vector3.up*.04f,.59f,.025f,Pine);
            saleArrow=g.Group(transform,"Place bottle here",counter+V(0,.61f,.22f));
            Arrow(saleArrow,Vector3.zero,.27f,Honey);saleArrow.localRotation=R(0,0,90);
            Box(counter+V(0,-.27f,.59f),V(1.11f,.57f,.12f),Brass);
            g.Sign("SELL",counter+V(0,-.145f,.66f),.23f,180,new Color(.05f,.018f,.012f));
            saleTag=g.Sign("+$"+Price,counter+V(0,-.385f,.66f),.34f,180,new Color(.05f,.018f,.012f));
            for(int i=0;i<4;i++)
            {
                float x=(i<2?2-i:1-i)*1.13f;
                toolsAt[i]=counter+V(x,.42f,.08f);
                g.Sign(Categories[i],counter+V(x,1.13f,-.41f),.229f,180,Color.white);
                Disc(transform,counter+V(x,.117f,.08f),.90f,.084f,Timber);
                rims[i]=Disc(transform,counter+V(x,.164f,.08f),.88f,.038f,Straw).GetComponent<MeshRenderer>();
                Disc(transform,counter+V(x,.19f,.08f),.82f,.022f,Pine);
                priceTags[i]=Board(transform,"Price tag",counter+V(x,-.203f,.59f),V(.94f,.38f,.12f),Iron).GetComponent<MeshRenderer>();
                shopLabels[i]=g.Sign("",counter+V(x,-.2f,.66f),.305f,180,Color.white);
                for(int j=0;j<4;j++)
                    steps[i,j]=Board(transform,"Upgrade step",counter+V(x+.30f-j*.20f,-.49f,.565f),V(.164f,.059f,.035f),Iron).GetComponent<MeshRenderer>();
            }
        }

        void RefreshMarket()
        {
            for(int i=0;i<4;i++)
            {
                int lv=Level(i);
                bool max=lv==4, available=!max && cash>=Prices[i,lv];
                priceTags[i].sharedMaterial=g.Paint(max?Pine:available?"29875C":"414F52");
                shopLabels[i].text=max?"MAX":"$"+Prices[i,lv];
                for(int j=0;j<4;j++)steps[i,j].sharedMaterial=g.Paint(j<lv?Brass:"73817A");
                if(displayed[i]==lv)continue;
                displayed[i]=lv;
                if(samples[i])Destroy(samples[i].gameObject);
                var t=g.Group(transform,Categories[i],toolsAt[i]-Vector3.up*.21f);
                samples[i]=t;
                int tier=Mathf.Min(lv,3);
                switch(i)
                {
                    case 0:HaulModel(t,tier);break;
                    case 1:PickModel(t,tier);break;
                    case 2:PressModel(t,tier);break;
                    case 3:FillModel(t,tier);break;
                }
            }
        }
        void HaulModel(Transform t,int tier)
        {
            if(tier==0)
            {
                for(int i=0;i<6;i++)Disc(t,V(0,.032f+i*.049f,0),.46f+i*.023f,.05f,i%2==0?Oak:Straw);
                for(int i=0;i<=12;i++)
                {
                    float a=i*Mathf.PI/12;
                    if(i>0)Rod(t,V(.28f*Mathf.Cos(a),.28f+.30f*Mathf.Sin(a),0),V(.28f*Mathf.Cos(a-.262f),.28f+.30f*Mathf.Sin(a-.262f),0),.035f,Straw);
                    g.Part(t,"Grapes",g.Fruit,V(.21f*Mathf.Cos(a*2),.333f,.19f*Mathf.Sin(a*2)),Vector3.one*.124f,i%2==0?Plum:"994982");
                }
                return;
            }
            Board(t,"Bed",V(0,.2f,0),V(.72f,.078f,.39f),Oak);
            for(int side=-1;side<=1;side+=2)
            {
                if(tier==1)Rod(t,V(-.24f,.17f,side*.13f),V(.46f,.28f,side*.13f),.045f,Timber);
                if(tier==2)Board(t,"Crates",V(side*.17f,.36f,0),V(.31f,.24f,.35f),Straw);
                if(tier!=1 || side<0)
                {
                    Disc(t,V(side*.24f,.113f,.15f),.21f,.09f,Iron).localRotation=R(90,0,0);
                    Disc(t,V(side*.24f,.113f,.20f),.086f,.02f,Straw).localRotation=R(90,0,0);
                }
            }
            if(tier==1)Board(t,"Barrow",V(-.07f,.32f,0),V(.50f,.20f,.38f),Green);
            if(tier==2)Rod(t,V(.34f,.18f,0),V(.41f,.59f,0),.06f,Iron);
            if(tier==3)
            {
                Board(t,"Cab",V(-.23f,.40f,0),V(.29f,.38f,.39f),Red);
                Board(t,"Window",V(-.23f,.48f,.2f),V(.21f,.12f,.022f),"BCE2DE");
                Board(t,"Cargo",V(.16f,.34f,0),V(.40f,.23f,.36f),Straw);
            }
        }
        void PickModel(Transform t,int tier)
        {
            if(tier==0)
            {
                foreach(int s in new[]{-1,1})
                {
                    Rod(t,V(s*.15f,.03f,0),V(0,.30f,0),.084f,Red);
                    Rod(t,V(0,.30f,0),V(-s*.10f,.62f,0),.053f,"DBE7D7");
                }
                Disc(t,V(0,.30f,.045f),.106f,.05f,Brass).localRotation=R(90,0,0);
            }
            else
            {
                Board(t,"Picking head",V(0,.23f,0),V(.47f,.23f,.31f),tier==1?Green:Red);
                for(int i=-3;i<=3;i++)Rod(t,V(i*.089f,.32f,0),V(i*.106f,.53f,.05f),.033f,Honey);
                for(int s=-1;s<=1;s+=2)
                {
                    if(tier>=2)Disc(t,V(s*.13f,.24f,.17f),.19f,.09f,Brass).localRotation=R(90,0,0);
                    if(tier==3)Disc(t,V(s*.23f,.105f,.09f),.19f,.20f,Iron).localRotation=R(90,0,0);
                }
            }
            for(int i=0;i<6;i++)g.Part(t,"Grape",g.Fruit,V(.25f+(i%3-1)*.07f,.13f+.085f*(i/3),.19f),Vector3.one*.105f,"A95397");
        }
        void PressModel(Transform t,int tier)
        {
            Disc(t,V(0,.195f,0),.53f,.37f,tier>=2?"92AAA3":Oak);
            foreach(float y in new[]{.08f,.32f})Disc(t,V(0,y,0),.55f,.041f,Iron);
            Disc(t,V(0,.389f,0),.48f,.021f,Must);
            Board(t,"Spout",V(0,.19f,.31f),V(.09f,.09f,.16f),Brass);
            if(tier==0)
            {
                g.Part(t,"Boot",g.Fruit,V(.04f,.455f,0),V(.34f,.15f,.17f),Timber);
                Disc(t,V(-.06f,.53f,0),.15f,.19f,Timber);
                return;
            }
            foreach(int s in new[]{-1,1})Board(t,"Frame",V(s*.31f,.32f,0),V(.06f,.64f,.08f),Red);
            Board(t,"Beam",V(0,.64f,0),V(.72f,.068f,.11f),Red);
            Disc(t,V(0,.53f,0),.11f,.20f,Iron);
            Disc(t,V(0,.44f,0),.40f,.047f,Brass);
            if(tier==3)Disc(t,V(.20f,.60f,.10f),.18f,.14f,Brass).localRotation=R(90,0,0);
        }
        void FillModel(Transform t,int tier)
        {
            float height=.64f;
            Board(t,"Manifold",V(0,height,0),V(.74f,.068f,.15f),Brass);
            for(int i=-1;i<=1;i++)
            {
                Disc(t,V(i*.219f,height-.078f,0),.049f,.12f,Iron);
                DisplayBottle(t,V(i*.219f,.052f,.01f),1);
            }
            Board(t,"Belt",V(0,.036f,0),V(.75f,.07f,.30f),Iron);
            if(tier>=1)for(int j=0;j<6;j++)Disc(t,V(j*.12f-.30f,.055f,.16f),.075f,.045f,Straw).localRotation=R(90,0,0);
            if(tier>=2)Board(t,"Pallet",V(0,.16f,.144f),V(.73f,.12f,.06f),Oak);
            if(tier==3)Arrow(t,V(0,.16f,.19f),.30f,Cream);
        }
        bool FocusMarket()
        {
            var ray=new Ray(eye.transform.position,eye.transform.forward);
            float nearest=3.55f;
            for(int i=0;i<4;i++)
            {
                var area=new Bounds(toolsAt[i]+V(0,-.055f,.03f),V(1.05f,1.66f,1.12f));
                if(area.IntersectRay(ray,out float distance) && distance<nearest)
                {shop=i;nearest=distance;}
            }
            var saleArea=new Bounds(counter+V(0,.52f,.1f),V(1.18f,2.1f,1.12f));
            if(saleArea.IntersectRay(ray,out float saleDistance) && saleDistance<nearest)
            {
                shop=-1;
                if(carrying){action=Action.Sell;prompt="Sell";}
                return true;
            }
            if(shop<0)return false;
            action=Action.Buy;prompt=Offer(shop);return true;
        }

        bool AtStall => (body.position-counter).sqrMagnitude<23 && Facing(counter,5.1f,.42f);
        void AnimateMarket()
        {
            bool browsing=AtStall;
            if(carrying)
            {
                Vector3 targetPos=browsing?V(.34f,-.51f,.54f):V(.29f,-.32f,.54f);
                heldBottle.localPosition=Vector3.Lerp(heldBottle.localPosition,targetPos,1-Mathf.Exp(-Time.deltaTime*12));
            }
            saleArrow.gameObject.SetActive(carrying);
            saleArrow.localPosition=SalePad+Vector3.up*(.42f+.048f*Mathf.Sin(Time.time*5));
            for(int i=0;i<4;i++)
            {
                bool focused=playing && action==Action.Buy && shop==i;
                int lv=Level(i);
                bool affordable=lv<4 && cash>=Prices[i,lv];
                rims[i].sharedMaterial=g.Paint(focused?Honey:affordable?Brass:Timber);
                var model=samples[i];
                float lift=focused?.085f:affordable?.025f+.02f*Mathf.Sin(Time.time*3):0;
                model.localPosition=Vector3.Lerp(model.localPosition,toolsAt[i]+Vector3.up*(lift-.21f),1-Mathf.Exp(-Time.deltaTime*14));
                model.localRotation=R(0,focused?Mathf.Sin(Time.time*2)*16:0,0);
            }
        }
        IEnumerator CoinReward(Vector3 at)
        {
            var payout=g.Group(transform,"Payout",at);
            CoinPile(payout,Vector3.zero);
            for(float t=0;t<1;t+=Time.deltaTime*1.35f)
            {
                payout.position=Vector3.Lerp(at,eye.transform.TransformPoint(V(.32f,.21f,.54f)),t*t)+Vector3.up*(.36f*Mathf.Sin(Mathf.PI*t));
                payout.localScale=Vector3.one*(1-t*t);
                yield return null;
            }
            Destroy(payout.gameObject);
        }
        void BuildDispatchMark()
        {
            var icon=g.Group(transform,"Case delivery",dispatch+V(0,2.25f,-1.82f));
            Board(icon,"Delivery crest",Vector3.zero,V(1.58f,.81f,.1f),Pine);
            for(int i=-1;i<=1;i++)DisplayBottle(icon,V(.39f+i*.17f,-.21f,.15f),.92f);
            for(int i=0;i<2;i++)Board(icon,"Crate slat",V(.39f,-.17f+i*.12f,.25f),V(.60f,.083f,.04f),Straw);
            Arrow(icon,V(-.06f,0,.13f),.25f,Cream);
            CoinPile(icon,V(-.55f,-.13f,.13f));
            foreach(int side in new[]{-1,1})
            {
                Board(transform,"Dispatch post",dispatch+V(side*1.21f,.75f,-1.87f),V(.11f,1.5f,.12f),Timber);
                for(int i=0;i<3;i++)
                    Rod(transform,dispatch+V(side*.48f,.057f,.78f-i*.52f),dispatch+V(0,.057f,.49f-i*.52f),.073f,Honey);
            }
        }
        void DrawOffer(float w,float h)
        {
            int lv=Level(shop);
            if(lv>=4)return;
            int price=Prices[shop,lv];
            string cost=cash>=price?"E   Buy":"$"+(price-cash)+" short";
            float labelWidth=caption.CalcSize(new GUIContent(prompt)).x;
            float keyWidth=center.CalcSize(new GUIContent(cost)).x+28;
            float width=labelWidth+keyWidth+38;
            float x=(w-width)*.5f,y=h-80;
            Panel(new Rect(x,y,width,44),Ink);
            GUI.Label(new Rect(x+15,y,labelWidth+5,44),prompt,caption);
            Rect button=new Rect(x+width-keyWidth-5,y+5,keyWidth,34);
            Panel(button,cash>=price?new Color(.035f,.25f,.13f):new Color(.36f,.25f,.2f));
            GUI.Label(button,cost,center);
        }
        void DrawDestination(Vector3 pos,float scale,float w,float h,string label)
        {
            Vector3 diff=pos-body.position;
            if(Vector3.ProjectOnPlane(diff,Vector3.up).sqrMagnitude<6.25f && Vector3.Dot(body.forward,diff)>0)return;
            Vector3 screen=eye.WorldToScreenPoint(pos+Vector3.up*1.9f);
            float x=screen.x/scale,y=h-screen.y/scale;
            if(screen.z<0)x=Vector3.Dot(body.right,diff)<0?0:w;
            if(x<70)label="‹  "+label;
            if(x>w-70)label+="  ›";
            float width=center.CalcSize(new GUIContent(label)).x+24;
            x=Mathf.Clamp(x,width/2+12,w-width/2-12);
            y=screen.z<0?h*.5f:Mathf.Clamp(y,82,h-80);
            Rect tag=new Rect(x-width/2,y,width,30);
            Panel(tag,Ink);
            GUI.Label(tag,label,center);
            Panel(new Rect(tag.x,tag.yMax,width,2),Gold);
        }
    }
}
