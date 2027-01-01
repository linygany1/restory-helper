using System;
using System.Collections.Generic;
using Restory.Data.Localization;
using Restory.Gameplay.PC;
using UnityEngine;
using Zenject;

namespace RestoryHelper
{
    /// Access to the game's services through its own dependency container.
    internal static class Game
    {
        static SceneContext context;
        static float nextSearch;
        static readonly Dictionary<Type, object> cache = new Dictionary<Type, object>();
        static readonly HashSet<Type> warned = new HashSet<Type>();

        /// True while a playable scene (workshop) is loaded.
        public static bool Ready
        {
            get
            {
                if (context != null) return true;
                if (cache.Count > 0) cache.Clear();
                if (Time.unscaledTime < nextSearch) return false;
                nextSearch = Time.unscaledTime + 1f;
                foreach (var c in UnityEngine.Object.FindObjectsByType<SceneContext>(FindObjectsSortMode.None))
                    if (c.HasResolved && c.Container.HasBinding<PcAppManager>())
                    {
                        context = c;
                        Plugin.Log.LogInfo("workshop scene found: " + c.gameObject.scene.name);
                        return true;
                    }
                return false;
            }
        }

        public static T Get<T>() where T : class
        {
            if (!Ready) return null;
            if (cache.TryGetValue(typeof(T), out var o) && !(o is UnityEngine.Object u && u == null)) return (T)o;
            var r = context.Container.TryResolve<T>();
            if (r == null)
                foreach (var c in UnityEngine.Object.FindObjectsByType<SceneContext>(FindObjectsSortMode.None))
                    if (c.HasResolved && (r = c.Container.TryResolve<T>()) != null) break;
            if (r == null) { if (warned.Add(typeof(T))) Plugin.Log.LogWarning("service not found: " + typeof(T).Name); }
            else cache[typeof(T)] = r;
            return r;
        }

        public static string Tr(string key)
        {
            if (string.IsNullOrEmpty(key)) return "?";
            var l = Get<LocalizationSystem>();
            return l == null ? key : l.GetTranslation(key);
        }
    }
}
