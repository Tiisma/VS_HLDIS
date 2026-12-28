using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Common;

namespace HLDIS
{
    /// <summary>
    /// Server configuration, stored in ModConfig/hldis.json. The server sends it to each client with the wake-up packet.
    /// </summary>
    public class HldisConfig
    {
        public const string FileName = "hldis.json";
        /// <summary>Entry of <see cref="Texts"/> used for languages that have no text of their own.</summary>
        public const string AnyLanguage = "default";

        public bool ShowFirstVisitMessage = true;
        /// <summary>No message for absences shorter than this many in-game days.</summary>
        public double MinimumDaysAway = 0;

        public bool ShowWeeks = false;
        public bool ShowHalfMonth = false;
        public bool ShowMonths = true;
        public bool ShowYears = true;
        /// <summary>"2 and a half months" instead of a whole number (weeks and months).</summary>
        public bool ShowHalves = true;
        /// <summary>"1 year and 3 months" instead of "1 year".</summary>
        public bool ShowMonthsWithYears = true;
        /// <summary>"early autumn" instead of "autumn".</summary>
        public bool ShowSeasonPart = true;

        /// <summary>Language code -> lang key without domain -> text. An empty text keeps the mod's translation.</summary>
        public Dictionary<string, Dictionary<string, string>> Texts = new Dictionary<string, Dictionary<string, string>>();

        /// <summary>Content of a newly written file: the three messages are listed, empty, for each shipped language.</summary>
        public static HldisConfig CreateDefault()
        {
            HldisConfig config = new HldisConfig();
            foreach (string language in new[] { AnyLanguage, "en", "fr" })
            {
                config.Texts[language] = new Dictionary<string, string>
                {
                    ["wakeup"] = "",
                    ["wakeup-short"] = "",
                    ["wakeup-first"] = ""
                };
            }
            return config;
        }

        /// <summary>
        /// Reads the file, or writes the default one if there is none. An unreadable file is left untouched and the defaults apply.
        /// </summary>
        public static HldisConfig Load(ICoreAPI api)
        {
            try
            {
                HldisConfig config = api.LoadModConfig<HldisConfig>(FileName);
                if (config == null)
                {
                    config = CreateDefault();
                    api.StoreModConfig(config, FileName);
                }
                return config;
            }
            catch (Exception e)
            {
                api.Logger.Error("[hldis] Cannot use ModConfig/{0}, using the default settings: {1}", FileName, e.Message);
                return CreateDefault();
            }
        }

        public DisplaySettings ToDisplaySettings()
        {
            DisplaySettings settings = new DisplaySettings
            {
                ShowWeeks = ShowWeeks,
                ShowHalfMonth = ShowHalfMonth,
                ShowMonths = ShowMonths,
                ShowYears = ShowYears,
                ShowHalves = ShowHalves,
                ShowMonthsWithYears = ShowMonthsWithYears,
                ShowSeasonPart = ShowSeasonPart,
                Texts = new Dictionary<string, string>()
            };

            foreach (KeyValuePair<string, Dictionary<string, string>> language in Texts ?? new Dictionary<string, Dictionary<string, string>>())
            {
                foreach (KeyValuePair<string, string> text in language.Value ?? new Dictionary<string, string>())
                {
                    if (string.IsNullOrWhiteSpace(text.Value)) continue;
                    settings.Texts[DisplaySettings.TextKey(language.Key, text.Key)] = text.Value;
                }
            }
            return settings;
        }

        /// <summary>Keys of <see cref="Texts"/> that no message uses, most likely typing mistakes.</summary>
        public IEnumerable<string> UnknownTextKeys(ICollection<string> knownKeys)
        {
            if (Texts == null) return Enumerable.Empty<string>();
            return Texts.Values.Where(t => t != null).SelectMany(t => t.Keys).Where(k => !knownKeys.Contains(k)).Distinct();
        }
    }
}
