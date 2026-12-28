using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Newtonsoft.Json;
using ProtoBuf;
using Xunit;

namespace HLDIS.Tests
{
    /// <summary>
    /// Final chat text, from the configuration file to the client. No server boot: the packet goes through protobuf as it does in game.
    /// </summary>
    public class MessageTests
    {
        const float EarlyFall = 0.73f;

        static Dictionary<string, string> LangFile(string language, [CallerFilePath] string thisFile = null)
        {
            string path = Path.Combine(Path.GetDirectoryName(thisFile), "..", "HLDIS", "assets", "hldis", "lang", language + ".json");
            return JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(path));
        }

        static string Compose(string configJson, double days, string language = "en", bool hasPrevious = true)
        {
            HldisConfig config = JsonConvert.DeserializeObject<HldisConfig>(configJson);
            WakeUpPacket packet = Serializer.DeepClone(new WakeUpPacket
            {
                HasPreviousVisit = hasPrevious,
                ElapsedDays = days,
                SeasonRel = EarlyFall,
                DaysPerMonth = 9,
                Settings = config.ToDisplaySettings()
            });
            Dictionary<string, string> lang = LangFile(language == "fr" ? "fr" : "en");
            return new WakeUpMessage(packet, language, key => lang[key]).Compose("Ann");
        }

        [Fact]
        public void Defaults_Should_UseTranslations()
        {
            Assert.Equal("You slept for about 8 days. It is early autumn.", Compose("{}", 8));
            Assert.Equal("You slept for about 1 year and 4 months. It is early autumn.", Compose("{}", 140));
            Assert.Equal("You slept for less than a day. It is early autumn.", Compose("{}", 0.5));
            Assert.Equal("Welcome. It is early autumn.", Compose("{}", 0, hasPrevious: false));
            Assert.Equal("Vous avez dormi environ 1 mois et demi. Nous sommes au début de l'automne.", Compose("{}", 13, "fr"));
        }

        [Fact]
        public void ReadmeExamples_Should_BeAccurate()
        {
            Assert.Equal("You slept for about 2 and a half months. It is early autumn.", Compose("{}", 23));
            Assert.Equal("You slept for about 1 week. It is early autumn.", Compose("{ShowWeeks: true}", 8));

            const string welcome = "{ShowHalfMonth: true, Texts: {default: {wakeup: \"Welcome back! You've been away for {elapsed}. It is now {season}.\"}}}";
            Assert.Equal("Welcome back! You've been away for half a month. It is now early autumn.", Compose(welcome, 5));

            const string simple = "{ShowHalves: false, ShowMonthsWithYears: false, ShowSeasonPart: false}";
            Assert.Equal("You slept for about 3 months. It is autumn.", Compose(simple, 23));
            Assert.Equal("You slept for about 1 year. It is autumn.", Compose(simple, 140));

            Assert.Equal("You slept for about 140 days. It is early autumn.", Compose("{ShowMonths: false, ShowYears: false}", 140));

            const string roleplay = "{Texts: {en: {wakeup: '{player} wakes after {elapsed}. It is {season}.', "
                + "'elapsed-month-half': 'a moon and a half', 'season-early-fall': 'harvest time'}}}";
            Assert.Equal("Ann wakes after a moon and a half. It is harvest time.", Compose(roleplay, 13));
        }

        [Fact]
        public void FalseSettings_Should_SurviveTheNetwork()
        {
            Assert.Equal("You slept for about 13 days. It is autumn.", Compose("{ShowMonths: false, ShowSeasonPart: false}", 13));
        }

        [Fact]
        public void Texts_Should_FollowLanguageThenDefaultThenTranslation()
        {
            const string json = "{Texts: {"
                + "default: {wakeup: 'Back after {elapsed}, {player}! {season} ({days})'},"
                + "FR: {wakeup: 'Re {0}, {1}', 'elapsed-days': '{count} jours pleins', 'wakeup-short': ''}}}";

            Assert.Equal("Back after 8 days, Ann! early autumn (8)", Compose(json, 8));
            Assert.Equal("Back after 8 days, Ann! early autumn (8)", Compose(json, 8, "de"));
            Assert.Equal("Re 8 jours pleins, au début de l'automne", Compose(json, 8, "fr"));
            Assert.Equal("Vous avez dormi moins d'une journée. Nous sommes au début de l'automne.", Compose(json, 0.5, "fr"));
        }

        [Fact]
        public void BadPlaceholders_Should_BeLeftVisible()
        {
            Assert.Equal("{oops} {7} { 8 days", Compose("{Texts: {en: {wakeup: '{oops} {7} { {elapsed}'}}}", 8));
        }

        [Fact]
        public void HalfMonth_Should_HaveItsOwnText()
        {
            Assert.Equal("You slept for about half a month. It is early autumn.", Compose("{ShowHalfMonth: true}", 5));
        }

        [Fact]
        public void NullTexts_Should_BeAccepted()
        {
            Assert.StartsWith("You slept", Compose("{Texts: null}", 8));
            Assert.StartsWith("You slept", Compose("{Texts: {en: null}}", 8));
        }

        [Fact]
        public void MissingSettings_Should_FallBackToDefaults()
        {
            Dictionary<string, string> lang = LangFile("en");
            WakeUpPacket packet = new WakeUpPacket { HasPreviousVisit = true, ElapsedDays = 8, DaysPerMonth = 9, SeasonRel = EarlyFall };
            Assert.Equal("You slept for about 8 days. It is early autumn.", new WakeUpMessage(packet, "en", key => lang[key]).Compose("Ann"));
        }

        [Theory]
        [InlineData("en")]
        [InlineData("fr")]
        public void LangFiles_Should_DefineExactlyTheConfigurableTexts(string language)
        {
            Assert.Equal(WakeUpMessage.TextKeys.OrderBy(k => k, StringComparer.Ordinal), LangFile(language).Keys.OrderBy(k => k, StringComparer.Ordinal));
        }

        [Fact]
        public void UnknownTextKeys_Should_BeReported()
        {
            HldisConfig config = HldisConfig.CreateDefault();
            Assert.Empty(config.UnknownTextKeys(WakeUpMessage.TextKeys.ToHashSet()));

            config.Texts["en"]["wakup"] = "typo";
            Assert.Equal(new[] { "wakup" }, config.UnknownTextKeys(WakeUpMessage.TextKeys.ToHashSet()));
        }
    }
}
