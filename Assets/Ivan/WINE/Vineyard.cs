using UnityEngine;
using static SunpressWinery.CellarShapes;

namespace SunpressWinery
{
    public sealed partial class Sunpress
    {
        const string Timber="855433", Oak="BA8250", Straw="EBC985", Iron="425350", Green="446D46", Cream="FFF1CF", Must="98224F", Plum="673467";
        static readonly Vector3 BaseVat=new(-2.2f,0,-5);
        Vector3 vat => BaseVat+Vector3.left*(1.12f*(VatScale-1));
        readonly Vector3 tap=new(-.92f,1.25f,-4.65f), counter=new(6.6f,1,-3.65f);
        readonly Vector3[] toolsAt=new Vector3[4];
        Transform liquid, stream, pourBottle, bottleFill;
        float InVat => juice+reserved*(1-filled);
        float juiceSurface => .22f+.80f*InVat/VatCapacity;
        void Box(Vector3 p,Vector3 s,string c) => g.Stamp(g.Box,p,s,c);
        void Post(Vector3 p,float h,float w,string c) => Box(p+Vector3.up*h*.5f,V(w,h,w),c);
        void World()
        {
            var randomState=Random.state; Random.InitState(825);
            var sun=g.Group(transform,"Late morning sun",Vector3.zero).gameObject.AddComponent<Light>();
            sun.type=LightType.Directional; sun.transform.rotation=R(37,-38,0); sun.intensity=1.47f;
            sun.color=new Color(1,.89f,.70f); sun.shadows=LightShadows.Soft; sun.shadowStrength=.62f;
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.73f,.76f,.79f);
            RenderSettings.fog=true; RenderSettings.fogMode=FogMode.Linear;
            RenderSettings.fogColor=new Color(.74f,.85f,.81f); RenderSettings.fogStartDistance=48; RenderSettings.fogEndDistance=138;
            Box(V(0,-.28f,0),V(260,.5f,260),"A9B766"); g.Solid(V(0,-.15f,8),V(125,.27f,115));
            Box(V(0,-.025f,-6),V(44,.06f,12),"DAB982");
            g.Sky();Hillside();
            for(int row=0;row<12;row++)
            {
                float axis=(row-5.5f)*3.25f;
                for(int i=0;i<11;i++)
                {
                    float z=i*2.9f+.45f;
                    float x=axis+Bend(z), y=Elevation(x,z);
                    Vector3 a=V(x,y,z-.43f);
                    float nextX=axis+Bend(z+2.9f);
                    Vector3 b=V(nextX,Elevation(nextX,z+2.9f),z+2.47f);
                    var rot=Quaternion.LookRotation(b-a);
                    g.Stamp(g.Box,(a+b)*.5f,V(1.05f,.068f,3.04f),"A5945D",rot);
                    g.Solid((a+b)*.5f+Vector3.up*.71f,V(.68f,1.42f,2.89f));
                    for(int level=0;level<2;level++)
                    {
                        Vector3 wire=Vector3.up*(1.05f+.6f*level);
                        g.Beam(a+wire,b+wire,.028f,"716851");
                    }
                    Post(V(x,y,z),2.02f,.11f,Timber);
                    g.Beam(V(x,y+.12f,z+.22f),V(x+.12f,y+1.48f,z+.65f),.14f,Timber);
                    for(int j=0;j<5;j++)
                    {
                        float f=z+j*.49f;
                        g.Stamp(g.Leaf,V(axis+Bend(f)+Random.Range(-.15f,.15f),Elevation(x,f)+1.58f+Random.Range(-.13f,.13f),f),
                            V(.98f,Random.Range(.7f,1f),1.32f),j%3==0?"67883D":j%3==1?"829747":"517B40",R(0,Random.Range(0,180),12));
                    }
                    for(int side=-1;side<=1;side+=2)
                    for(int bunch=0;bunch<2;bunch++)
                    {
                        float stemZ=z+.35f+bunch*1.25f;
                        Vector3 stem=V(axis+Bend(stemZ)+side*.43f,Elevation(x,stemZ)+Random.Range(1.26f,1.58f),stemZ);
                        g.Beam(stem+V(-.12f*side,.22f,-.08f),stem,.035f,Green);
                        for(int leaf=0;leaf<4;leaf++)
                        {
                            float t=leaf/3f;
                            Vector3 pos=stem+V(side*(.055f+t*.03f),.12f+Mathf.Sin(t*5)*.08f,(t-.5f)*.96f);
                            g.Stamp(g.VineLeaf,pos,Vector3.one*Random.Range(.28f,.47f),
                                leaf%2==0?"81A147":"659046",R(10,side*90+Random.Range(-24,24),Random.Range(-30,30)));
                        }
                        for(int k=0;k<6;k++)
                        {
                            int layer=k<3?0:k<5?1:2;
                            float offset=(k<3?k-1:k<5?k-3.5f:0)*.112f;
                            AddBerry(stem+V(side*(.045f+Random.Range(-.018f,.018f)), -.13f-layer*.112f,offset),Random.Range(.137f,.166f),k%3);
                        }
                    }
                }
            }
            for(int i=0;i<64;i++)
            {
                float a=i*.0982f, radius=Random.Range(59f,90f);
                g.Stamp(g.Leaf,V(Mathf.Sin(a)*radius,-4,Mathf.Cos(a)*radius+8),V(Random.Range(24,44),Random.Range(17,36),30),i%2==0?"829E69":"97AB77",R(0,i*17,0));
            }
            for(int i=0;i<76;i++)
            {
                var p=i<36?V(i%2==0?-23:23,0,i*.92f-4):V(Random.Range(-40,40),0,i%2==0?37:-19);
                Post(p,2,.34f,Timber);
                g.Stamp(g.Leaf,p+Vector3.up*3,V(1.6f,Random.Range(4.4f,6.6f),1.5f),i%2==0?"456D53":"38654D",R(0,i*16,0));
            }
            for(int i=0;i<420;i++)
            {
                float x=Random.Range(-27f,27f),z=Random.Range(-13f,34f);
                if(z<0 && Mathf.Abs(x)<11) continue;
                if(z>0 && Mathf.Abs(x-Bend(z))<.8f)continue;
                g.Stamp(g.Leaf,V(x,Elevation(x,z)+.094f,z),V(.11f,.27f,.14f),"859642",R(0,0,15));
                if(i%3==0) g.Stamp(g.Fruit,V(x,Elevation(x,z)+.26f,z),V(.13f,.07f,.13f),i%2==0?Cream:"E8AB49");
            }
            for(int i=0;i<15;i++)
            {
                float a=i*.419f+.14f*Mathf.Sin(i*12.7f);
                Vector3 basePos=V(Mathf.Sin(a)*66,Random.Range(10,21)+3.6f*Mathf.Sin(i*1.77f),Mathf.Cos(a)*66);
                float puff=.92f+.44f*Mathf.Cos(i*2.85f);
                for(int j=0;j<4;j++) g.Stamp(g.Fruit,basePos+V(j*3.1f*puff,puff*Mathf.Sin(j+i),0),
                    V(10,4.4f+Mathf.Sin(j*1.6f+i)*2.9f,6)*puff,"F7F1DB",R(0,i*17,0));
            }
            for(int i=0;i<150;i++)
            {
                float x=Random.Range(-21f,21f),z=Random.Range(-11f,-.5f);
                g.Stamp(g.Fruit,V(x,.01f,z),V(.08f+Random.value*.2f,.036f,.12f),i%2==0?"C7AC7F":"E2C794");
            }
            Winery(); Market(); g.Flush(); BuildEstate(); g.Flush();
            Wildflowers(); g.Flush(); Random.state=randomState;
        }

