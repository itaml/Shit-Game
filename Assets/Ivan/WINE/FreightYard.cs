using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static SunpressWinery.CellarShapes;

namespace SunpressWinery
{
    public sealed partial class Sunpress
    {
        readonly Vector3 bench=new(1.8f,.85f,-7.95f), palletBay=new(5.55f,.04f,-10.65f);
        readonly Vector3 dispatch=new(11.4f,.02f,-1.4f), truckStart=new(11.4f,0,-11.7f);
        readonly Vector3[] slips=new Vector3[5];
        readonly TextMesh[] orderText=new TextMesh[5];
        readonly MeshRenderer[] paper=new MeshRenderer[5];
        readonly Transform[] progressBars=new Transform[5];
        static readonly string[] Clients={"Lina Rossi","Caffè Alba","Bar Viola","Villa Serena","Porto Vini","Grand Wine Festival"};
        readonly int[] Quantities={6,12,24,60,240,1000}, Rewards={96,216,480,1440,7200,25000};
        readonly int[] delivered=new int[6];
        int order=-1, slip;
        enum FreightUse { None,Order,NewCase,LiftCase,Pack,DockCase,Stack,SetOnPallet,Jack,LoadTruck,Drive,Deliver,CaseLine,PalletLine }
        FreightUse use;
        WineCase heldCase,caseTarget,benchCase;
        WinePallet carriedPallet,palletTarget,loadingPallet;
        readonly List<WineCase> cases=new();
        readonly Stack<WineCase> emptyCases=new();
        readonly List<WinePallet> pallets=new(), truckLoad=new();
        readonly Stack<WinePallet> sparePallets=new();
        Transform truck,jack,heads,linePanel,coveredTruck;
        TextMesh dockText,benchText;
        Mesh packedGlass,caseWood,packedSix;
        Transform comb,rotor,secondDrum,conveyor;
        bool driving;
        float truckTravel,batchTime,nextSnap;
        int lineMode;
        const float Route=7f;
        bool HandlingFreight => heldCase || carriedPallet || driving;
        float FreightSpeed => heldCase?1f/(1.05f+.075f*heldCase.count+.13f*tower.Count):carriedPallet?.70f:1;
        string FreightStock() => driving?"Truck · "+truckLoad.Count+" / 4 pallets":carriedPallet?"Pallet · "+carriedPallet.cases.Count+" / 10 crates":heldCase?tower.Count>0?(tower.Count+1)+" crates   ·   Shift risks a spill":"Crate · "+heldCase.count+" / 6 bottles":"";
        string FreightGoal()
        {
            if(driving)return "W / S  Drive the loading lane     Q  Leave cab";
            if(heldCase && heldCase.count<6 && !FinalCase(heldCase))return "Pack six 750 ml bottles at the tap or case filler";
            if(carriedPallet && carriedPallet.cases.Count==0)return "Set down the jack and stack full cases";
            if(order<0)return "G  Festival   ·   Choose a customer slip at the order board   ·   "+Direction(slips[2]);
            if(carriedPallet && carriedPallet.cases.Count==10 && basketLevel>=4 && Quantities[order]>=240 && truckLoad.Count<4 && truckTravel<.3f)
                return "Load the flatbed   ·   "+Direction(truck.position);
            if(heldCase && heldCase.count==6 && tower.Count==0 && basketLevel>=3 && Quantities[order]>=60 && loadingPallet && loadingPallet.cases.Count<10)
                return "Stack on the pallet   ·   "+Direction(loadingPallet.transform.position);
            return Clients[order]+"   "+delivered[order]+" / "+Quantities[order]+" bottles   ·   "+Direction(dispatch);
        }
        void BuildPackingYard()
        {
            BuildCaseMeshes();
            comb=g.Group(eye.transform,"Powered harvesting head",V(-.30f,-.27f,.66f));
            Board(comb,"Motor",Vector3.zero,V(.17f,.18f,.31f),Green);
            rotor=g.Group(comb,"Comb rotor",V(0,.09f,.18f));
            secondDrum=g.Group(comb,"Twin reel",V(.16f,.09f,.18f));
            foreach(var reel in new[]{rotor,secondDrum})
            {
                g.Part(reel,"Brass hub",g.Drum,Vector3.zero,V(.13f,.24f,.13f),Oak).localRotation=R(0,0,90);
                for(int n=0;n<6;n++)Board(reel,"Picking tine",V(0,.085f*Mathf.Cos(n*Mathf.PI/3),.085f*Mathf.Sin(n*Mathf.PI/3)),V(.27f,.023f,.034f),Iron);
            }
            conveyor=g.Group(transform,"Pallet packing conveyor",Vector3.Lerp(bench,palletBay,.5f)+Vector3.up*.22f);
            Vector3 run=palletBay-bench;run.y=0;conveyor.rotation=Quaternion.LookRotation(run);
            Board(conveyor,"Belt",Vector3.zero,V(.58f,.10f,run.magnitude),Iron);
            for(int n=0;n<14;n++)Board(conveyor,"Roller",V(0,.065f,run.magnitude*(n/13f-.5f)),V(.57f,.033f,.06f),Oak);
            Board(transform,"Packing table",bench-Vector3.up*.075f,V(1.7f,.15f,1.04f),Oak);
            g.Solid(bench-Vector3.up*.43f,V(1.7f,.86f,1.04f));
            foreach(int x in new[]{-1,1}) foreach(int z in new[]{-1,1})
                Board(transform,"Bench leg",bench+V(.74f*x,-.45f,.40f*z),V(.09f,.89f,.09f),Timber);
            Board(transform,"Case dispenser",bench+V(.48f,.23f,-.2f),V(.63f,.44f,.16f),Green);
            g.Sign("EMPTY\nCASES",bench+V(.48f,.23f,-.105f),.19f,180,Color.white);
            linePanel=Board(transform,"Filler switch",bench+V(-.61f,.14f,.38f),V(.40f,.28f,.1f),Iron);
            benchText=g.Sign("PACK",linePanel.position+Vector3.forward*.06f,.15f,180,Color.white);
            heads=g.Group(transform,"Filling manifold",bench+V(-.11f,.68f,-.08f));
            Board(heads,"Brass manifold",Vector3.zero,V(.68f,.083f,.28f),"BD965F");
            for(int i=0;i<6;i++)g.Part(heads,"Fill head",g.Drum,Slot(i)+Vector3.down*.14f,V(.048f,.15f,.048f),Iron);
            Board(transform,"Order board",V(15.1f,1.72f,-5.6f),V(3.65f,1.56f,.14f),Green);
            for(int side=-1;side<=1;side+=2)
                Board(transform,"Noticeboard post",V(15.1f+side*1.53f,1.24f,-5.71f),V(.13f,2.48f,.16f),Timber);
            g.Solid(V(15.1f,1.4f,-5.6f),V(3.65f,2.4f,.12f));
            g.Sign("CELLAR ORDERS",V(15.1f,2.32f,-5.51f),.29f,180,Color.white);
            for(int i=0;i<5;i++)
            {
                slips[i]=V(15.1f,2.02f-i*.235f,-5.49f);
                paper[i]=Board(transform,"Posted order",slips[i]-Vector3.forward*.025f,V(3.37f,.215f,.02f),Cream).GetComponent<MeshRenderer>();
                progressBars[i]=Board(transform,"Delivered",slips[i]+V(0,-.096f,.002f),V(3.36f,.023f,.009f),"3F9668");
                orderText[i]=g.Sign("",slips[i],.182f,180,new Color(.018f,.035f,.023f));
            }
            Board(transform,"Dispatch pad",dispatch,V(3.4f,.03f,3.8f),"B89868");
            for(int side=-1;side<=1;side+=2)
            {
                Board(transform,"Painted curb",dispatch+V(side*1.65f,.025f,0),V(.09f,.04f,3.8f),Cream);
                Board(transform,"Painted curb",dispatch+V(0,.025f,side*1.86f),V(3.38f,.04f,.09f),Cream);
            }
            Board(transform,"Delivery sign",dispatch+V(0,1.5f,-1.84f),V(2.6f,.68f,.11f),Green);
            dockText=g.Sign("",dispatch+V(0,1.5f,-1.77f),.24f,180,Color.white);
            g.Sign("ESTATE BLOCKS  ·  DENSE FRUIT",V(Bend(19),Elevation(0,19)+2.35f,19),.20f,0,Color.white);
            Board(transform,"Block marker",V(Bend(19),Elevation(0,19)+2.35f,19.09f),V(2.7f,.4f,.12f),Green);
            jack=g.Group(transform,"Pallet jack",palletBay);
            for(int side=-1;side<=1;side+=2)
            {
                Board(jack,"Fork",V(side*.44f,.083f,-.08f),V(.16f,.09f,2.52f),"C59546");
                g.Part(jack,"Jack wheel",g.Drum,V(side*.44f,.08f,1.09f),V(.15f,.14f,.15f),Iron).localRotation=R(0,0,90);
            }
            Board(jack,"Handle",V(0,.61f,-1.43f),V(.07f,1.20f,.07f),Iron).localRotation=R(-11,0,0);
            Board(jack,"Grip",V(0,1.19f,-1.54f),V(.46f,.075f,.085f),Green);
            truck=g.Group(transform,"Estate flatbed",truckStart);
            Board(truck,"Flatbed",V(0,.66f,0),V(3.7f,.18f,5.75f),Oak);
            Board(truck,"Cab",V(0,1.2f,3.47f),V(2.4f,1.86f,1.28f),Green);
            Board(truck,"Windscreen",V(0,1.77f,4.125f),V(2.05f,.59f,.04f),"9EBFB5");
            for(int side=-1;side<=1;side+=2)
            {
                Board(truck,"Headlamp",V(side*.92f,.86f,4.14f),V(.27f,.15f,.05f),Cream);
                Board(truck,"Bed rail",V(side*1.86f,.69f,0),V(.065f,.21f,5.75f),Iron);
                for(int n=0;n<6;n++)Board(transform,"Loading lane",truckStart+V(side*2.02f,.025f,1.8f*n),V(.075f,.025f,.91f),Cream);
            }
            var brand=g.Sign("SUNPRESS",truckStart+V(0,1.12f,4.15f),.25f,180,Color.white);
            brand.transform.SetParent(truck,true);
            foreach(int x in new[]{-1,1}) foreach(int z in new[]{-1,1})
                g.Part(truck,"Tire",g.Drum,V(x*1.3f,.44f,z*2.15f),V(.84f,.30f,.84f),Iron).localRotation=R(0,0,90);
            coveredTruck=g.Group(transform,"Truck under canvas",truckStart);
            Board(coveredTruck,"Canvas",V(0,1.15f,0),V(3.66f,1.52f,5.72f),"919777");
            Board(coveredTruck,"Covered cab",V(0,1.34f,3.46f),V(2.55f,1.97f,1.32f),"778567");
            for(int s=-1;s<=1;s+=2)
            {
                Board(coveredTruck,"Rope",V(0,1.92f,1.98f*s),V(3.71f,.055f,.077f),Straw);
                foreach(int side in new[]{-1,1})
                {
                    Board(coveredTruck,"Rope",V(1.84f*side,1.16f,1.98f*s),V(.047f,1.53f,.077f),Straw);
                    Disc(coveredTruck,V(1.31f*side,.44f,2.15f*s),.84f,.30f,Iron).localRotation=R(0,0,90);
                }
            }
            Board(coveredTruck,"Tag",V(0,1.42f,4.16f),V(1.93f,.52f,.06f),Pine);
            var tag=g.Sign("4 PALLETS",truckStart+V(0,1.42f,4.2f),.285f,180,Milk);
            tag.transform.SetParent(coveredTruck,true);
            BuildDispatchMark();BuildContract();
            UpdateOrders();
        }
        void UpdateYard()
        {
            comb.gameObject.SetActive(pickLevel>=3 && !HandlingFreight);
            secondDrum.gameObject.SetActive(pickLevel>=4);
            conveyor.gameObject.SetActive(fillLevel>=3);
            heads.gameObject.SetActive(fillLevel>0);
            benchText.text=fillLevel==0?"PACK":fillLevel<3?"FILL 6":"FILL 60";
            jack.gameObject.SetActive(basketLevel>=3);
            truck.gameObject.SetActive(basketLevel>=4);coveredTruck.gameObject.SetActive(basketLevel<4);

        }
        static Vector3 Slot(int i)=>V((i%3-1)*.201f,.066f,(i/3-.5f)*.219f);
        void BuildCaseMeshes()
        {
            var pieces=new List<CombineInstance>();
            void Slat(Vector3 pos,Vector3 scale)=>pieces.Add(new CombineInstance{mesh=g.Box,transform=Matrix4x4.TRS(pos,Quaternion.identity,scale)});
            Slat(V(0,.028f,0),V(.69f,.056f,.51f));
            foreach(int side in new[]{-1,1})
            {
                for(int i=0;i<2;i++)
                {
                    Slat(V(0,.09f+i*.133f,side*.25f),V(.7f,.085f,.033f));
                    Slat(V(side*.343f,.09f+i*.133f,0),V(.033f,.085f,.51f));
                }
                Slat(V(side*.10f,.12f,0),V(.016f,.17f,.46f));
            }
            Slat(V(0,.12f,0),V(.66f,.17f,.018f));
            caseWood=g.Combine("Slotted case",pieces);pieces.Clear();
            for(int i=0;i<6;i++)pieces.Add(new CombineInstance{mesh=packedGlass,transform=Matrix4x4.Translate(Slot(i))});
            packedSix=g.Combine("Six packed bottles",pieces);
        }
        void Seal(WineCase c)
        {
            if(c.count!=6 || !c.pallet)return;
            foreach(var slot in c.slots)slot.gameObject.SetActive(false);
            c.sealedLoad.gameObject.SetActive(true);
        }
        WineCase NewCase()
        {
            WineCase c;
            if(emptyCases.Count>0)c=emptyCases.Pop();
            else
            {
                var t=g.Group(transform,"Six-bottle crate",Vector3.zero);c=t.gameObject.AddComponent<WineCase>();
                g.Part(t,"Wooden case",caseWood,Vector3.zero,Vector3.one,Oak);
                c.sealedLoad=g.Part(t,"Packed bottles",packedSix,Vector3.zero,Vector3.one,"563747");
                for(int i=0;i<6;i++)
                {
                    c.slots[i]=g.Part(t,"Bottle slot "+(i+1),packedGlass,Slot(i),Vector3.one,"563747");
                    g.Part(c.slots[i],"Cork",g.Drum,V(0,.49f,0),V(.061f,.038f,.061f),Straw);
                }
                c.shape=t.gameObject.AddComponent<BoxCollider>();c.shape.size=V(.70f,.53f,.52f);c.shape.center=Vector3.up*.265f;
                c.mass=t.gameObject.AddComponent<Rigidbody>();c.mass.isKinematic=true;
                c.mass.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
            }
            c.sealedLoad.gameObject.SetActive(false);c.count=0;c.mass.mass=1.6f;c.below=null;c.pallet=null;c.atBench=false;
            c.transform.SetParent(transform,false);c.transform.localScale=Vector3.one;c.transform.rotation=Quaternion.identity;
            foreach(var slot in c.slots){slot.gameObject.SetActive(false);}
            c.gameObject.SetActive(true);c.shape.enabled=true;cases.Add(c);return c;
        }
        void Recycle(WineCase c)
        {
            if(c==benchCase)benchCase=null;
            foreach(var other in cases)if(other.below==c)other.below=null;
            cases.Remove(c);c.mass.isKinematic=true;c.gameObject.SetActive(false);
            c.transform.SetParent(transform,false);c.pallet=null;emptyCases.Push(c);
        }
        void SnapBottle(WineCase c,Vector3 from,bool animate)
        {
            if(c.count>=6)return;
            int index=c.count++;if(c.count==6)Chime(1);var slot=c.slots[index];slot.localPosition=Slot(index);slot.gameObject.SetActive(true);
            c.mass.mass=1.6f+c.count*1.12f;
            if(animate)
            {
                StartCoroutine(FlyTo(slot,from,c.transform,Slot(index),.14f,.07f));
                if(Time.time>=nextSnap){Sound(3,.64f,1+index*.045f);Sound(1,.32f,.92f);nextSnap=Time.time+.055f;}
            }
        }
        void HoldCase(WineCase c)
        {
            c.mass.isKinematic=true;c.shape.enabled=false;
            if(c==benchCase){benchCase=null;if(!bulkLine)lineOn=false;}
            c.atBench=false;c.below=null;heldCase=c;
            c.transform.SetParent(eye.transform,false);c.transform.localPosition=V(.21f,-.33f,.76f);
            c.transform.localRotation=R(0,-10,0);c.transform.localScale=Vector3.one*.64f;RefreshLoad();Sound(1,.38f);
        }
        void ParkCase(WineCase c,Vector3 at)
        {
            c.mass.isKinematic=true;c.transform.SetParent(transform,true);c.transform.localScale=Vector3.one;
            c.transform.SetPositionAndRotation(at,Quaternion.identity);c.shape.enabled=true;
        }
        void ReleaseFreight(bool toss)
        {
            if(carriedPallet)
            {
                var p=carriedPallet;carriedPallet=null;p.transform.SetParent(transform,true);ParkJack();
                if(!loadingPallet && (p.transform.position-palletBay).sqrMagnitude<4)
                {p.transform.SetPositionAndRotation(palletBay,Quaternion.identity);loadingPallet=p;}
                RefreshLoad();return;
            }
            if(!heldCase)return;
            if(tower.Count>0){DropTop(toss);return;}
            if(!toss && (use==FreightUse.Stack || use==FreightUse.SetOnPallet || use==FreightUse.DockCase))
            {OperateFreight();return;}
            var c=heldCase;heldCase=null;
            ParkCase(c,body.position+body.forward*.94f+Vector3.up*(toss?1.12f:.1f));
            c.mass.isKinematic=false;
            c.mass.linearVelocity=toss?eye.transform.forward*(7.4f/(1+c.count*.12f))+Vector3.up*2:Vector3.zero;
            c.mass.angularVelocity=toss?body.right*(3.4f/(1+c.count*.1f)):Vector3.zero;RefreshLoad();
        }
        WinePallet NewPallet()
        {
            WinePallet p;
            if(sparePallets.Count>0)p=sparePallets.Pop();
            else
            {
                var t=g.Group(transform,"Ten-crate pallet",palletBay);p=t.gameObject.AddComponent<WinePallet>();
                for(int i=0;i<6;i++)Board(t,"Deck",V(-.72f+i*.287f,.12f,0),V(.23f,.08f,2.78f),Oak);
                for(int i=-1;i<=1;i++)Board(t,"Runner",V(0,.045f,i*1.05f),V(1.7f,.09f,.14f),Timber);
            }
            p.onTruck=false;p.gameObject.SetActive(true);p.transform.SetParent(transform,false);
            p.transform.SetPositionAndRotation(palletBay,Quaternion.identity);pallets.Add(p);return p;
        }
        void SupplyPallet(){loadingPallet=NewPallet();}
        void StackOn(WinePallet p,WineCase c)
        {
            if(c==benchCase)benchCase=null;c.atBench=false;c.below=null;
            c.mass.isKinematic=true;c.shape.enabled=false;c.pallet=p;
            int i=p.cases.Count;p.cases.Add(c);
            c.transform.SetParent(p.transform,false);c.transform.localScale=Vector3.one;c.transform.localRotation=Quaternion.identity;
            c.transform.localPosition=V((i%2-.5f)*.77f,.16f,(i/2-2)*.545f);Seal(c);
        }
        void ParkJack()
        {
            jack.SetParent(transform,false);jack.localPosition=palletBay;jack.localRotation=Quaternion.identity;
        }
        void RetirePallet(WinePallet p)
        {
            if(p==loadingPallet)loadingPallet=null;
            if(p==carriedPallet){carriedPallet=null;ParkJack();}
            truckLoad.Remove(p);pallets.Remove(p);p.onTruck=false;p.gameObject.SetActive(false);
            p.transform.SetParent(transform,false);sparePallets.Push(p);
        }
        void UpdateOrders()
        {
            for(int i=0;i<5;i++)
            {
                paper[i].gameObject.SetActive(posted[i]);
                orderText[i].gameObject.SetActive(posted[i]);
                orderText[i].text=Clients[i]+"     "+delivered[i]+" / "+Quantities[i]+" bottles     $"+Rewards[i];
                float fraction=(float)delivered[i]/Quantities[i];
                progressBars[i].gameObject.SetActive(posted[i] && fraction>0);
                progressBars[i].localScale=V(3.36f*fraction,.023f,.009f);
                progressBars[i].position=slips[i]+V((1-fraction)*1.68f,-.096f,.002f);
                paper[i].sharedMaterial=g.Paint(order==i?Brass:Cream);
            }
            UpdateContract();dockText.text=order<0?"DELIVERIES":Clients[order]+"\n"+delivered[order]+" / "+Quantities[order]+"     $"+Rewards[order];
        }
        bool PayCase(WineCase c,bool bulk=false)
        {
            if(order<0)return false;
            if(order==Festival)return FestivalCase(c);
            if(c.count!=6)return false;
            run.crates++;
            delivered[order]+=6;sold+=6;Recycle(c);
            if(delivered[order]==Quantities[order])
            {
                ShipOrder(order);order=-1;
            }
            else if(bulk)return true;
            else {Sound(1,.5f);FloatNumber(dispatch+Vector3.up*.8f,delivered[order]+" / "+Quantities[order],Gold);}
            UpdateOrders();RefreshMarket();return true;
        }
        void DeliverPallet(WinePallet p)
        {
            while(p.cases.Count>0 && order>=0)
            {
                // Unload full crates before the four-bottle festival remainder.
                int index=p.cases.Count-1;
                if(p.cases[index].count<6 && index>0)index--;
                var c=p.cases[index];if(c.count!=6 && !FinalCase(c))break;
                p.cases.RemoveAt(index);PayCase(c,true);
            }
            if(p.cases.Count==0)RetirePallet(p);
            if(order>=0)
            {
                UpdateOrders();
                if(!driving || truckLoad.Count==0)
                {
                    Sound(1,.5f);
                    FloatNumber(dispatch+Vector3.up*.8f,delivered[order]+" / "+Quantities[order],Gold);
                }
            }
        }
        void DeliverHeld()
        {
            if(heldCase){while(heldCase && PayCase(heldCase))NextCase();}
            else if(carriedPallet)DeliverPallet(carriedPallet);
            RefreshLoad();
        }
        void Command(FreightUse op,string message)
        {use=op;action=op==FreightUse.CaseLine || op==FreightUse.PalletLine?Action.BatchFill:Action.Freight;prompt=message;}
        bool ResolveFreight()
        {
            use=FreightUse.None;caseTarget=null;palletTarget=null;
            // Deliveries require freight at the marked yard, including the cab at its unloading stop.
            if((heldCase && AtDock(heldCase.transform.position)) || (carriedPallet && AtDock(carriedPallet.transform.position)))
            {
                if(order<0){prompt=Remaining>0?"G  Festival   ·   Or choose a local order":"Choose a local order";return true;}
                if(heldCase && heldCase.count<6 && !FinalCase(heldCase)){prompt="Delivery needs six bottles per crate";return true;}
                Command(FreightUse.Deliver,"Unload for "+Clients[order]);return true;
            }
            float closest=.97f;
            for(int i=0;i<5;i++)
            {
                if(!posted[i])continue;
                Vector3 to=slips[i]-eye.transform.position;float dot=Vector3.Dot(eye.transform.forward,to.normalized);
                if(to.sqrMagnitude<10 && dot>closest){closest=dot;slip=i;use=FreightUse.Order;}
            }
            if(use==FreightUse.Order){Command(use,delivered[slip]>=Quantities[slip]?"Reorder":order==slip?"Selected":"Select");return true;}
            if(basketLevel<4 && Facing(truckStart+V(0,1.4f,4.1f),3.7f,.87f))
            {prompt="Four-pallet truck   ·   Carry IV   ·   $"+Prices[0,3];return true;}
            if(basketLevel>=4 && Facing(truck.position+V(0,1,3.5f),3.7f,.72f) && !heldCase && !carrying && !carriedPallet)
            {Command(FreightUse.Drive,"Enter truck · "+truckLoad.Count+" / 4 pallets");return true;}
            if(carriedPallet && basketLevel>=4 && truckTravel<.3f && truckLoad.Count<4 && Facing(truck.position+Vector3.up*.75f,5.25f,.65f))
            {
                if(carriedPallet.cases.Count!=10 || carriedPallet.cases[9].count!=6){prompt="Load ten full crates on the pallet first";return true;}
                Command(FreightUse.LoadTruck,"Load pallet onto flatbed");return true;
            }
            if(carriedPallet)return false;
            if(heldCase && heldCase.count==6 && tower.Count<3 && fillLevel>0 && !benchCase && !lineOn && Facing(linePanel.position,3.2f,.979f))
            {Command(FreightUse.CaseLine,"Pack another crate   ·   T  Lift when ready");return true;}
            if(tower.Count>0){prompt="Q  Set down top crate    ·    Shift  Risk a wobble";return true;}
            if(heldCase && fillLevel>0 && !benchCase && !lineOn && Facing(linePanel.position,3.2f,.979f))
            {
                Command(FreightUse.DockCase,"Set crate on the packing bench");return true;
            }
            if(!heldCase && !carrying && fillLevel>0 && Facing(linePanel.position,3.2f,.979f))
            {
                if(lineOn){prompt="Packing   ·   B  Overload";return true;}
                if(BulkReady && FestivalPallet(loadingPallet)){prompt="Festival load ready   ·   Take the jack";return true;}
                bool bulk=BulkReady;
                if(bulk && loadingPallet.cases.Count==10 && loadingPallet.cases[9].count==6)
                {prompt="Pallet full · take the pallet jack";return true;}
                Command(bulk?FreightUse.PalletLine:FreightUse.CaseLine,lineOn?"Packing   ·   B  Overload":bulk?"Start automatic pallet line":"Start automatic case filler");
                if(!bulk && benchCase && (benchCase.count==6 || FinalCase(benchCase))){use=FreightUse.LiftCase;caseTarget=benchCase;action=Action.Freight;prompt="Lift full case from filler";}
                else if(juice<Recipe)prompt="Filler needs "+(Recipe-juice)+" more pressed grapes";
                return true;
            }
            if(!heldCase && Facing(bench+V(.48f,.24f,-.10f),3.05f,.982f))
            {
                Command(FreightUse.NewCase,carrying?"Pack bottle in new case":"Take empty six-slot crate");return true;
            }
            if(basketLevel>=3 && !carrying)
            {
                foreach(var p in pallets)
                {
                    if(p.onTruck || !AimedAtProp(p.transform.position+Vector3.up*.28f,.82f))continue;
                    palletTarget=p;
                    if(heldCase)
                    {
                        if(heldCase.count!=6 || p.cases.Count==10 || p.cases.Count>0 && p.cases[p.cases.Count-1].count<6){prompt="Pallet takes ten full crates";return true;}
                        Command(FreightUse.SetOnPallet,"Stack crate · "+(p.cases.Count+1)+" / 10");return true;
                    }
                    if(p.cases.Count>0 && p.cases[p.cases.Count-1].count<6 && !FestivalPallet(p)){prompt="Finish this crate at the filler";return true;}
                    Command(FreightUse.Jack,"Take pallet jack · "+p.cases.Count+" / 10 crates");return true;
                }
            }
            float score=float.MaxValue;
            foreach(var c in cases)
            {
                if(tower.Contains(c) || c==heldCase || c.pallet)continue;
                Vector3 point=c.transform.position+c.transform.up*.22f;
                if(!AimedAtProp(point,.32f))continue;
                float dist=(eye.transform.position-point).sqrMagnitude;
                if(dist<score){score=dist;caseTarget=c;}
            }
            if(!caseTarget)return false;
            if(heldCase)
            {
                if(heldCase.count==6 && caseTarget.count==6 && !HasTop(caseTarget)){Command(FreightUse.Stack,"Add to arms   ·   Q  Stack here");return true;}
                if(HasTop(caseTarget)){prompt="Stack on the upper crate";return true;}
                Command(FreightUse.Stack,"Stack carried crate");return true;
            }
            if(carrying)
            {
                if(caseTarget.count>=6){prompt="Crate full";return true;}
                Command(FreightUse.Pack,"Snap bottle into slot "+(caseTarget.count+1));return true;
            }
            if(HasTop(caseTarget)){prompt="Lift the upper crate first";return true;}
            Command(FreightUse.LiftCase,"Lift crate · "+caseTarget.count+" / 6 bottles");return true;
        }
        bool HasTop(WineCase c){foreach(var other in cases)if(other.below==c)return true;return false;}
        void OperateFreight()
        {
            switch(use)
            {
                case FreightUse.Order:
                    if(delivered[slip]==Quantities[slip])delivered[slip]=0;order=slip;StartOrder(order);UpdateOrders();Sound(1,.4f);break;
                case FreightUse.NewCase:
                    if(cases.Count>=96){Notify("Use an existing case");break;}
                    var fresh=NewCase();
                    if(carrying){bottles--;SnapBottle(fresh,heldBottle.position,true);}
                    HoldCase(fresh);break;
                case FreightUse.LiftCase:HoldCase(caseTarget);break;
                case FreightUse.Pack:
                    bottles--;SnapBottle(caseTarget,heldBottle.position,true);RefreshLoad();break;
                case FreightUse.DockCase:
                    benchCase=heldCase;heldCase=null;ParkCase(benchCase,bench+V(-.09f,0,-.05f));benchCase.atBench=true;
                    RefreshLoad();Sound(1,.5f);break;
                case FreightUse.Stack:
                    if(heldCase.count==6 && caseTarget.count==6 && UnityEngine.InputSystem.Keyboard.current?.qKey.isPressed!=true){AddToStack(caseTarget);break;}
                    var top=heldCase;heldCase=null;
                    var bounds=caseTarget.shape.bounds;
                    ParkCase(top,V(bounds.center.x,bounds.max.y+.012f,bounds.center.z));
                    caseTarget.mass.isKinematic=true;top.below=caseTarget;RefreshLoad();Sound(1);break;
                case FreightUse.SetOnPallet:
                    StackOn(palletTarget,heldCase);heldCase=null;RefreshLoad();Sound(1);break;
                case FreightUse.Jack:
                    carriedPallet=palletTarget;
                    if(loadingPallet==carriedPallet){loadingPallet=null;if(bulkLine)lineOn=false;}
                    carriedPallet.transform.SetParent(body,false);carriedPallet.transform.localPosition=V(0,.035f,1.84f);
                    carriedPallet.transform.localRotation=Quaternion.identity;
                    jack.SetParent(carriedPallet.transform,false);jack.localPosition=Vector3.zero;jack.localRotation=Quaternion.identity;
                    RefreshLoad();break;
                case FreightUse.LoadTruck:
                    var load=carriedPallet;carriedPallet=null;ParkJack();load.onTruck=true;
                    load.transform.SetParent(truck,false);int n=truckLoad.Count;
                    load.transform.localPosition=V((n%2-.5f)*1.76f,.75f,(n/2-.5f)*2.8f);
                    load.transform.localRotation=Quaternion.identity;truckLoad.Add(load);RefreshLoad();Sound(1);break;
                case FreightUse.Drive:
                    driving=true;walker.enabled=false;body.position=truck.position+V(0,1.28f,3.52f);RefreshLoad();
                    Notify("W / S drive · E unload at dispatch · Q exit");break;
                case FreightUse.Deliver:DeliverHeld();break;
            }
        }
        void RunFiller(float dt)
        {
            if(juice<Recipe)return;
            bool bulk=bulkLine;
            if(bulk && (!loadingPallet || loadingPallet.cases.Count>=10 && loadingPallet.cases[9].count==6))return;
            if(!bulk && benchCase && (benchCase.count==6 || FinalCase(benchCase)))return;
            int mode=bulk?2:1;if(mode!=lineMode){lineMode=mode;batchTime=0;}
            float interval=fillLevel switch{1=>.82f,2=>.48f,3=>.39f,_=>.16f};
            batchTime+=dt*lineRate;
            while(batchTime>=interval && juice>=Recipe && LineSpace)
            {
                WineCase c;
                if(bulk)
                {
                    var p=loadingPallet;
                    c=p.cases.Count>0?p.cases[p.cases.Count-1]:null;
                    if(!c || c.count==6)
                    {
                        if(p.cases.Count==10)break;
                        c=NewCase();StackOn(p,c);
                    }
                }
                else
                {
                    if(!benchCase){benchCase=NewCase();ParkCase(benchCase,bench+V(-.09f,0,-.05f));benchCase.atBench=true;}
                    c=benchCase;if(c.count==6)break;
                }
                batchTime-=interval;juice-=Recipe;RecordBottle();FirstVintage();
                SnapBottle(c,heads.position,true);
                if(c.count==6){Seal(c);FloatNumber(c.transform.position+Vector3.up*.48f,"6 / 6",Gold);Sound(1,.42f);}
            }
            batchTime=Mathf.Min(batchTime,interval);liquid.gameObject.SetActive(InVat>.001f);
        }
        void DriveTruck(UnityEngine.InputSystem.Keyboard key,float dt)
        {
            truckTravel=Mathf.Clamp(truckTravel+((key.wKey.isPressed?1:0)-(key.sKey.isPressed?1:0))*dt*3.1f,0,Route);
            truck.position=truckStart+Vector3.forward*truckTravel;body.position=truck.position+V(0,1.28f,3.52f);
            prompt="W / S  Drive     Q  Exit";
            if(truckTravel>=Route-.03f)
            {
                prompt=order>=0?"E  Deliver truckload     Q  Exit":"Select an order at the board · Q exit";
                if(order>=0 && key.eKey.wasPressedThisFrame)
                {
                    for(int i=truckLoad.Count-1;i>=0 && order>=0;i--)DeliverPallet(truckLoad[i]);
                }
            }
            if(key.qKey.wasPressedThisFrame)
            {driving=false;body.position=truck.position+V(1.7f,.04f,3.45f);walker.enabled=true;RefreshLoad();}
        }
        bool AtDock(Vector3 pos)=>Mathf.Abs(pos.x-dispatch.x)<1.6f && Mathf.Abs(pos.z-dispatch.z)<1.83f;
        void YardTick()
        {
            if(comb)
            {
                comb.gameObject.SetActive(pickLevel>=3 && body.position.z>0 && !HandlingFreight && !carrying && !inside && basketHeld);
                if(comb.gameObject.activeSelf){rotor.Rotate(Vector3.right,(90+kick*850)*Time.deltaTime);secondDrum.localRotation=rotor.localRotation;}
            }
            for(int i=pallets.Count-1;i>=0 && order>=0;i--)
            {
                var p=pallets[i];
                if(p!=carriedPallet && !p.onTruck && AtDock(p.transform.position) && p.cases.Count>0)DeliverPallet(p);
            }
            if(basketLevel>=3 && !loadingPallet)
            {
                bool clear=true;foreach(var p in pallets)if(!p.onTruck && (p.transform.position-palletBay).sqrMagnitude<4)clear=false;
                if(clear)SupplyPallet();
            }
            for(int i=cases.Count-1;i>=0;i--)
            {
                var c=cases[i];if(tower.Contains(c) || c==heldCase || c.pallet || c.atBench || c.below)continue;
                if(!c.mass.isKinematic && c.mass.IsSleeping())c.mass.isKinematic=true;
                Vector3 pos=c.transform.position;
                if(pos.y< -1 || Mathf.Abs(pos.x)>22 || pos.z< -14 || pos.z>35)
                    ParkCase(c,bench+Vector3.forward*1.25f-Vector3.up*.8f);
                else if(order>=0 && c.count==6 && Mathf.Abs(pos.x-dispatch.x)<1.55f && Mathf.Abs(pos.z-dispatch.z)<1.75f && pos.y<.85f && c.mass.linearVelocity.sqrMagnitude<.8f && !HasTop(c))
                    PayCase(c);
            }
        }
    }
}
