using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using static SunpressWinery.CellarShapes;

namespace SunpressWinery
{
    public sealed partial class Sunpress
    {
        readonly List<AudioClip> ambienceClips=new();
        readonly Transform[] motes=new Transform[54];
        readonly Transform[] workshop=new Transform[4];
        float lastChord=-1;
        AudioSource engine;
        AudioClip MakeLoop(string label,float[] samples,bool loop,float volume)
        {
            var clip=AudioClip.Create(label,samples.Length,1,24000,false);
            clip.SetData(samples,0);ambienceClips.Add(clip);
            if(loop)
            {
                var source=gameObject.AddComponent<AudioSource>();source.clip=clip;source.loop=true;
                source.volume=volume;source.Play();
            }
            return clip;
        }
        void PluckNote(float[] track,float start,int midi,float gain,float length)
        {
            float hz=440*Mathf.Pow(2,(midi-69)/12f);
            for(int i=0;i<length*24000;i++)
            {
                float t=i/24000f, phase=t*hz*2*Mathf.PI;
                float note=Mathf.Sin(phase)+.38f*Mathf.Sin(phase*2.002f)+.14f*Mathf.Sin(phase*3.001f);
                float amplitude=Mathf.Min(1,t*125)*Mathf.Exp(-5*t/length)*Mathf.Clamp01((length-t)*15);
                track[(i+(int)(start*24000))%track.Length]+=note*gain*amplitude;
            }
        }
        readonly AudioClip[] bells=new AudioClip[5];
        void StartAmbience()
        {
            var motor=new float[24000];
            for(int i=0;i<motor.Length;i++)
            {
                float a=i*Mathf.PI*2/24000;
                motor[i]=(.21f*Mathf.Sin(69*a)+.11f*Mathf.Sin(138*a)+.05f*Mathf.Sin(205*a))*(.8f+.2f*Mathf.Sin(12*a));
            }
            engine=gameObject.AddComponent<AudioSource>();engine.playOnAwake=false;engine.loop=true;
            engine.clip=MakeLoop("Courier motor",motor,false,0);
            var tune=new float[24000*32];
            int[,] harmony={{50,57,62,66,69},{45,52,61,64,69},{47,54,59,62,66},{43,50,59,62,67},
                            {50,57,62,66,69},{42,49,57,61,66},{43,50,59,62,67},{45,52,57,61,64}};
            int[] picking={0,2,3,4,1,3,2,3};
            for(int bar=0;bar<8;bar++)
            for(int n=0;n<8;n++)
            {
                float start=bar*4+n*.5f+(n%2)*.034f;
                PluckNote(tune,start,harmony[bar,picking[n]],n%4==0?.23f:.132f,2.4f);
                if(n==3 || n==6)PluckNote(tune,start+.25f,harmony[bar,bar%2==0?4:3]+12,.042f,1.8f);
            }
            MakeLoop("The west terrace",tune,true,.23f);
            var air=new float[24000*18];var noise=new System.Random(624);
            float wind=0;
            for(int i=0;i<air.Length;i++)
            {
                wind=Mathf.Lerp(wind,(float)noise.NextDouble()-.5f,.024f);
                air[i]=wind*(.64f+.24f*Mathf.Sin(i*Mathf.PI*6/air.Length));
            }
            foreach(float onset in new[]{1.1f,1.43f,5.25f,9.42f,9.74f,10.06f,15.7f})
            for(int j=0;j<5200;j++)
            {
                float f=j/5200f;
                air[(int)(onset*24000)+j]+=.087f*Mathf.Sin(f*Mathf.PI)*Mathf.Sin(f*(2400+230*f+80*Mathf.Sin(7*f+onset)));
            }
            MakeLoop("Olive trees and finches",air,true,.28f);
            int[][] notes={new[]{69,76},new[]{62,66,69},new[]{57,64,69,73},new[]{62,69,74,78,81},new[]{69,73,76,81}};
            for(int n=0;n<5;n++)
            {
                var data=new float[48000];
                for(int i=0;i<notes[n].Length;i++)PluckNote(data,i*(n<2?.07f:.135f),notes[n][i],.29f,1.25f);
                bells[n]=MakeLoop("Estate chime "+n,data,false,0);
            }
            for(int i=0;i<motes.Length;i++)motes[i]=g.Part(transform,"Dust",g.Fruit,Vector3.zero,Vector3.one*.013f,"FFEEB6");
            for(int i=0;i<6;i++)
            {
                var bird=g.Group(transform,"Swallow",Vector3.zero);
                for(int side=-1;side<=1;side+=2)
                {
                    var joint=g.Group(bird,"Wing",Vector3.zero);
                    g.Part(joint,"Feathers",g.Leaf,V(side*.24f,0,0),V(.53f,.051f,.19f),Iron);
                }
                birds.Add(bird);
            }
            for(int i=0;i<4;i++)
            {
                var pos=V(-7.12f,0,-5.7f-i*.68f);
                Board(transform,"Bench",pos+Vector3.up*.89f,V(1.05f,.09f,.69f),Oak);
                Board(transform,"Leg",pos+Vector3.up*.43f,V(.26f,.86f,.55f),Timber);
            }
        }
        void Chime(int id)
        {
            if(id==1 && Time.time-lastChord<.32f)return;
            lastChord=Time.time;var source=voices[voice++%voices.Length];
            source.pitch=1;source.PlayOneShot(bells[id],.68f);
        }
        void AnimateCountry()
        {
            float t=Time.time;
            sails.localRotation=R(0,0,t*11);
            for(int i=0;i<branches.Count;i++)
                branches[i].localRotation=R(2*Mathf.Sin(t*1.35f+i),i*37,4*Mathf.Sin(t*.92f+i*.73f));
            for(int i=0;i<birds.Count;i++)
            {
                var b=birds[i];float a=t*.083f+i*.14f;
                b.position=V(20*Mathf.Sin(a),9+Mathf.Sin(i*2+t*.63f),13+18*Mathf.Cos(a)+i);
                b.localRotation=R(0,90+a*Mathf.Rad2Deg,-10);
                float flap=Mathf.Sin(t*9+i)*26;
                b.GetChild(0).localRotation=R(0,0,flap);b.GetChild(1).localRotation=R(0,0,-flap);
            }
            for(int i=0;i<motes.Length;i++)
            {
                float h=.37f+Mathf.Repeat(i*.427f+t*.095f,2.64f);
                motes[i].position=V(-8+Mathf.Repeat(i*3.23f+t*.32f,17),h,-3.9f+3.4f*Mathf.Sin(i*1.27f+t*.15f));
            }
            bool nearby=(deliveryDoor.position-body.position).sqrMagnitude<7;
            deliveryDoor.localRotation=Quaternion.Slerp(deliveryDoor.localRotation,R(0,nearby?-95:0,0),Time.deltaTime*5);
            if(heads.gameObject.activeSelf)heads.position=bench+V(-.11f,.68f+(lineOn?.035f*Mathf.Sin(t*14):0),-.08f);
            tapLever.localRotation=Quaternion.Slerp(tapLever.localRotation,R(pouring?40:0,0,0),Time.deltaTime*12);
        }
    }
}
