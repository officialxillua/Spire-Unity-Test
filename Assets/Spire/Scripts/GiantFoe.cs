// Fishing with giants: the fish when it has come up onto the bank to fight (Felix, 31 December; Owen: "big fish that will sometimes surface as a mini boss").
// An enemy like the others, so that every class can aim at it, strike it and see its bar, but it has no mind of its own: when it strikes, how, and how much life
// it has left is decided by ONE game, that of the player who hooked it (GiantHost in GiantCore.cs), and comes to the others in the word of the fight.
// Every game reckons for itself whether a blow hits its own hero, as with the shared animals. It never leaves its place on the bank: nobody is chased anywhere.
// Three blows, each announced by a word over its head, a flash at its head, a warning sound and what the body does:
//   the tail: it curls up, then sweeps all around. Everybody close to it is hit. Step back or jump.
//   the wave: it rears up, then slams down, and a wave runs where it looked. Step aside or jump.
//   the lunge: it draws back, then shoots forward where it looked. Step aside.
// Foe.cs is untouched. NetFoes knows nothing of it (it is no den), so nothing there changes.
using UnityEngine;

namespace SpireTest
{
    public class GiantFoe : Foe
    {
        public readonly GiantBody body; public readonly int kind, step; /// what my blows did: told to the one game
        public System.Action<int> harm;
        /// 0 it comes up, 1 it fights, 2 it is beaten, 3 it slides back
        public int mode; float modeT; readonly Vector3 bank, from; readonly float waterY; float yaw, fromYaw; int atk, akind; float atkT = 99, ayaw, out_; bool hit, told, slammed; readonly float lie;
        static readonly string[] Cry = { "The tail!", "A wave!", "It lunges!" }; static readonly Color Spray = new Color(.8f, .95f, 1);
        public GiantFoe(GiantBody b, int kind, int step, Vector3 bank, float yaw, float waterY)
        {
            body = b; this.kind = kind; this.step = step; var K = GiantRules.Kinds[kind]; type = "beast"; name = K.name; boss = true; float R = Mathf.Clamp(b.Long * .28f, 1.1f, 2.1f); d = new KindD { s = Mathf.Max(.45f, b.Wide * .45f), r = R, hp = 1, sp = 0 }; r = R; hp = max = 1; st = "spawn"; paid = () => { };
            lie = Mathf.Max(.25f, b.Wide * .45f); bank.y = Mathf.Max(Wild.Y(bank.x, bank.z), waterY - .3f); this.bank = bank; this.waterY = waterY; pos = bank; a = this.yaw = yaw; from = b.Pos; fromYaw = b.Yaw;
        }
        public override bool Hunting { get { return mode == 1 && !gone; } }
        public override void Remove() { gone = true; body.Destroy(); if (Fight.Lock == this) Fight.Lock = null; }
        public override void Stun(float s) { } public override void Slow(float by, float s) { } public override void Break() { } public override void Parried(bool near) { flash = .13f; } public override void NetDie() { }
        public override bool Hurt(float dmg, float yaw_, float kb, float lift, bool big)
        {
            if (mode != 1 || gone || !(dmg > 0)) return false; if (markUntil > Fight.T) dmg *= markD; dmg = Mathf.Max(1, Mathf.Round(dmg * Random.Range(.94f, 1.06f))); if (harm != null) harm((int)dmg); flash = .13f; Wild.Stir();
            Pops.Say(pos + Vector3.up * (lie * 2 + 1.2f), ((int)dmg).ToString(), big ? Pops.Big : Pops.Plain); var at = pos + Vector3.up * lie - new Vector3(Mathf.Sin(yaw_), 0, Mathf.Cos(yaw_)) * r * .6f; Fx.Hit(at, yaw_, big, Fight.P != null ? Fight.P.col : Fx.White); Sfx.Hit(big, at, "skirm", false); return true;
        }
        /// how it stands, from the one game: every picture
        public void Sync(int mode_, float age, int hp_, int max_, int atk_, int akind_, float atkAge, float ayaw_)
        {
            if (mode_ != mode) { mode = mode_; modeT = age; if (mode == 1) { st = "move"; } else { st = mode == 2 ? "die" : "spawn"; if (Fight.Lock == this) Fight.Lock = null; } }
            max = Mathf.Max(1, max_); hp = mode == 2 ? 0 : Mathf.Clamp(hp_, 0, max); if (atk_ > atk) { atk = atk_; akind = Mathf.Clamp(akind_, 0, 2); atkT = atkAge; ayaw = ayaw_; hit = told = slammed = wet = false; }
        }
        static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }
        public override void Tick(float dt)
        {
            if (gone) return; clock += dt; modeT += dt; atkT += dt; flash -= dt; var P = Fight.P; float T = clock, flop = Mathf.Abs(Mathf.Sin(T * 2.6f)), roll = 80 + 7 * Mathf.Sin(T * 5.2f), pitch = 0, up = lie + .10f * flop; var mid = bank; float face = yaw;
            if (mode == 0)
            {   // out of the water, onto the bank
                float k = Ease(modeT / (float)GiantRules.Announce); mid = Vector3.Lerp(from, bank, k); mid.y = Mathf.Lerp(from.y, bank.y + up, k) + Mathf.Sin(k * Mathf.PI) * body.High * .5f; face = fromYaw + Mathf.DeltaAngle(fromYaw * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg) * Mathf.Deg2Rad * k; roll *= k; pitch = -25 * Mathf.Sin(k * Mathf.PI);
                if (Random.value < dt * 30) Fx.Bits(mid + Random.insideUnitSphere * body.Long * .3f, 2, Spray, 4, 9, .6f, .055f); pos = mid; a = face; body.Place(mid, face, pitch, roll); return;
            }
            if (mode == 2) { float k = Ease(modeT / .8f); body.Place(bank + Vector3.up * lie, yaw, 0, Mathf.Lerp(roll, 90, k)); pos = bank; return; }
            if (mode == 3)
            {   // back into the water, tail first
                float k = Ease(modeT / 2.6f); mid = Vector3.Lerp(bank, from, k); mid.y = Mathf.Lerp(bank.y + up, waterY - body.High * 1.2f, k * k); roll *= 1 - k; pos = bank; body.Place(mid, yaw, 12 * k, roll); if (Random.value < dt * 20 * (1 - k)) Fx.Bits(mid, 2, Spray, 3, 9, .5f, .05f); return;
            }
            // it fights
            float W = (float)GiantRules.Wind[akind], L = (float)GiantRules.BlowLasts[akind], u = atkT, fwd = 0; bool busy = atk > 0 && u < W + L + 1.3f;
            if (busy)
            {
                float turn = Ease(u / (W * .7f)); yaw += Mathf.DeltaAngle(yaw * Mathf.Rad2Deg, ayaw * Mathf.Rad2Deg) * Mathf.Deg2Rad * Mathf.Min(1, turn * dt * 8); face = yaw;
                if (!told) { told = true; Pops.Say(bank + Vector3.up * (lie * 2 + 1.8f), Cry[akind], Pops.Bad); Sfx.Play("warn", .55f, akind == 2 ? 1.1f : .9f, bank); }
                if (u < W && u > W - .32f && !slammed) { slammed = true; Fx.Flash(body.Head + Vector3.up * .3f, .7f + body.Wide * .3f, new Color(1, .35f, .3f)); }
                float dmg = (float)GiantRules.BossBlow(kind, step, akind) * Wild.Gap(GiantRules.Kinds[kind].lv); var to = P != null ? P.pos - bank : Vector3.zero; to.y = 0; float D = to.magnitude;
                if (akind == 0)
                {   // the tail: curl up, sweep round
                    float curl = Ease(u / W), sweep = Ease((u - W) / L); face = yaw - 1.2f * curl + (Mathf.PI * 2 + 1.2f) * sweep; /* once round, and it lies as before */ up += .25f * curl * (1 - sweep); roll = 80 + 10 * curl * (1 - sweep);
                    if (u >= W && u < W + L && Random.value < dt * 60) Fx.Dust(bank + new Vector3(Mathf.Sin(face + Mathf.PI), 0, Mathf.Cos(face + Mathf.PI)) * body.Long * .5f, 2, 3, .7f);
                    if (!hit && u >= W + L * .35f) { hit = true; Sfx.Play("whoosh", .7f, .7f, bank); if (P != null && !P.down && D < r + 3 && P.height < .7f) P.TakeHit(dmg, bank, false, this, true); }
                }
                else if (akind == 1)
                {   // the wave: rear up, slam down, and the water runs where it looked
                    float rear = Ease(u / W) * (u < W ? 1 : 0); pitch = -38 * rear; up += body.Long * .18f * rear; float v = (u - W) / L;
                    if (u >= W && !hit) { hit = true; Sfx.Play("splash", .7f, .8f, bank); Sfx.Play("boom", .35f, 1.2f, bank); Fight.Shake(.25f); Fx.Dust(bank, 10, 4, .9f); }
                    if (v >= 0 && v <= 1)
                    {
                        float front = 1.5f + v * 9; var f = new Vector3(Mathf.Sin(ayaw), 0, Mathf.Cos(ayaw)); for (int i = 0; i < 3; i++) { float w = ayaw + Random.Range(-.6f, .6f); Fx.Bits(bank + new Vector3(Mathf.Sin(w), 0, Mathf.Cos(w)) * front + Vector3.up * .2f, 1, Spray, 2.5f, 9, .45f, .06f); }
                        if (!wet && P != null && !P.down && Mathf.Abs(D - front) < .8f && P.height < .5f && Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, ayaw * Mathf.Rad2Deg)) < 38) { wet = true; P.TakeHit(dmg, bank, false, this, true); }
                    }
                }
                else
                {   // the lunge: draw back, shoot forward, slide home
                    float draw = Ease(u / W) * (u < W ? 1 : 0), go = Ease((u - W) / .3f), home = Ease((u - W - L) / 1.1f); fwd = -.9f * draw + 4.6f * go * (1 - home); if (u < W) up += .05f * Mathf.Sin(T * 40);
                    if (u >= W && u < W + L && !hit) { var at = bank + new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)) * fwd; var q = P != null ? P.pos - at : Vector3.one * 99; q.y = 0; if (u < W + .05f) Sfx.Play("whoosh", .8f, .9f, bank); if (P != null && !P.down && q.magnitude < r + .8f && P.height < body.Wide) { hit = true; P.TakeHit(dmg, at, false, this, true); } }
                    if (u >= W && u < W + L + .4f && Random.value < dt * 40) Fx.Dust(bank + new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)) * fwd, 2, 3, .7f);
                }
            }
            else { face = yaw + .07f * Mathf.Sin(T * 3.1f); if (flop < .06f && Random.value < dt * 20) Fx.Dust(bank, 3, 2, .6f); }
            mid = bank + new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)) * fwd + Vector3.up * up; pos = new Vector3(mid.x, bank.y, mid.z); a = face; body.Place(mid, face, pitch, roll);
            if (flash > 0) Fx.Dot(mid, body.Wide * .8f, Color.white, .25f * Mathf.Clamp01(flash / .13f));
        }
        bool wet;
    }
}
