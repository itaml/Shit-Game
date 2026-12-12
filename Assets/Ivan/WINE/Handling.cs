using System.Collections.Generic;
using UnityEngine;
using static SunpressWinery.CellarShapes;

namespace SunpressWinery
{
    public sealed partial class Sunpress
    {
        bool basketHeld=true;
        CellarProp basketProp,aimedItem;
        BoxCollider basketBox;
        readonly List<CellarProp> floorItems=new();
        sealed class Puddle
        {
            public Transform shape;
            public float radius,expires;
        }
        readonly List<Puddle> puddles=new();
        Vector3 momentum;
        float nextSpill;
        CellarProp AttachProp(Transform item,PropKind kind)
        {
            var prop=item.gameObject.AddComponent<CellarProp>();
            prop.cellar=this; prop.kind=kind;
            prop.mass=item.gameObject.AddComponent<Rigidbody>();
            prop.mass.mass=kind==PropKind.Basket?1.5f:kind==PropKind.Bottle?.4f:.045f;
            if(kind==PropKind.Grape){prop.mass.linearDamping=.55f;prop.mass.angularDamping=1.6f;}
            prop.mass.interpolation=RigidbodyInterpolation.Interpolate;
            prop.mass.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
            return prop;
        }
        void SetupBasketPhysics()
        {
            basketBox=basket.gameObject.AddComponent<BoxCollider>();basketBox.enabled=false;
            basketProp=AttachProp(basket,PropKind.Basket);basketProp.mass.isKinematic=true;
        }
        void ReleaseLoad(bool throwIt)
        {
            if(HandlingFreight){ReleaseFreight(throwIt);return;}
            if(carrying)
            {
                var origin=heldBottle.position;
                bottles--;RefreshLoad();
                var bottle=Bottle(transform,origin,out var contents);SetFill(contents,1);
                var shape=bottle.gameObject.AddComponent<CapsuleCollider>();
                shape.center=Vector3.up*.235f; shape.radius=.097f; shape.height=.48f;
                var prop=AttachProp(bottle,PropKind.Bottle); floorItems.Add(prop);
                Launch(prop,throwIt); return;
            }
            if(!basketHeld) return;
            basketHeld=false; basket.SetParent(transform,true);basket.localScale=GroundScale;
            basket.rotation=R(0,yaw,0);basketBox.enabled=true;
            Launch(basketProp,throwIt); Sound(1,.48f);
        }
        void Launch(CellarProp prop,bool throwIt)
        {
            Vector3 position;
            if(throwIt)
                position=body.position+Vector3.up*(prop.kind==PropKind.Basket?1f:1.28f)+body.forward*.75f;
            else if(prop.kind==PropKind.Basket)
                position=body.position+body.forward*.94f+Vector3.up*(Barrow?.54f:.12f);
            else position=body.position+body.forward*.68f+Vector3.up*.13f;
            prop.transform.position=position;prop.last=position;
            prop.mass.isKinematic=false;prop.loose=true;prop.thrown=throwIt;
            prop.mass.linearVelocity=throwIt?eye.transform.forward*(prop.kind==PropKind.Basket?5.8f:8)+Vector3.up*2:Vector3.zero;
            prop.mass.angularVelocity=throwIt?body.right*5:Vector3.zero;
            prop.mass.WakeUp();
        }
        void LiftBasket()
        {
            basketProp.loose=false;basketProp.mass.isKinematic=true;basketBox.enabled=false;
            basketHeld=true;ApplyEquipment(); Sound(1,.5f);
        }
        bool AimedAtProp(Vector3 p,float radius)
        {
            Vector3 d=p-eye.transform.position;
            float depth=Vector3.Dot(d,eye.transform.forward);
            return depth>.05f && d.sqrMagnitude<8.5f && d.sqrMagnitude-depth*depth<Mathf.Pow(radius+.045f*depth,2);
        }
        bool ResolveLooseItems()
        {
            aimedItem=null;
            if(!carrying && !basketHeld && AimedAtProp(basket.position+Vector3.up*.15f,Barrow?.58f:.40f))
            {action=Action.CollectBasket;prompt=Barrow?"Take wheelbarrow":"Lift basket";return true;}
            float nearest=float.MaxValue;
            foreach(var item in floorItems)
            {
                if(item.kind==PropKind.Grape && (!basketHeld || carrying || cargoCount>=Capacity)) continue;
                if(item.kind==PropKind.Bottle && bottles>=1) continue;
                Vector3 p=item.transform.position+item.transform.up*(item.kind==PropKind.Bottle?.20f:0);
                float dist=(eye.transform.position-p).sqrMagnitude;
                if(dist<nearest && AimedAtProp(p,.14f)){nearest=dist;aimedItem=item;}
            }
            if(!aimedItem) return false;
            action=aimedItem.kind==PropKind.Grape?Action.RecoverGrape:Action.RecoverBottle;
            prompt=action==Action.RecoverGrape?"Scoop "+aimedItem.grapes+" grapes":"Pick up bottle";return true;
        }
        void RemoveLoose(CellarProp item)
        {
            item.loose=false;floorItems.Remove(item);Destroy(item.gameObject);
        }
        void RecoverItem()
        {
            var tr=aimedItem.transform;
            if(aimedItem.kind==PropKind.Bottle)
            {
                floorItems.Remove(aimedItem); aimedItem.loose=false;Destroy(tr.gameObject);bottles++;RefreshLoad();Sound(3);return;
            }
            int accepted=Mathf.Min(Capacity-cargoCount,aimedItem.grapes);
            cargoCount+=accepted;aimedItem.grapes-=accepted;
            FlyGrapes(tr.position,basket,CargoSpot(0),accepted);SyncGrapes();
            if(aimedItem.grapes==0)RemoveLoose(aimedItem);Sound(0,.63f);
        }
        void TossGrape()
        {
            if(cargoCount==0){Notify("Pick a grape first");return;}
            Vector3 from=eye.transform.position+body.forward*.42f+Vector3.down*.14f;
            Vector3 velocity=eye.transform.forward*7.5f+Vector3.up*1.35f;
            Vector3 aim=vat+Vector3.up*1.12f;
            if(VatRoom>0 && Facing(aim,6,.962f))
            {
                float flight=Mathf.Clamp(Vector3.Distance(from,aim)/6,.32f,.92f);
                velocity=(aim-from)/flight-Physics.gravity*(.5f*flight);
            }
            EjectGrape(from,velocity);Sound(0,.48f,1.3f);
        }
        void TipHeld()
        {
            if(cargoCount==0){Notify("Basket empty");return;}
            if(Facing(vat+Vector3.up*.85f,3.55f,.65f))
            {
                if(VatRoom>0) Dump();else Notify("Vat full · bottle some juice");
                return;
            }
            Spill(cargoCount,basket.position+body.forward*.36f,body.forward*1.8f);
            StartCoroutine(Tip());
        }
        void EjectGrape(Vector3 from,Vector3 velocity,int amount=1)
        {
            CellarProp nearest=null;float best=float.MaxValue;int bodies=0;
            foreach(var item in floorItems)
            {
                if(item.kind!=PropKind.Grape)continue;
                bodies++;float sq=(item.transform.position-from).sqrMagnitude;
                if(sq<best){best=sq;nearest=item;}
            }
            if(bodies>=48 && nearest)
            {
                if(best>1.5f){Notify("Collect a spilled pile to free a throw");return;}
                nearest.grapes+=amount;
            }
            else
            {
                var item=g.Part(transform,"Spilled harvest",g.Fruit,from,Vector3.one*Mathf.Lerp(.15f,.34f,Mathf.Clamp01(amount/80f)),Plum);
                item.gameObject.AddComponent<SphereCollider>().radius=.49f;
                var prop=AttachProp(item,PropKind.Grape);prop.grapes=amount;prop.attractAfter=Time.time+1.25f;
                prop.last=from;prop.loose=true;floorItems.Add(prop);
                prop.mass.linearVelocity=velocity;prop.mass.angularVelocity=Random.insideUnitSphere*7;
            }
            cargoCount-=amount;SyncGrapes();
        }
        void Spill(int count,Vector3 from,Vector3 velocity)
        {
            count=Mathf.Min(count,cargoCount);
            int before=cargoCount,remaining=count;
            for(int i=Mathf.Min(8,count);i>0;i--)
            {
                int amount=remaining/i;remaining-=amount;
                EjectGrape(from+Random.insideUnitSphere*.13f,velocity+Random.insideUnitSphere*1.4f+Vector3.up*1.15f,amount);
            }
            int spilled=before-cargoCount;
            if(spilled>0){Sound(2,.52f,1.2f);FloatNumber(from,spilled.ToString("N0")+" spilled",Milk);}
        }
        bool OverVat(Vector3 world)
        {
            Vector3 delta=world-vat;
            return delta.x*delta.x+delta.z*delta.z<Mathf.Pow(1.02f*VatScale,2);
        }
        internal void TrackFlight(CellarProp prop)
        {
            var p=prop.transform.position;
            if(prop.kind==PropKind.Grape && VatRoom>0 && prop.last.y>=1.22f && p.y<=1.22f)
            {
                var crossing=Vector3.Lerp(prop.last,p,Mathf.InverseLerp(prop.last.y,p.y,1.22f));
                if(OverVat(crossing)){CatchGrape(prop,crossing);return;}
            }
            if(prop.kind==PropKind.Basket)
            {
                if(cargoCount>0 && Vector3.Dot(prop.transform.up,Vector3.up)<.3f && Time.time>=nextSpill)
                {nextSpill=Time.time+.12f;Spill(Mathf.Max(1,cargoCount/3),p+Vector3.up*.40f,prop.mass.linearVelocity*.6f);}
                if(Mathf.Abs(p.x)>21.5f || p.z< -13.6f || p.z>34.5f || p.y< -1 || (p.y>2.65f && prop.mass.IsSleeping()))
                {
                    prop.mass.position=V(0,.75f,-2);prop.mass.linearVelocity=Vector3.zero;prop.mass.angularVelocity=Vector3.zero;
                    prop.mass.WakeUp();Notify("Carrier returned to the winery yard");
                }
            }
            else if(p.y< -2 || Mathf.Abs(p.x)>24 || p.z< -16 || p.z>38)
            {floorItems.Remove(prop);prop.loose=false;Destroy(prop.gameObject);}
        }
        void CatchGrape(CellarProp prop,Vector3 hit)
        {
            int count=Mathf.Min(prop.grapes,VatRoom);rawCount+=count;prop.grapes-=count;
            if(prop.grapes==0)RemoveLoose(prop);
            else {prop.mass.position=vat+Vector3.forward*(1.4f*VatScale)+Vector3.up*.25f;prop.mass.linearVelocity=Vector3.zero;}
            SyncGrapes();Sound(2,.35f,1.3f);FloatNumber(hit,"+"+count+" vat",Milk);
        }
        internal void Impact(CellarProp prop,Collision hit)
        {
            if(hit.contactCount==0)return;
            Vector3 p=hit.GetContact(0).point;float speed=hit.relativeVelocity.magnitude;
            if(prop.kind==PropKind.Bottle && speed>(prop.thrown?2.3f:4.7f))
            {
                prop.loose=false;floorItems.Remove(prop);Destroy(prop.gameObject);
                Burst(p,"B6D7BC",15);Burst(p,Must,11);Sound(7,.95f);Sound(2,.67f);
                MakePuddle(p,.78f);Notify("Bottle shattered");return;
            }
            if(prop.kind==PropKind.Basket && prop.thrown && speed>2.6f)
            {
                prop.thrown=false;Spill(Mathf.CeilToInt(cargoCount*.45f),prop.transform.position+Vector3.up*.48f,Vector3.up*.4f);
                Sound(1,.8f,.78f);
            }
            if(prop.kind==PropKind.Grape && VatRoom>0 && OverVat(p) && p.y>1.03f && hit.GetContact(0).normal.y>.45f)
                CatchGrape(prop,p);
        }
        void MakePuddle(Vector3 at,float radius)
        {
            if(!Physics.Raycast(at+Vector3.up*.12f,Vector3.down,out var ground,4))return;
            Vector3 p=ground.point+Vector3.up*.019f;
            // Small breakages on a shelf drip onto the yard beside it.
            if(p.y>.25f)p=V(at.x,.024f,at.z+.32f);
            if(puddles.Count>=20){Destroy(puddles[0].shape.gameObject);puddles.RemoveAt(0);}
            var stain=g.Part(transform,"Spilled wine",g.Drum,p,V(radius*2,.012f,radius*1.6f),"A34463");
            stain.rotation=R(0,Random.Range(0f,180f),0);
            puddles.Add(new Puddle{shape=stain,radius=radius,expires=Time.time+70});
        }
        void MoveOutside(Vector3 wish,bool running,float dt)
        {
            bool slick=false;
            for(int i=puddles.Count-1;i>=0;i--)
            {
                var patch=puddles[i];
                if(Time.time>=patch.expires){Destroy(patch.shape.gameObject);puddles.RemoveAt(i);continue;}
                if((patch.shape.position-body.position).sqrMagnitude<patch.radius*patch.radius)slick=true;
            }
            float speed=(running?5.3f:3.35f)*FreightSpeed;
            momentum=Vector3.MoveTowards(momentum,body.TransformDirection(wish.normalized)*speed,dt*(slick?3.2f:38));
            Vector3 next=body.position+momentum*dt;
            if(Mathf.Abs(next.x)>22)momentum.x=0;
            if(next.z< -14 || next.z>35)momentum.z=0;
            walker.Move((momentum+Vector3.down*2)*dt);stride+=momentum.magnitude*dt*2.7f;
            eye.transform.localPosition=Vector3.up*(1.59f+Mathf.Sin(stride)*.004f*momentum.magnitude);
            if(!running || momentum.sqrMagnitude<4)return;
            for(int i=floorItems.Count-1;i>=0;i--)
            {
                var item=floorItems[i];if(item.kind!=PropKind.Grape || (item.transform.position-body.position).sqrMagnitude>.14f)continue;
                var p=item.transform.position;item.loose=false; floorItems.RemoveAt(i); Destroy(item.gameObject);
                MakePuddle(p,.34f);Sound(2,.45f);Burst(p,Must,4);
            }
        }
    }
}
