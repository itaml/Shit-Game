using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static SunpressWinery.CellarShapes;

namespace SunpressWinery
{
    [DisallowMultipleComponent]
    public sealed partial class Sunpress : MonoBehaviour
    {
        const int Recipe=600, BottleMl=750;
        int Price=12;
        TextMesh saleTag;
        [SerializeField] Material paint;
        [SerializeField] Shader glassShader, letteringShader;
        Material glass;
        Mesh glassProfile;
        CellarShapes g;
        CharacterController walker;
        Camera eye;
        Transform body, basket, heldBottle, boots, pickingHand, thumb, fingertip;
        Coroutine pluckMotion;
        readonly List<Transform> cargo=new(), loose=new();
        int juice, cash, basketLevel, pickLevel, stompLevel, sold;
        
        float basketTip, nextBubble;
        float yaw=27, pitch=6, stride, kick, pickReady, stompReady, filled;
        bool playing, inside, climbing, bottlePlaced, pouring, leftFoot;
        bool carrying => bottles>0;
        string prompt="", notice="";
        float noticeUntil;
        int target=-1, shop=-1;
        enum Action { None,Pick,Dump,Enter,Leave,Place,Fill,Take,Sell,Buy,CollectBasket,RecoverGrape,RecoverBottle, Freight, BatchFill, Press, Festival, Roll }
        Action action;
        Vector3 outside;
        readonly Vector3 basketHome=new(.295f,-.265f,.57f);
        void Awake()
        {
            g=new CellarShapes(transform,paint,letteringShader);
            glass=new Material(glassShader);
            glassProfile=g.Lathe("Blown glass",16,new[]{.025f,.045f,.30f,.34f,.374f,.49f},new[]{.087f,.099f,.099f,.081f,.036f,.036f});
            World(); PrepareFruit(); MakeSounds();
            body=g.Group(transform,"Picker",V(0,.04f,-1.45f));
            walker=body.gameObject.AddComponent<CharacterController>();
            walker.center=Vector3.up*.83f; walker.height=1.66f; walker.radius=.25f; walker.stepOffset=.26f;
            eye=g.Group(body,"First person",Vector3.up*1.59f).gameObject.AddComponent<Camera>();
            eye.gameObject.tag="MainCamera"; eye.gameObject.AddComponent<AudioListener>();
            eye.nearClipPlane=.03f; eye.farClipPlane=155; eye.fieldOfView=66;
            eye.clearFlags=CameraClearFlags.SolidColor; eye.backgroundColor=new Color(.59f,.81f,.89f);
            body.rotation=R(0,yaw,0); eye.transform.localRotation=R(pitch,0,0);
            MakeBasket();
            MakeHand();
            heldBottle=Bottle(eye.transform,V(.29f,-.32f,.54f),out var full);
            SetFill(full,1); heldBottle.localScale=Vector3.one*.7f; heldBottle.gameObject.SetActive(false);
            boots=g.Group(body,"Stomping boots",Vector3.zero);
            for(int i=0;i<2;i++)
            {
                var foot=g.Group(boots,"Boot",V(i==0?-.2f:.2f,.17f,.25f));
                g.Part(foot,"Leather toe",g.Fruit,V(0,0,.13f),V(.23f,.22f,.43f),Timber);
                g.Part(foot,"Cuff",g.Drum,V(0,.12f,0),V(.21f,.31f,.23f),"795035");
            }
            boots.gameObject.SetActive(false);
            SetupEquipment();
            BeginEstate();StartRun();
        }
        void MakeBasket()
        {
            basket=g.Group(eye.transform,"Picking basket",basketHome);
            basket.localScale=Vector3.one*.41f;
            g.Part(basket,"Base",g.Drum,Vector3.zero,V(.65f,.06f,.65f),Oak);
            for(int i=0;i<16;i++)
            {
                float a=i*Mathf.PI/8;
                var r=V(Mathf.Sin(a),0,Mathf.Cos(a));
                var stave=g.Part(basket,"Wicker",g.Box,r*.32f+Vector3.up*.135f,V(.134f,.29f,.031f),i%2==0?Oak:"CA9A60");
                stave.localRotation=R(0,a*Mathf.Rad2Deg,0);
                for(int j=0;j<3;j++)
                {
                    var band=g.Part(basket,"Weave",g.Box,r*.339f+Vector3.up*(.05f+j*.106f),V(.138f,.028f,.018f),Straw);
                    band.localRotation=stave.localRotation;
                }
            }
            for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/12,b=(i+1)*Mathf.PI/12;
                Vector3 p=V(Mathf.Cos(a)*.33f,.27f+Mathf.Sin(a)*.36f,.005f);
                Vector3 q=V(Mathf.Cos(b)*.33f,.27f+Mathf.Sin(b)*.36f,.005f);
                var slat=g.Part(basket,"Wrapped handle",g.Box,(p+q)*.5f,V(.035f,(p-q).magnitude+.007f,.045f),Straw);
                slat.localRotation=Quaternion.FromToRotation(Vector3.up,q-p);
            }
        }
        void MakeHand()
        {
            pickingHand=g.Group(eye.transform,"Picking hand",Vector3.zero);
            g.Part(pickingHand,"Sleeve",g.Drum,V(-.05f,-.085f,-.04f),V(.106f,.18f,.12f),Green).localRotation=R(-42,0,-28);
            g.Part(pickingHand,"Palm",g.Fruit,Vector3.zero,V(.11f,.13f,.106f),"D19469");
            thumb=g.Part(pickingHand,"Thumb",g.Fruit,V(.045f,.055f,.035f),V(.045f,.08f,.048f),"E6AF80");
            fingertip=g.Part(pickingHand,"Fingertip",g.Fruit,V(-.014f,.085f,.057f),V(.044f,.095f,.05f),"E6AF80");
            pickingHand.gameObject.SetActive(false);
        }
        IEnumerator Pluck(Vector3 fruit)
        {
            pickingHand.gameObject.SetActive(true);
            Vector3 start=V(-.27f,-.36f,.42f);
            Vector3 end=eye.transform.InverseTransformPoint(fruit).normalized*.61f-V(.02f,.075f,.015f);
            for(float t=0;t<1;t+=Time.deltaTime/.23f)
            {
                float reach=Mathf.Sin(t*Mathf.PI);
                pickingHand.localPosition=Vector3.Lerp(start,end,reach);
                thumb.localRotation=R(18,0,Mathf.Lerp(-32,14,reach));
                fingertip.localRotation=R(21,0,Mathf.Lerp(18,-12,reach));
                yield return null;
            }
            pickingHand.gameObject.SetActive(false); pluckMotion=null;
        }
        IEnumerator DeliverLoad()
        {
            Vector3 start=heldBottle.position;
            var delivery=Bottle(transform,heldBottle.position,out var wine);
            SetFill(wine,1);
            Vector3 end=SalePad+Vector3.up*.054f;
            for(float t=0;t<1;t+=Time.deltaTime*3)
            {
                delivery.position=Vector3.Lerp(start,end,t)+Vector3.up*(Mathf.Sin(Mathf.PI*t)*.16f);
                yield return null;
            }
            delivery.position=end;Sound(1,.32f,.92f);
            StartCoroutine(CoinReward(end));
            yield return new WaitForSeconds(.65f);
            for(float t=0;t<1;t+=Time.deltaTime*3)
            {
                delivery.position=end+V(0,-t*.46f,-t*.72f); yield return null;
            }
            Destroy(delivery.gameObject);
        }
        void Update()
        {
            DrawFruit();
            AnimateMarket();
            if(TickRun() || TickEstate())return;
            var mouse=Mouse.current; var key=Keyboard.current;
            if(mouse==null||key==null) return;
            if(!playing)
            {
                if(mouse.leftButton.wasPressedThisFrame) Capture(true);
                return;
            }
            if(key.escapeKey.wasPressedThisFrame || Cursor.lockState!=CursorLockMode.Locked)
            { Capture(false); return; }
            Vector2 look=mouse.delta.ReadValue()*.102f;
            yaw+=look.x; pitch=Mathf.Clamp(pitch-look.y,-80,85);
            body.rotation=R(0,yaw,0); eye.transform.localRotation=R(pitch,0,0);
            float dt=Time.deltaTime;
            Vector3 wish=V((key.dKey.isPressed?1:0)-(key.aKey.isPressed?1:0),0,(key.wKey.isPressed?1:0)-(key.sKey.isPressed?1:0));
            bool running=key.leftShiftKey.isPressed || key.rightShiftKey.isPressed;
            if(driving) { DriveTruck(key,dt); return; }
            if(!climbing)
            {
                if(inside) MoveInVat(wish,running,key.spaceKey.wasPressedThisFrame,dt);
                else MoveOutside(wish,running,dt);
            }
            kick=Mathf.MoveTowards(kick,0,dt*3.6f);
            PoseCarrier(dt);

            liquid.position=Vector3.Lerp(liquid.position,vat+Vector3.up*juiceSurface,1-Mathf.Exp(-dt*7));
            if(climbing) { prompt=""; return; }
            Resolve();
            bool press=mouse.leftButton.wasPressedThisFrame||key.eKey.wasPressedThisFrame;
            bool hold=mouse.leftButton.isPressed||key.eKey.isPressed;
            HandleCommands(key,press,hold);
            if(!inside && action==Action.Press && key.spaceKey.wasPressedThisFrame)StartCoroutine(Climb(true));
            else if(!inside && key.qKey.wasPressedThisFrame) ReleaseLoad(false);
            else if(!inside && key.fKey.wasPressedThisFrame) ReleaseLoad(true);
            else if(!inside && !HandlingFreight && !carrying && basketHeld && key.rKey.wasPressedThisFrame) TipHeld();
            else if(!inside && !HandlingFreight && !carrying && basketHeld && mouse.rightButton.wasPressedThisFrame) TossGrape();
            else if(action==Action.Pick && (pickLevel>=3?hold:press) && Time.time>=pickReady) Pick();
            else if(action==Action.BatchFill && hold) StartLine();
            else if(action==Action.Fill && hold) Fill(dt);
            else if(inside && mouse.leftButton.wasPressedThisFrame && jumpHeight<=0) Stomp(1);
            else if(press && (!inside || key.eKey.wasPressedThisFrame)) Interact();
            if(pouring && (action!=Action.Fill||!hold || filled>=1)) { pouring=false; stream.gameObject.SetActive(false); }
        }
        void Capture(bool value)
        {
            playing=value; Cursor.lockState=value?CursorLockMode.Locked:CursorLockMode.None; Cursor.visible=!value;
            if(!value) { SaveRun();if(machine)machine.volume=0;pouring=false; stream.gameObject.SetActive(false); }
        }
        void OnApplicationFocus(bool focus) { if(!focus && playing) Capture(false); }
        void OnDisable() { SaveRun();if(playing) Capture(false); }
        void OnDestroy() { DisposeEstate(); if(wineMesh) Destroy(wineMesh); g?.Dispose(); if(glass) Destroy(glass); if(clips!=null) foreach(var clip in clips) Destroy(clip); }
        bool Facing(Vector3 p,float distance,float dot)
        {
            Vector3 diff=p-eye.transform.position;
            return diff.sqrMagnitude<distance*distance && Vector3.Dot(eye.transform.forward,diff.normalized)>dot;
        }
        void Resolve()
        {
            action=Action.None; prompt=""; target=-1; shop=-1;
            if(inside) { action=Action.Leave; prompt=rawCount>0 && Gift(Spring)?"Space twice  Mega stomp     E  Out":rawCount>0?"WASD  Tread    Shift  Run    Space  Jump    E  Out":"E  Climb out"; return; }
            if(ResolveKing())return;
            if(ResolveFestival() || ResolveFreight())return;
            if(!HandlingFreight && ResolveLooseItems()) return;
            if(FocusMarket())return;
            if(!carrying && !carriedPallet && (!heldCase || heldCase.count<6) && Facing(tap,3.15f,.89f) &&
               (!Facing(vat+Vector3.up*.8f,3.3f,.93f) || Vector3.Angle(eye.transform.forward,tap-eye.transform.position)<Vector3.Angle(eye.transform.forward,vat+Vector3.up*.8f-eye.transform.position)))
            {
                if(!bottlePlaced){action=Action.Place; prompt="Set 750 ml bottle under tap";}
                else if(filled>=1){action=Action.Take;prompt=heldCase?"Snap bottle into slot "+(heldCase.count+1):"Cork & collect";}
                else if(juice+reserved<Recipe){prompt="Tap needs "+(Recipe-juice-reserved)+" more pressed grapes";}
                else {action=Action.Fill;prompt="Hold to fill   "+Mathf.RoundToInt(filled*BottleMl)+" / 750 ml";}
                return;
            }
            if(HandlingFreight)return;
            if(!carrying && Facing(vat+Vector3.up*.88f,3.6f*VatScale,.73f))
            {
                if(stompLevel>=2 && rawCount>0 && (cargoCount==0 || VatRoom==0))
                {
                    if(!pressOn){action=Action.Press;prompt="Start press   ·   "+rawCount.ToString("N0")+" grapes   ·   Space  Jump in";}
                    else prompt="Press running   ·   "+rawCount.ToString("N0")+" left   ·   B  Overload";
                    return;
                }
                action=basketHeld && cargoCount>0 && VatRoom>0?Action.Dump:Action.Enter;
                prompt=action==Action.Dump?"Tip "+Mathf.Min(cargoCount,VatRoom)+" grapes into vat":"Climb into vat"; return;
            }
            if(carrying || !basketHeld || cargoCount>=Capacity) return;
            target=FindFruit();
            if(target>=0) { action=Action.Pick; prompt=SparkReady && berries[target].shade==4?"Coral grape   ·   Cascade!":PickPrompts[pickLevel]; }
        }
        void Interact()
        {
            switch(action)
            {
                case Action.Roll:KickKing();break;
                case Action.Press: StartPress();break;
                case Action.Festival: ToggleContract();break;
                case Action.Dump: Dump(); break;
                case Action.Enter: case Action.Leave: StartCoroutine(Climb(!inside)); break;
                case Action.Place:
                    bottlePlaced=true; pourBottle.gameObject.SetActive(true); StartCoroutine(PlaceBottle()); Sound(3); break;
                case Action.Take:
                    Cork();bottlePlaced=false; filled=0; reserved=0; SetFill(bottleFill,0);
                    pourBottle.gameObject.SetActive(false);
                    if(heldCase) SnapBottle(heldCase,pourBottle.position,true);
                    else {bottles=1;RefreshLoad();StartCoroutine(FlyTo(heldBottle,pourBottle.position,heldBottle.parent,V(.29f,-.32f,.54f),.24f,.13f));Sound(3);}
                    break;
                case Action.Sell:
                    int total=bottles*Price;
                    cash+=total; sold+=bottles; bottles=0; RecordIncome(total);
                    StartCoroutine(DeliverLoad()); RefreshLoad(); Sound(5);
                    Burst(counter+Vector3.up*.35f,"F5C458",12); FloatNumber(counter+Vector3.up*.55f,"+$"+total,Gold);
                    RefreshMarket(); break;
                case Action.Freight: OperateFreight(); break;
                case Action.Buy: Buy(shop); break;
                case Action.CollectBasket: LiftBasket(); break;
                case Action.RecoverGrape: case Action.RecoverBottle: RecoverItem(); break;
            }
        }
        int reserved;
        void Fill(float dt)
        {
            if(reserved==0) { if(juice<Recipe) return; juice-=Recipe; reserved=Recipe; }
            if(!pouring) { nextBubble=Time.time; pouring=true; stream.gameObject.SetActive(true); }
            if(Time.time>=nextBubble) { Sound(4,.47f,.84f+filled*.43f); nextBubble=Time.time+.32f; }
            filled=Mathf.Min(1,filled+dt/FillSeconds); SetFill(bottleFill,filled);
            if(filled>=1) { RecordBottle();Sound(3); Notify("Bottle ready"); FirstVintage(); }
            liquid.gameObject.SetActive(InVat>.001f);
        }
        static void SetFill(Transform wine,float level)
        {
            float h=Mathf.Max(.002f,level*.29f);
            wine.localScale=V(.173f,h,.173f); wine.localPosition=V(0,.035f+h*.5f,0);
        }
        IEnumerator PlaceBottle()
        {
            Vector3 end=tap+Vector3.down*.63f, start=end+V(.17f,.13f,.26f);
            for(float t=0;t<1;t+=Time.deltaTime*5) {pourBottle.position=Vector3.Lerp(start,end,Mathf.SmoothStep(0,1,t)); yield return null;}
            pourBottle.position=end;
        }
        IEnumerator Climb(bool enter)
        {
            climbing=true; walker.enabled=false;
            if(enter) outside=body.position;
            Vector3 start=body.position, end=enter?vat+Vector3.up*.24f:outside;
            float from=pitch, to=enter?68:13;
            if(basketHeld) basket.gameObject.SetActive(false);
            for(float t=0;t<1;t+=Time.deltaTime*1.9f)
            {
                float f=Mathf.SmoothStep(0,1,t);
                body.position=Vector3.Lerp(start,end,f)+Vector3.up*(Mathf.Sin(f*Mathf.PI)*.65f);
                pitch=Mathf.Lerp(from,to,f); eye.transform.localRotation=R(pitch,0,0); yield return null;
            }
            body.position=end; pitch=to; inside=enter; climbing=false; walker.enabled=!inside;
            if(enter && rawCount>0) {stompReady=0;Stomp(4);}
            jumpHeight=jumpSpeed=0; eye.transform.localPosition=Vector3.up*1.59f; boots.gameObject.SetActive(inside); RefreshLoad(); Sound(1,.35f);
        }
        void Notify(string msg) { notice=msg; noticeUntil=Time.time+2; }
    }
}
