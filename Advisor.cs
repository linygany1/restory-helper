using System;
using System.Collections.Generic;
using System.Linq;
using Restory.Data.Devices;
using Restory.Data.Devices.Quality;
using Restory.Data.Elements;
using Restory.Data.Elements.Condition;
using Restory.Data.Shops.Elements;
using Restory.Gameplay.Delivery;
using Restory.Gameplay.Devices;
using Restory.Gameplay.Elements;
using Restory.Gameplay.Equipment.Ultrasonic;
using Restory.Gameplay.Inventory;
using Restory.Gameplay.Licenses;
using Restory.Gameplay.Shops;
using Restory.Gameplay.Shops.Devices;
using Restory.Gameplay.Shops.Elements;
using Restory.Gameplay.Workplace;
using Restory.StorageSystem.StorageElements;

namespace RestoryHelper
{
    internal struct Stock { public int Good, Dirty; public int Total => Good + Dirty; }

    internal class BuyPlan
    {
        public ElementInfo Element;
        public DeviceInfo Device;
        public ElementsShopItemData ShopItem;   // null: not sold (or no license)
        public int ShopCost;                    // cost of the needed amount of the clicked part
        public ILot Lot;                        // best marketplace lot containing the part
        public int LotValue;                    // shop price of all the needed parts found in that lot
        public int LotParts;                    // how many needed parts it covers
        public bool LotNeedsCleaning;
        public bool InShop => ShopItem != null;
        public bool LotIsBetter => Lot != null && (!InShop || Lot.Price < LotValue);
    }

    internal class BuildInfo
    {
        public DeviceInfo Device;
        public int Count;                       // complete sets in the inventory
        public int DirtyParts;                  // parts to clean for one set
        public int SalePrice;
        public Dictionary<ElementInfo, int> Missing = new Dictionary<ElementInfo, int>();
        public int MissingCount;
        public int MissingCost;                 // -1: something is not sold in the shop
    }

    internal static class Advisor
    {
        // Burnt parts derive from Dirty but need soldering, so they do not count as ready to use.
        static bool IsGood(ElementData d) => d?.Condition is PerfectElementCondition;
        static bool IsDirty(ElementData d) => d?.Condition is DirtyElementCondition && !(d.Condition is BurntElementCondition);
        public static bool IsUsable(ElementData d) => IsGood(d) || IsDirty(d);
        public static bool IsBroken(ElementData d) => d != null && d.IsInspected && d.Condition is DamagedElementCondition;

        static void Add(Dictionary<ElementInfo, int> d, ElementInfo e, int n) { d.TryGetValue(e, out var v); d[e] = v + n; }

        public static Dictionary<ElementInfo, Stock> Inventory()
        {
            var res = new Dictionary<ElementInfo, Stock>();
            var st = Game.Get<Inventory>()?.StorageElements;
            if (st == null) return res;
            for (int i = 0; i < st.Size; i++)
            {
                var slot = st[i];
                if (!(slot?.Item is StorageItemElement item)) continue;
                var data = item.ElementData;
                if (data?.Info == null || !IsUsable(data)) continue;
                res.TryGetValue(data.Info, out var s);
                if (IsGood(data)) s.Good += slot.Count; else s.Dirty += slot.Count;
                res[data.Info] = s;
            }
            return res;
        }

        /// Usable parts lying on the desk, in the ultrasonic bath or next to a dismantled device.
        static Dictionary<ElementInfo, int> OnDesk(DeviceContainer dc)
        {
            var seen = new HashSet<ElementBase>();
            var surface = Game.Get<WorkSurface>();
            if (surface != null) seen.UnionWith(surface.PlacedElements);
            var bath = Game.Get<SonicBath>();
            if (bath != null) seen.UnionWith(bath.InsertedElements.Keys);
            var parent = dc.transform.parent;
            if (parent != null && parent.TryGetComponent<DismantledDevicePack>(out var pack) && pack.PlacedElements != null)
                seen.UnionWith(pack.PlacedElements.ElementsOnSurface.Select(r => r.Element));
            var res = new Dictionary<ElementInfo, int>();
            foreach (var e in seen)
                if (e != null && e.Info != null && IsUsable(e.ConditionHandler?.ElementData)) Add(res, e.Info, 1);
            return res;
        }

