#ifndef HD2D_FIELD_WIND
#define HD2D_FIELD_WIND
// Eastward gusts travel through the meadow, shadows and branches together.
float FieldWind(float2 p, float t) {
    float front = dot(p,float2(.72,.39)) - t*1.88;
    float bend = sin(p.y*.71 - t*.43);
    float swell = .69 + .31*sin(.37*front + bend);
    return swell*(sin(front + .63*bend) + .31*sin(2.47*front + p.y*.81));
}
#endif
