using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Overcharge
{
    /// <summary>Conversation screen: the player types anything, the character answers, job offers arrive as a card.</summary>
    public class DialogueUi
    {
        readonly RectTransform root; readonly CanvasGroup g; readonly Image pic; readonly Text who, role, line, src, trustT, fearT; readonly Image trustB, fearB; readonly InputField input; readonly List<Ui.Btn> quick = new List<Ui.Btn>(); readonly RectTransform card; readonly Text cGiver, cTitle, cBrief, cGoal, cTerms; readonly Ui.Btn yes, no, bye, send; public Dialogue d; Npc npc; float show, chars, cardK, trust, fear; string full = "", mine = ""; bool streaming; readonly Text you; float camT; int shot; public bool Open { get { return d != null; } } float endT = -1;
        static Vector2 V(float x, float y) { return new Vector2(x, y); }
        static readonly string[] Quick = { "Bana göre bir iş var mı?", "Şehirde durum nasıl?", "Karşılığında ne vereceksin? Fazlasını isterim.", "Bana kendinden bahset." };
        public DialogueUi()
        {
            root = Ui.Canvas("Diyalog", 20); g = Ui.Group(root, 0); var sh = Ui.Img(Ui.Rect(root, "golge", V(.5f, 0), V(.5f, 0), Vector2.zero, V(2600, 560)), "ui_grad_v", new Color(.01f, .02f, .03f, .88f)); var p = Ui.Rect(root, "panel", V(.5f, 0), V(.5f, 0), V(0, 42), V(1480, 330));
            pic = Ui.Box(p, "portre", V(0, 1), V(0, 1), V(0, 0), V(188, 188), null, Color.white); Ui.Box(p, "cerceve", V(0, 1), V(0, 1), V(0, 0), V(188, 188), "ui_frame", new Color(.95f, .92f, .87f, .35f)); trustT = Ui.Txt(p, "guven", V(0, 1), V(0, 1), V(0, -200), V(188, 24), "Güven", Ui.Cond, 20, Ui.Dim); trustB = Ui.Track(p, "guven c", V(0, 1), V(0, 1), V(0, -226), V(188, 5), Palette.Volt); fearT = Ui.Txt(p, "korku", V(0, 1), V(0, 1), V(0, -240), V(188, 24), "Korku", Ui.Cond, 20, Ui.Dim); fearB = Ui.Track(p, "korku c", V(0, 1), V(0, 1), V(0, -266), V(188, 5), Palette.Rage);
            who = Ui.Soft(Ui.Txt(p, "kim", V(0, 1), V(0, 1), V(222, 6), V(700, 50), "", Ui.Title, 44, Ui.Text)); role = Ui.Soft(Ui.Txt(p, "rol", V(0, 1), V(0, 1), V(224, -44), V(800, 28), "", Ui.Cond, 22, Ui.Dim)); src = Ui.Soft(Ui.Txt(p, "kaynak", V(1, 1), V(1, 1), V(0, -4), V(520, 26), "", Ui.Cond, 19, Ui.Dim, TextAnchor.UpperRight)); you = Ui.Soft(Ui.Txt(p, "sen", V(0, 1), V(0, 1), V(224, -80), V(1240, 28), "", Ui.Body, 20, Util.A(Ui.Accent, .85f))); line = Ui.Soft(Ui.Txt(p, "satir", V(0, 1), V(0, 1), V(224, -110), V(1250, 112), "", Ui.Body, 29, Ui.Text));
            input = Ui.Input(p, "giris", V(0, 0), V(0, 0), V(222, 50), V(1064, 54), "Kendi cümlenle yaz, sonra Enter…", 24, 280); input.onSubmit.AddListener(s => Submit(s)); send = Ui.Button(p, "gonder", V(1, 0), V(1, 0), V(0, 50), V(182, 54), "Söyle", 25, () => Submit(input.text)); for (int i = 0; i < Quick.Length; i++) { int k = i; float w = i == 2 ? 392 : i == 0 ? 256 : i == 1 ? 232 : 246; float x = 222; for (int j = 0; j < i; j++) x += (j == 2 ? 392 : j == 0 ? 256 : 232) + 10; quick.Add(Ui.Button(p, "hizli" + i, V(0, 0), V(0, 0), V(x, 2), V(w, 40), Quick[i], 20, () => Submit(Quick[k]), TextAnchor.MiddleCenter, new Color(.62f, .72f, .80f, .5f))); } bye = Ui.Button(p, "git", V(1, 0), V(1, 0), V(0, 2), V(100, 40), "Ayrıl", 21, () => Submit("Görüşürüz."), TextAnchor.MiddleCenter, Palette.Bad);
            card = Ui.Rect(root, "teklif", V(1, .5f), V(1, .5f), V(-72, 150), V(480, 400)); Ui.Img(Ui.Fill(card, "zemin"), "ui_panel", new Color(.03f, .05f, .07f, .93f), true); Ui.Img(Ui.Rect(card, "serit", V(0, 1), V(0, 1), V(0, -16), V(5, 368)), null, Ui.Accent); cGiver = Ui.Txt(card, "veren", V(0, 1), V(0, 1), V(30, -22), V(420, 26), "", Ui.Cond, 21, Ui.Dim); cTitle = Ui.Txt(card, "ad", V(0, 1), V(0, 1), V(30, -46), V(430, 50), "", Ui.Title, 42, Ui.Text); cBrief = Ui.Txt(card, "ozet", V(0, 1), V(0, 1), V(30, -102), V(424, 124), "", Ui.Body, 21, Ui.Text); cGoal = Ui.Txt(card, "hedef", V(0, 1), V(0, 1), V(30, -232), V(424, 52), "", Ui.Head, 23, Ui.Accent); cTerms = Ui.Txt(card, "kosul", V(0, 1), V(0, 1), V(30, -288), V(424, 26), "", Ui.Cond, 20, Palette.Heal); yes = Ui.Button(card, "kabul", V(0, 0), V(0, 0), V(28, 24), V(206, 54), "Kabul et", 25, Accept, TextAnchor.MiddleCenter, Palette.Volt); no = Ui.Button(card, "ret", V(1, 0), V(1, 0), V(-24, 24), V(206, 54), "Geri çevir", 25, () => Submit("Hayır, bu işi istemiyorum."), TextAnchor.MiddleCenter, Palette.Rage); root.gameObject.SetActive(false);
        }
        public void Begin(Npc n, Dialogue dl)
        {
            npc = n; d = dl; root.gameObject.SetActive(true); card.gameObject.SetActive(false); cardK = 0; endT = -1; frame = -1; pic.sprite = Res.Sprite("p:" + d.npc.id); who.text = d.npc.name; role.text = char.ToUpper(d.npc.role[0], new System.Globalization.CultureInfo("tr-TR")) + d.npc.role.Substring(1) + (d.radio ? "  ·  telsiz bağlantısı" : ""); trust = d.mem.trust; fear = d.mem.fear; full = ""; chars = 0; mine = ""; you.text = ""; line.text = ""; streaming = false; shot = 0; camT = 0; input.text = ""; d.OnTurn = OnTurn; if (npc != null) npc.talking = true; Sfx.Hush(); d.Open(); Focus();
        }
        void Focus() { input.ActivateInputField(); Ui.Select(input); }
        void Submit(string s)
        {
            if (d == null || d.busy || endT > 0) return; s = Util.Clean(s, 280); if (s.Length == 0) { Focus(); return; } input.text = ""; mine = s; you.text = "Sen: " + s; full = ""; chars = 0; line.text = ""; if (npc != null) { shot = 1; camT = 0; } var it = Intent.Read(s); if (Game.P != null) Game.P.rig.Act(it.threat > .3f ? "talk_excited" : Util.Rand(0, 1) < .5f ? "talk1" : "talk2", .3f); if (it.refuse && d.offer != null) { d.Refuse(); card.gameObject.SetActive(false); } d.Say(s); if (!GameInput.PadActive) Focus();
        }
        void OnTurn(Turn t)
        {
            if (d == null) return; full = t.reply; if (!streaming) chars = 0; streaming = false; src.text = Source(t); if (npc != null) { npc.Gesture(t.tone); shot = 0; camT = 0; } if (t.offer != null) Card(t.offer); else if (d.offer == null) card.gameObject.SetActive(false); if (t.end) endT = 2.2f; if (t.remember != "") Game.I.Hud.Toast(d.npc.name + " bunu hatırlayacak", Palette.Mist);
        }
        string Source(Turn t) { return t.llm ? "LM Studio  ·  " + Game.I.Llm.Active + "  ·  " + (Game.I.Llm.LastMs / 1000).ToString("0.0") + " sn" : t.note != "" ? "Yerleşik yazar  ·  " + Util.Clean(t.note, 60) : "Yerleşik yazar  ·  LM Studio kapalı"; }
        void Card(Quest q) { card.gameObject.SetActive(true); cardK = 0; cGiver.text = q.Giver.name + " bir iş teklif ediyor"; cTitle.text = q.title; cBrief.text = q.brief; cGoal.text = q.s1.text; cTerms.text = "+" + q.Xp + " tecrübe" + (q.bonus > .01f ? "  ·  pazarlık payı %" + Mathf.RoundToInt(q.bonus * 100) : "") + (q.forced ? "  ·  tehditle" : ""); if (q.terms != "" && q.bonus <= .01f) cTerms.text += "  ·  " + q.terms; Sfx.Ui("quest_new", .4f, 1.2f); }
        void Accept() { if (d == null || d.offer == null) return; var q = d.offer; d.Accept(); End(); Game.I.Quests.Start(q); }
        public void End() { if (d == null) return; d.ended = true; d.Close(); d = null; if (npc != null) { npc.talking = false; npc.talkLvl = 0; } npc = null; Ui.Deselect(); Game.I.DialogueClosed(); }
        public void Tick(float ud)
        {
            show = Mathf.MoveTowards(show, d != null ? 1 : 0, ud * 4); g.alpha = show; g.interactable = g.blocksRaycasts = d != null; if (d == null) { if (show <= 0 && root.gameObject.activeSelf) root.gameObject.SetActive(false); return; }
            if (GameInput.Pause) { End(); return; } string part = d.busy ? d.partial : ""; if (part.Length > 1) { if (!streaming) { streaming = true; chars = 0; } full = part; } int n0 = (int)chars; if (full.Length > 0) chars = Mathf.Min(full.Length, chars + ud * 46); int n = Mathf.Min(full.Length, (int)chars); bool typing = n < full.Length || d.busy && streaming; if (n != n0 || line.text.Length != n) line.text = full.Substring(0, n); if (n != n0 && n % 3 == 0 && n < full.Length && full[n] > ' ') Sfx.Ui("blip" + (1 + (full[n] % 4)), .13f, npc != null && npc.rig.female || d.npc.id == "kivilcim" ? 1.35f : .85f); if (d.busy && full.Length == 0) line.text = Ui.Col(Ui.Dim, new string('.', 1 + (int)(Time.unscaledTime * 3) % 3)); if (npc != null) npc.talkLvl = typing && n < full.Length ? .25f + .75f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 11) * Mathf.Sin(Time.unscaledTime * 6.1f)) : 0;
            trust = Mathf.MoveTowards(trust, d.mem.trust, ud * 25); fear = Mathf.MoveTowards(fear, d.mem.fear, ud * 25); Ui.Bar(trustB, trust / 100); Ui.Bar(fearB, fear / 100); trustT.text = "Güven  " + Mathf.RoundToInt(trust); fearT.text = "Korku  " + Mathf.RoundToInt(fear); bool can = !d.busy && endT < 0; foreach (var q in quick) q.b.interactable = can; send.b.interactable = bye.b.interactable = yes.b.interactable = no.b.interactable = can; if (card.gameObject.activeSelf) { cardK = Mathf.MoveTowards(cardK, 1, ud * 4); card.anchoredPosition = V(-72 + (1 - Util.Smooth(0, 1, cardK)) * 80, 150); } if (endT > 0 && n >= full.Length) { endT -= ud; if (endT <= 0) { End(); return; } }
            CamShot(ud);
        }
        int frame = -1, frameShot = -1; // which framing is in use, re-chosen at every cut
        static bool Clear(Vector3 p, Vector3 a) { Vector3 v = p - a; return !Physics.CheckSphere(p, .16f, Layers.World) && !Physics.SphereCast(a, .10f, v.normalized, out _, v.magnitude, Layers.World); }
        /// <summary>Framings from best to safest: over the shoulder on either side, then a closer single of the face.</summary>
        static void Frame(int i, Vector3 a, Vector3 b, out Vector3 p, out Vector3 l, out float fov)
        {
            float gap = Util.FlatDist(a, b), side = i % 2 == 0 ? 1 : -1; Vector3 f = Util.Flat(a - b).normalized, r = Vector3.Cross(Vector3.up, f) * side;
            if (i < 2) { p = b - f * .55f + r * .62f + Vector3.up * .10f; l = a - r * .18f - Vector3.up * .10f; fov = 31; }
            else if (i < 4) { p = a - f * Mathf.Min(1.5f, gap * .8f) + r * .55f + Vector3.up * .04f; l = a - r * .16f - Vector3.up * .06f; fov = 36; }
            else { p = a - f * .95f + r * .22f; l = a - r * .10f - Vector3.up * .03f; fov = 38; }
        }
        void CamShot(float ud)
        {
            if (npc == null) return; camT += ud; if (shot == 1 && camT > 2.4f) { shot = 0; camT = 0; }
            Vector3 a = shot == 0 ? npc.Head : Game.P.Head, b = shot == 0 ? Game.P.Head : npc.Head, p, l; float fov;
            if (frameShot != shot || frame < 0) { frameShot = shot; for (frame = 0; frame < 5; frame++) { Frame(frame, a, b, out p, out l, out fov); if (Clear(p, a)) break; } }
            Frame(frame, a, b, out p, out l, out fov); Cam.Script(p, Quaternion.LookRotation(l - p), fov * (1 + Mathf.Sin(Time.unscaledTime * .25f) * .02f));
        }
    }
}
