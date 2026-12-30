using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace HD2DKit
{
    // Horizontal reaches running toward +X. All distances in world metres.
    public static class StreamBed
    {
        public readonly struct Stone
        {
            public readonly float x, offset, width, depth;
            public Stone(float x, float offset, float width, float depth)
            {
                if (!(width > 0 && depth > 0)) throw new ArgumentOutOfRangeException(nameof(width));
                this.x=x; this.offset=offset; this.width=width; this.depth=depth;
            }
        }

        public static Color Current(float along, float cross, float depth, Stone[] stones, out Vector2 eddy)
        {
            eddy=new Vector2(100,100);
            float bend=0,wake=0,white=0;
            foreach(var rock in stones)
            {
                if (!(rock.width>0 && rock.depth>0)) throw new ArgumentException("Invalid stone");
                float x=(along-rock.x)/rock.width;
                float y=(cross-rock.offset)/rock.depth;
                var d=new Vector2(x-1.76f,y);
                if(d.sqrMagnitude<eddy.sqrMagnitude) eddy=d;
                if(x< -3 || x>7 || Abs(y)>4)continue;
                float r=Sqrt(x*x+y*y);
                bend+=rock.depth*y*Exp(-.44f*x*x-.54f*y*y)*1.28f;
                white=Max(white,Exp(-5*(r-1)*(r-1))*Clamp01(.83f-.43f*x));
                wake=Max(wake,SmoothStep(0,1,InverseLerp(.22f,1.27f,x))*Exp(-.11f*x*x-.64f*y*y));
            }
            return new Color(Clamp01((128+180*bend)/255),wake,white,Clamp01(depth*1.2f));
        }

        public static Mesh Build(float start, float end, float level, int nx, int nz,
            Func<float,float> center, Func<float,float> halfWidth,
            Func<float,float,float> ground, params Stone[] stones)
        {
            if(!(end>start) || nx<1 || nz<2 || (nx+1d)*(nz+1d)>65535)
                throw new ArgumentException("Split the reach or adjust grid resolution");
            int count=(nx+1)*(nz+1), t=0;
            var vertices=new Vector3[count];
            var uv=new Vector2[count];
            var eddy=new Vector2[count];
            var banks=new Vector2[count];
            var colors=new Color32[count];
            var triangles=new int[nx*nz*6];
            for(int i=0;i<=nx;i++)
            {
                float u=(float)i/nx,x=Lerp(start,end,u),z=center(x),w=halfWidth(x);
                if(!(w>0)) throw new ArgumentException("Channel width must be positive");
                for(int j=0;j<=nz;j++)
                {
                    int k=i*(nz+1)+j;
                    float v=(float)j/nz,d=(2*v-1)*(w+.30f);
                    vertices[k]=new Vector3(x,level,z+d);
                    uv[k]=new Vector2(u,v);
                    banks[k]=new Vector2(z,w);
                    colors[k]=Current(x,d,level-ground(x,z+d),stones,out eddy[k]);
                    if(i==nx || j==nz) continue;
                    int b=k+nz+1;
                    triangles[t++]=k; triangles[t++]=k+1; triangles[t++]=b;
                    triangles[t++]=b; triangles[t++]=k+1; triangles[t++]=b+1;
                }
            }
            var mesh=new Mesh {name="Brook",vertices=vertices,uv=uv,uv2=eddy,uv3=banks,colors32=colors,triangles=triangles};
            var bounds=mesh.bounds;
            bounds.Expand(new Vector3(0,.32f,0));
            mesh.bounds=bounds;
            return mesh;
        }
    }
}
