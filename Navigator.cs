using System.Collections;
using System.Linq;
using Restory.Data.Devices;
using Restory.Data.Elements;
using Restory.Gameplay.Equipment.PersonalComputers;
using Restory.Gameplay.OverlayActivators;
using Restory.Gameplay.PC;
using Restory.Gameplay.Shops.Devices;
using Restory.UI.Presenters;
using Restory.UI.Presenters.PauseMenu;
using Restory.UI.Presenters.Shops;
using Restory.UI.Presenters.Shops.Devices;
using Restory.UI.Presenters.Shops.Elements;

namespace RestoryHelper
{
    /// Opens the in-game computer on the right page. Never buys anything itself.
    internal static class Navigator
    {
        public static ElementInfo PinnedElement;   // shown first and framed in the parts shop
        public static ILot PinnedLot;              // shown first and framed on the marketplace
        public static bool Busy;

        public static void ClearPins() { PinnedElement = null; PinnedLot = null; }

        public static bool PcVisible => Game.Ready && (Game.Get<PcActivator>()?.IsPcWindowVisible ?? false);

        public static bool BrowserVisible => PcVisible && Game.Get<PcAppManager>()?.LaunchedApp is GUI_WebBrowser;

        public static IEnumerator Open(BuyPlan plan, bool flea)
        {
            if (Busy) yield break;
            Busy = true;
            try
            {
                var activator = Game.Get<PcActivator>(); var pc = Game.Get<PcInteractiveWorkplaceItem>();
                var apps = Game.Get<PcAppManager>(); var screen = Game.Get<GUI_PcWindowsXpScreen>(); var pause = Game.Get<GUI_PauseMenu>();
                if (activator == null || pc == null || apps == null || screen == null) { Ui.Toast(Lang.T("Компьютер не найден", "Computer not found")); yield break; }
                if (activator.IsBlocked || (pause != null && pause.IsShown)) { Ui.Toast(Lang.T("Сейчас компьютер открыть нельзя", "The computer can't be opened right now")); yield break; }
                if (!pc.IsInternetOn) { Ui.Toast(Lang.T("На компьютере нет интернета", "The computer has no internet")); yield break; }
                var browserApp = apps.InstalledApps.FirstOrDefault(a => a != null && a.PcAppPrefab is GUI_WebBrowser);
                if (browserApp == null) { Ui.Toast(Lang.T("Браузер ещё не установлен", "The browser isn't installed yet")); yield break; }

                PinnedElement = flea ? null : plan.Element;
                PinnedLot = flea ? plan.Lot : null;
                pc.IsOn = true;
                activator.ShowWindow();
                yield return null;
                if (screen.CurrentState == PcScreenStates.InstallingApp) { Ui.Toast(Lang.T("Сначала завершите установку программы", "Finish installing the program first")); yield break; }
                if (!(apps.LaunchedApp is GUI_WebBrowser)) { apps.LaunchPcApp(browserApp); yield return null; }
                if (!(apps.LaunchedApp is GUI_WebBrowser browser)) { Ui.Toast(Lang.T("Не удалось открыть браузер", "Couldn't open the browser")); yield break; }

                if (flea) yield return OpenFlea(browser); else yield return OpenShop(browser, plan);
                Ui.ShowAdvice(plan, flea);
            }
            finally { Busy = false; }
        }

        static IEnumerator OpenShop(GUI_WebBrowser browser, BuyPlan plan)
        {
            var tab = browser.PageSwitcher.Tabs.FirstOrDefault(t => t.BrowserPage is GUI_ElementsShopPage);
            if (tab == null) { Ui.Toast(Lang.T("Магазин деталей пока недоступен", "The parts shop isn't available yet")); yield break; }
            browser.PageSwitcher.ResolveTabClick(tab);
            var page = (GUI_ElementsShopPage)tab.BrowserPage;
            page.CurrentState = ShopPanelState.ProductsSelection;
            yield return null;
            if (!plan.InShop || plan.Device == null) yield break;
            var filter = page.ProductsPanel.Filter;
            filter.SelectCategory(plan.Device.Category);
            yield return null;
            int model = filter.deviceModels.IndexOf(plan.Device.NameLocalizationKey);
            if (model >= 0) filter.view.modelsDropdown.value = model;
            filter.UpdateFilteredInfo();
            yield return null;
            ScrollTop(page.ProductsPanel.virtualizedScrollList);
        }

        static IEnumerator OpenFlea(GUI_WebBrowser browser)
        {
            var tab = browser.PageSwitcher.Tabs.FirstOrDefault(t => t.BrowserPage is GUI_DeviceShopPage);
            if (tab == null) { Ui.Toast(Lang.T("Барахолка пока недоступна", "The marketplace isn't available yet")); yield break; }
            browser.PageSwitcher.ResolveTabClick(tab);
            var page = (GUI_DeviceShopPage)tab.BrowserPage;
            page.CurrentState = ShopPanelState.ProductsSelection;
            yield return null;
            var panel = page.shopPanel;
            panel.UpdateShownItems();
            ScrollTop(panel.virtualizedScrollList);
            yield return null;
            var card = panel.items.Values.FirstOrDefault(i => i != null && i.ShopLot == PinnedLot);
            if (card != null) panel.ResolveItemButtonClicked(card);
        }

        static void ScrollTop(Mandragora.Utils.VirtualizedScrollList list)
        {
            if (list.scrollRect == null) return;
            list.scrollRect.verticalNormalizedPosition = 1f;
            list.RefreshImmediate();
        }
    }
}
