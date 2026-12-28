using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace HLDIS
{
    /// <summary>
    /// Builds the chat message from the packet. Each text comes from the server's configuration (player's language, then "default"),
    /// otherwise from the mod's translations.
    /// </summary>
    public class WakeUpMessage
    {
        static readonly Regex Placeholder = new Regex(@"\{(\w+)\}", RegexOptions.CultureInvariant);

        /// <summary>Every text the configuration can replace.</summary>
        public static readonly IReadOnlyCollection<string> TextKeys = BuildTextKeys();

        readonly WakeUpPacket packet;
        readonly DisplaySettings settings;
        readonly string language;
        readonly Func<string, string> translate;

        /// <param name="translate">Returns the mod's unformatted translation of a key without domain.</param>
        public WakeUpMessage(WakeUpPacket packet, string language, Func<string, string> translate)
        {
            this.packet = packet;
            // A 1.0.0 server sends no settings.
            settings = packet.Settings ?? new HldisConfig().ToDisplaySettings();
            this.language = language;
            this.translate = translate;
        }

        public string Compose(string playerName)
        {
            string season = Text(SeasonPhase.TextKey(packet.SeasonRel, settings.ShowSeasonPart));
            (string, string) player = ("player", playerName);
            (string, string) days = ("days", ((long)Math.Floor(packet.ElapsedDays)).ToString(CultureInfo.InvariantCulture));

            if (!packet.HasPreviousVisit)
            {
                return Text("wakeup-first", ("season", season), player);
            }
            if (ElapsedTime.IsLessThanADay(packet.ElapsedDays))
            {
                return Text("wakeup-short", ("season", season), player, days);
            }
            return Text("wakeup", ("elapsed", Elapsed()), ("season", season), player, days);
        }

        string Elapsed()
        {
            ElapsedAmount amount = ElapsedTime.Measure(packet.ElapsedDays, packet.DaysPerMonth, settings);

            switch (amount.Unit)
            {
                case EnumElapsedUnit.Days:
                    return Counted("day", amount.Count, false);
                case EnumElapsedUnit.Weeks:
                    return Counted("week", amount.Count, amount.Half);
                case EnumElapsedUnit.Months:
                    return amount.Count == 0 ? Text("elapsed-half-month") : Counted("month", amount.Count, amount.Half);
                default:
                    string years = Counted("year", amount.Count, false);
                    if (amount.ExtraMonths == 0) return years;
                    return Text("elapsed-and", ("years", years), ("months", Counted("month", amount.ExtraMonths, false)));
            }
        }

        // Keys: elapsed-day, -days, -week, -week-half, -weeks, -weeks-half, -month(s)..., -year, -years.
        string Counted(string unit, int count, bool half)
        {
            string key = "elapsed-" + unit + (count == 1 ? "" : "s") + (half ? "-half" : "");
            return Text(key, ("count", count.ToString(CultureInfo.InvariantCulture)));
        }

        /// <summary>
        /// Fills placeholders by name ({season}) or position ({0}). Unknown ones are left as they are, so a typing mistake
        /// in the configuration shows up in chat instead of failing.
        /// </summary>
        string Text(string key, params (string Name, string Value)[] args)
        {
            string text = settings.FindText(language, key) ?? settings.FindText(HldisConfig.AnyLanguage, key) ?? translate(key);

            return Placeholder.Replace(text, match =>
            {
                string name = match.Groups[1].Value;
                for (int i = 0; i < args.Length; i++)
                {
                    if (name == args[i].Name || name == i.ToString(CultureInfo.InvariantCulture)) return args[i].Value;
                }
                return match.Value;
            });
        }

        static HashSet<string> BuildTextKeys()
        {
            HashSet<string> keys = new HashSet<string>
            {
                "wakeup", "wakeup-short", "wakeup-first",
                "elapsed-day", "elapsed-days", "elapsed-year", "elapsed-years", "elapsed-and", "elapsed-half-month"
            };
            foreach (string unit in new[] { "week", "month" })
            {
                keys.UnionWith(new[] { "", "s", "-half", "s-half" }.Select(suffix => "elapsed-" + unit + suffix));
            }
            foreach (string season in new[] { "spring", "summer", "fall", "winter" })
            {
                keys.UnionWith(new[] { "", "early-", "mid-", "late-" }.Select(part => "season-" + part + season));
            }
            return keys;
        }
    }
}
