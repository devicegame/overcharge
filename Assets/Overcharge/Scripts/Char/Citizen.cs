using System.Collections.Generic;
using UnityEngine;

namespace Overcharge
{
    /// <summary>Everyday people: they stroll the street graph, gossip, panic, cheer or curse depending on karma.</summary>
    public class Citizen : Actor
    {
        public enum C { Walk, Stand, Flee, Cower, Cheer, Injured, Dead, Follow } public C st = C.Walk; public bool injured, quest; int i, j, pi, pj; Vector3 goal; float sT, speed, barkT, deadT; public Actor buddy; bool fem; public Vector3 post; string idle;
        public Citizen(string model, Vector3 p, float y)
        {
            side = Side.Civ; Make(model, p, y); fem = model.StartsWith("cit_f"); hp = maxHp = 60; speed = Util.Rand(1.05f, 1.45f); City.NearestCross(p, out i, out j); pi = i; pj = j; goal = Pave(City.cross[i, j]); barkT = Util.Rand(2, 15); idle = fem ? (Util.Rand(0, 1) < .5f ? "f_idle" : "f_listen") : Util.Rand(0, 1) < .5f ? "idle" : "idle_look"; float k = Util.Rand(.82f, 1.08f); rig.SetCol("_Tint", new Color(k, k * Util.Rand(.95f, 1.02f), k * Util.Rand(.92f, 1.02f), 1)); label = "Vatandaş";
        }
        Vector3 Pave(Vector3 c) { return c + new Vector3(Util.Rand(-1f, 1f) * City.colW[i] * .38f, 0, Util.Rand(-1f, 1f) * City.rowW[j] * .38f); }
        public void Stand(Vector3 p, float y, Actor with) { st = C.Stand; post = p; yaw = y; buddy = with; sT = Util.Rand(12, 40); }
        public void Injure() { injured = true; st = C.Injured; hp = 25; rig.Play("sit", .2f); label = "Yaralı"; }
        public void Healed() { injured = false; hp = maxHp; st = C.Cheer; sT = 4.5f; rig.Act("getup_front", .1f, 1.4f); Bark(Pick("Sağ ol… Sağ ol Murdoc!", "Hayatımı kurtardın.", "Annem sana dua edecek.", "Işık bizimle.")); }
        static string Pick(params string[] s) { return s[Util.RandI(0, s.Length)]; } void Bark(string s) { Game.I.Hud.Bark(this, s); barkT = Util.Rand(14, 40); }
        public override void Damage(float d, Vector3 dir, float knock, Hurt k, Actor src)
        {
            if (dead) return; hp -= d; flash = .9f; rig.Hit(dir, 1); if (src != null && src.side == global::Overcharge.Side.Player && d > 1) { Karma.Add(hp <= 0 ? -5 : -.8f, hp <= 0 ? "Bir sivil öldü" : "Sivile zarar verdin"); DistrictSim.I.Morale(City.DistrictAt(t.position), -.03f); } if (hp <= 0) { dead = true; st = C.Dead; rig.Act(Util.Rand(0, 1) < .5f ? "die_back" : "die_front", .1f, 1.1f, false, true); Game.I.Quests.OnCivDown(this, src); } else if (!injured) { if (hp < 26 && !quest) Injure(); else Panic(); }
        }
        public void Panic() { if (injured || dead || st == C.Follow) return; bool cow = Util.Rand(0, 1) < .3f; if (st != C.Flee && st != C.Cower && Util.Rand(0, 1) < .3f) Bark(Pick("Kaçın!", "Yine başladılar!", "Allah'ım!", "Çocuklar içeri!")); st = cow ? C.Cower : C.Flee; sT = cow ? 6 : 7; }
        public override void Tick(float dt)
        {
            Tint(dt); sT -= dt; barkT -= dt; var pl = Game.P; float dist = Vector3.Distance(t.position, pl.t.position); rig.far = dist > 38; Vector3 want = Vector3.zero; if (dead) { deadT += dt; float k = (deadT - 14) / 2; if (k > 0) rig.Set("_Dissolve", Mathf.Clamp01(k)); rig.Tick(dt); if (k > 1) Remove(); return; }
            bool scary = Game.NoiseAt(t.position); if (scary && st != C.Flee && st != C.Cower && !injured) Panic(); rig.look = dist < 7 && !injured ? (Vector3?)pl.Head : buddy != null && st == C.Stand && !buddy.gone ? (Vector3?)buddy.Head : null;
            switch (st)
            {
                case C.Walk: { Vector3 d = Util.Flat(goal - t.position); if (d.magnitude < 1.2f || blocked > .8f) { blocked = 0; int oi = i, oj = j; City_Next(); pi = oi; pj = oj; } want = d.normalized * speed; if (dist < 8 && barkT < 0 && pl.state != Player.S.Climb) React(); if (sT < -30 && Util.Rand(0, 1) < dt * .05f) { st = C.Stand; post = t.position; sT = Util.Rand(5, 12); buddy = null; } break; }
                case C.Stand: { Vector3 d = Util.Flat(post - t.position); if (d.magnitude > .5f) want = d.normalized * speed; else { if (buddy != null && !buddy.gone) Turn(buddy.t.position - t.position, 160, dt); if (!rig.Acting && Util.Rand(0, 1) < dt * .22f) rig.Act(buddy != null ? (fem ? Pick("f_talk1", "f_talk2", "f_talk_excited") : Pick("talk1", "talk2", "talk_excited")) : fem ? "f_listen" : Pick("phone", "think", "idle_look"), .35f); } if (dist < 8 && barkT < 0) React(); if (sT < 0 && !quest) { st = C.Walk; buddy = null; } break; }
                case C.Flee: want = Util.Flat(t.position - (Game.NoisePos.sqrMagnitude > .1f ? Game.NoisePos : pl.t.position)).normalized * 4.3f; if (blocked > .3f) { want = Quaternion.Euler(0, 80, 0) * want; } if (sT < 0) { st = C.Walk; sT = 0; blocked = 0; City.NearestCross(t.position, out i, out j); goal = Pave(City.cross[i, j]); } break;
                case C.Cower: rig.Play("cower", .2f); if (sT < 0) { st = C.Walk; } break;
                case C.Cheer: Turn(pl.t.position - t.position, 300, dt); if (!rig.Acting) rig.Act(Pick("cheer", "clap", "wave"), .2f); if (sT < 0) { st = C.Walk; rig.StopAct(); } break;
                case C.Injured: rig.Play("sit", .25f); if (dist < 12 && barkT < 0) Bark(Pick("Yardım… et…", "Kimse yok mu?", "Bacağım… kalkamıyorum.")); break;
                case C.Follow: { Vector3 d = Util.Flat(goal - t.position); if (d.magnitude > .7f) want = d.normalized * Mathf.Min(4.6f, speed * 2.2f); break; }
            }
            if (injured) { rig.Tick(dt); return; } Walk(want, dt, 9); float v = Util.Flat(velocity).magnitude; if (v > .15f) Turn(velocity, 260, dt); if (st != C.Cower) rig.Loco(v, idle); rig.Tick(dt);
        }
        public void GoTo(Vector3 p) { st = C.Follow; goal = p; } void City_Next() { Nav.RandomNext(ref i, ref j, pi, pj); goal = Pave(City.cross[i, j]); }
        void React()
        {
            int d = City.DistrictAt(t.position); var s = DistrictSim.I; float k = Karma.V, r = Util.Rand(0, 1); if (k > 35 && r < .55f) { st = C.Cheer; sT = 3.5f; Bark(Pick("Murdoc! Buradayız!", "Işığımızı geri verdin!", "Kızım adını duvara yazdı.", "Eyvallah abi!")); return; } if (k < -35 && r < .6f) { Bark(Pick("O geliyor… bakma yüzüne.", "Ondan uzak dur.", "Bizden ne istiyorsun?!", "Canavar…")); Panic(); return; }
            if (s.power[d] < .3f) Bark(Pick("Üç gündür buzdolabı çalışmıyor.", "Yine kesildi elektrik.", "Mumla oturuyoruz be.", "Santral patladığından beri karanlık.")); else if (s.gang[d] > .6f) Bark(Pick("Kablocular haraç istiyor.", "Akşam sokağa çıkma.", "Bakırı söküp satıyorlar.", "Makara'nın adamları köşede.")); else if (s.gang[d] < .2f) Bark(Pick("Mahalle nefes aldı valla.", "Çete çekildi, şükür.", "Çocuklar yine sokakta.")); else Bark(Pick("Gün batımı güzel bugün.", "Çay demledik, gelsene.", "Rüzgâr döndü, lodos var.", "Sen şu elektrikli değil misin?", "Balık bu sene az."));
        }
    }
}
