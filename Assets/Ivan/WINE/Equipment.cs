using UnityEngine;
using static SunpressWinery.CellarShapes;

namespace SunpressWinery
{
    public sealed partial class Sunpress
    {
        readonly int[,] Prices={{12,30,120,840},{12,30,96,600},{12,36,240,1800},{12,120,120,2100}};
        static readonly string[,] Upgrades={
            {"Deep field basket","Vineyard wheelbarrow","Pallet jack & wagon","Four-pallet truck"},
            {"Bunch shears","Bush shaker","Grape vacuum","Cyclone vacuum"},
            {"Cooper's vat","Hydraulic press","Tank press","Industrial crusher"},
            {"Six-head filler","Case line","Pallet filler","High-speed pallet line"}};
        readonly int[] CarrierSizes={100,600,6000,36000,180000}, PressSizes={600,3600,36000,144000,720000};
        readonly int[] CrushPower={6,80,900,9000,60000};
        int fillLevel,bottles,cargoCount,rawCount;
        int Capacity => CarrierSizes[basketLevel];
        int VatCapacity => PressSizes[stompLevel];
        int VatRoom => Mathf.Max(0,VatCapacity-rawCount-Mathf.CeilToInt(InVat-.0001f));
        float FillSeconds => 2.4f/(1+fillLevel)/lineRate;
        float VatScale => 1+.17f*stompLevel;
        bool Barrow => basketLevel>=2;
        Transform vatFrame,wicker,barrow,wheel,tool,tapLever,pressedBadge;
        readonly TextMesh[] shopLabels=new TextMesh[4];
        int Level(int trade)=>trade switch{0=>basketLevel,1=>pickLevel,2=>stompLevel,_=>fillLevel};
        string Offer(int trade)
        {
            int lv=Level(trade);
            if(lv==4)return "";
            string change=trade switch
            {
                0=>CarrierSizes[lv].ToString("N0")+" → "+CarrierSizes[lv+1].ToString("N0")+" grapes",
                1=>PickPower[lv].ToString("N0")+" → "+PickPower[lv+1].ToString("N0")+" / pick",
                2 when lv>=1=>PressRate(lv+1).ToString("N0")+" grapes / sec",
                2=>CrushPower[lv].ToString("N0")+" → "+CrushPower[lv+1].ToString("N0")+" / step",
                _=>FillRates[lv]+" → "+FillRates[lv+1]
            };
            return Upgrades[trade,lv]+"   ·   "+change;
        }
        static string BottleCount(int count)=>count==1?"1 bottle":count+" bottles";
        void Buy(int trade)
        {
            int level=Level(trade);
            if(level>=4){Notify("Fully upgraded");return;}
            int cost=Prices[trade,level];
            if(cash<cost){Notify("Earn $"+(cost-cash)+" more");return;}
            cash-=cost;LogUpgrade(trade,level,cost);
            EquipmentArrival(trade,level);
            switch(trade){case 0:basketLevel++;break;case 1:pickLevel++;break;case 2:stompLevel++;break;case 3:fillLevel++;break;}
            ApplyEquipment();
            Sound(6); Burst(toolsAt[trade],Straw,12);
            FloatNumber(toolsAt[trade],"- $"+cost,Gold);
        }
        Transform Board(Transform parent,string name,Vector3 pos,Vector3 size,string color)
            =>g.Part(parent,name,g.Box,pos,size,color);
        void SetupEquipment()
        {
            wicker=g.Group(null,"Woven basket",Vector3.zero);
            while(basket.childCount>0) basket.GetChild(0).SetParent(wicker,false);
            wicker.SetParent(basket,false);
            barrow=g.Group(basket,"Orchard wheelbarrow",Vector3.zero);
            Board(barrow,"Bed",Vector3.zero,V(.70f,.085f,.86f),Green);
            for(int side=-1;side<=1;side+=2)
            {
                Board(barrow,"Side rail",V(side*.36f,.15f,0),V(.055f,.34f,.93f),Green).localRotation=R(0,0,-side*9);
                Board(barrow,"Beech handle",V(side*.28f,-.07f,-.48f),V(.068f,.075f,.96f),Oak);
                Board(barrow,"Stand",V(side*.26f,-.24f,-.26f),V(.055f,.46f,.055f),Iron);
                Board(barrow,"End board",V(0,.15f,side*.44f),V(.72f,.33f,.045f),Oak);
            }
            wheel=g.Group(barrow,"Front wheel",V(0,-.22f,.44f));
            g.Part(wheel,"Iron tire",g.Drum,Vector3.zero,V(.49f,.11f,.49f),Iron).localRotation=R(0,0,90);
            g.Part(wheel,"Hub",g.Drum,Vector3.zero,V(.19f,.14f,.19f),Oak).localRotation=R(0,0,90);
            Board(wheel,"Spoke",V(.062f,0,0),V(.014f,.43f,.04f),Oak);
            tool=g.Group(pickingHand,"Harvest shears",V(.014f,.08f,.055f));
            for(int i=-1;i<=1;i+=2)
                Board(tool,"Curved blade",V(i*.022f,.05f,0),V(.019f,.13f,.019f),"CFD8BC").localRotation=R(25,0,-i*14);
            for(int i=0;i<2;i++)
                Board(boots.GetChild(i),"Reinforced sole",V(0,-.08f,.13f),V(.25f,.055f,.40f),Iron);
            pressedBadge=Board(vatFrame,"Cooper's brass plate",V(-1.12f,.62f,1.20f),V(.44f,.24f,.025f),"D5AB69");
            tapLever=Board(transform,"High-flow lever",tap+V(-.095f,.18f,0),V(.09f,.07f,.32f),Green);
            SetupBasketPhysics(); BuildPackingYard(); ApplyEquipment();
        }
        Vector3 CarryScale => Barrow?V(.98f+(basketLevel-2)*.2f,1,1.06f):Vector3.one*(basketLevel==0?.41f:.48f);
        Vector3 GroundScale => Barrow?CarryScale:Vector3.one*(basketLevel==0?1:1.18f);
        void ApplyEquipment()
        {
            wicker.gameObject.SetActive(!Barrow);barrow.gameObject.SetActive(Barrow);
            if(basketHeld)
            {
                basket.SetParent(Barrow?body:eye.transform,false);
                basket.localScale=CarryScale; basket.localPosition=Barrow?V(0,.55f,.89f):basketHome;
                basket.localRotation=Quaternion.identity;
            }
            if(!basketHeld) basket.localScale=GroundScale;
            basketBox.size=Barrow?V(.84f,.72f,1.35f):V(.7f,.36f,.7f);
            basketBox.center=Barrow?V(0,-.08f,-.08f):V(0,.15f,0);
            SyncGrapes();
            tool.gameObject.SetActive(pickLevel>=1);
            thumb.localScale=V(.045f,.08f,.048f)*(pickLevel>0?1.16f:1);
            vatFrame.localScale=V(VatScale,1,VatScale);
            liquid.localScale=V(2.14f*VatScale,1,2.14f*VatScale);
            pressedBadge.gameObject.SetActive(stompLevel>0);
            for(int i=0;i<2;i++) boots.GetChild(i).GetChild(2).gameObject.SetActive(stompLevel>0);
            tapLever.gameObject.SetActive(fillLevel>0);tapLever.localScale=V(.09f,.07f,.30f+fillLevel*.11f);
            stream.localScale=V(.034f+fillLevel*.012f,.32f,.034f+fillLevel*.012f);
            UpdateYard();UpdatePress();
            RefreshMarket();
            RefreshLoad();
        }
        void RefreshLoad()
        {
            basket.gameObject.SetActive(!basketHeld || (!inside && !climbing && !HandlingFreight));
            heldBottle.gameObject.SetActive(bottles>0);
        }
        void PoseCarrier(float dt)
        {
            if(!basketHeld) return;
            Vector3 home=Barrow?V(0,.55f,.89f):carrying?V(-.33f,-.46f,.48f):basketHome;
            if(AtStall && !Barrow)home.y=-.49f;
            basket.localPosition=Vector3.Lerp(basket.localPosition,home+V(Mathf.Sin(stride*.5f)*.009f,-kick*.028f,0),1-Mathf.Exp(-dt*12));
            basket.localRotation=R(kick*6+basketTip*47,0,Mathf.Sin(stride*.5f)*1.3f-basketTip*18);
            if(Barrow) wheel.localRotation=R(stride*32,0,0);
        }
    }
}
