using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Overcharge
{
    /// <summary>Tiny builder for uGUI: every screen in the game is assembled from these few calls.</summary>
    public static class Ui
    {
        public static Font Title { get { return Res.Font("BigShoulders-ExtraBold"); } } public static Font Head { get { return Res.Font("BarlowCondensed-SemiBold"); } } public static Font Cond { get { return Res.Font("BarlowCondensed-Medium"); } } public static Font Body { get { return Res.Font("Barlow-Medium"); } }
        public static readonly Color Panel = new Color(.035f, .060f, .085f, .90f), Line = new Color(.62f, .72f, .80f, .20f), Text = Util.Hex("F2ECDF"), Dim = Util.Hex("A9B8C4"), Accent = Util.Hex("FFC53D");
        public static Transform Root; public static readonly List<Selectable> dummy = new List<Selectable>();
        public static RectTransform Canvas(string n, int order)
        {
            var g = new GameObject(n, typeof(RectTransform)); if (Root) g.transform.SetParent(Root, false); var c = g.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = order; c.pixelPerfect = false; var s = g.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920, 1080); s.matchWidthOrHeight = .6f; g.AddComponent<GraphicRaycaster>(); return (RectTransform)g.transform;
        }
        public static void EventSystemInit(Transform root) { if (EventSystem.current != null) return; var g = new GameObject("EventSystem"); g.transform.SetParent(root, false); g.AddComponent<EventSystem>(); var m = g.AddComponent<InputSystemUIInputModule>(); m.AssignDefaultActions(); }
        /// <summary>a = anchor (0..1), p = pivot, pos/size in reference pixels.</summary>
        public static RectTransform Rect(Transform parent, string n, Vector2 a, Vector2 p, Vector2 pos, Vector2 size) { var g = new GameObject(n, typeof(RectTransform)); var r = (RectTransform)g.transform; r.SetParent(parent, false); r.anchorMin = r.anchorMax = a; r.pivot = p; r.anchoredPosition = pos; r.sizeDelta = size; return r; }
        public static RectTransform Fill(Transform parent, string n, float l = 0, float b = 0, float r = 0, float t = 0) { var g = new GameObject(n, typeof(RectTransform)); var q = (RectTransform)g.transform; q.SetParent(parent, false); q.anchorMin = Vector2.zero; q.anchorMax = Vector2.one; q.offsetMin = new Vector2(l, b); q.offsetMax = new Vector2(-r, -t); return q; }
        public static Image Img(RectTransform r, string sprite, Color c, bool ray = false) { var i = r.gameObject.AddComponent<Image>(); if (sprite != null) { i.sprite = Res.Sprite(sprite); if (i.sprite != null && i.sprite.border.sqrMagnitude > 0) { i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 1; } } i.color = c; i.raycastTarget = ray; return i; }
        public static Image Box(Transform parent, string n, Vector2 a, Vector2 p, Vector2 pos, Vector2 size, string sprite, Color c, bool ray = false) { return Img(Rect(parent, n, a, p, pos, size), sprite, c, ray); }
        public static Text Txt(Transform parent, string n, Vector2 a, Vector2 p, Vector2 pos, Vector2 size, string s, Font f, int px, Color c, TextAnchor al = TextAnchor.UpperLeft, bool wrap = true)
        {
            var r = Rect(parent, n, a, p, pos, size); var t = r.gameObject.AddComponent<Text>(); t.font = f; t.fontSize = px; t.color = c; t.alignment = al; t.text = s; t.raycastTarget = false; t.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; t.supportRichText = true; t.lineSpacing = 1f; return t;
        }
        public static T Soft<T>(T t, float a = .75f, float d = 1.6f) where T : Graphic { var s = t.gameObject.AddComponent<Shadow>(); s.effectColor = new Color(0, 0, 0, a); s.effectDistance = new Vector2(0, -d); return t; }
        public static CanvasGroup Group(Component c, float a = 1) { var g = c.gameObject.AddComponent<CanvasGroup>(); g.alpha = a; return g; }
        public class Btn { public Button b; public Image bg; public Text label; public RectTransform r; public Action click; public bool sel; public void Set(bool on) { if (r.gameObject.activeSelf != on) r.gameObject.SetActive(on); } }
        /// <summary>Flat button with an amber edge that slides in on hover; plays the hover and click sounds.</summary>
        public static Btn Button(Transform parent, string n, Vector2 a, Vector2 p, Vector2 pos, Vector2 size, string label, int px, Action click, TextAnchor al = TextAnchor.MiddleCenter, Color? tint = null)
        {
            var r = Rect(parent, n, a, p, pos, size); var bg = Img(r, "ui_panel", new Color(.10f, .15f, .20f, .94f), true); var edge = Img(Rect(r, "kenar", new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(0, 0), new Vector2(5, size.y - 12)), null, tint ?? Accent); var b = r.gameObject.AddComponent<Button>(); b.targetGraphic = bg; b.transition = Selectable.Transition.None; var nv = b.navigation; nv.mode = Navigation.Mode.Automatic; b.navigation = nv; var t = Txt(r, "yazi", new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(al == TextAnchor.MiddleLeft ? 10 : 0, 0), new Vector2(size.x - (al == TextAnchor.MiddleLeft ? 40 : 24), size.y), label, Head, px, Text, al); var o = new Btn { b = b, bg = bg, label = t, r = r, click = click }; var h = r.gameObject.AddComponent<Hover>(); h.Init(o, edge); b.onClick.AddListener(() => { Sfx.Ui("ui_click", .6f); if (o.click != null) o.click(); }); return o;
        }
        public static InputField Input(Transform parent, string n, Vector2 a, Vector2 p, Vector2 pos, Vector2 size, string hint, int px, int max)
        {
            var r = Rect(parent, n, a, p, pos, size); var bg = Img(r, "ui_panel", new Color(.015f, .03f, .045f, .96f), true); Img(Fill(r, "cerceve"), "ui_frame", new Color(.62f, .72f, .80f, .45f)); var tr = Fill(r, "yazi", 18, 6, 18, 6); var t = tr.gameObject.AddComponent<Text>(); t.font = Body; t.fontSize = px; t.color = Text; t.alignment = TextAnchor.MiddleLeft; t.supportRichText = false; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.raycastTarget = false; var hr = Fill(r, "ipucu", 18, 6, 18, 6); var h = hr.gameObject.AddComponent<Text>(); h.font = Body; h.fontSize = px; h.color = new Color(.66f, .72f, .77f, .75f); h.alignment = TextAnchor.MiddleLeft; h.text = hint; h.raycastTarget = false; var f = r.gameObject.AddComponent<InputField>(); f.textComponent = t; f.placeholder = h; f.characterLimit = max; f.lineType = InputField.LineType.SingleLine; f.targetGraphic = bg; f.transition = Selectable.Transition.None; f.caretColor = Accent; f.customCaretColor = true; f.caretWidth = 2; f.selectionColor = new Color(.37f, .83f, 1, .35f); return f;
        }
        public static Slider Slider(Transform parent, string n, Vector2 a, Vector2 p, Vector2 pos, Vector2 size, float min, float max, float v, Action<float> ch)
        {
            var r = Rect(parent, n, a, p, pos, size); Img(r, null, new Color(0, 0, 0, 0), true); var tr = Img(Rect(r, "ray", new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(size.x, 6)), null, new Color(.62f, .72f, .80f, .28f)); var fa = Rect(r, "dolu alan", new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(size.x, 6)); var fr = Fill(fa, "dolu"); Img(fr, null, Accent); var ha = Rect(r, "tutamac alan", new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(size.x - 18, 22)); var hr = Rect(ha, "tutamac", new Vector2(0, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(22, 0)); var hi = Img(hr, "ui_circle", Text, true); var s = r.gameObject.AddComponent<Slider>(); s.fillRect = fr; s.handleRect = hr; s.targetGraphic = hi; s.minValue = min; s.maxValue = max; s.value = v; s.onValueChanged.AddListener(x => ch(x)); return s;
        }
        public static void Bar(Image i, float k) { var r = i.rectTransform; r.anchorMin = new Vector2(0, 0); r.anchorMax = new Vector2(Mathf.Clamp01(k), 1); r.offsetMin = r.offsetMax = Vector2.zero; }
        /// <summary>Track with a fill child; returns the fill.</summary>
        public static Image Track(Transform parent, string n, Vector2 a, Vector2 p, Vector2 pos, Vector2 size, Color fill, float back = .22f) { var t = Box(parent, n, a, p, pos, size, null, new Color(.62f, .72f, .80f, back)); var f = Img(Fill(t.transform, "dolu"), null, fill); return f; }
        public static void Select(Selectable s) { if (EventSystem.current != null && s != null) EventSystem.current.SetSelectedGameObject(s.gameObject); }
        public static void Deselect() { if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null); }
        public static string Col(Color c, string s) { return "<color=#" + ColorUtility.ToHtmlStringRGB(c) + ">" + s + "</color>"; }
    }

    public class Hover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        Ui.Btn b; Image edge; bool over, sel; float k; public void Init(Ui.Btn x, Image e) { b = x; edge = e; }
        public void OnPointerEnter(PointerEventData e) { over = true; Sfx.Ui("ui_hover", .3f); } public void OnPointerExit(PointerEventData e) { over = false; } public void OnSelect(BaseEventData e) { sel = true; } public void OnDeselect(BaseEventData e) { sel = false; } void OnDisable() { over = false; k = 0; }
        void Update() { bool on = b.b.interactable && (over || sel && GameInput.PadActive || b.sel); k = Mathf.MoveTowards(k, on ? 1 : 0, Time.unscaledDeltaTime * 8); float a = b.b.interactable ? 1 : .4f; b.bg.color = Color.Lerp(new Color(.10f, .15f, .20f, .90f * a), new Color(.20f, .27f, .33f, .98f), k); edge.color = Util.A(edge.color, (.35f + .65f * k) * a); edge.rectTransform.sizeDelta = new Vector2(4 + 5 * k, edge.rectTransform.sizeDelta.y); b.label.color = Color.Lerp(Util.A(Ui.Text, .92f * a), Color.white, k); }
    }
}
