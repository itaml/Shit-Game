using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static SunpressWinery.CellarShapes;

namespace SunpressWinery
{
    public sealed partial class Sunpress
    {
        Transform ram,plate,nozzle,cork,halo;
        AudioSource machine;
        bool pressOn,lineOn,bulkLine;
        float lineRate=1,pressRate=1,pressClock,boostUntil,coolUntil,nextMess;
        int lastBenchCount=-1,lastBenchLimit=-1;
        int PressRate(int level)=>Mathf.RoundToInt((level switch{2=>270,3=>1150,4=>4700,_=>0})*pressRate);
        bool FestivalPallet(WinePallet p)=>order==Festival && p && p.cases.Count>0 && (p.cases.Count-1)*6+p.cases[p.cases.Count-1].count>=Remaining;
        bool BulkReady=>!benchCase && fillLevel>=3 && loadingPallet && basketLevel>=3;
        bool FinalCase(WineCase c)=>order==Festival && c && c.count>0 && c.count>=Remaining;
        bool LineSpace
        {
            get
            {
                if(!bulkLine)return !benchCase || (benchCase.count<6 && !FinalCase(benchCase));
                if(!loadingPallet)return false;
                var list=loadingPallet.cases;
                int packed=list.Count==0?0:(list.Count-1)*6+list[list.Count-1].count;
                return packed<60 && (order!=Festival || packed<Remaining);
            }
        }
        void UpdatePress()
        {
            if(!ram)
            {
                ram=g.Group(transform,"Hydraulic frame",vat);
                for(int s=-1;s<=1;s+=2)
                {
                    Board(ram,"Guide",V(s*1.14f,1.56f,-.41f),V(.11f,1.68f,.12f),Pine);
                    Board(ram,"Bolt",V(s*1.14f,2.25f,-.41f),V(.15f,.12f,.16f),Brass);
                }
                Board(ram,"Bridge",V(0,2.34f,-.41f),V(2.45f,.18f,.22f),Green);
                Disc(ram,V(0,2.3f,-.41f),.39f,.48f,Iron);
                plate=g.Group(ram,"Press piston",Vector3.zero);
                Disc(plate,V(0,.62f,-.41f),.17f,1.21f,"C6CDB8");
                Disc(plate,V(0,0,-.25f),1.35f,.13f,Oak);
                Disc(plate,V(0,.07f,-.25f),1.36f,.044f,Brass);
                nozzle=Disc(comb,V(0,.08f,.23f),.32f,.22f,Pine);
                nozzle.localRotation=R(90,0,0);
                Disc(nozzle,V(0,.10f,0),.37f,.06f,Brass);
                Disc(nozzle,V(0,.14f,0),.3f,.03f,Iron);
                cork=Disc(transform,Vector3.zero,.067f,.079f,Oak);
                cork.gameObject.SetActive(false);
                Disc(heldBottle,V(0,.504f,0),.067f,.055f,Oak);
                halo=g.Group(transform,"Splash ring",Vector3.zero);
                for(int j=0;j<26;j++)
                {
                    float a=j*Mathf.PI/13;
                    Board(halo,"Crest",V(Mathf.Sin(a),0,Mathf.Cos(a)),V(.225f,.045f,.055f),j%3==0?"FFB88C":"FFF2D3").localRotation=R(0,a*Mathf.Rad2Deg,0);
                }
                halo.gameObject.SetActive(false);
            }
            ram.position=vat;ram.localScale=V(VatScale,1,VatScale);
            ram.gameObject.SetActive(stompLevel>=2);
            plate.localPosition=Vector3.up*1.49f;
            nozzle.localScale=V(.32f,.22f,.32f)*(pickLevel==4?1.32f:1);
        }
        void StartPress(){pressOn=true;Sound(1,.8f,.58f);pressClock=.29f;}
        void StartLine()
        {
            if(lineOn || juice<Recipe || fillLevel==0)return;
            bulkLine=use==FreightUse.PalletLine;
            if(!LineSpace)return;
            lineOn=true;Sound(3,.53f,.78f);
        }
        void HandleCommands(Keyboard key,bool press,bool hold)
        {
            GiftInput(key);
            if(key.gKey.wasPressedThisFrame && !inside)ToggleContract();
            if(key.bKey.wasPressedThisFrame && (pressOn || lineOn) && Time.time>=coolUntil)
            {
                boostUntil=Time.time+5;coolUntil=Time.time+12;Sound(6,.52f,1.45f);
                Notify("Overload   ·   triple speed");
            }
            if(key.tKey.wasPressedThisFrame && heldCase && heldCase.count==6 && tower.Count<3)
            {
                WineCase nearest=null;float d=9;
                foreach(var c in cases)
                {
                    if(c==heldCase || tower.Contains(c) || c.pallet || c.count<6 || HasTop(c))continue;
                    float dist=(c.transform.position-body.position).sqrMagnitude;
                    if(dist<d){nearest=c;d=dist;}
                }
                if(nearest)AddToStack(nearest);else Notify("Move near a full crate");
            }
            if(press || (hold && action==Action.Pick && Time.time>=pickReady))
            {
                if(run.firstInteraction<0)run.firstInteraction=run.seconds;
                if(action==Action.None && !inside)run.misses++;
            }
        }
        void TickMachinery(float dt)
        {
            bool boost=Time.time<boostUntil;
            float cycle=dt*(boost?3:1);
            if(pressOn)
            {
                pressClock+=cycle;
                while(pressClock>=.36f && rawCount>0)
                {
                    pressClock-=.36f;
                    int count=Mathf.Min(rawCount,Mathf.Max(1,Mathf.RoundToInt(.36f*PressRate(stompLevel))));
                    BurstKing();PulsePile(vat,boost?3:1);rawCount-=count;juice+=count;liquid.gameObject.SetActive(true);SyncGrapes();
                    var hit=vat+V(0,juiceSurface+PileHeight+.11f,.46f);
                    Splash(hit,boost?3:1,count);Sound(1,.55f,.61f);
                    FloatNumber(hit+Vector3.up*.62f,"+"+WineVolume(count),Gold);
                }
                if(rawCount==0){pressOn=false;Chime(0);}
            }
            if(stompLevel>=2)
            {
                ram.gameObject.SetActive(!inside && !climbing);
                float phase=pressClock*Mathf.PI/.36f;
                plate.localPosition=Vector3.up*(pressOn?Mathf.Lerp(juiceSurface+.16f,1.53f,Mathf.Pow(Mathf.Sin(phase),2)):1.53f);
            }
            if(lineOn)
            {
                RunFiller(cycle);
                if(!LineSpace || juice<Recipe){lineOn=false;Chime(2);}
            }
            if(boost && (lineOn || pressOn) && Time.time>=nextMess)
            {
                nextMess=Time.time+.68f;
                Vector3 p=lineOn?bench:vat;
                Burst(p+Vector3.up*1.26f,Must,18,1.5f);
                MakePuddle(p+V(Random.Range(-.72f,.72f),.18f,lineOn?1.02f:VatScale*1.45f),.46f);
            }
            bool sucking=action==Action.Pick && pickLevel>=3 && kick>.01f;
            if(fillLevel>0)
            {
                bool bulk=lineOn?bulkLine:BulkReady;
                int count=bulk && loadingPallet && loadingPallet.cases.Count>0?(loadingPallet.cases.Count-1)*6+loadingPallet.cases[loadingPallet.cases.Count-1].count:benchCase?benchCase.count:0;
                int limit=bulk?60:6;
                if(order==Festival)limit=Mathf.Min(limit,Remaining);
                if(count!=lastBenchCount || limit!=lastBenchLimit)
                {
                    lastBenchLimit=limit;lastBenchCount=count;
                    benchText.text=count==0?"FILL "+limit:count+" / "+limit;
                }
            }
            machine.volume=Mathf.MoveTowards(machine.volume,sucking?.39f:pressOn || lineOn?.19f:0,dt*2);
            machine.pitch=Mathf.Lerp(machine.pitch,sucking?2.45f+kick*.32f:boost?1.92f:lineOn?1.3f:.82f,dt*8);
            if(tower.Count>0 && heldCase)BalanceStack(dt);
        }
        void Cork(){StartCoroutine(PopCork());}
        IEnumerator PopCork()
        {
            cork.gameObject.SetActive(true);Sound(0,.68f,.68f);
            for(float t=0;t<1;t+=Time.deltaTime*6)
            {
                cork.position=Vector3.Lerp(tap+V(.14f,.09f,0),heldCase?heldCase.transform.position+Vector3.up*.3f:heldBottle.TransformPoint(V(0,.51f,0)),t*t);
                yield return null;
            }
            cork.gameObject.SetActive(false);Sound(1,.38f,1.4f);
        }
        void Shockwave(Vector3 center,bool mega){StartCoroutine(Ring(center,mega));}
        IEnumerator Ring(Vector3 center,bool mega)
        {
            halo.gameObject.SetActive(true);Sound(1,1,.49f);
            FloatNumber(center+Vector3.up*.52f,mega?"Mega stomp!":"Super stomp!",Gold);
            for(float t=0;t<1;t+=Time.deltaTime*2.7f)
            {
                halo.position=vat+Vector3.up*(Mathf.Max(juiceSurface,liquid.position.y)+PileHeight+.18f+.14f*Mathf.Sin(t*Mathf.PI));
                halo.localScale=V(t*VatScale,1-t,t*VatScale);yield return null;
            }
            halo.gameObject.SetActive(false);
        }
        void SunGrape(Vector3 pos)
        {
            int tip=pickLevel*2;cash+=tip;RecordIncome(tip);RefreshMarket();
            FloatNumber(pos+Vector3.up*.28f,"Sun grape   +$"+tip,Gold);Burst(pos,Brass,9);Chime(0);
        }
        readonly List<WineCase> tower=new();
        float sway,unstable;
        void AddToStack(WineCase c)
        {
            if(tower.Count>=3)return;
            tower.Add(heldCase);HoldCase(c);ArrangeStack();Sound(3,.4f);
        }
        void ArrangeStack()
        {
            if(!heldCase)return;
            for(int i=0;i<=tower.Count;i++)
            {
                var t=i<tower.Count?tower[i].transform:heldCase.transform;
                t.localPosition=tower.Count==0?V(.21f,-.33f,.76f):V(.43f+sway*i,-.49f+i*.197f,.95f);
                t.localScale=Vector3.one*(tower.Count==0?.64f:.36f);
                t.localRotation=R(0,-10,-sway*100*i);
            }
        }
        void BalanceStack(float dt)
        {
            float speed=momentum.magnitude;
            sway=Mathf.Lerp(sway,Mathf.Sin(stride*.65f)*speed*.0055f*tower.Count,dt*9);
            unstable=Mathf.Clamp(unstable+dt*(speed>3.7f*FreightSpeed?tower.Count*.25f:-1),0,1);
            ArrangeStack();
            if(unstable>=1){DropTop(false);Sound(3);Notify("Whoops!  Crate slipped");}
        }
        void NextCase()
        {
            unstable=sway=0;heldCase=null;
            if(tower.Count>0){heldCase=tower[tower.Count-1];tower.RemoveAt(tower.Count-1);ArrangeStack();}
        }
        void DropTop(bool toss)
        {
            var c=heldCase;NextCase();
            ParkCase(c,body.position+body.forward*1.05f+Vector3.up*.98f);
            c.mass.isKinematic=false;c.mass.linearVelocity=toss?eye.transform.forward*5:body.right*.7f;Sound(1,.5f);
        }
    }
}
