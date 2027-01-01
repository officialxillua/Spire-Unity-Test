// A door that stands open (Inside.cs), the same sums for the street, its windows and the rooms.
// _SpireDoorS: half the width of the opening, its height, 1: the eye is in the street, 2: the eye is in the room (0: no door open), round above or not: 0, or how large the arch is, 1 for a door 1.15 wide. The opening lies in the plane z = 0 of _SpireDoorM, z out into the street.
// _SpireDoorB: how far the knob, the panels and the glass of the painted door stand out before that plane, and from which height on: they give way to the leaf that moves. 0: nothing does.
#ifndef SPIRE_DOORWAY
#define SPIRE_DOORWAY
float4x4 _SpireDoorM; float4 _SpireDoorS, _SpireDoorB;
bool DoorHole(float2 q) { float x = abs(q.x), y = q.y - _SpireDoorS.y; if (x >= _SpireDoorS.x || y >= 0 || q.y <= -.02) return false; return _SpireDoorS.w < .5 || x < _SpireDoorS.x - .3254 * (y + .547 * _SpireDoorS.w) && x < _SpireDoorS.x - .110 * _SpireDoorS.w - 1.3732 * (y + .209 * _SpireDoorS.w); }
// does the look from the eye to p go through the opening?
bool DoorThru(float3 c, float3 p) { if ((c.z > 0) == (p.z > 0)) return false; float3 q = lerp(c, p, c.z / (c.z - p.z)); return DoorHole(q.xy); }
// what belongs to the city. world: false for figures and things, which stay while the eye is in the room
bool DoorCuts(float3 w, float3 eye, bool world)
{
    if (_SpireDoorS.z < .5) return false; float3 p = mul(_SpireDoorM, float4(w, 1)).xyz, c = mul(_SpireDoorM, float4(eye, 1)).xyz;
    if (world && _SpireDoorB.x > 0 && p.z >= 0 && p.z < _SpireDoorB.x && p.y > _SpireDoorB.y && DoorHole(p.xy)) return true;
    bool thru = DoorThru(c, p); return _SpireDoorS.z < 1.5 ? thru : world && !(thru && p.z > 0);
}
// what belongs to the room: from the street only what lies behind the opening
bool DoorHides(float3 w, float3 eye)
{
    if (_SpireDoorS.z < .5 || _SpireDoorS.z > 1.5) return false; float3 p = mul(_SpireDoorM, float4(w, 1)).xyz, c = mul(_SpireDoorM, float4(eye, 1)).xyz; return c.z <= 0 || p.z >= 0 || !DoorThru(c, p);
}
#endif
