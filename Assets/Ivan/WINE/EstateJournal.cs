using UnityEngine;
namespace SunpressWinery
{
    public sealed partial class Sunpress
    {
        Font estateFont,noteFont;
        Material noteInk;
        GUIStyle serif,hand,smallPrint,filmTitle;
        static readonly Color Parchment=new(.995f,.934f,.798f,.96f), Sepia=new(.224f,.133f,.09f), Burgundy=new(.42f,.115f,.16f);
        void PrepareJournal()
        {
            estateFont=Font.CreateDynamicFontFromOSFont(new[]{"Baskerville","Georgia","Times New Roman"},38);
            noteFont=Font.CreateDynamicFontFromOSFont(new[]{"Bradley Hand","Apple Chancery","Georgia"},25);
            if(noteFont)
            {
                noteInk=new Material(letteringShader){mainTexture=noteFont.material.mainTexture};
                Font.textureRebuilt+=UpdateNoteAtlas;
                foreach(var note in orderText)
                {
                    note.font=noteFont;note.characterSize=.0195f;
                    note.GetComponent<MeshRenderer>().sharedMaterial=noteInk;
                }
            }
            serif=Style(21,Sepia,TextAnchor.MiddleLeft,FontStyle.Bold);serif.font=estateFont;
            hand=Style(18,Burgundy,TextAnchor.MiddleLeft,FontStyle.Bold);hand.font=estateFont;
            smallPrint=Style(14,Sepia,TextAnchor.MiddleLeft,FontStyle.Normal);
            filmTitle=Style(40,Milk,TextAnchor.MiddleCenter,FontStyle.Bold);filmTitle.font=estateFont;
        }
        void UpdateNoteAtlas(Font font)
        {
            if(font==noteFont && noteInk)noteInk.mainTexture=font.material.mainTexture;
        }
        void Paper(Rect r)
        {
            Panel(new Rect(r.x+2,r.y+4,r.width,r.height),new Color(.14f,.08f,.04f,.31f));
            Panel(r,Parchment);
            Panel(new Rect(r.x,r.y,4,r.height),Burgundy);
            Panel(new Rect(r.x+10,r.y+5,r.width-20,1),new Color(.58f,.33f,.2f,.37f));
        }
        void Opening(float w,float h)
        {
            float t=(Time.time-startTime)/6.5f;
            Panel(new Rect(0,0,w,h*.09f),Ink);Panel(new Rect(0,h*.79f,w,h*.21f),Ink);
            GUI.Label(new Rect(0,h*.795f,w,52),t<.48f?"Sunpress Vineyard":"The Grand Wine Festival",filmTitle);
            GUI.Label(new Rect(0,h*.795f+53,w,30),t<.48f?"You inherited the family vineyard. Then a letter arrived.":"Deliver 1,000 bottles. Local orders will pay for better tools.",center);
            GUI.Label(new Rect(w-143,9,130,27),"Tab   Skip",center);
        }
        int NextTrade
        {
            get
            {
                for(int tier=0;tier<4;tier++)
                    for(int i=0;i<4;i++)
                    {
                        int trade=i==0?1:i==1?0:i;
                        if(Level(trade)==tier)return trade;
                    }
                return -1;
            }
        }
        void Portrait(float x,float y,int i)
        {
            Color skin=new[]{new Color(.98f,.7f,.49f),new Color(.69f,.39f,.26f),new Color(.87f,.52f,.34f),new Color(.99f,.77f,.54f),new Color(.83f,.53f,.36f)}[i];
            Color coat=new[]{Burgundy,Ink,new Color(.43f,.27f,.47f),new Color(.18f,.42f,.55f),new Color(.53f,.32f,.16f)}[i];
            Color hair=i==4?Milk:i==3?new Color(.81f,.46f,.15f):Sepia;
            void Pixel(int a,int b,int w,int h,Color c)=>Panel(new Rect(x+a*3,y+b*3,w*3,h*3),c);
            Pixel(0,0,16,16,coat);Pixel(2,2,12,12,hair);Pixel(4,4,9,9,skin);Pixel(6,12,5,2,skin);
            Pixel(5,6,1,2,Sepia);Pixel(10,6,1,2,Sepia);Pixel(7,10,3,1,Burgundy);
            Pixel(4,8,2,1,new Color(.91f,.41f,.29f));Pixel(11,8,2,1,new Color(.91f,.41f,.29f));
            if(i==1 || i==4){Pixel(5,9,7,1,hair);Pixel(4,10,2,1,hair);Pixel(11,10,2,1,hair);}
            if(i==0 || i==4){Pixel(1,3,14,1,Gold);Pixel(4,1,8,2,i==0?Gold:Milk);}
            if(i==2){Pixel(3,5,11,1,Sepia);Pixel(4,6,3,2,Ink);Pixel(9,6,3,2,Ink);}
            if(i==3){Pixel(1,1,4,4,Milk);Pixel(2,2,2,2,Burgundy);}
            Pixel(3,14,10,1,Milk);Pixel(7,14,2,2,Gold);
        }
        void Journal(float w,float h)
        {
            Paper(new Rect(17,17,293,85));
            GUI.Label(new Rect(32,23,270,27),"Grand Wine Festival",serif);
            GUI.Label(new Rect(33,50,268,22),delivered[Festival].ToString("N0")+" / 1,000     ·     "+(run.ended?"Free play":order==Festival?"Selected   ·   G  Switch":"G  Select festival"),smallPrint);
            Panel(new Rect(33,78,259,7),new Color(.73f,.59f,.42f));
            Panel(new Rect(33,78,259*delivered[Festival]/1000f,7),Burgundy);
            if(order>=0 && order<Festival)
            {
                Paper(new Rect(17,109,270,66));Portrait(30,119,order);
                GUI.Label(new Rect(88,116,190,27),Clients[order],hand);
                GUI.Label(new Rect(88,144,195,23),delivered[order]+" / "+Quantities[order]+" bottles     +$"+Rewards[order],smallPrint);
            }
            int next=NextTrade;
            if(next>=0 && action!=Action.Buy && !driving)
            {
                int lv=Level(next);
                string benefit=next switch{0=>CarrierSizes[lv+1].ToString("N0")+" grapes per trip",1=>"Up to "+PickPower[lv+1].ToString("N0")+" per pick",2=>lv==0?"80 grapes per step":PressRate(lv+1).ToString("N0")+" grapes/sec",_=>FillRates[lv+1]};
                Paper(new Rect(w-291,h-91,271,70));
                GUI.Label(new Rect(w-278,h-83,252,25),Upgrades[next,lv],hand);
                GUI.Label(new Rect(w-278,h-56,252,21),"$"+Prices[next,lv]+"   ·   "+benefit,smallPrint);
            }
            if(heldCase && heldCase.count==6 && tower.Count<3)
                GUI.Label(new Rect(26,185,267,28),"T   Lift another nearby crate",headline);
            if(showing)
            {
                float width=Mathf.Min(334,w*.40f);
                float left=w-width-20+Mathf.Pow(1-Mathf.Clamp01(beatTime*5),2)*width;
                var r=new Rect(left,71,width,width*.5625f);
                Paper(new Rect(left-5,64,width+10,r.height+85));
                GUI.DrawTexture(r,inset);
                if(beat.kind==Moment.Request)Portrait(left+6,r.y+6,beat.index);
                GUI.Label(new Rect(left+9,r.yMax+3,width-15,28),beat.title,serif);
                GUI.Label(new Rect(left+9,r.yMax+32,width-12,31),beat.detail,smallPrint);
                Panel(new Rect(r.xMax-80,r.y+5,75,22),Ink);
                GUI.Label(new Rect(r.xMax-80,r.y+5,75,22),"Tab  Skip",caption);
            }
        }
        void Welcome(float h)
        {
            Paper(new Rect(22,h-182,445,159));
            GUI.Label(new Rect(40,h-170,407,31),"Grand Wine Festival   ·   1,000 bottles",serif);
            GUI.Label(new Rect(40,h-134,402,22),"WASD  Walk     Shift  Run     Space  Jump in the vat",smallPrint);
            GUI.Label(new Rect(40,h-111,402,22),"Click or E  Interact     Right click  Toss grape",smallPrint);
            GUI.Label(new Rect(40,h-88,402,22),"Q  Drop    F  Throw    R  Tip    G  Contract    Esc  Pause",smallPrint);
            GUI.Label(new Rect(40,h-60,403,28),run.seconds>0?"Resume   ·   "+Clock(run.seconds)+"   ·   "+NextGoal:"Click to play   ·   Autosave on",hand);
        }
    }
}