        static Dictionary<ElementInfo, int> InDelivery()
        {
            var res = new Dictionary<ElementInfo, int>();
            var ds = Game.Get<DeliveryService>();
            if (ds == null) return res;
            IEnumerable<HeldElement> all = ds.purchasedElements?.AllHeldElements ?? new List<HeldElement>();
            if (ds.deliveryBox != null) all = all.Concat(ds.deliveryBox.ContainedElements);
            foreach (var h in all) if (h?.ElementData?.Info != null && IsUsable(h.ElementData)) Add(res, h.ElementData.Info, h.HeldAmount);
            foreach (var box in ds.PurchasedElementsBoxes)
                foreach (var d in box.Elements) if (d?.Info != null && IsUsable(d)) Add(res, d.Info, 1);
            return res;
        }

        /// Parts the device on the desk still lacks, after everything the player already owns or has ordered.
        public static Dictionary<ElementInfo, int> MissingFor(DeviceContainer dc, ElementInfo focus, out string alreadyHave)
        {
            var need = new Dictionary<ElementInfo, int>();
            foreach (var s in dc.Device.ElementSockets)
            {
                var e = s.CompatibleElementInfo;
                if (e == null || e.Category == ElementCategory.Small) continue;
                if (s.NestedElement == null || IsBroken(s.NestedElement.ConditionHandler?.ElementData)) Add(need, e, 1);
            }
            var inv = Inventory(); var desk = OnDesk(dc); var way = InDelivery();
            var res = new Dictionary<ElementInfo, int>();
            foreach (var kv in need)
            {
                inv.TryGetValue(kv.Key, out var i); desk.TryGetValue(kv.Key, out var d); way.TryGetValue(kv.Key, out var w);
                int left = kv.Value - i.Total - d - w;
                if (left > 0) res[kv.Key] = left;
            }
            alreadyHave = null;
            if (!res.ContainsKey(focus))
            {
                inv.TryGetValue(focus, out var i); desk.TryGetValue(focus, out var d); way.TryGetValue(focus, out var w);
                var parts = new List<string>();
                if (i.Total > 0) parts.Add(Lang.T("на складе ", "in stock: ") + i.Total + (i.Good == 0 ? Lang.T(" (грязн.)", " (dirty)") : ""));
                if (d > 0) parts.Add(Lang.T("на столе ", "on the desk: ") + d);
                if (w > 0) parts.Add(Lang.T("в доставке ", "on its way: ") + w);
                alreadyHave = parts.Count > 0 ? string.Join(", ", parts) : null;
            }
            return res;
        }

        static Dictionary<ElementInfo, ElementsShopItemData> ShopItems() =>
            Game.Get<ElementsShopService>()?.GetAllowedElementItems().Where(i => i.IsInStock)
                .GroupBy(i => i.Element).ToDictionary(g => g.Key, g => g.First())
            ?? new Dictionary<ElementInfo, ElementsShopItemData>();

        static int CostOf(ElementsShopItemData i, int n) => i.Price * Math.Max(n, i.MinCount);

        public static BuyPlan Plan(ElementInfo element, Dictionary<ElementInfo, int> missing)
        {
            var shop = ShopItems();
            var plan = new BuyPlan { Element = element, Device = element.SourceDevice as DeviceInfo };
            missing.TryGetValue(element, out var needed);
            needed = Math.Max(1, needed);
            if (shop.TryGetValue(element, out var item)) { plan.ShopItem = item; plan.ShopCost = CostOf(item, needed); }
            if (!Plugin.ConsiderFleaMarket.Value) return plan;

            int best = int.MinValue;
            foreach (var lot in Game.Get<ShopsService>()?.Lots ?? (IReadOnlyList<ILot>)Array.Empty<ILot>())
            {
                var parts = UsableParts(lot);
                if (parts == null || !parts.TryGetValue(element, out _)) continue;
                int value = 0, count = 0; bool dirty = false;
                foreach (var kv in parts)
                {
                    int want = kv.Key == element ? needed : missing.TryGetValue(kv.Key, out var m) ? m : 0;
                    int take = Math.Min(want, kv.Value.Total);
                    if (take == 0) continue;
                    count += take;
                    dirty |= kv.Value.Good < take;
                    if (shop.TryGetValue(kv.Key, out var si)) value += CostOf(si, take);
                }
                if (value - lot.Price <= best) continue;
                best = value - lot.Price;
                plan.Lot = lot; plan.LotValue = value; plan.LotParts = count; plan.LotNeedsCleaning = dirty;
            }
            return plan;
        }

