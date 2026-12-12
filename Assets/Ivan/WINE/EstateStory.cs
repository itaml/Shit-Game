using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static SunpressWinery.CellarShapes;

namespace SunpressWinery
{
    public sealed partial class Sunpress
    {
        enum Moment { Vintage, Request, Shipment, Purchase, Income, Terrace, Legacy }
        struct SceneBeat
        {
            public Moment kind;
            public int index;
            public string title,detail;
            public Transform package;
        }
        readonly Queue<SceneBeat> stories=new();
        readonly bool[] posted=new bool[5];
        readonly string[] requests={"Picnic for two. Plus my aunts.","The espresso crowd is staying.","Jazz night. No corks on stage!","A toast for every cousin.","Fill the ferry before I do."};
        readonly string[] vanPaint={Tile,Green,Plum,"487E92","A26A37"};
        int income,fulfilled,ordersOffered;
        bool vintage,expanded,legacy,intro=true,showing;
        float startTime,beatTime;
        SceneBeat beat;
        Camera postcard;
        RenderTexture inset;
        Transform van,vanBoxes,vanBody;
        readonly Vector3 vanStop=new(17.6f,0,-2.62f);
        readonly Vector3 vanRoad=new(27,0,-2.62f);
        Vector3 playerEye;
        Quaternion playerRotation;
        string NextGoal
        {
            get
            {
                if(run.ended)return "Free play";
                if(!vintage)return "Bottle the first vintage";
                if(sold==0)return "Sell your first bottle";
                if(fulfilled==0)return "Complete a customer order";
                if(income<1000)return "Earn $1,000   ·   $"+income;
                if(!expanded)return "Restore the west terrace";
                if(!legacy)return "Fulfil a 240-bottle export";
                return "Family estate restored";
            }
        }
        void BeginEstate()
        {
            startTime=Time.time;playerEye=eye.transform.localPosition;playerRotation=eye.transform.localRotation;
            basket.gameObject.SetActive(false);
            postcard=g.Group(transform,"Estate events",Vector3.zero).gameObject.AddComponent<Camera>();
            postcard.CopyFrom(eye);postcard.enabled=false;postcard.fieldOfView=48;
            inset=new RenderTexture(640,360,24){name="Estate postcard"};postcard.targetTexture=inset;
            van=g.Group(transform,"Village courier",vanRoad);
            vanBody=Board(van,"Enamel body",V(.72f,.81f,0),V(1.31f,1.05f,1.34f),Tile);
            Board(van,"Cream cab",V(.76f,1.4f,0),V(1.02f,.52f,1.32f),Cream);
            Board(van,"Glass",V(.73f,1.42f,-.673f),V(.76f,.37f,.032f),"54848C");
            Board(van,"Bed",V(-.65f,.52f,0),V(1.65f,.20f,1.3f),Timber);
            for(int s=-1;s<=1;s+=2)
            {
                Board(van,"Rail",V(-.65f,.78f,.62f*s),V(1.65f,.23f,.08f),Oak);
                for(int end=-1;end<=1;end++)
                {
                    if(end==0)continue;
                    Disc(van,V(s*.93f,.34f,end*.61f),.65f,.18f,Iron).localRotation=R(90,0,0);
                    Disc(van,V(s*.93f,.34f,end*.72f),.31f,.05f,Cream).localRotation=R(90,0,0);
                }
            }
            vanBoxes=g.Group(van,"Packed orders",Vector3.zero);
            for(int i=0;i<4;i++)
            {
                Vector3 p=V(-1.04f+i%2*.74f,.63f,(i/2-.5f)*.56f);
                g.Part(vanBoxes,"Delivery crate",caseWood,p,Vector3.one,Oak);
                g.Part(vanBoxes,"Wine",packedSix,p,Vector3.one,"622941");
            }
            van.gameObject.SetActive(false);
            StartAmbience();UpdateOrders();
        }
        void FirstVintage()
        {
            if(vintage)return;
            vintage=true;oldBoards.gameObject.SetActive(false);restoration[0].gameObject.SetActive(true);
            stories.Enqueue(new SceneBeat{kind=Moment.Vintage,title="Our first vintage",detail="The cellar reopens"});
            Invite(0);
            CheckRestoration();
        }
        void RecordIncome(int amount)
        {
            int prior=income;
            income+=amount;
            if(prior<1000 && income>=1000)
                stories.Enqueue(new SceneBeat{kind=Moment.Income,title="The first $1,000",detail="Lifetime sales · The family ledger is in the black"});
            if(ordersOffered==0)Invite(0);
            CheckRestoration();
        }
        void Invite(int index)
        {
            if(index>=5 || index<ordersOffered)return;
            ordersOffered=index+1;
            stories.Enqueue(new SceneBeat{kind=Moment.Request,index=index,title=Clients[index],detail=requests[index]+"   ·   "+Quantities[index]+" bottles   $"+Rewards[index]});
        }
        void CheckRestoration()
        {
            if(!expanded && income>=1000 && fulfilled>0 && vintage)
            {
                expanded=true;
                stories.Enqueue(new SceneBeat{kind=Moment.Terrace,title="The west terrace opens",detail="$1,000 earned   ·   The family tasting room returns"});
            }
            if(!legacy && expanded && deliveredExport)
            {
                legacy=true;
                stories.Enqueue(new SceneBeat{kind=Moment.Legacy,title="Casa Sunpress",detail="Your family's vineyard is thriving again"});
            }
        }
        bool deliveredExport;
        void ShipOrder(int customer)
        {
            stories.Enqueue(new SceneBeat{kind=Moment.Shipment,index=customer,title=Clients[customer],
                detail=Quantities[customer]+" bottles   ·   +$"+Rewards[customer]});
        }
        void EquipmentArrival(int trade,int tier)
        {
            var model=Instantiate(samples[trade],transform);
            model.gameObject.SetActive(false);
            stories.Enqueue(new SceneBeat{kind=Moment.Purchase,index=trade,title=Upgrades[trade,tier],detail="Installed at Sunpress",package=model});
        }
        void BeginBeat()
        {
            beat=stories.Dequeue();showing=true;beatTime=0;postcard.enabled=true;
            bool delivery=beat.kind==Moment.Shipment || beat.kind==Moment.Request || beat.kind==Moment.Purchase;
            van.gameObject.SetActive(delivery);
            vanBoxes.gameObject.SetActive(beat.kind==Moment.Shipment);
            vanBody.GetComponent<MeshRenderer>().sharedMaterial=g.Paint(vanPaint[beat.index]);
            if(beat.package)
            {
                beat.package.gameObject.SetActive(true);beat.package.localScale=Vector3.one*1.35f;
                beat.package.rotation=Quaternion.identity;
            }
            if(beat.kind==Moment.Request)voices[voice++%voices.Length].PlayOneShot(horn,.43f);
            if(delivery){Sound(1,.38f,.62f);engine.Play();}
            else Chime(3);
        }
        void FinishBeat()
        {
            showing=false;postcard.enabled=false;van.gameObject.SetActive(false);engine.Stop();
            if(beat.package)
            {
                var place=V(-7.12f,.93f,-5.7f-beat.index*.68f);
                if(workshop[beat.index])Destroy(workshop[beat.index].gameObject);
                workshop[beat.index]=beat.package;beat.package.position=place;beat.package.localScale=Vector3.one*.92f;
                Burst(place,Brass,8);Chime(2);
            }
            if(beat.kind==Moment.Request)
            {
                posted[beat.index]=true;
                StartOrder(beat.index);
                envelope.gameObject.SetActive(false);
                if(order<0)order=beat.index;else if(order==Festival)previousOrder=beat.index;
                UpdateOrders();Chime(1);
            }
            if(beat.kind==Moment.Shipment)
            {
                int reward=Rewards[beat.index];
                cash+=reward;fulfilled++;FinishOrder(beat.index);OfferGift();
                if(order<0 && ordersOffered>=5 && Remaining>0)order=Festival;
                UpdateOrders();
                deliveredExport|=beat.index==4;
                restoration[1].gameObject.SetActive(true);
                StartCoroutine(CoinReward(dispatch+Vector3.up*.7f));
                FloatNumber(dispatch+Vector3.up*1.2f,"+$"+reward,Gold);
                Notify(Clients[beat.index]+"   +$"+reward);Chime(4);
                RecordIncome(reward);RefreshMarket();Invite(ordersOffered);
            }
            if(beat.kind==Moment.Terrace)
            {
                terraceGate.gameObject.SetActive(false);restoration[2].gameObject.SetActive(true);
            }
            if(beat.kind==Moment.Legacy)restoration[3].gameObject.SetActive(true);
        }
        void Frame(Camera cam,Vector3 point,Vector3 look)
        {
            cam.transform.position=point;cam.transform.LookAt(look);
        }
        void PlayBeat(float t)
        {
            float eased=Mathf.SmoothStep(0,1,t);
            var view=vanStop+V(-2.45f,1.94f,2.52f);
            Vector3 focus=vanStop+Vector3.up*.85f;
            if(engine.isPlaying)
            {
                float rev=beat.kind==Moment.Shipment?t:1-t;
                engine.pitch=.8f+.38f*rev;engine.volume=.07f+.13f*rev;
            }
            switch(beat.kind)
            {
                case Moment.Request:
                    van.position=Vector3.Lerp(vanRoad,vanStop,Mathf.SmoothStep(0,1,t*1.75f));
                    if(t<.62f)Frame(postcard,view,van.position+Vector3.up*.9f);
                    else
                    {
                        if(!envelope.gameObject.activeSelf){envelope.gameObject.SetActive(true);Chime(0);}
                        float post=Mathf.SmoothStep(0,1,(t-.62f)*3.2f);
                        envelope.position=slips[beat.index]+V(1-post,(1-post)*.58f,1.1f-post);
                        envelope.localRotation=R(0,0,26*(post-1));
                        envelope.localScale=Vector3.one*(1-post);
                        if(post>.89f && !posted[beat.index]){posted[beat.index]=true;UpdateOrders();Sound(1,.5f);}
                        Frame(postcard,slips[beat.index]+V(.4f*(1-t),.12f,2.52f),slips[beat.index]);
                    }
                    break;
                case Moment.Shipment:
                    van.position=Vector3.Lerp(vanStop,vanRoad,Mathf.SmoothStep(0,1,(t-.44f)*1.8f));
                    vanBoxes.localPosition=Vector3.Lerp(V(-2,1.1f,0),Vector3.zero,Mathf.SmoothStep(0,1,t*2.7f));
                    Frame(postcard,view+Vector3.right*t,Vector3.Lerp(focus,van.position+Vector3.up*.85f,.7f));
                    break;
                case Moment.Purchase:
                    van.position=Vector3.Lerp(vanRoad,vanStop,Mathf.SmoothStep(0,1,t*2));
                    Vector3 depot=V(-7.12f,.93f,-5.7f)+Vector3.back*beat.index*.68f;
                    if(t<.53f)
                    {
                        beat.package.position=van.position+V(-.65f,.64f,0);
                        Frame(postcard,view,van.position+V(-.6f,1,0));
                    }
                    else
                    {
                        beat.package.position=depot+Vector3.up*(1-Mathf.SmoothStep(0,1,(t-.53f)*3));
                        Frame(postcard,depot+V(1.86f,1.1f,1.4f),depot+Vector3.up*.37f);
                    }
                    break;
                case Moment.Income:
                    Frame(postcard,V(15.6f+eased,1.8f,-7.55f),V(16.1f,1,-8.95f));
                    break;
                case Moment.Terrace:
                    restoration[2].gameObject.SetActive(true);
                    terraceGate.localRotation=R(0,eased*90,0);
                    Frame(postcard,terrace+V(4-3*eased,2.35f,5.4f),terrace+Vector3.up*1.42f);
                    break;
                default:
                    if(beat.kind==Moment.Legacy)restoration[3].gameObject.SetActive(true);
                    Frame(postcard,V(-5+eased*2,2.45f,-2.25f),V(-3,beat.kind==Moment.Legacy?3.2f:1.75f,-7.3f));
                    break;
            }
        }
        bool TickEstate()
        {
            AnimateCountry();
            var keys=Keyboard.current;
            bool skip=keys!=null && keys.tabKey.wasPressedThisFrame;
            if(intro)
            {
                float t=(Time.time-startTime)/6.5f;
                if(t<.48f)Frame(eye,V(7-13*t,7-6*t,19-22*t),V(-2,1.7f,-5));
                else Frame(eye,V(-8+8*(t-.48f),3.7f-2*(t-.48f),-.45f),V(-3,1.95f,-7));
                bool click=Mouse.current!=null && Mouse.current.leftButton.wasPressedThisFrame;
                if(t>=1 || skip || click)
                {
                    intro=false;eye.transform.localPosition=playerEye;eye.transform.localRotation=playerRotation;RefreshLoad();
                    if(click || skip)Capture(true);
                }
                return true;
            }
            if(!showing && stories.Count>0)BeginBeat();
            if(showing)
            {
                beatTime+=Time.deltaTime;
                float length=beat.kind==Moment.Purchase?1.65f:2.55f;
                PlayBeat(Mathf.Min(1,beatTime/length));
                if(skip || beatTime>=length)FinishBeat();
            }
            return false;
        }
        void DisposeEstate()
        {
            if(postcard)postcard.targetTexture=null;
            if(inset){inset.Release();Destroy(inset);}
            if(hillMesh)Destroy(hillMesh);
            if(pathMesh)Destroy(pathMesh);
            foreach(var clip in ambienceClips)if(clip)Destroy(clip);
            if(panorama)panorama.targetTexture=null;
            foreach(var photo in new[]{before,after})if(photo){photo.Release();Destroy(photo);}
            if(estateFont)Destroy(estateFont);
            Font.textureRebuilt-=UpdateNoteAtlas;
            if(noteInk)Destroy(noteInk);
            if(noteFont)Destroy(noteFont);
        }
    }
}
