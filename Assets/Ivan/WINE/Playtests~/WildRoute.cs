using System.Collections;
using UnityEngine;
using static SunpressWinery.CellarShapes;

namespace SunpressWinery
{
    // Focused fixture. In contrast with the festival route this jumps straight to the
    // shears unlock and runs real rigidbody steps on the hillside.
    public sealed partial class Sunpress
    {
        IEnumerator WildRoute()
        {
            intro=false;eye.transform.localPosition=playerEye;eye.transform.localRotation=playerRotation;RefreshLoad();
            Time.timeScale=1;run.seconds=100;
            if(kingInVat)
            {
                Verify(rawCount==Recipe && kingStock==Recipe && gifts==Domino,"saved king and gift");
                int before=run.harvested;
                inside=true;body.position=vat+Vector3.up*.24f;boots.gameObject.SetActive(true);
                yield return Footfall(boots.GetChild(0),4);
                Verify(juice==Recipe && rawCount==0 && kingStock==0 && before==run.harvested,"royal crush");
                fulfilled=2;OfferGift();SelectGift(Spring);
                rawCount=Recipe;juice=0;SyncGrapes();
                basket.gameObject.SetActive(false);eye.transform.localRotation=R(68,0,0);Resolve();
                MoveInVat(Vector3.zero,false,false,.016f);
                yield return new WaitForSeconds(.6f);yield return Shot("mound");
                MoveInVat(Vector3.zero,false,true,.04f);
                MoveInVat(Vector3.zero,false,true,.04f);
                Verify(rebounded,"double jump");
                for(int i=0;i<60 && jumpHeight>0;i++)MoveInVat(Vector3.zero,false,false,.025f);
                yield return new WaitForSeconds(.21f);yield return Shot("splash");yield return new WaitForSeconds(.28f);
                Verify(juice==32*CrushPower[stompLevel],"mega stomp");
                inside=false;body.position=V(0,.1f,-1.5f);fulfilled=3;OfferGift();SelectGift(Magnet);
                cargoCount=20;EjectGrape(body.position+Vector3.forward*.6f,Vector3.zero,20);
                floorItems[0].attractAfter=0;PullSpills(.03f);
                Verify(cargoCount==20 && floorItems.Count==0 && gifts==7,"magnet");
                Debug.Log("PASS restore, royal crush, mega stomp, magnet");Application.Quit();yield break;
            }
            vintage=true;run.produced=1;run.harvested=600;pickLevel=1;ApplyEquipment();
            View(V(0,.04f,-.5f),V(1.15f,1.3f,.82f));
            target=berries.FindIndex(b=>b.shade==4 && b.pos.x>0 && b.pos.x<1.6f && b.pos.z<3);
            int Stock(){int sum=0;foreach(var b in berries)sum+=b.stock;return sum;}
            int stock=Stock();
            Verify(target>=0,"coral berry");
            View(V(.22f,.03f,.06f),berries[target].pos);
            Verify(action==Action.Pick && berries[target].shade==4,"aim at coral");
            yield return Shot("coral");
            Capture(true);Pick();
            yield return new WaitForSeconds(.57f);
            Capture(false);
            Verify(chainLinks>=3 && run.harvested==cargoCount+600 && cargoCount<=Capacity && stock-Stock()==cargoCount,"cascade count "+chainLinks);
            yield return Shot("cascade");
            cargoCount=0;SyncGrapes();
            GrowKing();yield return new WaitForSeconds(1.25f);
            View(V(Bend(3),Elevation(0,3)+.02f,2.77f),king.position);
            Verify(action==Action.Roll,"aim at king "+action);
            yield return Shot("king");
            int kicks=0;
            while(kicks<8 && !kingInVat)
            {
                if(leap==0){KickKing();kicks++;}
                for(float t=0;t<1.1f && !kingInVat;t+=Time.deltaTime){TickKing(Time.deltaTime);yield return null;}
                Debug.Log("ROLL "+king.position+" "+leap);
            }
            Verify(kingInVat && rawCount==Recipe,"king arrival "+king.position);
            View(vat+V(0,.05f,2.9f),vat+Vector3.up*.91f);yield return Shot("vat");
            fulfilled=1;OfferGift();yield return Shot("gifts");SelectGift(Domino);
            SaveRun();Debug.Log("PASS cascade, king, gift. Kicks "+kicks);Application.Quit();
        }
    }
}
