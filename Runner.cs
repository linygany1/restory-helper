using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using Restory.Data.Devices;
using Restory.Data.Elements;
using Restory.Gameplay.Devices;
using Restory.UI.Presenters.PauseMenu;
using UnityEngine;

namespace RestoryHelper
{
    internal class Runner : MonoBehaviour
    {
        public static Runner Instance;
        public static List<BuildInfo> Builds = new List<BuildInfo>();
        float nextScan;
        HashSet<DeviceInfo> ready;          // null until the first scan of a loaded game
        bool scanFailed;
        Dictionary<ElementInfo, int> lacking;   // parts the current device lacks, refreshed at most every 0.4 s
        float nextLacking;
        bool lackingFailed;
        float shiftAt = -10f, askedAt = -10f;
        ElementInfo askedAbout;

        void Awake() => Instance = this;

        void Update()
        {
            if (!Game.Ready) { ready = null; Builds.Clear(); Navigator.ClearPins(); Ui.HideAll(); return; }

            bool pc = Navigator.PcVisible;
            if (!Navigator.BrowserVisible && !Navigator.Busy && (Navigator.PinnedElement != null || Navigator.PinnedLot != null)) { Navigator.ClearPins(); Ui.HideAdvice(); }

            if (Plugin.PanelKey.Value.IsDown()) Ui.TogglePanel();
            if (UnityInput.Current.GetKey(KeyCode.LeftShift) || UnityInput.Current.GetKey(KeyCode.RightShift)) shiftAt = Time.unscaledTime;

            if (Time.unscaledTime >= nextScan)
            {
                nextScan = Time.unscaledTime + 1f;
                try { Rescan(); scanFailed = false; }
                catch (Exception e) { if (!scanFailed) Plugin.Log.LogError("scan: " + e); scanFailed = true; }
            }
            var pause = Game.Get<GUI_PauseMenu>();
            Ui.Refresh(!pc && !(pause != null && pause.IsShown));
        }

        void Rescan()
        {
            Builds = Advisor.Scan();
            var now = new HashSet<DeviceInfo>(Builds.Where(b => b.Count > 0).Select(b => b.Device));
            if (Plugin.Toasts.Value && ready != null)
            {
                var fresh = now.Where(d => !ready.Contains(d)).Select(d => Game.Tr(d.NameLocalizationKey)).ToList();
                if (fresh.Count > 0) Ui.Toast(Lang.T("Можно собрать на продажу: ", "Ready to build and sell: ") + string.Join(", ", fresh));
            }
            ready = now;
        }

        /// True when the device on the desk needs this part and there is none in stock, on the desk or on its way.
        public bool IsLacking(ElementInfo element)
        {
            if (Time.unscaledTime >= nextLacking)
            {
                nextLacking = Time.unscaledTime + 0.4f;
                try
                {
                    var dc = Game.Get<DeviceService>()?.PlacedDeviceContainer;
                    lacking = dc == null ? null : Advisor.MissingFor(dc, element, out _);
                }
                catch (Exception e) { if (!lackingFailed) Plugin.Log.LogError("notepad: " + e); lackingFailed = true; lacking = null; }
            }
            return lacking != null && lacking.ContainsKey(element);
        }

        public void BuyForCurrentDevice(ElementInfo element)
        {
            try
            {
                var dc = Game.Get<DeviceService>()?.PlacedDeviceContainer;
                if (dc == null) return;
                var missing = Advisor.MissingFor(dc, element, out var have);
                // Shift counts for a moment after its release: the click arrives on mouse up. A repeated click does the same.
                bool force = Time.unscaledTime - shiftAt < 0.4f || (element == askedAbout && Time.unscaledTime - askedAt < 5f);
                if (have != null && !force)
                {
                    askedAbout = element; askedAt = Time.unscaledTime;
                    Ui.Toast(Lang.T("Деталь уже есть: " + have + ". Кликните ещё раз, чтобы всё равно купить", "You already have this part (" + have + "). Click again to buy it anyway"));
                    return;
                }
                askedAbout = null;
                Buy(element, missing);
            }
            catch (Exception e) { Plugin.Log.LogError(e); }
        }

        public void Buy(ElementInfo element, Dictionary<ElementInfo, int> missing)
        {
            var plan = Advisor.Plan(element, missing);
            Plugin.Log.LogInfo($"buy {element.name}: shop={(plan.InShop ? plan.ShopCost.ToString() : "-")} lot={(plan.Lot == null ? "-" : plan.Lot.Price + " covers " + plan.LotParts + " worth " + plan.LotValue)} -> {(plan.LotIsBetter ? "flea" : "shop")}");
            if (!plan.InShop && plan.Lot == null) { var name = Game.Tr(element.NameLocalizationKey); Ui.Toast(Lang.T("«" + name + "» сейчас нет ни в магазине, ни на барахолке", "\"" + name + "\" is not sold in the shop or on the marketplace right now")); return; }
            StartCoroutine(Navigator.Open(plan, plan.LotIsBetter));
        }

        public void OpenOther(BuyPlan plan, bool flea) => StartCoroutine(Navigator.Open(plan, flea));
    }
}
