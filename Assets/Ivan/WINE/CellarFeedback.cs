using UnityEngine;
using static SunpressWinery.CellarShapes;

namespace SunpressWinery
{
    public sealed partial class Sunpress
    {
        readonly AudioSource[] voices=new AudioSource[12];
        int voice;
        AudioClip[] clips;
        void MakeSounds()
        {
            for(int i=0;i<voices.Length;i++) {voices[i]=gameObject.AddComponent<AudioSource>();voices[i].playOnAwake=false;}
            var rng=new System.Random(442);
            float[] lengths={.13f,.19f,.32f,.22f,.65f,.43f,.58f,.39f,.55f};
            string[] names={"Skin pop","Wood knock","Grape squish","Glass chink","Wine trickle","Cash drawer","Workshop chime","Breaking glass","Press slosh"};
            clips=new AudioClip[names.Length];
            for(int j=0;j<clips.Length;j++)
            {
                const int rate=24000; float length=lengths[j];
                var samples=new float[Mathf.CeilToInt(length*rate)];
                float phase=0, noise=0;
                for(int i=0;i<samples.Length;i++)
                {
                    float t=(float)i/rate, u=t/length;
                    float hiss=(float)rng.NextDouble()*2-1;
                    noise=Mathf.Lerp(noise,hiss,.17f);
                    float hz=j switch {
                        0=>245+910*Mathf.Exp(-t*48), 1=>65+85*Mathf.Exp(-t*42),
                        2=>78+260*Mathf.Exp(-t*18)+22*Mathf.Sin(t*70),
                        3=>1480,4=>540+180*Mathf.Sin(t*43)+140*Mathf.Sin(t*79),
                        5=>t<.12f?780:1174, _=>t<.13f?587:t<.27f?740:988 };
                    phase+=2*Mathf.PI*hz/rate;
                    float tone=Mathf.Sin(phase), env=Mathf.Exp(-u*(j==4?1:5));
                    if(j==0) tone=tone*.76f+hiss*.21f*Mathf.Exp(-t*95);
                    if(j==1) tone=tone*.68f+noise*.65f;
                    if(j==2) tone=tone*.54f+noise*1.6f*(.65f+.35f*Mathf.Sin(t*99));
                    if(j==3) tone=tone*.47f+Mathf.Sin(phase*2.73f)*.24f;
                    if(j==4) tone=noise*.8f+tone*.22f*Mathf.Pow(.5f+.5f*Mathf.Sin(t*63),4);
                    if(j==8)
                    {
                        float swell=Mathf.Sin(t*19)*.5f+.5f;
                        float bubbles=Mathf.Pow(.5f+.5f*Mathf.Cos(68*t+4*Mathf.Sin(22*t)),6);
                        tone=noise*(.52f+.85f*swell)+.32f*bubbles*Mathf.Sin(1280*t+12*Mathf.Sin(39*t));
                        env=Mathf.Exp(-u*3.4f);
                    }
                    if(j==7)
                    {
                        float clatter=.35f+.65f*Mathf.Pow(.5f+.5f*Mathf.Cos(93*t+5*Mathf.Sin(22*t)),4);
                        tone=(hiss*.43f+Mathf.Sin(t*13769)*.3f+Mathf.Sin(t*18773)*.21f)*clatter;
                    }
                    if(j==5 || j==6) {tone=tone*.54f+Mathf.Sin(phase*2)*.16f; env*=.65f+.35f*Mathf.Cos(t*44);}
                    samples[i]=Mathf.Clamp(tone*env*Mathf.Clamp01(t*600)*Mathf.Clamp01((1-u)*14),-1,1);
                }
                var clip=AudioClip.Create(names[j],samples.Length,1,rate,false); clip.SetData(samples,0); clips[j]=clip;
            }
        }
        void Sound(int id,float volume=.78f,float pitchMultiplier=1)
        {
            var audioOut=voices[voice++ % voices.Length];
            audioOut.pitch=pitchMultiplier*Random.Range(.96f,1.04f);
            audioOut.PlayOneShot(clips[id],volume*.78f);
        }

