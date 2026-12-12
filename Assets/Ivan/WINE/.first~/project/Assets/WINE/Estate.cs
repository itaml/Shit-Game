using System.Collections.Generic;
using UnityEngine;
using static SunpressWinery.CellarShapes;

namespace SunpressWinery
{
    public sealed partial class Sunpress
    {
        const string Stone="C9B493", Plaster="F2D8A6", Tile="BD6040";
        readonly List<Transform> branches=new(), birds=new();
        readonly Transform[] restoration=new Transform[4];
        Transform oldBoards, terraceGate, sails, deliveryDoor;
        readonly Vector3 terrace=new(-14,0,-6);
        static float Bend(float z)=>.93f*Mathf.Sin(z*.19f)+.036f*z;
        static float Elevation(float x,float z)
        {
            if(z<=0)return 0;
            return Mathf.SmoothStep(0,1,z/10f)*(.42f+z*.044f+.22f*Mathf.Sin(x*.36f+z*.14f));
        }
        void Wildflowers()
        {
            // Restrict the clusters to the grassy seams beside the trellises.
            // Static stamps share the existing palette and have no colliders.
            Random.InitState(352);
            for(int row=0;row<12;row++)
            for(int patch=0;patch<14;patch++)
            {
                float side=row==5?1:row==6?-1:patch%2==0?1:-1;
                float z=patch*2.21f+Random.Range(.18f,.85f);
                string color=patch%4==0?"F28273":patch%4==1?"E8AB49":Cream;
                for(int j=0;j<6;j++)
                {
                    float f=z+Random.Range(-.19f,.32f);
                    float x=(row-5.5f)*3.25f+Bend(f)+side*Random.Range(.55f,.81f);
                    var root=V(x,Elevation(x,f),f);
                    float h=Random.Range(.11f,.27f);
                    float lean=Random.Range(-39f,39f);
                    g.Stamp(g.Leaf,root+Vector3.up*(h*.39f),V(.065f,h,.055f),j%2==0?"67883D":"859642",R(0,0,lean));
                    if(j>=3)continue;
                    var flower=root+Vector3.up*h;
                    g.Beam(root,flower,.012f,Green);
                    var tilt=R(Random.Range(-38f,38f),j*61,lean);
                    for(int petal=0;petal<3;petal++)
                        g.Stamp(g.Fruit,flower,V(.106f,.024f,.043f),color,tilt*R(0,petal*60,0));
                    g.Stamp(g.Fruit,flower+tilt*V(0,.014f,0),V(.042f,.032f,.042f),Brass);
                }
            }
        }
        void Hillside()
        {
            const int wide=56,deep=40;
            var vertices=new Vector3[(wide+1)*(deep+1)];
            var tris=new List<int>();
            for(int z=0;z<=deep;z++)
            for(int col=0;col<=wide;col++)
            {
                int i=z*(wide+1)+col;
                float x=col-wide/2;
                vertices[i]=V(x,Elevation(x,z)-.009f,z);
                if(z==deep || col==wide)continue;
                int next=i+wide+1;
                tris.AddRange(new[]{i,next,i+1,i+1,next,next+1});
            }
            var m=new Mesh{name="South-facing slopes",vertices=vertices,triangles=tris.ToArray()};
            m.RecalculateNormals();
            var grass=g.Part(transform,"Vine terraces",m,Vector3.zero,Vector3.one,"ACB861");
            grass.gameObject.AddComponent<MeshCollider>().sharedMesh=m;
            hillMesh=m;
            // Match the footpath to the same triangles used for the walkable slope.
            var trail=new Vector3[(deep+1)*2];
            var indices=new List<int>();
            for(int z=0;z<=deep;z++)
            {
                for(int side=0;side<2;side++)
                {
                    float x=Bend(z)+(side-.5f)*(1.55f+.14f*Mathf.Cos(z*2));
                    trail[2*z+side]=V(x,Elevation(x,z)+.012f,z);
                }
                int k=z*2;
                if(z<deep)indices.AddRange(new[]{k,k+2,k+1,k+1,k+2,k+3});
            }
            pathMesh=new Mesh{name="Worn vineyard path",vertices=trail,triangles=indices.ToArray()};
            pathMesh.RecalculateNormals();
            g.Part(transform,"Footpath",pathMesh,Vector3.zero,Vector3.one,"D6B77D");
        }
        Mesh hillMesh,pathMesh;
        void Roof(Vector3 center,float width,float depth)
        {
            foreach(int side in new[]{-1,1})
            {
                var pitch=R(18*side,0,0);
                var pos=center+V(0,depth*.081f,side*depth*.25f);
                g.Stamp(g.Box,pos,V(width,.15f,depth*.54f),Tile,pitch);
                for(float x=-width*.49f;x<width*.5f;x+=.25f)
                    g.Stamp(g.Box,pos+V(x,.085f,0),V(.075f,.058f,depth*.54f),"D07B54",pitch);
            }
            Box(center+Vector3.up*(depth*.164f+.10f),V(width,.15f,.22f),"974935");
        }
        void Arbor(Vector3 p,float w,float d,string title)
        {
            Roof(p+Vector3.up*3.1f,w+.55f,d+.56f);
            foreach(int side in new[]{-1,1})
            {
                for(int end=-1;end<=1;end+=2)
                {
                    Vector3 post=p+V(side*w*.5f,0,end*d*.5f);
                    Post(post,3.13f,.16f,Timber);Box(post+Vector3.up*.26f,V(.32f,.54f,.32f),Stone);
                    g.Beam(post+Vector3.up*2.24f,post+V(-side*.65f,3,0),.105f,Oak);
                }
                Box(p+V(0,2.93f,side*d*.5f),V(w+.25f,.19f,.17f),Timber);
            }
            Box(p+V(0,2.68f,d*.5f),V(2.4f,.42f,.12f),Pine);
            var titleSign=g.Sign(title,p+V(0,2.68f,d*.5f+.075f),.30f,180,Color.white);
            if(p==terrace)titleSign.transform.SetParent(restoration[2],true);
        }
        void Olive(Vector3 p,float size)
        {
            Post(p,2.3f*size,.24f*size,Timber);
            for(int j=0;j<4;j++)
            {
                float a=j*Mathf.PI*.5f;
                Vector3 end=p+V(Mathf.Sin(a)*.78f,2.45f+Random.value*.6f,Mathf.Cos(a)*.76f)*size;
                g.Beam(p+Vector3.up*1.4f*size,end,.14f*size,Timber);
                var b=g.Part(transform,"Olive canopy",g.Leaf,end,V(2.62f,1.64f,2.24f)*size,j%2==0?"67865C":"829A57");
                branches.Add(b);
            }
        }
        void StoneWall(Vector3 start,Vector3 end,int count)
        {
            for(int i=0;i<count;i++)
            {
                var p=Vector3.Lerp(start,end,(i+.5f)/count);
                p.y=Elevation(p.x,p.z);
                for(int j=0;j<3;j++)
                    g.Stamp(g.Box,p+Vector3.up*(.14f+j*.269f),V(.46f,.28f,(end-start).magnitude/count*.98f),
                        j==2?"E1CCA8":i%3==0?"AF9877":Stone,Quaternion.LookRotation(end-start)*R(0,Random.Range(-3,3),0));
            }
        }
        void Garden(Vector3 center,int count)
        {
            for(int i=0;i<count;i++)
            {
                var p=center+V(Random.Range(-1.6f,1.6f),0,Random.Range(-.42f,.42f));
                float h=Random.Range(.20f,.57f);
                g.Stamp(g.Leaf,p+Vector3.up*h*.5f,V(.19f,h,.17f),"71864A",R(0,0,i%3*12));
                g.Stamp(g.Fruit,p+Vector3.up*h,V(.105f,.18f,.095f),i%4==0?"F2C757":"A47AB2");
            }
        }
        void BuildEstate()
        {
            // The press sits in a stone court. Two open sheds share a back wall and a clear aisle.
            g.Stamp(g.Drum,vat,V(7.7f,.034f,5.5f),"CFB995");
            for(int i=0;i<32;i++)
            {
                float a=i*Mathf.PI/16;
                g.Stamp(g.Box,vat+V(3.58f*Mathf.Cos(a),.018f,2.54f*Mathf.Sin(a)),V(.4f,.03f,.52f),i%2==0?Stone:"E3CCA3",R(0,-a*Mathf.Rad2Deg,0));
            }
            Arbor(V(2.35f,0,-9.25f),3.25f,4.35f,"Bottling");
            Arbor(V(6.5f,0,-10.65f),4.3f,4.6f,"Cellar");
            Box(V(4.6f,1.53f,-13.02f),V(8.5f,3.1f,.24f),Plaster);
            g.Solid(V(4.6f,1.53f,-13.02f),V(8.5f,3.1f,.24f));
            for(int i=0;i<8;i++)
            {
                var p=V(7.80f,.48f+(i/4)*.97f,-12.1f+i%4*.9f);
                g.Stamp(g.Drum,p,V(.86f,.91f,.86f),Oak);
                foreach(int side in new[]{-1,1})g.Stamp(g.Drum,p+Vector3.up*side*.31f,V(.89f,.06f,.89f),Iron);
            }
            for(int i=0;i<5;i++)
            {
                var p=V(1.26f+i%3*.86f,.05f+(i/3)*.51f,-10.9f);
                for(int j=0;j<3;j++)Box(p+Vector3.up*j*.17f,V(.78f,.135f,.58f),j%2==0?Oak:Straw);
                foreach(int side in new[]{-1,1})Box(p+V(side*.34f,.15f,.31f),V(.065f,.49f,.07f),Timber);
            }
            // Office porch, desk and hinged door behind the order board.
            Arbor(V(16.1f,0,-8.12f),5.2f,4.48f,"Estate office");
            Box(V(16.1f,1.52f,-10.35f),V(5.42f,3.12f,.18f),Plaster);
            Box(V(18.71f,1.55f,-8.1f),V(.20f,3.15f,4.58f),Plaster);
            g.Solid(V(16.1f,1.52f,-10.35f),V(5.42f,3.12f,.18f));
            g.Solid(V(18.71f,1.55f,-8.1f),V(.20f,3.15f,4.58f));
            Box(V(16,.88f,-8.9f),V(2.6f,.13f,.95f),Timber);
            for(int i=-1;i<=1;i+=2)Box(V(16+i,.43f,-8.9f),V(.21f,.9f,.8f),Oak);
            g.Solid(V(16,.48f,-8.9f),V(2.6f,.94f,.95f));
            Box(V(16.2f,.97f,-8.9f),V(.58f,.05f,.4f),Cream);
            for(int line=0;line<6;line++)Box(V(16.19f,.997f,-9.04f+.05f*line),V(.44f,.003f,.006f),Oak);
            CoinPile(transform,V(15.74f,.95f,-8.81f));
            Box(V(15.1f,1.76f,-10.21f),V(1.4f,1.34f,.08f),"669C99");
            deliveryDoor=g.Group(transform,"Office gate",V(18.42f,0,-5.92f));
            Board(deliveryDoor,"Door",V(-.64f,1.13f,0),V(1.27f,2.25f,.095f),Green);
            Board(deliveryDoor,"Latch",V(-1.14f,1.04f,.09f),Vector3.one*.095f,Brass);
            Arbor(V(-7.62f,0,-6.67f),1.8f,3.54f,"Workshop");
            // Old west terrace and its restored tasting pergola.
            StoneWall(V(-19,0,-12),V(-19,0,-.8f),15);
            StoneWall(V(-19,0,-12),V(-9,0,-12),14);
            StoneWall(V(-19,0,-1),V(-10,0,-1),12);
            terraceGate=g.Group(transform,"West terrace gate",V(-9,0,-6));
            for(int j=0;j<8;j++)Board(terraceGate,"Weathered picket",V(0,.66f,-2.16f+j*.62f),V(.11f,1.32f,.25f),Timber);
            for(int i=0;i<2;i++)Board(terraceGate,"Rail",V(0,.4f+i*.65f,0),V(.13f,.15f,5.15f),Oak);
            terraceGate.gameObject.AddComponent<BoxCollider>().size=V(.25f,2.8f,5.15f);
            Box(V(-8.89f,1.65f,-6),V(.13f,.46f,2.14f),Pine);
            g.Sign("West Terrace",V(-8.8f,1.65f,-6),.26f,-90,Color.white);
            Post(V(-8.89f,0,-6.92f),1.68f,.12f,Timber);
            for(int i=0;i<4;i++)restoration[i]=g.Group(transform,"Family estate · "+(i+1),Vector3.zero);
            oldBoards=g.Group(transform,"Abandoned shutters",Vector3.zero);
            for(int side=-1;side<=1;side+=2)
            {
                for(int i=0;i<3;i++)Board(oldBoards,"Boarded window",V(-3+side*2.5f,1.27f+i*.34f,-7.45f),V(1.55f,.16f,.09f),"886846").localRotation=R(0,0,side*(i*8-12));
                var planter=V(-3+side*2.5f,.98f,-7.35f);
                Board(restoration[0],"Window box",planter,V(1.52f,.22f,.33f),Tile);
                for(int i=0;i<12;i++)
                    g.Part(restoration[0],"Geranium",g.Fruit,planter+V(i*.117f-.64f,.18f+Random.value*.08f,.04f),Vector3.one*.155f,i%3==0?Cream:"D44940");
            }
            for(int i=0;i<24;i++)
            {
                float x=-7+i*.65f;
                Vector3 a=V(x,4.75f-.29f*Mathf.Sin(i*Mathf.PI/6),-6.94f);
                Board(restoration[1],"Festival pennant",a,V(.29f,.34f,.034f),i%3==0?Tile:i%3==1?Cream:Green).localRotation=R(0,0,45);
                if(i>0)Rod(restoration[1],a+Vector3.up*.2f,V(x-.65f,4.95f-.29f*Mathf.Sin((i-1)*Mathf.PI/6),-6.94f),.027f,Timber);
            }
            g.Flush();
            Arbor(terrace,6.6f,4.9f,"Family reserve");
            for(int i=-1;i<=1;i++)
            {
                var p=terrace+Vector3.right*i*2.04f;
                g.Stamp(g.Drum,p+Vector3.up*.52f,V(.65f,1.04f,.65f),Timber);
                g.Stamp(g.Drum,p+Vector3.up*1.08f,V(1.33f,.10f,1.33f),Oak);
                DisplayBottle(restoration[2],p+Vector3.up*1.13f,1);
                for(int side=-1;side<=1;side+=2)
                {
                    Box(p+V(0,.36f,side*1.16f),V(1.46f,.17f,.35f),Oak);
                    foreach(int leg in new[]{-1,1})Post(p+V(.53f*leg,0,side*1.16f),.30f,.17f,Timber);
                    var glassAt=p+V(.28f*side,1.14f,.22f);
                    g.Stamp(g.Drum,glassAt,V(.105f,.018f,.105f),Cream);
                    g.Stamp(g.Drum,glassAt+Vector3.up*.067f,V(.018f,.14f,.018f),Cream);
                    g.Stamp(g.Fruit,glassAt+Vector3.up*.17f,V(.135f,.16f,.135f),Must);
                }
                Box(p+V(0,1.136f,0),V(.245f,.012f,1.29f),"D25D46");
            }
            for(int i=0;i<18;i++)
            {
                float x=-17.4f+i*.4f;
                g.Stamp(g.Leaf,V(x,2.88f+.09f*Mathf.Sin(i),-3.49f),V(.7f,.38f,.46f),i%2==0?Green:"72974F");
                g.Stamp(g.Fruit,V(x,2.67f,-3.45f),V(.15f,.23f,.16f),Plum);
            }
            g.Flush(restoration[2]);
            Board(restoration[3],"Family crest",V(-3,3.75f,-7.29f),V(3.15f,.76f,.19f),Pine);
            var honor=g.Sign("Casa Sunpress",V(-3,3.74f,-7.18f),.41f,180,Color.white);
            honor.transform.SetParent(restoration[3],true);
            foreach(var r in restoration)r.gameObject.SetActive(false);
            for(int i=0;i<10;i++)
            {
                var pos=V(-11-i*.8f,0,-1.7f);
                g.Stamp(g.Leaf,pos+Vector3.up*.48f,V(1.6f,1.14f,1.42f),"77934E");
            }
            for(int i=0;i<14;i++)
            {
                float z=i*2.5f;
                foreach(int side in new[]{-1,1})
                {
                    float x=side*21;
                    Post(V(x,Elevation(x,z),z),1.09f,.12f,Oak);
                    for(int j=0;j<2;j++)g.Beam(V(x,Elevation(x,z)+.4f+j*.43f,z),V(x,Elevation(x,z+2.5f)+.4f+j*.43f,z+2.5f),.085f,Timber);
                }
            }
            for(int i=0;i<19;i++)
            {
                float x=i%2==0?-20.1f:20.55f,z=Random.Range(-12,33);
                Olive(V(x,Elevation(x,z),z),Random.Range(.8f,1.3f));
            }
            Olive(V(-7.3f,0,-2.6f),1.13f);Olive(V(19,0,-3),1.22f);
            Garden(V(-6.25f,0,-2.15f),45);Garden(V(16,0,-10.9f),35);Garden(V(-14,0,-9),45);
            for(int i=0;i<75;i++)
            {
                float x=-18+i*.5f;
                g.Stamp(g.Drum,V(x,.007f,-3.4f+1.42f*Mathf.Cos(x*.34f)),V(1.42f,.021f,2.11f),"E6C791");
            }
            for(int i=0;i<4;i++)
            {
                var p=V(-6.6f+i*.26f,0,-7.28f);
                g.Beam(p,p+V(.16f,1.45f,0),.057f,Oak);
                Box(p+V(.16f,1.46f,0),V(.22f,.32f,.078f),Iron);
            }
            Box(V(-6.5f,.51f,-4.75f),V(.48f,.13f,1.82f),Oak);
            foreach(int s in new[]{-1,1})Post(V(-6.5f,0,-4.75f+s*.66f),.53f,.21f,Timber);
            Vector3 mill=V(-8,0,37);
            g.Stamp(g.Drum,mill+Vector3.up*5,V(4.3f,9f,4.3f),Plaster);
            g.Stamp(g.Leaf,mill+Vector3.up*9.5f,V(6,4,6),Tile);
            sails=g.Group(transform,"Mill sails",mill+V(0,7.5f,-2.35f));
            for(int i=0;i<4;i++)
            {
                var arm=g.Group(sails,"Canvas wing",Vector3.zero);arm.localRotation=R(0,0,90*i);
                Board(arm,"Spar",V(0,2.1f,0),V(.12f,4.2f,.17f),Timber);
                Board(arm,"Sail",V(.41f,2.85f,0),V(.77f,2.65f,.06f),Cream);
            }
        }
    }
}
