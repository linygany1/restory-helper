using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace RestoryHelper
{
    [BepInPlugin("local.restory.helper", "Restory Helper", "1.0.0")]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        internal static ConfigEntry<KeyboardShortcut> PanelKey;
        internal static ConfigEntry<bool> PeekInsideLots, ConsiderFleaMarket, Toasts;
        internal static ConfigEntry<int> MaxMissing;
        internal static ConfigEntry<float> ChipX, ChipY;

        void Awake()
        {
            Log = Logger;
            PanelKey = Config.Bind("Склад", "PanelKey", new KeyboardShortcut(KeyCode.F8), "Клавиша окна «Что можно собрать».");
            MaxMissing = Config.Bind("Склад", "MaxMissing", 3, new ConfigDescription("Показывать в «почти собрано» устройства, где не хватает не больше стольких деталей.", new AcceptableValueRange<int>(0, 10)));
            Toasts = Config.Bind("Склад", "Toasts", true, "Всплывающее сообщение, когда из склада стало можно собрать новое устройство.");
            ConsiderFleaMarket = Config.Bind("Покупка", "ConsiderFleaMarket", true, "Сравнивать магазин деталей с барахолкой.");
            PeekInsideLots = Config.Bind("Покупка", "PeekInsideLots", true,
                "true: мод знает настоящее состояние каждой детали внутри лота барахолки. false: честный режим, учитываются только лоты с видимым качеством «рабочее».");
            ChipX = Config.Bind("Интерфейс", "ChipX", 24f, "Положение кнопки «Склад» (её можно перетаскивать мышью).");
            ChipY = Config.Bind("Интерфейс", "ChipY", -220f, "Положение кнопки «Склад».");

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
    }
}
