using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RestoryHelper
{
    /// The mod's own overlay: "stock" button, build list, price comparison bar, toast.
    internal static class Ui
    {
        public static readonly Color Accent = new Color(0.93f, 0.49f, 0.16f);
        static readonly Color Back = new Color(0.13f, 0.12f, 0.15f, 0.95f), Row = new Color(1f, 1f, 1f, 0.07f),
            Text = new Color(0.95f, 0.93f, 0.88f), Muted = new Color(0.72f, 0.69f, 0.65f), Green = new Color(0.55f, 0.83f, 0.47f);
        const float PanelWidth = 600f;
        const int MaxRows = 12;

        static GameObject root, chip, panel, advice, toast;
        static TMP_Text chipText, toastText;
        static TMP_FontAsset font;
        static bool panelOpen;
        static float toastUntil;
        static string shownKey;
        static int builtFor;

        static bool Ensure()
        {
            if (root != null && builtFor == Lang.Key) return true;
            if (root != null) { UnityEngine.Object.Destroy(root); root = panel = advice = null; shownKey = null; }
            font = PickFont();
            if (font == null) return false;
            builtFor = Lang.Key;
            root = new GameObject("RestoryHelperCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            UnityEngine.Object.DontDestroyOnLoad(root);
            var c = root.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 29000;
            var s = root.GetComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920, 1080); s.matchWidthOrHeight = 1f;

            chip = Box(root.transform, "Chip", Back, new Vector2(0, 1), new Vector2(Plugin.ChipX.Value, Plugin.ChipY.Value), 0);
            chipText = Label(chip.transform, "", 20, Text);
            chip.AddComponent<ChipHandle>();

            toast = Box(root.transform, "Toast", Back, new Vector2(0.5f, 0), new Vector2(0, 150), 0);
            toastText = Label(toast.transform, "", 22, Text);
            toast.GetComponent<Image>().raycastTarget = false;
            toast.SetActive(false);
            return true;
        }

        static TMP_FontAsset PickFont()
        {
            char letter = Lang.SampleLetter;
            bool Names(TMP_FontAsset f) => f != null && f.HasCharacter(letter, true, true);
            bool Ok(TMP_FontAsset f) => Names(f) && f.HasCharacter('¥', true, true);
            var used = UnityEngine.Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(t => t.font != null).GroupBy(t => t.font).OrderByDescending(g => g.Count()).Select(g => g.Key);
            var all = used.Concat(new[] { TMP_Settings.defaultFontAsset }).Concat(Resources.FindObjectsOfTypeAll<TMP_FontAsset>()).ToList();
            return all.FirstOrDefault(Ok) ?? all.FirstOrDefault(Names) ?? all.FirstOrDefault(f => f != null);
        }

        public static void HideAll() { if (root != null) { root.SetActive(false); HideAdvice(); } }

        public static void TogglePanel() { panelOpen = !panelOpen; shownKey = null; }

        /// Called every frame; the list is rebuilt only when its contents change.
        public static void Refresh(bool roomVisible)
        {
            if (!Ensure()) return;
            root.SetActive(true);
            if (toast.activeSelf && Time.unscaledTime > toastUntil) toast.SetActive(false);
            chip.SetActive(roomVisible);
            if (panel != null) panel.SetActive(roomVisible && panelOpen);
            if (!roomVisible) return;
            var key = Key();
            if (key == shownKey) return;
            shownKey = key;
            int n = Runner.Builds.Count(b => b.Count > 0);
            chipText.text = Lang.T("Склад", "Stock") + (n > 0 ? ": <color=#8CD478>" + Lang.T("можно собрать ", "can build ") + n + "</color>" : "");
            if (panel != null) { UnityEngine.Object.Destroy(panel); panel = null; }
            if (panelOpen) BuildPanel();
        }

        static string Key()
        {
            var sb = new StringBuilder(panelOpen ? "1" : "0");
            foreach (var b in Runner.Builds)
            {
                sb.Append('|').Append(b.Device.name).Append(b.Count).Append(',').Append(b.DirtyParts).Append(',').Append(b.SalePrice).Append(',').Append(b.MissingCost);
                foreach (var m in b.Missing) sb.Append(m.Key.name).Append(m.Value);
            }
            return sb.ToString();
        }

        static void BuildPanel()
        {
            panel = Box(root.transform, "Panel", Back, new Vector2(0, 1), PanelPos(), PanelWidth);
            Label(panel.transform, "<b>" + Lang.T("Что можно собрать из склада", "What you can build from stock") + "</b>  <size=70%><color=#B8B0A6>" + Plugin.PanelKey.Value + Lang.T(" — закрыть", " to close") + "</color></size>", 24, Text);
            var full = Runner.Builds.Where(b => b.Count > 0).ToList();
            var partial = Runner.Builds.Where(b => b.Count == 0).ToList();
            if (full.Count == 0) Label(panel.transform, Lang.T("Полных комплектов пока нет.", "No complete sets yet."), 19, Muted);
            foreach (var b in full.Take(MaxRows))
            {
                var row = Box(panel.transform, "Row", Row, null, Vector2.zero, 0);
                Label(row.transform, "<b>" + Game.Tr(b.Device.NameLocalizationKey) + "</b>" + (b.Count > 1 ? " ×" + b.Count : "") + "   <color=#8CD478>" + Lang.T("продажа ¥", "sells for ¥") + b.SalePrice + "</color>", 20, Text);
                Label(row.transform, b.DirtyParts > 0 ? Lang.T("Все детали есть, почистить: ", "You have every part. To clean: ") + b.DirtyParts : Lang.T("Все детали есть и чистые", "You have every part, all clean"), 17, Muted);
            }
            if (partial.Count > 0) Label(panel.transform, "<b>" + Lang.T("Почти собрано", "Almost complete") + "</b>  <size=80%><color=#B8B0A6>" + Lang.T("клик — купить недостающее", "click to buy what's missing") + "</color></size>", 21, Text);
            foreach (var b in partial.Take(Math.Max(0, MaxRows - full.Count)))
            {
                var row = Box(panel.transform, "Row", Row, null, Vector2.zero, 0);
                string money = b.MissingCost < 0 ? Lang.T("в магазине есть не всё", "some parts are not in the shop")
                    : Lang.T("докупить ¥", "parts ¥") + b.MissingCost + Lang.T(", продажа ¥", ", sells for ¥") + b.SalePrice + (b.SalePrice > b.MissingCost ? "" : Lang.T(" — невыгодно", " (not worth it)"));
                Label(row.transform, "<b>" + Game.Tr(b.Device.NameLocalizationKey) + "</b>   " + money, 20, Text);
                Label(row.transform, Lang.T("Не хватает: ", "Missing: ") + string.Join(", ", b.Missing.Select(m => Game.Tr(m.Key.NameLocalizationKey) + (m.Value > 1 ? " ×" + m.Value : ""))), 17, Muted);
                var info = b;
                Click(row, () => Runner.Instance.Buy(info.Missing.Keys.First(), info.Missing));
            }
        }

        static Vector2 PanelPos() => new Vector2(Plugin.ChipX.Value, Plugin.ChipY.Value - 52f);

        internal static void MoveChip(Vector2 delta)
        {
            var r = (RectTransform)chip.transform;
            var size = ((RectTransform)root.transform).rect.size;
            var p = r.anchoredPosition + delta / root.GetComponent<Canvas>().scaleFactor;
            p.x = Mathf.Clamp(p.x, 0, size.x - r.rect.width); p.y = Mathf.Clamp(p.y, -size.y + r.rect.height, 0);
            r.anchoredPosition = p;
            if (panel != null) ((RectTransform)panel.transform).anchoredPosition = p + new Vector2(0, -52f);
        }

        internal static void SaveChip() { var p = ((RectTransform)chip.transform).anchoredPosition; Plugin.ChipX.Value = p.x; Plugin.ChipY.Value = p.y; }

        public static void ShowAdvice(BuyPlan plan, bool flea)
        {
            HideAdvice();
            if (!Ensure()) return;
            advice = Box(root.transform, "Advice", Back, new Vector2(0, 0), new Vector2(150, 8), 990);
            Label(advice.transform, Lang.T("Нужна деталь: ", "Part needed: ") + "<b>" + Game.Tr(plan.Element.NameLocalizationKey) + "</b>", 21, Text);
            if (plan.InShop) Option(plan, false, flea, Lang.T("Магазин деталей: ¥", "Parts shop: ¥") + plan.ShopCost + (plan.LotIsBetter ? "" : Better));
            else Label(advice.transform, Lang.T("В магазине деталей её сейчас нет", "Not in the parts shop right now"), 18, Muted);
            if (plan.Lot != null)
            {
                string what = Lang.T("Барахолка: «" + Game.Tr(plan.Lot.NameKey) + "» за ¥", "Marketplace: \"" + Game.Tr(plan.Lot.NameKey) + "\" for ¥") + plan.Lot.Price + Lang.T(", нужных деталей ", ", needed parts: ") + plan.LotParts
                    + (plan.LotValue > 0 ? Lang.T(" (в магазине ¥", " (¥") + plan.LotValue + Lang.T(")", " in the shop)") : "") + (plan.LotNeedsCleaning ? Lang.T(", нужна чистка", ", needs cleaning") : "")
                    + (plan.LotIsBetter ? Better : "");
                Option(plan, true, flea, what);
            }
            else if (Plugin.ConsiderFleaMarket.Value) Label(advice.transform, Lang.T("На барахолке подходящих лотов нет", "No suitable lots on the marketplace"), 18, Muted);
        }

        static string Better => "  <color=#8CD478>" + Lang.T("выгоднее", "better deal") + "</color>";

        static void Option(BuyPlan plan, bool toFlea, bool nowFlea, string text)
        {
            var row = Box(advice.transform, "Option", Row, null, Vector2.zero, 0);
            Label(row.transform, text + (toFlea == nowFlea ? "" : "   <color=#EE7D29><u>" + Lang.T("открыть", "open") + "</u></color>"), 19, Text);
            if (toFlea != nowFlea) Click(row, () => Runner.Instance.OpenOther(plan, toFlea));
        }

        public static void HideAdvice() { if (advice != null) UnityEngine.Object.Destroy(advice); advice = null; }

        public static void Toast(string text)
        {
            Plugin.Log.LogInfo("toast: " + text);
            if (!Ensure()) return;
            toastText.text = text; toastUntil = Time.unscaledTime + 5f; ((RectTransform)toast.transform).anchoredPosition = new Vector2(0, advice != null ? 230 : 150);
            toast.SetActive(true);
        }

        // ---- building blocks ----

        static GameObject Box(Transform parent, string name, Color color, Vector2? anchor, Vector2 pos, float width)
        {
            var g = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            g.transform.SetParent(parent, false);
            g.GetComponent<Image>().color = color;
            var l = g.GetComponent<VerticalLayoutGroup>();
            l.padding = new RectOffset(14, 14, 8, 8); l.spacing = 5; l.childForceExpandHeight = false; l.childControlHeight = l.childControlWidth = true;
            if (anchor.HasValue)
            {
                var r = (RectTransform)g.transform;
                r.anchorMin = r.anchorMax = r.pivot = anchor.Value; r.anchoredPosition = pos;
                var f = g.AddComponent<ContentSizeFitter>();
                f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                if (width > 0) r.sizeDelta = new Vector2(width, 0); else f.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            }
            return g;
        }

        static TMP_Text Label(Transform parent, string text, float size, Color color)
        {
            var g = new GameObject("Text", typeof(RectTransform));
            g.transform.SetParent(parent, false);
            var t = g.AddComponent<TextMeshProUGUI>();
            t.font = font; t.fontSize = size; t.color = color; t.text = text; t.raycastTarget = false; t.richText = true;
            return t;
        }

        static void Click(GameObject g, Action action)
        {
            var b = g.AddComponent<Button>();
            b.targetGraphic = g.GetComponent<Image>();
            var c = b.colors; c.normalColor = Color.white; c.highlightedColor = c.selectedColor = new Color(1, 1, 1, 1); c.colorMultiplier = 1; b.colors = c;
            var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
            b.onClick.AddListener(() => action());
        }
    }

    /// The "stock" button: click toggles the list, dragging moves the button.
    internal class ChipHandle : MonoBehaviour, IPointerClickHandler, IDragHandler, IEndDragHandler
    {
        public void OnPointerClick(PointerEventData e) { if (!e.dragging) Ui.TogglePanel(); }
        public void OnDrag(PointerEventData e) => Ui.MoveChip(e.delta);
        public void OnEndDrag(PointerEventData e) => Ui.SaveChip();
    }
}