        static Dictionary<ElementInfo, Stock> UsableParts(ILot lot)
        {
            IEnumerable<ElementData> data;
            bool trustQuality = false;
            if (lot is IDeviceShopLot d)
            {
                if (d.Device?.DeviceInfo == null) return null;
                var lic = Game.Get<LicensesService>();
                // a device without a license arrives sealed and can not be taken apart
                if (lic != null && !lic.IsLicensed(d.Device.DeviceInfo) && !d.Device.IsInteractableWhenUnlicensed) return null;
                if (!Plugin.PeekInsideLots.Value)
                {
                    if (!(d.Quality is WorkingDeviceQuality) && !(d.Quality is IdealDeviceQuality)) return null;
                    trustQuality = true;
                }
                data = d.Device.GetElementsCondition();
            }
            else if (lot is IElementsBoxLot b)
            {
                if (!Plugin.PeekInsideLots.Value) return null;
                data = b.BoxData?.Elements;
            }
            else return null;
            if (data == null) return null;
            var res = new Dictionary<ElementInfo, Stock>();
            foreach (var e in data)
            {
                if (e?.Info == null || e.Info.Category == ElementCategory.Small) continue;
                bool good = !trustQuality && IsGood(e);
                if (!good && !trustQuality && !IsDirty(e)) continue;
                res.TryGetValue(e.Info, out var s);
                if (good) s.Good++; else s.Dirty++;
                res[e.Info] = s;
            }
            return res;
        }

        static readonly Dictionary<DeviceInfo, Dictionary<ElementInfo, int>> recipes = new Dictionary<DeviceInfo, Dictionary<ElementInfo, int>>();

        /// Every part of a device except screws: the game hands those out itself when a device is built from scratch.
        static Dictionary<ElementInfo, int> Recipe(DeviceInfo d)
        {
            if (recipes.TryGetValue(d, out var r)) return r;
            r = new Dictionary<ElementInfo, int>();
            if (d.prefab != null && d.prefab.Device != null)
                foreach (var s in d.Sockets)
                    if (s != null && s.CompatibleElementInfo != null && s.CompatibleElementInfo.Category != ElementCategory.Small)
                        Add(r, s.CompatibleElementInfo, 1);
            return recipes[d] = r;
        }

        /// Compares the inventory with the full part list of every licensed device.
        public static List<BuildInfo> Scan()
        {
            var res = new List<BuildInfo>();
            var db = Game.Get<DeviceInfoDatabase>(); var lic = Game.Get<LicensesService>(); var sell = Game.Get<DeviceSellPriceEstimationService>();
            if (db == null || lic == null || sell == null) return res;
            var inv = Inventory();
            if (inv.Count == 0) return res;
            Dictionary<ElementInfo, ElementsShopItemData> shop = null;
            foreach (var di in db.Devices)
            {
                if (!(di is DeviceInfo dev) || !lic.IsLicensed(dev)) continue;
                var recipe = Recipe(dev);
                if (recipe.Count == 0) continue;
                var b = new BuildInfo { Device = dev, Count = int.MaxValue };
                int owned = 0;
                foreach (var kv in recipe)
                {
                    inv.TryGetValue(kv.Key, out var s);
                    owned += Math.Min(s.Total, kv.Value);
                    b.Count = Math.Min(b.Count, s.Total / kv.Value);
                    b.DirtyParts += Math.Max(0, Math.Min(kv.Value, s.Total) - s.Good);
                    int left = kv.Value - s.Total;
                    if (left > 0) { b.Missing[kv.Key] = left; b.MissingCount += left; }
                }
                if (b.Count == 0 && (owned == 0 || b.MissingCount > Plugin.MaxMissing.Value)) continue;
                b.SalePrice = sell.EstimateNonOrderDeviceSellPrice(dev);
                if (b.MissingCount > 0)
                {
                    shop = shop ?? ShopItems();
                    foreach (var kv in b.Missing)
                    {
                        if (!shop.TryGetValue(kv.Key, out var item)) { b.MissingCost = -1; break; }
                        b.MissingCost += CostOf(item, kv.Value);
                    }
                }
                res.Add(b);
            }
            return res.OrderBy(b => b.MissingCount).ThenByDescending(b => b.SalePrice - Math.Max(0, b.MissingCost)).ToList();
        }
    }
}
