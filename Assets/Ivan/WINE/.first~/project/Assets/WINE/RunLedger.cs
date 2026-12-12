using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using static SunpressWinery.CellarShapes;

namespace SunpressWinery
{
    public sealed partial class Sunpress
    {
        [System.Serializable] sealed class Metrics
        {
            public float seconds,firstInteraction=-1,firstBottle=-1,firstUpgrade=-1,lastUpgrade,finish,finalRate;
            public float walking,harvesting,processing,transporting,session;
            public float waitingHarvest,waitingCrush,waitingFill,waitingTransport,waitingShipping;
            public int misses,harvested,produced,crates;
            public bool ended;
            public string bottleneck,summary;
            public List<string> upgrades=new(),orders=new();
            public float[] accepted={-1,-1,-1,-1,-1};
            public List<float> recent=new();
        }
        [System.Serializable] sealed class Load
        {
            public int count,parent;
            public Vector3 pos;
        }
        [System.Serializable] sealed class Snapshot
        {
            public Metrics metrics;
            public int cash,sold,income,fulfilled,offered,active,previous,raw,juice,basket,bottles,reserved;
            public int gifts,kingStock,kingsPicked;
            public bool kingInVat;
            public Vector3 kingPosition;
            public int[] levels,delivered;
            public bool bottle,export,press,line,bulk;
            public float fill,travel;
            public List<int> pending=new(),fruit=new();
            public List<Load> pallets=new(),cases=new(),loose=new();
        }
        Metrics run=new();
        bool ready;
        float nextSave,nextSample;
        string folder;
        string savePath=>Path.Combine(folder,"festival.json");
        string sessionFile;
        static string Clock(float sec)=>((int)sec/60)+":"+((int)sec%60).ToString("00");
        void StartRun()
        {
            folder=Application.persistentDataPath;
            sessionFile="session-"+System.DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+".json";
            MakeMound();SetupFestival();
        }
        void RecordBottle()
        {
            run.produced++;if(run.firstBottle<0)run.firstBottle=run.seconds;
            run.recent.Add(run.seconds);
        }
        float ProductionRate()
        {
            run.recent.RemoveAll(t=>t<run.seconds-300);
            return run.recent.Count*60/Mathf.Max(1,Mathf.Min(300,run.seconds));
        }
        void LogUpgrade(int trade,int lv,int cost)
        {
            if(run.firstUpgrade<0)run.firstUpgrade=run.seconds;
            run.upgrades.Add(Upgrades[trade,lv]+" $"+cost+" at "+Clock(run.seconds)+" (+"+Clock(run.seconds-run.lastUpgrade)+")");
            run.lastUpgrade=run.seconds;
        }
        void StartOrder(int i)
        {
            if(run.accepted[i]<0)run.accepted[i]=run.seconds;
        }
        void FinishOrder(int i)
        {
            run.orders.Add(Clients[i]+" at "+Clock(run.seconds)+" in "+Clock(run.seconds-Mathf.Max(0,run.accepted[i])));
            run.accepted[i]=-1;
        }
        string Bottleneck()=>HandlingFreight || benchCase && benchCase.count==6?"shipping":
            juice>=Recipe || lineOn?"bottling":rawCount>0?"crushing":cargoCount>=Capacity?"transport":"harvest";
        bool TickRun()
        {
            if(!ready)return true;
            if(finale){FinalShot();return true;}
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(Keyboard.current?.f8Key.wasPressedThisFrame==true){tuning=!tuning;Capture(!tuning);}
            if(tuning)return true;
#endif
            if(!playing || intro)return false;
            float dt=Time.deltaTime;
            run.seconds+=dt;run.session+=dt;
            if(HandlingFreight || carrying || cargoCount>0 && momentum.sqrMagnitude>.12f)run.transporting+=dt;
            else if(action==Action.Pick && kick>0)run.harvesting+=dt;
            else if(!inside && momentum.sqrMagnitude>.12f)run.walking+=dt;
            else if(inside || pouring || pressOn || lineOn)run.processing+=dt;
            TickKing(dt);PullSpills(dt);TickMachinery(dt);
            if(run.seconds>=nextSample){nextSample=run.seconds+1;run.bottleneck=Bottleneck();ProductionRate();}
            switch(run.bottleneck)
            {
                case "shipping":run.waitingShipping+=dt;break;
                case "bottling":run.waitingFill+=dt;break;
                case "crushing":run.waitingCrush+=dt;break;
                case "transport":run.waitingTransport+=dt;break;
                default:run.waitingHarvest+=dt;break;
            }
            if(run.seconds>=nextSave){nextSave=run.seconds+12;SaveRun();}
            return false;
        }
        Snapshot SnapshotRun()
        {
            var s=new Snapshot{metrics=run,gifts=gifts,kingStock=kingStock,kingsPicked=kingsPicked,kingInVat=kingInVat,
                kingPosition=king && leap==0?king.position:KingHome,cash=cash,sold=sold,income=income,fulfilled=fulfilled,offered=ordersOffered,
                active=order,previous=previousOrder,raw=rawCount,juice=juice,basket=cargoCount,bottles=bottles,reserved=reserved,
                levels=new[]{basketLevel,pickLevel,stompLevel,fillLevel},delivered=delivered,bottle=bottlePlaced,export=deliveredExport,
                press=pressOn,line=lineOn,bulk=bulkLine,fill=filled,travel=truckTravel};
            if(showing && beat.kind==Moment.Shipment)s.pending.Add(beat.index);
            foreach(var b in stories)if(b.kind==Moment.Shipment)s.pending.Add(b.index);
            foreach(var p in pallets)s.pallets.Add(new Load{parent=p.onTruck?truckLoad.IndexOf(p):p==loadingPallet?-1:-2,pos=p.transform.position});
            // Keep packed order even when a case was picked up and put back on another pallet.
            foreach(var p in pallets)foreach(var c in p.cases)s.cases.Add(new Load{count=c.count,parent=pallets.IndexOf(p)});
            foreach(var c in cases)if(!c.pallet)s.cases.Add(new Load{count=c.count,parent=c==benchCase?-2:c==heldCase?-3:tower.Contains(c)?-4:-1,pos=c.transform.position});
            foreach(var item in floorItems)s.loose.Add(new Load{pos=item.transform.position,count=item.kind==PropKind.Bottle?-1:item.grapes});
            for(int i=0;i<berries.Count;i++)if(berries[i].stock!=berries[i].mature)
            {s.fruit.Add(i);s.fruit.Add(berries[i].stock);s.fruit.Add(Mathf.CeilToInt(berries[i].respawn-Time.time));}
            return s;
        }
        void SaveRun()
        {
            if(!ready || run.seconds<=0)return;
            try
            {
                Directory.CreateDirectory(folder);
                File.WriteAllText(savePath+".tmp",JsonUtility.ToJson(SnapshotRun()));
                if(File.Exists(savePath))File.Replace(savePath+".tmp",savePath,savePath+".bak");
                else File.Move(savePath+".tmp",savePath);
                File.WriteAllText(Path.Combine(folder,sessionFile),JsonUtility.ToJson(run,true));
            }
            catch(System.Exception e){Debug.LogWarning("Save failed "+e.Message);Notify("Could not save");}
        }
        Snapshot ReadRun()
        {
            foreach(var file in new[]{savePath,savePath+".bak"})
            {
                if(!File.Exists(file))continue;
                try
                {
                    var s=JsonUtility.FromJson<Snapshot>(File.ReadAllText(file));
                    if(s?.metrics!=null && s.levels?.Length==4 && s.delivered?.Length==6)return s;
                }
                catch(System.Exception e){Debug.LogWarning("Unreadable save "+e.Message);}
            }
            return null;
        }
        void LoadRun()
        {
            var s=ReadRun();if(s==null)return;
            run=s.metrics;run.session=0;nextSave=run.seconds+12;
            cash=s.cash;sold=s.sold;income=s.income;fulfilled=s.fulfilled;ordersOffered=s.offered;order=s.active;previousOrder=s.previous;
            rawCount=s.raw;juice=s.juice;cargoCount=s.basket;bottles=s.bottles;reserved=s.reserved;filled=s.fill;bottlePlaced=s.bottle;
            pressOn=s.press;lineOn=s.line;bulkLine=s.bulk;truckTravel=s.travel;truck.position=truckStart+Vector3.forward*truckTravel;
            s.delivered.CopyTo(delivered,0);
            for(int i=0;i<ordersOffered;i++){posted[i]=true;if(delivered[i]<Quantities[i]){StartOrder(i);if(order<0)order=i;}}
            foreach(int i in s.pending)ShipOrder(i);
            vintage=run.produced>0;deliveredExport=s.export;expanded=income>=1000 && fulfilled>0 && vintage;legacy=expanded && deliveredExport;
            oldBoards.gameObject.SetActive(!vintage);terraceGate.gameObject.SetActive(!expanded);
            restoration[0].gameObject.SetActive(vintage);restoration[1].gameObject.SetActive(fulfilled>0);
            restoration[2].gameObject.SetActive(expanded);restoration[3].gameObject.SetActive(legacy || run.ended);
            for(int i=0;i<4;i++)if(s.levels[i]>0)
            {
                int n=s.levels[i]-1;
                switch(i){case 0:basketLevel=n;break;case 1:pickLevel=n;break;case 2:stompLevel=n;break;case 3:fillLevel=n;break;}
                RefreshMarket();workshop[i]=Instantiate(samples[i],transform);
                workshop[i].position=V(-7.12f,.93f,-5.7f-i*.68f);workshop[i].rotation=Quaternion.identity;workshop[i].localScale=Vector3.one*.92f;
            }
            basketLevel=s.levels[0];pickLevel=s.levels[1];stompLevel=s.levels[2];fillLevel=s.levels[3];
            ApplyEquipment();UpdateOrders();
            liquid.gameObject.SetActive(InVat>0);liquid.position=vat+Vector3.up*juiceSurface;
            pourBottle.gameObject.SetActive(bottlePlaced);SetFill(bottleFill,filled);
            foreach(var row in s.pallets)
            {
                var p=NewPallet();p.transform.position=row.pos;
                if(row.parent>=0){p.onTruck=true;truckLoad.Add(p);p.transform.SetParent(truck,true);}
                else if(row.parent==-1)loadingPallet=p;
            }
            foreach(var row in s.cases)
            {
                var c=NewCase();for(int n=0;n<row.count;n++)SnapBottle(c,Vector3.zero,false);
                if(row.parent>=0)StackOn(pallets[row.parent],c);
                else if(row.parent==-2){benchCase=c;c.atBench=true;ParkCase(c,bench+V(-.09f,0,-.05f));}
                else if(row.parent==-3)HoldCase(c);
                else if(row.parent==-4){c.shape.enabled=false;c.transform.SetParent(eye.transform,false);tower.Add(c);}
                else ParkCase(c,row.pos);
            }
            ArrangeStack();
            foreach(var row in s.loose)
            {
                if(row.count>0){cargoCount+=row.count;EjectGrape(row.pos,Vector3.zero,row.count);}
                else
                {
                    var t=Bottle(transform,row.pos,out var contents);SetFill(contents,1);
                    var shape=t.gameObject.AddComponent<CapsuleCollider>();shape.center=Vector3.up*.235f;shape.radius=.097f;shape.height=.48f;
                    var item=AttachProp(t,PropKind.Bottle);floorItems.Add(item);item.loose=true;item.last=row.pos;
                }
            }
            for(int k=0;k<s.fruit.Count;k+=3)
            {
                int i=s.fruit[k];var b=berries[i];b.stock=s.fruit[k+1];
                if(b.stock==0){b.respawn=Time.time+Mathf.Max(1,s.fruit[k+2]);ripening.Add(i);fruitBatches[b.batch].matrices[b.slot]=default;}
            }
            gifts=s.gifts;kingsPicked=s.kingsPicked;kingStock=s.kingStock;
            if(kingStock>0)
            {
                PlaceKing(s.kingPosition);kingInVat=s.kingInVat;
                if(kingInVat){kingBody.isKinematic=true;king.GetComponent<SphereCollider>().enabled=false;}
            }
            intro=false;RefreshLoad();Notify("Welcome back");
        }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        bool tuning;
        void BalancePanel(float w,float h)
        {
            GUI.Box(new Rect(w*.5f-254,18,508,555),"F8   ·   Cellar balance   ·   "+run.bottleneck);
            GUILayout.BeginArea(new Rect(w*.5f-230,45,460,510));
            float Slider(string title,float v,float lo,float hi)
            {
                GUILayout.Label(title+"   "+v.ToString("0.##"));
                return GUILayout.HorizontalSlider(v,lo,hi);
            }
            pressRate=Slider("Press speed",pressRate,.2f,6);
            lineRate=Slider("Line speed",lineRate,.2f,6);
            Price=Mathf.RoundToInt(Slider("Sale price",Price,1,100));saleTag.text="+$"+Price;
            CarrierSizes[basketLevel]=Mathf.RoundToInt(Slider("Carrier",Capacity,Mathf.Max(1,cargoCount),360000));
            PressSizes[stompLevel]=Mathf.RoundToInt(Slider("Vat",VatCapacity,Mathf.Max(Recipe,rawCount+juice+reserved),1000000));
            PickPower[pickLevel]=Mathf.RoundToInt(Slider("Grapes per pull",PickPower[pickLevel],1,120000));
            for(int i=0;i<4;i++)if(Level(i)<4)Prices[i,Level(i)]=Mathf.RoundToInt(Slider(Upgrades[i,Level(i)],Prices[i,Level(i)],0,3000));
            if(GUI.changed){RefreshMarket();SyncGrapes();}
            GUILayout.EndArea();
        }
#endif
    }
}
