using Restory.Data.Localization;
using UnityEngine;

namespace RestoryHelper
{
    public enum ModLanguage { Auto, English, Russian }

    /// The mod's own texts: Russian when the game is in Russian, English for every other language.
    internal static class Lang
    {
        public static SystemLanguage GameLanguage
        {
            get
            {
                var l = Game.Get<LocalizationSystem>();
                return l == null || l.gameSettingsManager == null ? SystemLanguage.English : l.gameSettingsManager.Localization;
            }
        }

        static bool IsRussian => Plugin.Language.Value == ModLanguage.Auto
            ? GameLanguage == SystemLanguage.Russian : Plugin.Language.Value == ModLanguage.Russian;

        /// Changes when the overlay has to be rebuilt (texts or font).
        public static int Key => (int)GameLanguage * 2 + (IsRussian ? 1 : 0);

        public static string T(string russian, string english) => IsRussian ? russian : english;

        /// A letter the overlay font must have to show the game's part names.
        public static char SampleLetter
        {
            get
            {
                switch (GameLanguage)
                {
                    case SystemLanguage.Russian: case SystemLanguage.Ukrainian: return 'Я';
                    case SystemLanguage.Japanese: return 'の';
                    case SystemLanguage.Korean: return '한';
                    case SystemLanguage.Chinese: case SystemLanguage.ChineseSimplified: return '这';
                    case SystemLanguage.ChineseTraditional: return '這';
                    default: return Plugin.Language.Value == ModLanguage.Russian ? 'Я' : 'A';
                }
            }
        }
    }
}
