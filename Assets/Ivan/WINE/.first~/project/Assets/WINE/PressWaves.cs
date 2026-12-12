using UnityEngine;
using static SunpressWinery.CellarShapes;

namespace SunpressWinery
{
    public sealed partial class Sunpress
    {
        const int Rings=26, Sectors=64;
        readonly Vector3[] surface=new Vector3[1+Rings*Sectors];
        Mesh wineMesh;
        struct Wave
        {
            public Vector2 origin;
            public float start, height;
        }
        readonly Wave[] waves=new Wave[6];
        int nextWave;
        struct Bubble
        {
            public Transform shape;
            public Vector2 origin, drift;
            public float start, duration, size;
        }
        readonly Bubble[] froth=new Bubble[80];
        int nextBubbleIndex;

        Mesh BuildWineSurface()
        {
            wineMesh=new Mesh{name="Press surface"};
            wineMesh.MarkDynamic();
            var indices=new int[Sectors*(Rings*2-1)*3];
            int cursor=0;
            for(int ring=1;ring<=Rings;ring++)
            for(int i=0;i<Sectors;i++)
            {
                float a=i*2*Mathf.PI/Sectors;
                int first=1+(ring-1)*Sectors;
                int v=first+i, next=first+(i+1)%Sectors;
                surface[v]=V(Mathf.Sin(a),0,Mathf.Cos(a))*(.5f*ring/Rings);
                indices[cursor++]=ring==1?0:v-Sectors;
                indices[cursor++]=v;
                indices[cursor++]=next;
                if(ring>1)
                {
                    indices[cursor++]=v-Sectors;
                    indices[cursor++]=next;
                    indices[cursor++]=next-Sectors;
                }
            }
            wineMesh.vertices=surface;
            wineMesh.triangles=indices;
            wineMesh.RecalculateNormals();
            wineMesh.bounds=new Bounds(Vector3.zero,V(1.1f,.6f,1.1f));
            return wineMesh;
        }

        void Splash(Vector3 hit,int force,int crushed)
        {
            Vector2 origin=new(hit.x-vat.x,hit.z-vat.z);
            float strength=.5f+.18f*force+.08f*Mathf.Log10(1+crushed);
            waves[nextWave++%waves.Length]=new Wave{origin=origin,start=Time.time,height=.115f*strength};
            Sound(8,.48f*strength,1.15f-.075f*force);
            int spray=Mathf.RoundToInt(17*strength);
            for(int i=0;i<spray;i++)
            {
                float angle=i*2*Mathf.PI/spray+Random.Range(-.15f,.15f);
                Vector2 dir=new(Mathf.Sin(angle),Mathf.Cos(angle));
                int index=nextBubbleIndex++%froth.Length;
                var shape=froth[index].shape;
                if(!shape)shape=g.Part(transform,"Juice foam",g.Fruit,hit,Vector3.one*.01f,i%3==0?"FFD3B9":"EC8298");
                shape.gameObject.SetActive(true);
                froth[index]=new Bubble{
                    shape=shape,origin=origin+dir*.09f,drift=dir*Random.Range(.18f,.54f)*strength,
                    start=Time.time,duration=Random.Range(.55f,1.55f),size=Random.Range(.021f,.06f)
                };
                var droplet=spare.Count>0?spare.Pop():g.Part(transform,"Spray",g.Fruit,hit,Vector3.one,Must);
                droplet.GetComponent<MeshRenderer>().sharedMaterial=g.Paint(i%3==0?"E76583":Must);
                droplet.gameObject.SetActive(true);
                droplet.position=hit+V(dir.x*.12f,0,dir.y*.12f);
                float rise=Random.Range(1.25f,2.4f)*strength;
                float size=Random.Range(.025f,.055f)*strength;
                droplet.localScale=Vector3.one*size;
                drops.Add(new Drop{shape=droplet,size=size,life=rise*.25f,
                    velocity=V(dir.x*strength,rise,dir.y*strength),spray=true});
            }
        }

        float WaveHeight(Vector2 point)
        {
            float height=0;
            foreach(var wave in waves)
            {
                float age=Time.time-wave.start;
                if(wave.height==0 || age>1.45f)continue;
                float offset=(point-wave.origin).magnitude-age*2.15f;
                float crest=offset-.12f;
                height+=wave.height*Mathf.Exp(-age*2.4f)*
                    (Mathf.Exp(-crest*crest*44)-.78f*Mathf.Exp(-offset*offset*30));
            }
            return Mathf.Max(.202f-liquid.position.y,height);
        }

        void AnimateWine()
        {
            bool wet=liquid.gameObject.activeSelf;
            if(wet && (inside || Time.time-waves[(nextWave+waves.Length-1)%waves.Length].start<1.6f))
            {
                for(int i=0;i<surface.Length;i++)
                {
                    var v=surface[i];
                    surface[i].y=WaveHeight(new Vector2(v.x,v.z)*liquid.localScale.x);
                }
                wineMesh.vertices=surface;
                wineMesh.RecalculateNormals();
            }
            foreach(var fruit in loose)
            {
                if(!fruit.gameObject.activeSelf)continue;
                var p=fruit.position;
                float lift=wet?WaveHeight(new Vector2(p.x-vat.x,p.z-vat.z)):0;
                float resting=(wet?liquid.position.y:.22f)+PileHeight+fruit.localScale.x*.47f;
                p.y=Mathf.Lerp(p.y,resting+lift,1-Mathf.Exp(-Time.deltaTime*14));
                fruit.position=p;
            }
            foreach(var bubble in froth)
            {
                if(!bubble.shape || !bubble.shape.gameObject.activeSelf)continue;
                float t=(Time.time-bubble.start)/bubble.duration;
                if(!wet || t>=1){bubble.shape.gameObject.SetActive(false);continue;}
                Vector2 p=Vector2.ClampMagnitude(bubble.origin+bubble.drift*(1-(1-t)*(1-t)),1.02f*VatScale);
                bubble.shape.position=liquid.position+V(p.x,WaveHeight(p)+.003f,p.y);
                bubble.shape.localScale=V(1,.52f,1)*bubble.size*(1-t*t);
            }
        }
    }
}