        void Winery()
        {
            // Limewashed cellar and open tiled porch.
            Box(V(-3,1.48f,-9.6f),V(8,3,3.8f),"F4DAAA"); g.Solid(V(-3,1.5f,-9.6f),V(8,3,3.8f));
            for(int side=-1;side<=1;side+=2)
            {
                g.Stamp(g.Box,V(-3,3.43f,-9.6f+side*1.12f),V(8.7f,.22f,2.52f),"B75F40",R(side*23,0,0));
                for(int j=0;j<30;j++)
                    g.Stamp(g.Box,V(-7.18f+j*.29f,3.55f,-9.6f+side*1.12f),V(.08f,.1f,2.53f),"C7754F",R(side*23,0,0));
            }
            Box(V(-3,1.07f,-7.67f),V(1.3f,2.12f,.1f),Green);
            for(int s=-1;s<=1;s+=2)
                Box(V(-3+s*2.5f,1.6f,-7.64f),V(1.1f,1.1f,.12f),"567D6D");
            Box(V(-3,2.71f,-7.61f),V(4.7f,.55f,.13f),Green);
            g.Sign("S U N P R E S S",-Vector3.forward*7.52f+V(-3,2.71f,0),.57f,180,Color.white);
            for(int s=-1;s<=1;s+=2)
            {
                float x=-3+s*2.5f;
                Box(V(x,1.58f,-7.55f),V(.075f,1.07f,.06f),Cream);
                Box(V(x,1.58f,-7.54f),V(1.09f,.07f,.06f),Cream);
                Box(V(x,1.02f,-7.51f),V(1.34f,.1f,.28f),Oak);
                for(int j=-1;j<=1;j+=2)
                {
                    Box(V(x+.74f*j,1.57f,-7.61f),V(.30f,1.1f,.09f),Green);
                    for(int slat=0;slat<6;slat++) Box(V(x+.74f*j,1.18f+slat*.15f,-7.55f),V(.25f,.035f,.055f),"739277");
                }
            }
            for(int i=0;i<2;i++)
            {
                Vector3 p=V(-5.4f-i*.89f,0,-6.8f+i*.12f);
                g.Stamp(g.Drum,p+Vector3.up*.51f,V(.84f,1.02f,.84f),i==0?Oak:Timber);
                foreach(float h in new[]{.12f,.83f}) g.Stamp(g.Drum,p+Vector3.up*h,V(.86f,.055f,.86f),Iron);
                g.Stamp(g.Drum,p+Vector3.up*1.04f,V(.78f,.04f,.78f),Timber);
            }
            g.Flush();
            vatFrame=g.Group(transform,"Expandable press",BaseVat+Vector3.right*1.12f);
            for(int i=0;i<24;i++)
            {
                float a=i*Mathf.PI/12; var radial=V(Mathf.Sin(a),0,Mathf.Cos(a));
                g.Stamp(g.Box,vat+radial*1.12f+Vector3.up*.62f,V(.31f,1.24f,.13f),i%3==0?Oak:i%3==1?"A87143":"B78048",R(0,a*Mathf.Rad2Deg,0));
                foreach(float h in new[]{.22f,.96f})
                    g.Stamp(g.Box,vat+radial*1.196f+Vector3.up*h,V(.32f,.082f,.035f),Iron,R(0,a*Mathf.Rad2Deg,0));
            }
            var wall=vatFrame.gameObject.AddComponent<BoxCollider>();
            wall.center=V(-1.12f,.55f,0); wall.size=V(1.94f,1.1f,1.94f);
            g.Stamp(g.Drum,vat+Vector3.up*.135f,V(2.16f,.12f,2.16f),Timber);
            liquid=g.Part(transform,"Pressed juice",BuildWineSurface(),vat+Vector3.up*.22f,V(2.14f,1,2.14f),Must);
            liquid.gameObject.SetActive(false);
            for(int i=0;i<3;i++) Box(vat+V(0,.1f+i*.17f,1.86f-i*.24f),V(.79f,.2f+i*.33f,.34f),Oak);
            g.Flush(vatFrame);
            g.Beam(vat+V(1,.98f,.35f),tap+Vector3.up*.04f,.13f,"CD9858");
            Box(tap+V(0,.045f,0),V(.12f,.17f,.12f),"D5AB69");
            Box(tap+V(-.12f,.16f,0),V(.12f,.09f,.27f),Iron);
            Box(tap+V(.04f,-.69f,0),V(.73f,.12f,.65f),Oak);
            Post(tap+V(.04f,-1.25f,0),.55f,.22f,Timber);
            stream=g.Part(transform,"Flow from spout",g.Drum,tap+Vector3.down*.14f,V(.034f,.32f,.034f),Must);
            stream.gameObject.SetActive(false);
            pourBottle=Bottle(transform,tap+Vector3.down*.63f,out bottleFill); pourBottle.gameObject.SetActive(false);
        }

        Transform Bottle(Transform parent,Vector3 p,out Transform fill)
        {
            var t=g.Group(parent,"Glass bottle",p);
            var shell=g.Part(t,"Glass",glassProfile,Vector3.zero,Vector3.one,Cream);
            shell.GetComponent<MeshRenderer>().sharedMaterial=glass;
            g.Part(t,"Punt",g.Drum,V(0,.025f,0),V(.19f,.032f,.19f),"7CABA0");
            g.Part(t,"Lip",g.Drum,V(0,.49f,0),V(.094f,.026f,.094f),"99BC9E");
            fill=g.Part(t,"Wine",g.Drum,V(0,.035f,0),V(.173f,.002f,.173f),Must);
            return t;
        }
    }
}