        static readonly Color Ink=new(.08f,.14f,.12f,.88f), Milk=new(1,.96f,.84f), Gold=new(1,.8f,.42f);
        GUIStyle caption, headline, center;
        GUIStyle Style(int size,Color color,TextAnchor anchor,FontStyle weight)
        {
            var s=new GUIStyle(GUI.skin.label){fontSize=size,alignment=anchor,fontStyle=weight,padding=new RectOffset(0,0,0,0)};
            s.normal.textColor=color; return s;
        }
        void Panel(Rect r,Color color)
        {
            GUI.color=color; GUI.DrawTexture(r,Texture2D.whiteTexture); GUI.color=Color.white;
        }
        string Direction(Vector3 spot)
        {
            Vector3 delta=spot-body.position;
            float angle=Vector3.SignedAngle(body.forward,new Vector3(delta.x,0,delta.z),Vector3.up);
            string way=Mathf.Abs(angle)>145?"behind":angle>30?"right":angle< -30?"left":"ahead";
            return way+"  ·  "+Mathf.RoundToInt(new Vector2(delta.x,delta.z).magnitude)+" m";
        }
        static string WineVolume(int grapes)
        {
            float ml=grapes*((float)BottleMl/Recipe);
            return ml<1000?ml.ToString("0.##")+" ml":(ml/1000f).ToString("0.##")+" L";
        }
        Vector3 VineTarget=>new(0,0,pickLevel>=2?22:pickLevel==1?11:2);
        string Goal()
        {
            if(inside) return rawCount>0?"Tread the fruit   ·   "+rawCount+" left":juice>=Recipe?"Climb out to use the tap":"Climb out to pick more grapes";
            if(HandlingFreight)return FreightGoal();
            if(KingOut && !carrying && cargoCount==0 && VatRoom>=kingStock && rawCount==0 && juice<Recipe)
                return "King grape   ·   Roll to the vat   ·   "+Direction(king.position);
            if(carrying)
                return "Deliver "+BottleCount(bottles)+"   ·   "+Direction(counter);
            if(!carrying && benchCase && (benchCase.count==6 || FinalCase(benchCase)))return "Lift the packed crate   ·   "+Direction(benchCase.transform.position);
            if(loadingPallet && loadingPallet.cases.Count>0 && !lineOn && (loadingPallet.cases.Count==10 && loadingPallet.cases[9].count==6 || FestivalPallet(loadingPallet)))
                return "Take the loaded pallet   ·   "+Direction(loadingPallet.transform.position);
            if(truckLoad.Count==4 && order>=0)return "Take the truck to dispatch   ·   "+Direction(truck.position);
            if(NextTrade>=0 && cash>=Prices[NextTrade,Level(NextTrade)] && cargoCount==0 && !pressOn && !lineOn)
                return "Market   ·   "+Upgrades[NextTrade,Level(NextTrade)]+"   ·   "+Direction(toolsAt[NextTrade]);
            if(pressOn || lineOn)return (pressOn?"Press   "+rawCount.ToString("N0")+" raw    ":"")+(lineOn?"Packing   ":"")+(Time.time<boostUntil?"Overload!":Time.time<coolUntil?"Cooling":"B   Overload");
            if(fillLevel>0 && juice>=Recipe && order>=0)return "Fill for "+Clients[order]+" at the packing bench   ·   "+Direction(linePanel.position);
            if((bottlePlaced && reserved>0) || juice>=Recipe)
                return "Bottle at the brass tap   ·   "+Direction(tap);
            if(rawCount>0 && (rawCount+juice>=Recipe || VatRoom==0)) return (stompLevel>=2?"Start the hydraulic press":"Jump into the vat")+"   ·   "+Direction(vat);
            if(!basketHeld) return "Retrieve your "+(Barrow?"wheelbarrow":"basket")+"   ·   "+Direction(basket.position);
            if(cargoCount>=Capacity || (sold==0 && cargoCount+juice+rawCount>=Recipe))
                return "Tip your harvest into the vat   ·   "+Direction(vat);
            if(sold>0 && pickLevel==0 && cash>=12)return "Buy bunch shears at the market   ·   "+Direction(toolsAt[1]);
            if(truckTravel>.3f && truckLoad.Count==0 && basketLevel==4)return "Reverse the flatbed to load   ·   "+Direction(truck.position);
            if(pickLevel>=1 && cargoCount==0)return "Dense fruit uphill   ·   "+Direction(VineTarget);
            if(order>=0 && cargoCount==0)return "Harvest for "+Clients[order]+"   ·   "+Direction(VineTarget);
            if(sold>0) return cargoCount==0?"Pick a fresh load in the vineyard":"Keep picking or tip at the vat   ·   "+Direction(vat);
            return "First 750 ml   ·   "+(juice+rawCount+cargoCount)+" / "+Recipe+" grapes";
        }
        struct Receipt {public Vector3 world;public string text;public Color color;public float start;}
        readonly Receipt[] receipts=new Receipt[7];
        int receipt;
        void FloatNumber(Vector3 world,string text,Color color)
        {
            receipts[receipt]=new Receipt{world=world,text=text,color=color,start=Time.time};
            receipt=(receipt+1)%receipts.Length;
        }
        void DrawReceipts(float scale,float h)
        {
            foreach(var r in receipts)
            {
                float age=Time.time-r.start;if(r.text==null || age>.80f)continue;
                var screen=eye.WorldToScreenPoint(r.world+Vector3.up*(.08f+age*.42f));
                if(screen.z<=.12f)continue;
                Rect box=new Rect(screen.x/scale-65,h-screen.y/scale-29,130,25);
                GUI.color=new Color(.14f,.10f,.15f,1-age/.80f);
                GUI.Label(box,r.text,center);box.y-=1.5f;
                GUI.color=new Color(r.color.r,r.color.g,r.color.b,1-age/.80f);GUI.Label(box,r.text,center);
            }
            GUI.color=Color.white;
        }
        void OnGUI()
        {
            if(!eye) return;
            if(caption==null)
            {
                PrepareJournal();
                caption=Style(15,Milk,TextAnchor.MiddleLeft,FontStyle.Normal);
                headline=Style(19,Milk,TextAnchor.MiddleLeft,FontStyle.Bold);
                center=Style(16,Milk,TextAnchor.MiddleCenter,FontStyle.Bold);
            }
            float scale=Mathf.Clamp(Mathf.Min(Screen.width/1050f,Screen.height/620f),.65f,1.65f);
            float w=Screen.width/scale,h=Screen.height/scale;
            GUI.matrix=Matrix4x4.Scale(V(scale,scale,1));
            if(!ready){Panel(new Rect(0,0,w,h),Ink);GUI.Label(new Rect(0,h*.45f,w,55),"Casa Sunpress",filmTitle);return;}
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(tuning){BalancePanel(w,h);return;}
#endif
            if(finale){EndCard(w,h);return;}
            if(intro){Opening(w,h);return;}
            if(!playing){Welcome(h);return;}
            Journal(w,h);DrawChain(w,h);GiftCard(w,h);
            DrawReceipts(scale,h);
            string stock=HandlingFreight?FreightStock():carrying?"750 ml bottle":inside?rawCount.ToString("N0")+" raw · "+WineVolume(juice):basketHeld?cargoCount.ToString("N0")+" / "+Capacity.ToString("N0")+" grapes":"Hands free";
            string stats=stock+"     ·     $"+cash;
            float width=caption.CalcSize(new GUIContent(stats)).x+32;
            Panel(new Rect(w-width-20,20,width,34),Ink);
            GUI.Label(new Rect(w-width-4,20,width,34),stats,caption);
            float cx=w*.5f, cy=h*.5f;
            Panel(new Rect(cx-2,cy-2,4,4),action!=Action.None?Gold:Milk);
            if(action==Action.Pick && target>=0)
            {
                var screen=eye.WorldToScreenPoint(berries[target].pos);
                float x=screen.x/scale,y=h-screen.y/scale;
                Panel(new Rect(x-7,y,3,1),Gold); Panel(new Rect(x+4,y,3,1),Gold);
            }
            if(action==Action.Buy)
            {
                DrawOffer(w,h);
                return;
            }
            if(prompt.Length>0)
            {
                string hint=(inside || action==Action.None?"":action==Action.Fill?"LMB  /  E     ":"E     ")+prompt;
                float pw=center.CalcSize(new GUIContent(hint)).x+30;
                float hintY=action==Action.Sell || (action==Action.Freight && use==FreightUse.Order)?h-90:cy+35;
                Panel(new Rect(cx-pw*.5f,hintY,pw,31),Ink);
                Panel(new Rect(cx-pw*.5f,hintY,3,31),Gold);
                GUI.Label(new Rect(cx-pw*.5f,hintY,pw,31),hint,center);
            }
            if(carrying && !HandlingFreight){if(!AtStall)DrawDestination(order==Festival?dispatch:SalePad,scale,w,h,order==Festival?"Festival":"+$"+Price);return;}
            if((heldCase && (heldCase.count==6 || FinalCase(heldCase)) || carriedPallet) && !driving && !carrying && !inside)
            {
                Vector3 goalPos=order<0?slips[2]:dispatch;
                if(order>=0 && heldCase && heldCase.count==6 && tower.Count==0 && loadingPallet && Quantities[order]>=60 && loadingPallet.cases.Count<10)goalPos=loadingPallet.transform.position;
                if(order>=0 && carriedPallet && carriedPallet.cases.Count==10 && basketLevel>=4 && Quantities[order]>=240 && truckLoad.Count<4 && truckTravel<.3f)goalPos=truck.position;
                DrawDestination(goalPos,scale,w,h,order<0?"Orders":goalPos==dispatch?"Deliver":goalPos==truck.position?"Truck":"Pallet");
                return;
            }
            if((AtStall || use==FreightUse.Order) && prompt.Length>0)return;
            string goal=Time.time<noticeUntil?notice:Goal();
            float gw=caption.CalcSize(new GUIContent(goal)).x+34;
            Panel(new Rect(20,h-52,gw,32),Ink); Panel(new Rect(20,h-52,3,32),Gold);
            GUI.Label(new Rect(36,h-52,gw,32),goal,caption);
        }
    }
}
