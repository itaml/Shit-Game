using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static SunpressWinery.CellarShapes;

namespace SunpressWinery
{
    public sealed partial class Sunpress
    {
        sealed class Berry
        {
            public Vector3 pos;
            public float size, respawn;
            public int shade, batch, slot, stock, mature;
            public Matrix4x4 Matrix => Matrix4x4.TRS(pos,Quaternion.identity,V(size,size*1.08f,size));
        }
        sealed class Batch
        {
            public Material material;
            public Matrix4x4[] matrices;
        }
        readonly List<Berry> berries=new();
        readonly List<Batch> fruitBatches=new();
        readonly string[] skins={Plum,"784071","543057",Brass,Spark};
        readonly List<int> ripening=new();
        readonly List<Berry> coral=new();
        readonly Matrix4x4[] glints=new Matrix4x4[96];
        Batch coralBatch;
        // Near blocks expose individual berries. Dense estate blocks use one mesh per fruiting spray.
        // Stock belongs to the field, so changing tools never multiplies an existing harvest.
        void AddBerry(Vector3 pos,float scale,int shade)
        {
            if(berries.Count%198==95)shade=3;
            else if(berries.Count%24==2 || berries.Count%24==14)shade=4;
            int stock=pos.z<9?1:pos.z<21?6:600;
            berries.Add(new Berry{pos=pos,size=scale*(stock==1?1:stock==6?1.18f:1.55f),shade=shade,stock=stock,mature=stock});
        }
        static readonly string[] PickPrompts={"Pick one grape","Clip bunch","Shake bush","Hold · grape vacuum","Hold · cyclone vacuum"};
        readonly int[] PickPower={1,36,600,6000,60000};
        void PrepareFruit()
        {
            for(int shade=0;shade<skins.Length;shade++)
            {
                var group=berries.FindAll(b=>b.shade==shade);
                for(int start=0;start<group.Count;start+=1023)
                {
                    var batch=new Batch{material=g.Paint(skins[shade]),matrices=new Matrix4x4[Mathf.Min(1023,group.Count-start)]};
                    for(int i=0;i<batch.matrices.Length;i++)
                    {
                        var berry=group[start+i]; berry.batch=fruitBatches.Count; berry.slot=i;
                        batch.matrices[i]=berry.Matrix;
                    }
                    if(shade==4){coral.AddRange(group);coralBatch=batch;}
                    fruitBatches.Add(batch);
                }
            }
        }
        void DrawFruit()
        {
            DrawMound();
            for(int i=ripening.Count-1;i>=0;i--)
            {
                var b=berries[ripening[i]];
                if(b.respawn>Time.time) continue;
                b.respawn=0;b.stock=b.mature; fruitBatches[b.batch].matrices[b.slot]=b.Matrix; ripening.RemoveAt(i);
            }
            DrawCoral();
            foreach(var batch in fruitBatches)
                Graphics.RenderMeshInstanced(new RenderParams(batch.material){shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off,receiveShadows=true},g.Fruit,0,batch.matrices);
        }
        void DrawCoral()
        {
            if(coralBatch==null)return;
            coralBatch.material=g.Paint(SparkReady?Spark:Plum);
            if(!SparkReady || inside || !basketHeld)return;
            int n=0;
            var camera=eye.transform;
            foreach(var b in coral)
            {
                if(b.stock==0 || (b.pos-body.position).sqrMagnitude>45)continue;
                float glow=Mathf.Max(0,Mathf.Sin(Time.time*4+b.slot*1.72f));
                if(glow<.1f || n+2>glints.Length)continue;
                var p=b.pos+(camera.position-b.pos).normalized*b.size*.52f+camera.up*b.size*.33f;
                var rotation=camera.rotation*R(0,0,glow*22);
                float s=b.size*glow;
                glints[n++]=Matrix4x4.TRS(p,rotation,V(.55f*s,.083f*s,.083f*s));
                glints[n++]=Matrix4x4.TRS(p,rotation,V(.083f*s,.78f*s,.083f*s));
            }
            if(n>0)Graphics.RenderMeshInstanced(new RenderParams(g.Paint(Cream)){shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off},g.Fruit,0,glints,n);
        }
        int FindFruit()
        {
            Vector3 from=eye.transform.position, forward=eye.transform.forward;
            int best=-1; float score=float.MaxValue;
            for(int i=0;i<berries.Count;i++)
            {
                var b=berries[i]; if(b.respawn>0) continue;
                Vector3 v=b.pos-from; float sq=v.sqrMagnitude;
                if(sq>(pickLevel>=3?52f:12.25f)*(Gift(Magnet)?2:1)) continue;
                float offset=Bend(b.pos.z);
                float rowX=(Mathf.Round((b.pos.x-offset)/3.25f+5.5f)-5.5f)*3.25f+offset;
                if((b.pos.x-rowX)*(from.x-rowX)<0) continue;
                float along=Vector3.Dot(v,forward); if(along<=0) continue;
                float off=Mathf.Max(0,sq-along*along);
                if(off>Mathf.Pow((pickLevel>=3?.7f:.19f)+along*.09f,2)) continue;
                float rank=off/sq+sq*.00009f;
                if(SparkReady && b.shade==4)rank*=.48f;
                if(rank<score) {best=i; score=rank;}
            }
            return best;
        }
        Vector3 CargoSpot(int index)
        {
            if(Barrow)
            {
                int cols=basketLevel==2?5:6;
                int row=index/cols%6,layer=index/(cols*6);
                return V((index%cols-(cols-1)*.5f)*(.58f/cols),.10f+layer*.091f,(row-2.5f)*.128f);
            }
            int perLayer=basketLevel==0?7:10;
            float a=index*2.39996f, r=.241f*Mathf.Sqrt(((index%perLayer)+.5f)/perLayer);
            return V(Mathf.Cos(a)*r,.11f+.086f*(index/perLayer),Mathf.Sin(a)*r);
        }
        void Pick()
        {
            if(target<0 || !basketHeld || cargoCount>=Capacity)return;
            bool spark=false;
            int group=pickLevel switch{0=>1,1=>6,2=>24,3=>264,_=>528};
            int start=target/group*group, span=Mathf.Min(group,berries.Count-start);
            int budget=Mathf.Min(Capacity-cargoCount,PickPower[pickLevel]),picked=0;
            Vector3 from=berries[target].pos;
            for(int n=0;n<span && picked<budget;n++)
            {
                int index=start+(target-start+n)%span;
                int amount=TakeFruit(index,budget-picked);
                if(amount>0 && berries[index].shade==4)spark=true;
                picked+=amount;
            }
            if(picked==0)return;
            bool unlocked=SparkReady;
            run.harvested+=picked;cargoCount+=picked;SyncGrapes();
            if(unlocked && !cascading && cargoCount<Capacity && (spark || Gift(Domino)))StartCoroutine(Cascade(from));
            FlyGrapes(from,basket,CargoSpot(Mathf.Max(0,Visible(cargoCount,Capacity)-1)),picked);
            if(pluckMotion!=null)StopCoroutine(pluckMotion);
            pluckMotion=pickLevel<3?StartCoroutine(Pluck(from)):null;
            Burst(from,"AA7397",3+Mathf.Min(picked,8),.55f);Sound(0,.82f,1+cargoCount%6*.035f);
            StartCoroutine(HarvestSounds(Mathf.Min(6,picked)));FloatNumber(from,"+"+picked.ToString("N0"),Milk);kick=1;
            pickReady=Time.time+(pickLevel==0?.23f:pickLevel>=3?.44f:.16f);
            if(cargoCount==Capacity){Notify(!unlocked && SparkReady?"Coral grapes now start cascades":Barrow?"Hauler full":"Basket full");Chime(0);}
        }
        IEnumerator HarvestSounds(int count)
        {
            if(count>1){yield return new WaitForSeconds(.045f);Sound(0,.45f,1.28f);}
            yield return new WaitForSeconds(.15f);Sound(1,.23f+count*.035f,1.35f);
        }
        const int Samples=36;
        static int Visible(int amount,int capacity)=>Mathf.Min(amount,Mathf.CeilToInt(Samples*Mathf.Sqrt((float)amount/capacity)));
        void SyncGrapes()
        {
            DisplayPile(cargo,basket,cargoCount,Capacity,true);
            DisplayPile(loose,transform,rawCount,VatCapacity,false);
        }
        void DisplayPile(List<Transform> pile,Transform parent,int amount,int capacity,bool inBasket)
        {
            int visible=Visible(amount,capacity);
            while(pile.Count<visible)
                pile.Add(g.Part(parent,"Fruit pile",g.Fruit,Vector3.zero,Vector3.one,skins[pile.Count%3]));
            for(int i=0;i<pile.Count;i++)
            {
                var fruit=pile[i];fruit.gameObject.SetActive(i<visible);
                if(i>=visible)continue;
                if(inBasket)
                {
                    fruit.localPosition=CargoSpot(i);
                    fruit.localScale=Vector3.one*(Barrow?.14f:.125f);
                }
                else
                {
                    float angle=i*2.39996f,rad=.87f*VatScale*Mathf.Sqrt(((i*17%Samples)+.5f)/Samples);
                    fruit.position=vat+V(Mathf.Sin(angle)*rad,juiceSurface+.09f+PileHeight,Mathf.Cos(angle)*rad);
                    fruit.localScale=Vector3.one*Mathf.Lerp(.15f,.23f,(float)amount/capacity);
                }
            }
        }
        readonly Stack<Transform> transitPool=new();
        int activeFlights;
        void FlyGrapes(Vector3 from,Transform parent,Vector3 localEnd,int quantity)
        {
            int count=Mathf.Min(quantity,pickLevel>=4?42:pickLevel>=3?24:7,72-activeFlights);
            for(int i=0;i<count;i++)StartCoroutine(Flight(from,parent,localEnd,i));
        }
        IEnumerator Flight(Vector3 from,Transform parent,Vector3 end,int i)
        {
            activeFlights++;
            var fruit=transitPool.Count>0?transitPool.Pop():g.Part(transform,"Flying fruit",g.Fruit,from,Vector3.one*.12f,Plum);
            fruit.gameObject.SetActive(true);fruit.position=from;
            bool suction=pickLevel>=3 && parent==basket;
            Vector3 scatter=Random.insideUnitSphere*(suction?.45f:.09f);
            if(suction)from+=scatter;
            for(float t=0;t<1;t+=Time.deltaTime/(.23f+i*.009f))
            {
                float angle=t*10+i*2.4f;
                Vector3 swirl=suction?eye.transform.TransformDirection(V(Mathf.Sin(angle),Mathf.Cos(angle),0))*.28f:Vector3.zero;
                fruit.position=Vector3.Lerp(from,parent.TransformPoint(end),t)+Mathf.Sin(t*Mathf.PI)*(Vector3.up*.29f+scatter+swirl);
                yield return null;
            }
            fruit.gameObject.SetActive(false);transitPool.Push(fruit);activeFlights--;
        }
        IEnumerator FlyTo(Transform item,Vector3 from,Transform parent,Vector3 to,float duration,float arc)
        {
            for(float t=0;t<1;t+=Time.deltaTime/duration)
            {
                if(!item || item.parent!=parent) yield break;
                float ease=1-(1-t)*(1-t);
                item.position=Vector3.Lerp(from,parent.TransformPoint(to),ease)+Vector3.up*(Mathf.Sin(t*Mathf.PI)*arc);
                yield return null;
            }
            if(item && item.parent==parent) item.localPosition=to;
        }
        void Dump()
        {
            int count=Mathf.Min(cargoCount,VatRoom);
            if(count==0)return;
            cargoCount-=count;rawCount+=count;PourPile(count);
            FlyGrapes(basket.position,transform,vat+Vector3.up*.60f,count);SyncGrapes();
            FloatNumber(vat+Vector3.up*1.35f,"+"+count.ToString("N0")+" grapes",Milk);
            Notify(cargoCount>0?"Vat full · "+cargoCount+" left":"Harvest tipped");Sound(2);StartCoroutine(Tip());
        }
        IEnumerator Tip()
        {
            for(float t=0;t<1;t+=Time.deltaTime*2.3f)
            {
                basketTip=Mathf.Sin(t*Mathf.PI);
                yield return null;
            }
            basketTip=0;
        }
        float jumpHeight,jumpSpeed;
        bool rebounded;
        void MoveInVat(Vector3 wish,bool running,bool jump,float dt)
        {
            Vector3 offset=Vector3.ProjectOnPlane(body.position-vat,Vector3.up);
            offset+=body.TransformDirection(wish.normalized)*(running?2.45f:1.28f)*dt;
            offset=Vector3.ClampMagnitude(offset,.80f*VatScale);
            body.position=vat+offset+Vector3.up*.24f;
            if(jump && jumpHeight>0 && Gift(Spring) && !rebounded)
            {rebounded=true;jumpSpeed=3.95f;Sound(0,.6f,1.46f);FloatNumber(body.position+Vector3.up,"Bounce!",Gold);}
            if(jump && jumpHeight<=0){rebounded=false;jumpSpeed=3.10f;Sound(1,.24f,1.35f);}
            if(jumpHeight>0 || jumpSpeed>0)
            {
                jumpSpeed-=dt*10.8f;jumpHeight+=jumpSpeed*dt;
                if(jumpHeight<=0){jumpHeight=jumpSpeed=0;stompReady=0;Stomp(rebounded?6:4);rebounded=false;}
            }
            else if(wish.sqrMagnitude>0)Stomp(running?2:1);
            eye.transform.localPosition=Vector3.up*(1.59f+jumpHeight-cameraDip);
            boots.localPosition=Vector3.up*(Mathf.Max(0,liquid.position.y-.32f)+PileHeight+jumpHeight);
        }
        float cameraDip;
        void Stomp(int force)
        {
            if(Time.time<stompReady)return;
            stompReady=Time.time+(force==1?.40f:force==2?.29f:.38f);
            var foot=boots.GetChild(leftFoot?0:1);leftFoot=!leftFoot;
            StartCoroutine(Footfall(foot,force));
        }
        IEnumerator Footfall(Transform foot,int force)
        {
            Vector3 home=foot.localPosition;
            Vector3 center=foot.position;
            Transform struck=null;
            float reach=(force>=4?2.3f:force==2?.92f:.72f)*VatScale;
            float best=reach*reach;
            foreach(var grape in loose)
            {
                if(!grape.gameObject.activeSelf)continue;
                float distance=Vector3.ProjectOnPlane(grape.position-foot.position,Vector3.up).sqrMagnitude;
                if(distance<best){best=distance;center=grape.position;struck=grape;}
            }
            Vector3 impact=foot.parent.InverseTransformPoint(center);
            impact.y=home.y-.065f;
            for(float t=0;t<1;t+=Time.deltaTime*10)
            {
                foot.localPosition=Vector3.Lerp(home,impact,t)+Vector3.up*(.24f*Mathf.Sin(t*Mathf.PI));
                yield return null;
            }
            foot.localPosition=impact;
            int strength=(force==6?32:force==4?9:force)*CrushPower[stompLevel];
            if(kingInVat && force>=4)strength=Mathf.Max(strength,kingStock);
            int count=struck?Mathf.Min(rawCount,strength):0;
            rawCount-=count;
            if(count>0)
            {
                FloatNumber(center+Vector3.up*.14f,"+"+WineVolume(count),Gold);
                if(force>=2)Sound(1,.38f+Mathf.Min(count,10)*.025f,.8f);
                juice+=count; liquid.gameObject.SetActive(true);
                center.y=Mathf.Max(juiceSurface,liquid.position.y)+PileHeight+.12f;
                Splash(center,force,count);if(force>=4)Shockwave(center,force==6);
                BurstKing();
                if(force==6){Burst(center,Brass,17,1.5f);Chime(1);}
                PulsePile(center,force);
                if(count>=6)
                {
                    Burst(center+Vector3.up*.08f,"C84670",Mathf.Min(count,15),1.25f);
                    Sound(0,.45f,.68f);
                }
                Burst(center,Must,Mathf.Min(10,count));
                CompressFruit(struck,center,force);
                Sound(2,.70f+Mathf.Min(count,8)*.04f,1.05f-Mathf.Min(count,14)*.017f);
                if(rawCount==0 && juice>=Recipe) Notify("Juice ready at the brass tap");
            }
            else if(juice>0)
            {
                center.y=liquid.position.y;
                Splash(center,1,0);
            }
            else Sound(1,.52f);
            for(float t=0;t<1;t+=Time.deltaTime*5.5f)
            {
                if(!inside) break;
                foot.localPosition=Vector3.Lerp(impact,home,Mathf.SmoothStep(0,1,t));
                cameraDip=(.018f+force*.012f)*Mathf.Sin(Mathf.PI*t);
                yield return null;
            }
            foot.localPosition=home;
            cameraDip=0;
        }
        // Retire the nearest samples first so a stomp clears fruit where the boot landed.
        void CompressFruit(Transform struck,Vector3 hit,int force)
        {
            int remaining=Visible(rawCount,VatCapacity);
            int visible=loose.FindLastIndex(fruit=>fruit.gameObject.activeSelf)+1;
            var skin=g.Part(transform,"Squashed skin",g.Fruit,struck.position,struck.localScale,Plum);
            StartCoroutine(Squash(skin));
            while(visible>remaining)
            {
                int nearest=0;
                for(int i=1;i<visible;i++)
                    if((loose[i].position-hit).sqrMagnitude<(loose[nearest].position-hit).sqrMagnitude)nearest=i;
                visible--;
                (loose[nearest],loose[visible])=(loose[visible],loose[nearest]);
                loose[visible].gameObject.SetActive(false);
            }
            for(int i=0;i<remaining;i++)
            {
                var fruit=loose[i];
                var away=Vector3.ProjectOnPlane(fruit.position-hit,Vector3.up);
                float shove=Mathf.Max(0,.52f-away.magnitude)*(.18f+.06f*force);
                if(away.sqrMagnitude<.0001f)away=body.forward;
                var offset=Vector3.ProjectOnPlane(fruit.position-vat,Vector3.up)+away.normalized*shove;
                fruit.position=vat+Vector3.ClampMagnitude(offset,.88f*VatScale)+Vector3.up*(juiceSurface+.09f+PileHeight);
                fruit.localScale=Vector3.one*Mathf.Lerp(.15f,.23f,(float)rawCount/VatCapacity);
            }
        }
        IEnumerator Squash(Transform grape)
        {
            Vector3 initial=grape.localScale;
            for(float t=0;t<1;t+=Time.deltaTime*8)
            {
                grape.localScale=Vector3.Scale(initial,V(1+t*.48f,1-t*.96f,1+t*.48f));
                var p=grape.position;
                p.y=liquid.position.y+grape.localScale.y*.42f;
                grape.position=p;
                yield return null;
            }
            Destroy(grape.gameObject);
        }
        struct Drop {public Transform shape; public Vector3 velocity; public float age,life,size; public bool spray;}
        readonly List<Drop> drops=new();
        readonly Stack<Transform> spare=new();
        void Burst(Vector3 at,string color,int count,float strength=1)
        {
            for(int i=0;i<count;i++)
            {
                var p=spare.Count>0?spare.Pop():g.Part(transform,"Droplet",g.Fruit,at,Vector3.one,color);
                p.GetComponent<MeshRenderer>().sharedMaterial=g.Paint(color);
                p.position=at; p.gameObject.SetActive(true);
                float size=Random.Range(.025f,.075f)*strength;
                p.localScale=V(size,size*1.5f,size);
                drops.Add(new Drop{shape=p,size=size,life=Random.Range(.25f,.48f),velocity=(Random.insideUnitSphere*1.5f+Vector3.up*2.1f)*strength});
            }
        }
        void LateUpdate()
        {
            YardTick();
            AnimateWine();
            float dt=Time.deltaTime;
            for(int i=drops.Count-1;i>=0;i--)
            {
                var d=drops[i]; d.age+=dt;
                if(d.age>=d.life) {d.shape.gameObject.SetActive(false); spare.Push(d.shape); drops.RemoveAt(i); continue;}
                d.velocity+=Vector3.down*(dt*8); d.shape.position+=d.velocity*dt;
                if(d.spray && d.velocity.y<0 && d.shape.position.y<=liquid.position.y)d.age=d.life;
                float scale=d.size*(1-d.age/d.life);
                d.shape.localScale=d.spray?V(scale,scale*(1+.48f*Mathf.Abs(d.velocity.y)),scale):Vector3.one*scale;
                drops[i]=d;
            }
        }
    }
}
