using UnityEngine;
using static SunpressWinery.CellarShapes;

namespace SunpressWinery
{
    public sealed partial class Sunpress
    {
        Transform king,royalSkin,crown;
        Rigidbody kingBody;
        int kingStock,kingsPicked;
        bool kingInVat,kingKicked;
        float leap,thump,lastNudge;
        Vector3 launchPoint;
        bool KingOut=>kingStock>0 && !kingInVat && king;
        Vector3 KingHome=>V(Bend(6),Elevation(0,6)+.82f,6);

        void MakeKing()
        {
            king=g.Group(transform,"King grape",KingHome);
            royalSkin=g.Part(king,"Velvet skin",g.Fruit,Vector3.zero,V(1.37f,1.34f,1.37f),"8A397C");
            // A little wax bloom and a gold crown make the silhouette readable from the gate.
            for(int i=0;i<8;i++)
            {
                float a=i*Mathf.PI/4;
                g.Part(royalSkin,"Freckle",g.Fruit,V(.43f*Mathf.Sin(a),.18f,.43f*Mathf.Cos(a)),V(.046f,.024f,.046f),"D999C5");
            }
            crown=g.Group(transform,"Harvest crown",Vector3.zero);
            Disc(crown,Vector3.zero,.52f,.115f,Brass);
            Disc(crown,V(0,-.055f,0),.55f,.054f,Oak);
            for(int i=0;i<7;i++)
            {
                float a=i*2*Mathf.PI/7;
                Vector3 p=V(Mathf.Sin(a)*.223f,.09f,Mathf.Cos(a)*.223f);
                Board(crown,"Point",p,V(.164f,.164f,.068f),Brass).localRotation=R(0,a*Mathf.Rad2Deg,45);
                g.Part(crown,"Pearl",g.Fruit,p+Vector3.up*.116f,Vector3.one*.071f,Cream);
            }
            var shape=king.gameObject.AddComponent<SphereCollider>();shape.radius=.67f;
            kingBody=king.gameObject.AddComponent<Rigidbody>();
            kingBody.mass=5;kingBody.linearDamping=.88f;kingBody.angularDamping=.68f;
            kingBody.interpolation=RigidbodyInterpolation.Interpolate;
            kingBody.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            Physics.IgnoreCollision(shape,walker);
            king.gameObject.SetActive(false);crown.gameObject.SetActive(false);
        }
        void PlaceKing(Vector3 p)
        {
            if(!king)MakeKing();
            king.gameObject.SetActive(true);crown.gameObject.SetActive(true);
            king.localScale=Vector3.one;kingBody.isKinematic=false;
            kingBody.position=p;kingBody.linearVelocity=kingBody.angularVelocity=Vector3.zero;
            king.GetComponent<SphereCollider>().enabled=true;
            Physics.IgnoreCollision(king.GetComponent<SphereCollider>(),walker);
            crown.position=p+Vector3.up*.73f;
            leap=0;kingKicked=false;
        }
        void GrowKing()
        {
            if(kingStock>0 || !vintage || pickLevel<1 || kingsPicked>fulfilled)return;
            // Each customer unlocks one new fruit, separate from normal vineyard stock.
            kingStock=Recipe*(basketLevel>=3?10:basketLevel==2?3:1);
            kingStock=Mathf.Min(kingStock,VatCapacity);
            PlaceKing(KingHome);thump=1;
            Notify("A king grape grew on the vineyard path!");Chime(2);Burst(KingHome,Brass,16);
        }
        bool ResolveKing()
        {
            if(!KingOut || leap>0 || HandlingFreight || carrying || !Facing(king.position,3.8f,.90f))return false;
            if((king.position-vat).sqrMagnitude<10 && VatRoom<kingStock && Facing(vat+Vector3.up,4,.85f))return false;
            prompt="Roll king grape    ·    "+kingStock.ToString("N0")+" grapes";
            action=Action.Roll;return true;
        }
        void KickKing()
        {
            if(!KingOut || leap>0)return;
            Vector3 p=kingBody.position;
            if(p.z<.4f && (p-vat).sqrMagnitude<13 && VatRoom<kingStock)
            {Notify("Make room in the vat   ·   "+kingStock.ToString("N0")+" grapes");return;}
            Vector3 toward=p.z>.35f?V(Bend(Mathf.Max(0,p.z-3.5f)),0,p.z-3.5f):vat;
            Vector3 direction=Vector3.ProjectOnPlane(toward-p,Vector3.up).normalized;
            // Steer gently down the curved path so one bad kick never loses the fruit.
            kingBody.linearVelocity=direction*(p.z>0?6.6f:5.5f)+Vector3.up*1.62f;
            kingBody.angularVelocity=Vector3.Cross(Vector3.up,direction)*8;
            kingKicked=true;lastNudge=Time.time;thump=1;kick=1;
            Sound(1,.84f,.67f);Sound(0,.66f,.55f);Burst(p+Vector3.up*.6f,Brass,7);
        }
        void TickKing(float dt)
        {
            if(kingInVat)
            {
                if(rawCount==0){BurstKing();return;}
                king.position=vat+Vector3.up*(juiceSurface+.61f);crown.position=king.position+Vector3.up*.7f;
                return;
            }
            if(!KingOut){if(!inside && !climbing && !driving && !showing)GrowKing();return;}
            Vector3 p=kingBody.position;
            if(leap>0)
            {
                leap=Mathf.Min(1,leap+dt*1.7f);
                king.position=Vector3.Lerp(launchPoint,vat+Vector3.up*(juiceSurface+.61f),leap)+Vector3.up*(1.71f*Mathf.Sin(Mathf.PI*leap));
                if(leap>=1)
                {
                    if(VatRoom<kingStock || inside || climbing || pressOn){PlaceKing(vat+V(0,.85f,2.4f));return;}
                    rawCount+=kingStock;run.harvested+=kingStock;kingsPicked++;kingInVat=true;leap=0;
                    SyncGrapes();Chime(1);Sound(2);Burst(king.position,Brass,18);
                    FloatNumber(vat+Vector3.up*1.6f,"+"+kingStock.ToString("N0"),Gold);
                    Notify("Crown splash   ·   Jump in!");
                }
            }
            else
            {
                if(p.y<-.3f || Mathf.Abs(p.x)>4.1f || p.z>10 || p.z< -7.4f){PlaceKing(KingHome);return;}
                if(kingKicked && p.z>0 && kingBody.linearVelocity.z<-.4f)
                    kingBody.AddForce(Vector3.right*((Bend(p.z)-p.x)*13-kingBody.linearVelocity.x*3),ForceMode.Acceleration);
                if(kingKicked && !inside && !climbing && !pressOn && VatRoom>=kingStock &&
                   Vector3.ProjectOnPlane(p-vat,Vector3.up).magnitude<1.38f*VatScale+1.12f)
                {
                    launchPoint=p;leap=.001f;
                    kingBody.isKinematic=true;king.GetComponent<SphereCollider>().enabled=false;
                    Sound(0,.8f,1.4f);
                }
                else if(!inside && !HandlingFreight && !carrying && momentum.magnitude>2 && Time.time-lastNudge>.8f &&
                        (body.position+Vector3.up*.65f-p).sqrMagnitude<1.06f && Vector3.Dot(momentum,p-body.position)>0)
                    KickKing();
            }
            thump=Mathf.MoveTowards(thump,0,dt*2.7f);
            float squash=.16f*thump*Mathf.Cos(11*thump);
            royalSkin.localScale=V(1.37f+squash,1.34f-squash,1.37f+squash);
            crown.position=king.position+Vector3.up*(.73f+.035f*Mathf.Sin(Time.time*4)-squash*.5f);
            crown.localRotation=R(0,Time.time*38,4*Mathf.Sin(Time.time*3));
        }
        void BurstKing()
        {
            if(!kingInVat)return;
            var at=king.position;
            king.gameObject.SetActive(false);crown.gameObject.SetActive(false);
            Burst(at,Brass,27,1.55f);Burst(at,Plum,27,1.32f);Sound(0,.94f,.47f);Chime(3);
            FloatNumber(at+Vector3.up*.32f,"Royal crush!",Gold);
            kingStock=0;kingInVat=false;
        }
    }
}
