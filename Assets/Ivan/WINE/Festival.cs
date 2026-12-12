using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using static SunpressWinery.CellarShapes;

namespace SunpressWinery
{
    public sealed partial class Sunpress
    {
        const int Festival=5;
        int Remaining=>Quantities[Festival]-delivered[Festival];
        readonly Vector3 contractAt=new(11.4f,3.54f,-3.24f);
        TextMesh tally;
        Transform ribbon,envelope,finalLoad;
        int previousOrder=-1;
        bool finale,results;
        float film;
        Camera panorama;
        RenderTexture before,after;
        AudioClip fanfare,horn;
        void BuildContract()
        {
            Board(transform,"Gilt frame",contractAt,V(4.14f,1.52f,.18f),Oak);
            Board(transform,"Festival contract",contractAt+Vector3.forward*.09f,V(4,1.41f,.05f),"702541");
            for(int s=-1;s<=1;s+=2)
            {
                Board(transform,"Festival posts",contractAt+V(s*1.86f,-1.69f,-.08f),V(.124f,3.49f,.12f),Timber);
                Disc(transform,contractAt+V(s*1.86f,.83f,0),.19f,.17f,Brass);
                for(int i=0;i<3;i++)
                    Board(transform,"Gold leaf",contractAt+V(s*1.77f,.41f-i*.145f,.14f),Vector3.one*.081f,Brass).localRotation=R(0,0,45);
            }
            g.Sign("GRAND WINE FESTIVAL",contractAt+V(0,.37f,.14f),.325f,180,Gold);
            tally=g.Sign("",contractAt+V(0,-.055f,.14f),.236f,180,Milk);
            Board(transform,"Goal",contractAt+V(0,-.44f,.14f),V(3.57f,.105f,.021f),Timber);
            ribbon=Board(transform,"Delivered",contractAt,V(1,.105f,.025f),Brass);
            envelope=g.Group(transform,"Letter from the village",Vector3.zero);
            Board(envelope,"Linen",Vector3.zero,V(.8f,.48f,.03f),Cream);
            for(int s=-1;s<=1;s+=2)Rod(envelope,V(s*.4f,.24f,.025f),V(0,-.04f,.025f),.019f,Oak);
            Disc(envelope,V(0,-.04f,.04f),.13f,.043f,Tile).localRotation=R(90,0,0);
            envelope.gameObject.SetActive(false);
        }
        void UpdateContract()
        {
            float f=1-Remaining/1000f;
            tally.text=delivered[Festival].ToString("N0")+" / 1,000     ·     "+(Remaining>0?Remaining+" left":"Signed & sealed");
            ribbon.localScale=V(Mathf.Max(.001f,f*3.57f),.105f,.027f);
            ribbon.position=contractAt+V(1.785f*(1-f),-.44f,.16f);
        }
        bool ResolveFestival()
        {
            if(Remaining==0 || HandlingFreight)return false;
            if(carrying && AtDock(body.position) && order==Festival)
            {action=Action.Festival;prompt="Send bottle to festival";return true;}
            if(!Facing(contractAt,5.4f,.955f))return false;
            action=Action.Festival;prompt=order==Festival?"Festival selected   ·   G  Local orders":"Ship to festival   ·   $25,000";return true;
        }
        void ToggleContract()
        {
            if(Remaining==0)return;
            if(action==Action.Festival && order==Festival && carrying && AtDock(body.position))
            {
                bottles--;RefreshLoad();SendFestival(1);return;
            }
            if(order==Festival)
            {
                order=previousOrder;
                if(order<0 || delivered[order]>=Quantities[order])order=System.Array.FindIndex(posted,x=>x);
                if(order>=0 && delivered[order]>=Quantities[order])
                {
                    order=-1;
                    for(int i=0;i<5;i++)if(posted[i] && delivered[i]<Quantities[i])order=i;
                }
            }
            else{previousOrder=order;order=Festival;}
            UpdateOrders();Sound(1);Notify(order<0?"Reorder at the office":Clients[order]);
        }
        bool FestivalCase(WineCase c)
        {
            if(c.count<6 && !FinalCase(c))return false;
            int n=c.count;run.crates++;Recycle(c);SendFestival(n);return true;
        }
        void SendFestival(int n)
        {
            int accepted=Mathf.Min(n,Remaining);
            int extra=(n-accepted)*Price;
            sold+=n;delivered[Festival]+=accepted;
            if(extra>0){cash+=extra;RecordIncome(extra);Notify("Surplus sold   +$"+extra);}
            if(run.crates%10==0 || n==1)Chime(0);
            if(n==1 || run.crates%10==0 || heldCase)
            {
                Burst(dispatch+Vector3.up*.9f,Brass,9);
                FloatNumber(dispatch+Vector3.up*1.35f,delivered[Festival]+" / 1,000",Gold);
            }
            if(Remaining==0)
            {
                order=-1;cash+=Rewards[Festival];RecordIncome(Rewards[Festival]);fulfilled++;
                run.finish=run.seconds;run.ended=true;run.orders.Add("Festival "+run.seconds.ToString("0.0"));
                run.finalRate=ProductionRate();
                run.summary=Report();
                StartFinale();
            }
            UpdateOrders();RefreshMarket();
        }
        void SetupFestival()
        {
            machine=gameObject.AddComponent<AudioSource>();machine.clip=engine.clip;machine.volume=0;machine.loop=true;machine.Play();
            finalLoad=g.Group(van,"Festival reserve",Vector3.zero);
            for(int i=0;i<8;i++)
            {
                Vector3 p=V(-1.04f+i%2*.74f,1.20f+i/4*.555f,((i/2)%2-.5f)*.56f);
                g.Part(finalLoad,"Festival crate",caseWood,p,Vector3.one,Oak);
                g.Part(finalLoad,"Reserve",packedSix,p,Vector3.one,"592640");
            }
            Board(finalLoad,"Silk band",V(-.67f,1.52f,.615f),V(1.57f,.25f,.045f),Tile);
            finalLoad.gameObject.SetActive(false);
            float[] music=new float[24000*10];
            int[] melody={62,66,69,74,73,71,69,66,67,71,74,78,76,73,69,73,74,78,81,86};
            for(int i=0;i<melody.Length;i++)
            {
                PluckNote(music,i*.35f,melody[i],.41f,2.1f);
                if(i%2==0)PluckNote(music,i*.35f,new[]{50,54,55,57,50}[i/4],.31f,1.85f);
            }
            fanfare=MakeLoop("A toast to Sunpress",music,false,0);
            var call=new float[12000];
            for(int i=0;i<call.Length;i++)
            {
                float t=i/24000f;
                call[i]=(.18f*Mathf.Sin(1885*t)+.13f*Mathf.Sin(2375*t))*Mathf.Clamp01(22*(.105f-Mathf.Abs(t%.25f-.12f)));
            }
            horn=MakeLoop("Village horn",call,false,0);
            panorama=g.Group(transform,"Estate portrait",Vector3.zero).gameObject.AddComponent<Camera>();
            panorama.CopyFrom(eye);panorama.fieldOfView=51;
            Frame(panorama,V(-1.8f,3.26f,-.48f),V(-3,2.03f,-7.2f));
            before=new RenderTexture(768,432,24);after=new RenderTexture(768,432,24);
            panorama.targetTexture=before;panorama.enabled=true;
            StartCoroutine(FirstPhoto());
        }
        IEnumerator FirstPhoto()
        {
            yield return new WaitForEndOfFrame();
            panorama.enabled=false;
            LoadRun();ready=true;
            startTime=Time.time;
        }
        void StartFinale()
        {
            finale=true;film=0;Capture(false);
            if(showing)FinishBeat();
            while(stories.Count>0){BeginBeat();FinishBeat();}
            restoration[3].gameObject.SetActive(true);
            panorama.targetTexture=after;panorama.enabled=true;
            van.gameObject.SetActive(true);van.position=vanStop;
            vanBoxes.gameObject.SetActive(true);finalLoad.gameObject.SetActive(true);
            vanBoxes.localPosition=Vector3.zero;
            voices[voice++%voices.Length].PlayOneShot(fanfare,.78f);
            postcard.enabled=true;SaveRun();
        }
        void FinalShot()
        {
            AnimateCountry();film+=Time.deltaTime;
            if(film>.22f)panorama.enabled=false;
            if(!results)
            {
                float u=Mathf.SmoothStep(0,1,(film-1.6f)/3);
                if(film>1.3f && film-Time.deltaTime<=1.3f)voices[voice++%voices.Length].PlayOneShot(horn,.65f);
                finalLoad.localPosition=Vector3.up*(1-Mathf.SmoothStep(0,1,film*1.28f))*1.65f;
                van.position=Vector3.Lerp(vanStop,vanRoad,u);
                if(film<4.4f)Frame(postcard,vanStop+V(-3.7f,2.85f,3.8f)+Vector3.right*u*4,van.position+V(-.37f,1.23f,0));
                else Frame(postcard,V(-8+film,film*.85f,film*1.34f),V(-2,1,-5));
                if(Time.frameCount%5==0)Burst(van.position+V(-1,2.9f,0),Time.frameCount%2==0?Tile:Brass,8,1.5f);
                if(film>=8.5f || Keyboard.current?.tabKey.wasPressedThisFrame==true){results=true;postcard.enabled=false;}
            }
            else if(Mouse.current?.leftButton.wasPressedThisFrame==true || Keyboard.current?.enterKey.wasPressedThisFrame==true)
            {
                finale=results=false;finalLoad.gameObject.SetActive(false);van.gameObject.SetActive(false);
                Capture(true);Notify("Free play   ·   The estate is yours");
            }
        }
        string Report()
        {
            float baseRate=run.firstBottle>0?60/run.firstBottle:1;
            return "Grapes picked     "+run.harvested.ToString("N0")+"      ·      Bottles     "+run.produced.ToString("N0")+
                "\nOrders     "+fulfilled+"      ·      Crates     "+run.crates+"      ·      Sales     $"+income.ToString("N0")+
                "\n"+Clock(run.seconds)+"      ·      "+run.finalRate.ToString("0.0")+" bottles/min in the last 5 min      ·      "+(run.finalRate/baseRate).ToString("0.0")+"× first pace";
        }
        void EndCard(float w,float h)
        {
            if(!results)
            {
                GUI.DrawTexture(new Rect(0,0,w,h),inset,ScaleMode.ScaleAndCrop);
                Panel(new Rect(0,h-94,w,94),Ink);
                GUI.Label(new Rect(0,h-89,w,51),"Grand Wine Festival   ·   1,000 bottles",filmTitle);
                GUI.Label(new Rect(0,h-39,w,30),"+$25,000      ·      Tab  Skip",center);return;
            }
            Panel(new Rect(0,0,w,h),Ink);
            float x=w*.5f-408,y=h*.5f-273;
            Paper(new Rect(x,y,816,546));
            var title=new GUIStyle(filmTitle);title.normal.textColor=Burgundy;
            GUI.Label(new Rect(x,y+15,816,55),"A toast to the family",title);
            for(int i=0;i<2;i++)
            {
                float left=x+24+i*388;
                GUI.DrawTexture(new Rect(left,y+80,378,213),i==0?before:after);
                GUI.Label(new Rect(left,y+294,375,31),i==0?"Our first morning":"Festival day",hand);
            }
            var detail=new GUIStyle(serif){alignment=TextAnchor.MiddleCenter,fontSize=19};
            GUI.Label(new Rect(x+10,y+334,796,113),run.summary,detail);
            Panel(new Rect(x+219,y+464,378,50),Burgundy);
            GUI.Label(new Rect(x+219,y+464,378,50),"Click to continue   ·   Free play",center);
        }
    }
}
