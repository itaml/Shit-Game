using UnityEngine;

namespace SunpressWinery
{
    internal sealed partial class CellarShapes
    {
        readonly Texture2D dabs;

        // A single tile for the entire palette. Red carries paint density, green
        // shifts the pigment temperature, blue holds the grooves left by hairs.
        static Texture2D BrushTile()
        {
            const int size=512;
            var pixels=new Color32[size*size];
            var rng=new System.Random(8125);
            float Roll()=>(float)rng.NextDouble();
            for(int i=0;i<pixels.Length;i++)pixels[i]=new Color32(128,128,(byte)rng.Next(50,206),255);
            void Stroke(int length,int width,float opacity)
            {
                int x=rng.Next(size),y=rng.Next(size);
                float slope=(Roll()-.5f)*.96f,bend=(Roll()-.5f)*width*.65f;
                float density=Roll()*224+16,hue=Roll()*220+18;
                for(int v=-width;v<=width;v++)
                {
                    float edge=(float)v/width;
                    int reach=(int)(length*(.93f-.38f*edge*edge+Roll()*.1f));
                    int start=(int)(length*(.19f*edge+Roll()*.075f));
                    float load=opacity*(.62f+.38f*Roll())*Mathf.Min(1,3*(1-Mathf.Abs(edge)));
                    float bristle=Roll()*250;
                    for(int u=-reach;u<=reach;u++)
                    {
                        float t=(float)u/length;
                        float weight=load*Mathf.Min(1,(reach-Mathf.Abs(u))*.21f);
                        int row=y+v+Mathf.RoundToInt(slope*u+bend*t*t);
                        int at=(row & (size-1))*size+((x+u+start)&(size-1));
                        var old=pixels[at];
                        pixels[at]=new Color32((byte)Mathf.Lerp(old.r,density,weight),
                            (byte)Mathf.Lerp(old.g,hue,weight),(byte)Mathf.Lerp(old.b,bristle,weight),255);
                    }
                }
            }
            for(int i=0;i<420;i++)Stroke(rng.Next(21,62),rng.Next(6,19),.94f);
            for(int i=0;i<1400;i++)Stroke(rng.Next(6,29),rng.Next(2,8),.76f);
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,true,true)
            {name="Apricot • dry brush",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Repeat,anisoLevel=4};
            texture.SetPixels32(pixels);texture.Apply(true,true);return texture;
        }

        public void Sky()
        {
            var dome=Object.Instantiate(Fruit);
            var tris=dome.triangles;
            System.Array.Reverse(tris);
            dome.triangles=tris;owned.Add(dome);
            var sky=Part(root,"Summer sky",dome,V(0,0,9),Vector3.one*218,"A4DEFC");
            sky.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
