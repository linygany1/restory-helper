using System;
using HarmonyLib;
using Restory.Data.Shops.Elements;
using Restory.Gameplay.Elements;
using Restory.Gameplay.Shops.Devices;
using Restory.UI.Presenters.Notepad;
using Restory.UI.Presenters.Shops.Devices;
using Restory.UI.Presenters.Shops.Elements;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RestoryHelper
{
    /// Makes the rows of missing or broken parts in the notepad clickable.
    [HarmonyPatch(typeof(GUI_NotepadElementItem), nameof(GUI_NotepadElementItem.Init))]
    internal static class NotepadPatch
    {
        public static bool IsBuyable(ElementData data) => data == null || Advisor.IsBroken(data);

        static void Postfix(GUI_NotepadElementItem __instance)
        {
            try
            {
                var view = __instance.View;
                if (!view.TryGetComponent<NotepadClick>(out var click)) click = view.gameObject.AddComponent<NotepadClick>();
                click.Item = __instance;
                click.Refresh();
            }
            catch (Exception e) { Plugin.Log.LogError(e); }
        }
    }

    internal class NotepadClick : MonoBehaviour, IPointerClickHandler
    {
        const string Open = "<u>", Close = "</u>";
        public GUI_NotepadElementItem Item;
        float next;

        void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.5f;
            Refresh();
        }

        /// Underlines the part only while the player has no replacement for it; follows the desk, stock and deliveries.
        public void Refresh()
        {
            if (Item == null) return;
            var label = Item.View.elementName;
            string now = label.text ?? "";
            bool marked = now.StartsWith(Open);
            string plain = marked ? now.Substring(Open.Length, now.Length - Open.Length - Close.Length) : now;
            bool want = plain.Length > 0 && Item.Info != null && NotepadPatch.IsBuyable(Item.ElementData) && Runner.Instance.IsLacking(Item.Info);
            if (want != marked) label.text = want ? Open + plain + Close : plain;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            if (Item == null || Item.Info == null || !NotepadPatch.IsBuyable(Item.ElementData)) return;
            Runner.Instance.BuyForCurrentDevice(Item.Info);
        }
    }

    [HarmonyPatch(typeof(GUI_ElementsShopProductsPanelFilter), nameof(GUI_ElementsShopProductsPanelFilter.SortFilteredItems))]
    internal static class ShopSortPatch
    {
        static void Postfix(GUI_ElementsShopProductsPanelFilter __instance)
        {
            if (Navigator.PinnedElement == null) return;
            var list = __instance.filteredElementItems;
            int i = list.FindIndex(x => x.Element == Navigator.PinnedElement);
            if (i <= 0) return;
            var it = list[i]; list.RemoveAt(i); list.Insert(0, it);
        }
    }

    [HarmonyPatch(typeof(GUI_ElementsShopElement), nameof(GUI_ElementsShopElement.Init))]
    internal static class ShopItemPatch
    {
        static void Postfix(GUI_ElementsShopElement __instance, ElementsShopItemData shopItemData) =>
            Frame.Set(__instance.transform, Navigator.PinnedElement != null && shopItemData.Element == Navigator.PinnedElement);
    }

    [HarmonyPatch(typeof(GUI_DeviceShopPanel), nameof(GUI_DeviceShopPanel.UpdateShownItems))]
    internal static class FleaListPatch
    {
        static void Postfix(GUI_DeviceShopPanel __instance)
        {
            var lot = Navigator.PinnedLot;
            if (lot == null || !System.Linq.Enumerable.Contains(__instance.shopsService.Lots, lot)) return;
            var list = __instance.filteredLots;
            if (list.Count > 0 && list[0] == lot) return;
            __instance.virtualizedScrollList.Clear();
            list.Remove(lot);
            list.Insert(0, lot);
            __instance.virtualizedScrollList.Init(list.Count, __instance.CreateItems, __instance.DestroyItems);
        }
    }

    [HarmonyPatch(typeof(GUI_DeviceShopItem), nameof(GUI_DeviceShopItem.Init))]
    internal static class FleaItemPatch
    {
        static void Postfix(GUI_DeviceShopItem __instance, ILot shopLot) =>
            Frame.Set(__instance.transform, Navigator.PinnedLot != null && shopLot == Navigator.PinnedLot);
    }

    /// Orange frame around the recommended item. Shop rows are pooled, so it is switched off as well as on.
    internal static class Frame
    {
        const string Name = "RestoryHelperFrame";

        public static void Set(Transform row, bool on)
        {
            var t = row.Find(Name);
            if (t == null)
            {
                if (!on) return;
                var root = new GameObject(Name, typeof(RectTransform), typeof(LayoutElement));
                root.GetComponent<LayoutElement>().ignoreLayout = true;
                t = root.transform;
                t.SetParent(row, false);
                Stretch((RectTransform)t, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                const float w = 5f;
                Side(t, new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(w, 0));
                Side(t, new Vector2(1, 0), new Vector2(1, 1), new Vector2(-w, 0), Vector2.zero);
                Side(t, new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, w));
                Side(t, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -w), Vector2.zero);
            }
            t.gameObject.SetActive(on);
            if (on) t.SetAsLastSibling();
        }

        static void Side(Transform parent, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var g = new GameObject("side", typeof(RectTransform), typeof(Image));
            g.transform.SetParent(parent, false);
            var img = g.GetComponent<Image>(); img.color = Ui.Accent; img.raycastTarget = false;
            Stretch((RectTransform)g.transform, aMin, aMax, oMin, oMax);
        }

        static void Stretch(RectTransform r, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        { r.anchorMin = aMin; r.anchorMax = aMax; r.offsetMin = oMin; r.offsetMax = oMax; }
    }
}
