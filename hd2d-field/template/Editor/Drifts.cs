using UnityEngine;
using static UnityEngine.Mathf;

namespace FIELDNAME.Making
{
    // Where flowers and bushes gather. Scattering each plant by itself gives an even noise that the eye cannot rest on.
    // Here every bed is one colour and one shape of flower, with bare turf left between the beds.
    // Only positions and numbers, no scene: scripts can draw the result without Unity.
    public static class Drifts
    {
        const float Bed=4.6f,Group=7.5f; // metres from one possible bed or group to the next
        static float Hash(int x,int z,int salt)
        {
            unchecked{uint h=(uint)(x*374761393+z*668265263+salt*1274126177);h=(h^(h>>13))*1274126177u;h^=h>>16;return (h&0xffffff)/16777216f;}
        }

        // 0 on bare turf, 1 in the heart of a bed. share is the part of the possible beds that is planted.
        // stained and kind are the same for the whole bed.
        public static float Flowers(float x,float z,float share,float stain,out bool stained,out int kind)
        {
            float best=0;stained=false;kind=0;int cx=FloorToInt(x/Bed),cz=FloorToInt(z/Bed);
            for(int j=cz-1;j<=cz+1;j++)for(int i=cx-1;i<=cx+1;i++)
            {
                if(Hash(i,j,1)>=share)continue;
                float u=(i+Lerp(.25f,.75f,Hash(i,j,2)))*Bed,v=(j+Lerp(.25f,.75f,Hash(i,j,3)))*Bed;
                float wide=Lerp(.85f,1.9f,Hash(i,j,4)),deep=wide*Lerp(.5f,.8f,Hash(i,j,5)); // wider than deep: seen from the south
                float d=Sqrt((x-u)*(x-u)/(wide*wide)+(z-v)*(z-v)/(deep*deep))+(PerlinNoise(x*1.3f+17,z*1.3f+5)-.5f)*.7f;
                float k=1-SmoothStep(0,1,InverseLerp(.55f,1.05f,d));
                if(k<=best)continue;
                best=k;stained=Hash(i,j,6)<stain;kind=(int)(Hash(i,j,7)*3);
            }
            return best;
        }

        // The members of the group of bushes in one square of the grid: one large, the others smaller and close to it. x, z and radius; empty when bare.
        public static Vector3[] Bushes(int i,int j,float share)
        {
            if(Hash(i,j,11)>=share)return System.Array.Empty<Vector3>();
            int n=3+(int)(Hash(i,j,12)*3);var all=new Vector3[n];
            float x=(i+Lerp(.25f,.75f,Hash(i,j,13)))*Group,z=(j+Lerp(.25f,.75f,Hash(i,j,14)))*Group,big=Lerp(.95f,1.4f,Hash(i,j,15)),turn=Hash(i,j,16)*2*PI;
            all[0]=new Vector3(x,z,big);
            for(int k=1;k<n;k++)
            {
                float a=turn+k*2.4f,r=big*Lerp(.42f,.7f,Hash(i,j,20+k)),reach=(big+r)*Lerp(.72f,.95f,Hash(i,j,30+k));
                all[k]=new Vector3(x+Cos(a)*reach,z+Sin(a)*reach*.6f,r);
            }
            return all;
        }
        // Turf is not one even height either: short and bright where one walks and looks, tall and deeper in slow patches. x: height, y: brightness.
        public static Vector2 Turf(float x,float z)
        {
            float k=SmoothStep(0,1,InverseLerp(.50f,.64f,PerlinNoise(x*.21f+9,z*.30f+3)));
            return new Vector2(Lerp(.42f,1.25f,k),Lerp(1.12f,.70f,k));
        }
        // One tuft of a bush. The foot is dark, the crown and the side toward the sun (left) are bright: this step is what makes it stand out from the grass.
        public static float Crown(float up,float side)=>Lerp(.30f,1.22f,SmoothStep(0,1,InverseLerp(.12f,.95f,up*.85f+.15f-side*.22f)));
        public static int Square(float at)=>FloorToInt(at/Group);
    }
}
