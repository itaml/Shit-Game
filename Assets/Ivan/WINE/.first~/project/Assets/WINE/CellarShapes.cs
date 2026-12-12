using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SunpressWinery
{
    // All scenery shares a handful of flat-shaded meshes and a small paint palette.
    internal sealed partial class CellarShapes
    {
        public readonly Mesh Box, Drum, Fruit, Leaf, VineLeaf;
        readonly Transform root;
        readonly Material paintBase, lettering;
        readonly Font signFont;
        readonly Dictionary<string, Material> paints = new();
        readonly Dictionary<string, List<CombineInstance>> batches = new();
        readonly List<Mesh> owned = new();
        public static Vector3 V(float x, float y, float z) => new(x,y,z);
        public static Quaternion R(float x, float y, float z) => Quaternion.Euler(x,y,z);

        public CellarShapes(Transform parent, Material paint, Shader letterShader)
        {
            root = parent; paintBase = paint; dabs=BrushTile();
            signFont=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            lettering=new Material(letterShader){mainTexture=signFont.material.mainTexture};
            Font.textureRebuilt+=UpdateFontAtlas;
            VineLeaf = MakeLeaf();
            Box = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            Drum = Lathe("Turned wood", 14, new[]{-.5f,.5f}, new[]{.5f,.5f});
            Fruit = Lathe("Grape", 9, new[]{-.5f,-.35f,.04f,.37f,.5f}, new[]{.02f,.35f,.5f,.32f,.02f});
            Leaf = Lathe("Faceted foliage", 7, new[]{-.5f,-.17f,.22f,.5f}, new[]{.04f,.5f,.46f,.04f});
        }

        Mesh MakeLeaf()
        {
            // Five pointed lobes folded along a raised midrib.
            Vector3[] outline={V(0,.37f,0),V(.12f,.29f,0),V(.34f,.39f,.01f),V(.30f,.17f,0),
                V(.5f,.19f,0),V(.38f,-.04f,0),V(.19f,-.12f,0),V(.24f,-.23f,0),
                V(.09f,-.28f,0),V(0,-.55f,.08f),V(-.15f,-.27f,0),V(-.25f,-.23f,0),
                V(-.2f,-.12f,0),V(-.41f,-.04f,0),V(-.49f,.20f,0),V(-.29f,.16f,0),
                V(-.33f,.38f,0),V(-.13f,.29f,0)};
            var verts=new List<Vector3>(); var ids=new List<int>();
            for(int i=0;i<outline.Length;i++)
            {
                var a=outline[i]; var b=outline[(i+1)%outline.Length]; var mid=V(0,.1f,.105f);
                foreach(var v in new[]{a,b,mid,b,a,mid}) {ids.Add(verts.Count); verts.Add(v);}
            }
            var m=new Mesh{name="Vine leaf"};m.SetVertices(verts);m.SetTriangles(ids,0);m.RecalculateNormals();
            owned.Add(m);return m;
        }
        public Mesh Lathe(string name, int sides, float[] y, float[] rad)
        {
            var verts = new List<Vector3>();
            var ids = new List<int>();
            void Face(Vector3 a,Vector3 b,Vector3 c)
            {
                ids.Add(verts.Count); verts.Add(a);
                ids.Add(verts.Count); verts.Add(b);
                ids.Add(verts.Count); verts.Add(c);
            }
            Vector3 Point(int i,int h)
            {
                float a=i*Mathf.PI*2/sides;
                return V(Mathf.Cos(a)*rad[h],y[h],Mathf.Sin(a)*rad[h]);
            }
            for(int i=0;i<sides;i++)
            {
                for(int h=0;h<y.Length-1;h++)
                {
                    Vector3 a=Point(i,h), b=Point(i+1,h), c=Point(i,h+1), d=Point(i+1,h+1);
                    Face(a,c,b); Face(c,d,b);
                }
                int t=y.Length-1;
                Face(Vector3.up*y[0],Point(i,0),Point(i+1,0));
                Face(Vector3.up*y[t],Point(i+1,t),Point(i,t));
            }
            var m=new Mesh{name=name}; m.SetVertices(verts); m.SetTriangles(ids,0); m.RecalculateNormals();
            owned.Add(m); return m;
        }

        public Material Paint(string hex)
        {
            if(paints.TryGetValue(hex,out var m)) return m;
            m=new Material(paintBase){name=hex,enableInstancing=true};
            ColorUtility.TryParseHtmlString("#"+hex,out var color);
            m.color=color;
            m.SetTexture("_Dabs",dabs);
            int kind=hex switch {
                "A4DEFC"=>4,
                "F7F1DB"=>3,
                "673467" or "784071" or "543057" or "98224F"=>2,
                _ when color.g>color.r && color.g>color.b=>1,
                _=>0
            };
            m.SetFloat("_Kind",kind);
            float gloss=hex switch {
                "98224F" or "A34463"=>.78f,
                "673467" or "784071" or "543057"=>.36f,
                _=>.16f
            };
            m.SetFloat("_Smoothness",gloss);
            paints.Add(hex,m); return m;
        }

        public void Stamp(Mesh mesh,Vector3 p,Vector3 scale,string color,Quaternion rotation=default)
        {
            if(!batches.TryGetValue(color,out var list)) batches.Add(color,list=new());
            list.Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.TRS(p,rotation==default?Quaternion.identity:rotation,scale)});
        }
        public void Beam(Vector3 a,Vector3 b,float width,string color)
        {
            Stamp(Box,(a+b)*.5f,V(width,(b-a).magnitude,width),color,Quaternion.FromToRotation(Vector3.up,b-a));
        }
        public Mesh Combine(string name,List<CombineInstance> pieces)
        {
            var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};
            mesh.CombineMeshes(pieces.ToArray());owned.Add(mesh);return mesh;
        }
        public void Flush(Transform parent=null)
        {
            foreach(var pair in batches)
            {
                var m=new Mesh{name="Scenery "+pair.Key,indexFormat=IndexFormat.UInt32};
                m.CombineMeshes(pair.Value.ToArray()); owned.Add(m);
                var part=Part(root,m.name,m,Vector3.zero,Vector3.one,pair.Key);
                if(parent) part.SetParent(parent,true);
            }
            batches.Clear();
        }
        public Transform Group(Transform parent,string name,Vector3 pos)
        {
            var t=new GameObject(name).transform;
            t.SetParent(parent,false); t.localPosition=pos; return t;
        }
        public Transform Part(Transform parent,string name,Mesh mesh,Vector3 pos,Vector3 scale,string color)
        {
            var t=Group(parent,name,pos); t.localScale=scale;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Paint(color);
            return t;
        }
        public BoxCollider Solid(Vector3 center,Vector3 size)
        {
            var box=root.gameObject.AddComponent<BoxCollider>(); box.center=center; box.size=size; return box;
        }
        void UpdateFontAtlas(Font font)
        {
            if(font==signFont) lettering.mainTexture=font.material.mainTexture;
        }
        public TextMesh Sign(string label,Vector3 p,float height,float yaw,Color ink)
        {
            var t=Group(root,label,p); t.localRotation=R(0,yaw,0);
            var text=t.gameObject.AddComponent<TextMesh>();
            text.font=signFont;
            text.GetComponent<MeshRenderer>().sharedMaterial=lettering;
            text.text=label; text.anchor=TextAnchor.MiddleCenter; text.alignment=TextAlignment.Center;
            text.fontSize=72; text.characterSize=height*.1f; text.color=ink; return text;
        }
        public void Dispose()
        {
            Font.textureRebuilt-=UpdateFontAtlas; Object.Destroy(lettering);Object.Destroy(dabs);
            foreach(var m in owned) Object.Destroy(m);
            foreach(var m in paints.Values) Object.Destroy(m);
        }
    }
}
