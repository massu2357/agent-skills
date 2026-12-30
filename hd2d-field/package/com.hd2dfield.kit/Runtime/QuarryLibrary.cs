using System;
using UnityEngine;

namespace HD2DKit
{
    [Serializable]
    public sealed class QuarryLibrary
    {
        public Model[] models;
        [Serializable]
        public sealed class Model
        {
            public string name;
            public float[] xyz, outline;
            public int[] triangles;

            // Flat normals preserve fractured planes. UV2 selects the mineral layer.
            public Mesh Build(Vector3 scale)
            {
                if(!(scale.x>0 && scale.y>0 && scale.z>0)) throw new ArgumentException("Invalid stone scale");
                int n=triangles.Length;
                var p=new Vector3[n];
                var facet=new Vector2[n];
                var indices=new int[n];
                for(int i=0;i<n;i++)
                {
                    int k=3*triangles[i];
                    p[i]=Vector3.Scale(new Vector3(xyz[k],xyz[k+2],xyz[k+1]),scale);
                    indices[i]=i%3==0 ? i : (i%3==1 ? i+1 : i-1);
                    facet[i]=Vector2.one;
                }
                var mesh=new Mesh {name=name,vertices=p,uv2=facet,triangles=indices};
                mesh.RecalculateNormals();
                return mesh;
            }
        }
    }
}
