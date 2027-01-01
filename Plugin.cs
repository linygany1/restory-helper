using System;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace RestoryHelper
{
    [BepInPlugin("local.restory.helper", "Restory Helper", "1.1.0")]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        internal static ConfigEntry<KeyboardShortcut> PanelKey;
        internal static ConfigEntry<bool> PeekInsideLots, ConsiderFleaMarket, Toasts;
        internal static ConfigEntry<int> MaxMissing;
        internal static ConfigEntry<ModLanguage> Language;
        internal static ConfigEntry<float> ChipX, ChipY;

        void Awake()
        {
            Log = Logger;
            RenameOldSections();
            PanelKey = Config.Bind("Stock", "PanelKey", new KeyboardShortcut(KeyCode.F8), "Key for the stock window. / Клавиша окна «Склад».");
            MaxMissing = Config.Bind("Stock", "MaxMissing", 3, new ConfigDescription("\"Almost complete\" lists devices that lack at most this many parts. / Показывать в «почти собрано» устройства, где не хватает не больше стольких деталей.", new AcceptableValueRange<int>(0, 10)));
            Toasts = Config.Bind("Stock", "Toasts", true, "Show a message when a new device can be built from stock. / Всплывающее сообщение, когда из склада стало можно собрать новое устройство.");
            ConsiderFleaMarket = Config.Bind("Buying", "ConsiderFleaMarket", true, "Compare the parts shop with the marketplace. / Сравнивать магазин деталей с барахолкой.");
            PeekInsideLots = Config.Bind("Buying", "PeekInsideLots", true,
                "true: the mod knows the real condition of every part inside a marketplace lot. false: fair mode, only lots with a visible working condition count. / true: мод знает настоящее состояние каждой детали внутри лота барахолки. false: честный режим, учитываются только лоты с видимым качеством «рабочее».");
            Language = Config.Bind("Interface", "Language", ModLanguage.Auto, "Language of the mod's texts. Auto follows the game: Russian or English. / Язык мода. Auto: как в игре.");
            ChipX = Config.Bind("Interface", "ChipX", 24f, "Position of the stock button, which can be dragged with the mouse. / Положение кнопки «Склад» (её можно перетаскивать мышью).");
            ChipY = Config.Bind("Interface", "ChipY", -220f, "Position of the stock button. / Положение кнопки «Склад».");

            var harmony = new Harmony("local.restory.helper");
            foreach (var t in new[] { typeof(NotepadPatch), typeof(ShopSortPatch), typeof(ShopItemPatch), typeof(FleaListPatch), typeof(FleaItemPatch) })
            {
                try { harmony.CreateClassProcessor(t).Patch(); Log.LogInfo("patched " + t.Name); }
                catch (Exception e) { Log.LogError("patch failed " + t.Name + ": " + e); }
            }

            var go = new GameObject("RestoryHelper") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<Runner>();
        }

        /// Version 1.0.0 had Russian section names in the settings file: rename them so that the player's values are kept.
        void RenameOldSections()
        {
            try
            {
                if (!File.Exists(Config.ConfigFilePath)) return;
                var old = File.ReadAllText(Config.ConfigFilePath);
                var text = old.Replace("[Склад]", "[Stock]").Replace("[Покупка]", "[Buying]").Replace("[Интерфейс]", "[Interface]");
                if (text == old) return;
                File.WriteAllText(Config.ConfigFilePath, text);
                Config.Reload();
            }
            catch (Exception e) { Log.LogWarning("settings: " + e.Message); }
        }
    }
}
