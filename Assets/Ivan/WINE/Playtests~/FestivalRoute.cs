using System.Collections;
using UnityEngine;
using static SunpressWinery.CellarShapes;
namespace SunpressWinery{
public sealed partial class Sunpress
{
    string dir=>System.Environment.GetEnvironmentVariable("WINE_CHECK");
    void Hud(){playing=true;}
    void Verify(bool ok,string msg){if(!ok){Debug.LogError("FAIL "+msg);Application.Quit(1);throw new System.Exception(msg);}}
    IEnumerator Shot(string name){yield return null;Application.onBeforeRender+=Hud;yield return new WaitForEndOfFrame();Application.onBeforeRender-=Hud;playing=false;ScreenCapture.CaptureScreenshot(dir+"/"+name+".png");yield return null;}
    void ClearBeats(){if(showing)FinishBeat();while(stories.Count>0){BeginBeat();FinishBeat();}}
    void Purchase(int t){var l=Level(t);Buy(t);Verify(Level(t)==l+1,"trade "+t+" at "+l+" cash "+cash);ClearBeats();}
    void Travel(float meters){run.seconds+=meters/3.5f+.74f;}
    IEnumerator Fruit(int need)
    {
        int n=0,trips=0;
        while(need>0){
            int goal=Mathf.Min(need,Capacity);
            while(cargoCount<goal){
                target=berries.FindIndex(b=>b.stock>0 && (pickLevel==0?b.pos.z<9:pickLevel==1?b.pos.z>=9 && b.pos.z<21:b.pos.z>=21));
                if(target<0) {foreach(var i in ripening)berries[i].respawn=Time.time-.01f;DrawFruit();continue;}
                int before=cargoCount;Pick();
                Verify(cargoCount>before,"no pick");
                run.seconds+=pickLevel==0?.384f:pickLevel<3?.43f:.48f;
                if(++n%16==0)yield return null;
            }
            Travel(pickLevel==0?15:pickLevel==1?32:55);
            int prior=cargoCount;Dump();trips++;
            Verify(prior>cargoCount,"vat overflow "+rawCount+" "+juice+" "+cargoCount);
            need-=prior-cargoCount;
        }
        Debug.Log("HARVEST "+n+" pulls "+trips+" loads "+Clock(run.seconds));
        if(stompLevel<=1){
            inside=true;boots.gameObject.SetActive(true);body.position=vat+Vector3.up*.24f;
            while(rawCount>0){
                int before=rawCount;
                yield return Footfall(boots.GetChild(0),4);run.seconds+=.72f;
                Verify(rawCount<before,"jump failed");
            }
            inside=false;boots.gameObject.SetActive(false);
        }else{
            View(vat+V(0,0,3.2f),vat+Vector3.up);Verify(action==Action.Press,"press targeting "+action);StartPress();
            while(pressOn){TickMachinery(.18f);run.seconds+=.18f;if(Time.frameCount%3==0 || rawCount%7==0)yield return null;}
        }
        Travel(5);
    }
    void View(Vector3 p,Vector3 at){body.position=p;eye.transform.LookAt(at);Resolve();}
    void ManualSale(){
        if(!bottlePlaced){action=Action.Place;Interact();}
        Fill(3);Verify(filled>=1,"bottle");action=Action.Take;Interact();run.seconds+=4;Travel(11);action=Action.Sell;Interact();ClearBeats();
    }
    IEnumerator Start()
    {
        Application.runInBackground=true;folder=dir+"/save";Debug.Log("Test start "+folder);
        Application.targetFrameRate=60;
        while(!ready)yield return null;
        if(System.Environment.GetEnvironmentVariable("WILD_CHECK")=="1"){yield return WildRoute();yield break;}
        Time.timeScale=3;
        if(!vintage && reserved==0){
            yield return Shot("opening");intro=false;eye.transform.localPosition=playerEye;eye.transform.localRotation=playerRotation;RefreshLoad();
            View(V(0,.04f,-1.45f),V(1.16f,1.2f,.8f));Verify(action==Action.Pick,"first target");
            yield return Shot("start");
            yield return Fruit(600);
            Verify(juice==600 && run.harvested==600,"manual harvest");
            View(V(.3f,.04f,-3.3f),tap);Verify(action==Action.Place,"tap targeting "+action);
            action=Action.Place;Interact();Fill(1);SaveRun();
            Debug.Log("PASS checkpoint 1 "+Clock(run.seconds));Application.Quit();yield break;
        }
        intro=false;
        if(!vintage){
            Verify(reserved==600 && filled>0 && filled<1 && juice==0,"restore tap");
            ManualSale();Verify(cash==12 && order==0,"first sale");Purchase(1);
            for(int i=0;i<3;i++){yield return Fruit(Recipe-juice);ManualSale();Purchase(i==0?0:i==1?2:3);}
            View(V(11.5f,.03f,-.35f),contractAt);yield return Shot("contract");
        }
        if(fulfilled==0 && delivered[0]==6){ClearBeats();Verify(fulfilled==1,"payout");Purchase(1);Purchase(0);Purchase(2);}
        if(fulfilled==1 && delivered[1]==0){View(vat+V(0,0,3.2f),vat+Vector3.up);Verify(action==Action.Enter,"vat targeting");}
        if(truckLoad.Count>0)Verify(truckLoad.Count==2,"truck load");
        for(int i=fulfilled;i<=5;i++)
        {
            Verify(order==i,"order "+order+" wanted "+i);
            Debug.Log("STAGE "+i+" cash "+cash+" "+Clock(run.seconds));
            while(delivered[i]<Quantities[i]){
                Verify(run.produced<1500,"delivery loop");int aboard=truckLoad.Count*60;
                int n=Mathf.Min(fillLevel>=3?60:6,Quantities[i]-delivered[i]-aboard);
                if(n<=0)break;
                if(juice<n*Recipe)yield return Fruit(n*Recipe-juice);
                if(fillLevel>=3 && !loadingPallet)SupplyPallet();
                View(bench+V(-.61f,-.8f,1.8f),linePanel.position);Verify(action==Action.BatchFill,"filler targeting "+action);StartLine();
                Verify(lineOn,"line failed "+i+" "+n);
                int ticks=0;
                while(lineOn){TickMachinery(.1f);run.seconds+=.1f;if(++ticks%16==0)yield return null;Verify(ticks<500,"line");}
                if(fillLevel<3){
                    Verify(benchCase && benchCase.count==6,"full case");HoldCase(benchCase);
                    Travel(25);DeliverHeld();
                    if(i==0){Debug.Log("PASS checkpoint 2");SaveRun();Application.Quit();yield break;}
                }
                else{
                    Verify(loadingPallet.cases[loadingPallet.cases.Count-1].count==6 || FestivalPallet(loadingPallet),"short pallet");View(palletBay+V(0,0,2.1f),palletBay+Vector3.up*.27f);Verify(use==FreightUse.Jack,"jack targeting "+use);OperateFreight();
                    if(i==4 || i==5 && n==60){
                        View(truckStart+V(-3.7f,.04f,0),truckStart+Vector3.up*.75f);Verify(use==FreightUse.LoadTruck,"truck loading "+use);OperateFreight();Travel(13);
                        if(i==4 && truckLoad.Count==2){SaveRun();Debug.Log("PASS checkpoint 3");Application.Quit();yield break;}
                        if(truckLoad.Count==4){for(int j=3;j>=0;j--)DeliverPallet(truckLoad[j]);Travel(26);}
                    }else{Travel(26);DeliverHeld();}
                }
                yield return null;
            }
            if(i==5)break;
            ClearBeats();Verify(fulfilled==i+1,"paid");
            if(i==1){Purchase(1);Purchase(0);}
            if(i==2){Purchase(2);Purchase(3);Purchase(3);}
            if(i==3){Purchase(1);Purchase(0);}
            if(i==4){Purchase(2);Purchase(3);View(V(-1,.03f,-1.2f),vat+Vector3.up);yield return Shot("press");}
        }
        Verify(Remaining==0 && run.ended && run.harvested==run.produced*600+juice+cargoCount+rawCount,"final balance");
        Debug.Log("PASS festival "+run.summary+" "+run.harvested+" "+run.produced+" "+juice);
        yield return Shot("departure");while(!results)yield return null;
        yield return Shot("result");yield return new WaitForSeconds(.45f);Application.Quit();
    }
}}
