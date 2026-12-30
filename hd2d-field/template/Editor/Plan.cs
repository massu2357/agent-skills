using System;
using System.IO;
using UnityEngine;

namespace FIELDNAME.Making
{
    // What plan.json says. scripts/plan_check.py of the skill reads the same file, so keep the names the same on both sides.
    [Serializable] public sealed class Plan
    {
        public string title="";
        public float[] bounds; // west, south, east, north, in metres. Leave 25 m around the outermost way
        public float[] start,hearth; // where the hero wakes, and the fire of the resting place
        public Kind[] kinds=Array.Empty<Kind>();
        public Way[] ways=Array.Empty<Way>();
        public Pool[] pools=Array.Empty<Pool>();
        public Area[] areas=Array.Empty<Area>();
        public Daylight light=new();

        [Serializable] public sealed class Kind // a kind of ground. Every way has one, and its surroundings follow
        {
            public string name;
            public string ground="path"; // path: trodden soil / grass: green to the middle / rock: bare rock with cliffs around / camp: the resting place
            public string water="none"; // around: boardwalks over a marsh / over: a flooded floor
            public bool ember; // light glows in the cracks
            public float grass=1,flowers=.3f,stained=.1f,reeds=0,trees=.5f,boulders=.5f,litter=.5f,bushes=.45f; // 0..1. flowers and bushes: the part of the possible beds and groups that is planted
            public float[] grassColour={.24f,.40f,.40f},flowerColour={1.08f,1.06f,1.04f},stainColour={.72f,.03f,.06f};
            public bool Rock=>ground=="rock";
        }
        [Serializable] public sealed class Way { public string kind; public float[] from,to,half,height; }
        [Serializable] public sealed class Pool { public float[] at; public float rx,rz; }
        [Serializable] public sealed class Area
        {
            public string name,theme="",landmark=""; // see Places.cs
            public float[] at,label; public float radius; public bool arena; // open ground for a great foe
            public float fogStart=36,fogEnd=84,sunlight=.95f,motes=24;
            public float[] fog,sun,ambient,shaft,mote; // colours
        }
        [Serializable] public sealed class Daylight
        {
            public string name="Before dawn";
            public float[] angles={33,64},sun={.97f,.87f,1},sky={.25f,.30f,.52f},side={.20f,.22f,.40f},ground={.16f,.16f,.28f},fog={.27f,.25f,.40f};
            public float strength=1.75f,fogStart=40,fogEnd=100;
            public float[] turf={.55f,.86f,.86f,.7f},soil={.62f,.62f,.80f},rock={.66f,.56f,.72f};
        }
        public static Plan Read(string path)
        {
            var p=JsonUtility.FromJson<Plan>(File.ReadAllText(path));
            if(p.bounds==null || p.bounds.Length!=4 || p.start==null || p.ways.Length==0)throw new InvalidDataException(path);
            return p;
        }
    }
}
