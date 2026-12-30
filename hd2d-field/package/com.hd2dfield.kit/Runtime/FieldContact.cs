using UnityEngine;

namespace HD2DKit
{
    public static class FieldContact
    {
        // Plant/actor disc versus one simple world-space XZ footprint. Include
        // the full wind envelope for plants. Polygons may be concave.
        public static bool Overlap(Vector2 center, float radius, Vector2[] rim)
        {
            if(rim==null || rim.Length<3 || !(radius>=0)) throw new System.ArgumentException("Invalid footprint");
            bool inside=false;
            Vector2 a=rim[rim.Length-1];
            foreach(Vector2 b in rim)
            {
                Vector2 d=b-a;
                float t=d.sqrMagnitude>0 ? Mathf.Clamp01(Vector2.Dot(center-a,d)/d.sqrMagnitude) : 0;
                if((a+t*d-center).sqrMagnitude<=radius*radius) return true;
                if((a.y>center.y)!=(b.y>center.y) && center.x<a.x+d.x*(center.y-a.y)/d.y)
                    inside=!inside;
                a=b;
            }
            return inside;
        }

        // Upward-facing world-space triangle under an actor's centre.
        // A separate per-piece height limit and radius check still apply.
        public static bool Support(Vector2 xz,Vector3 a,Vector3 b,Vector3 c,float minUp,out float y)
        {
            y=0;
            var n=Vector3.Cross(b-a,c-a);
            if(n.y<=1e-8f || n.y<minUp*n.magnitude) return false;
            var p=new Vector3(xz.x,0,xz.y);
            float u=Vector3.Cross(b-p,c-p).y/n.y;
            float v=Vector3.Cross(c-p,a-p).y/n.y;
            float w=1-u-v;
            if(Mathf.Min(u,Mathf.Min(v,w)) < -1e-5f)return false;
            y=u*a.y+v*b.y+w*c.y;
            return true;
        }
    }
}
