using System.Collections.Generic;
using ProtoBuf;

namespace HLDIS
{
    /// <summary>
    /// Sent by the server to the client when the player enters the game.
    /// </summary>
    [ProtoContract]
    public class WakeUpPacket
    {
        /// <summary>False on the player's first visit to this world.</summary>
        [ProtoMember(1)]
        public bool HasPreviousVisit;

        /// <summary>In-game days elapsed since the last disconnect.</summary>
        [ProtoMember(2)]
        public double ElapsedDays;

        /// <summary>IGameCalendar.GetSeasonRel at the player's position (0..1, hemisphere included).</summary>
        [ProtoMember(3)]
        public float SeasonRel;

        /// <summary>IGameCalendar.DaysPerMonth of the world, used to express long absences in months and years.</summary>
        [ProtoMember(4)]
        public int DaysPerMonth;

        /// <summary>The server's display settings.</summary>
        [ProtoMember(5)]
        public DisplaySettings Settings;
    }

    /// <summary>
    /// Display part of <see cref="HldisConfig"/>. No field initializers: protobuf does not send false, so a default of true would win.
    /// </summary>
    [ProtoContract]
    public class DisplaySettings
    {
        [ProtoMember(1)]
        public bool ShowWeeks;

        [ProtoMember(2)]
        public bool ShowHalfMonth;

        [ProtoMember(3)]
        public bool ShowMonths;

        [ProtoMember(4)]
        public bool ShowYears;

        [ProtoMember(5)]
        public bool ShowHalves;

        [ProtoMember(6)]
        public bool ShowMonthsWithYears;

        [ProtoMember(7)]
        public bool ShowSeasonPart;

        /// <summary>Texts set by the server, keyed by <see cref="TextKey"/>. Null when there are none.</summary>
        [ProtoMember(8)]
        public Dictionary<string, string> Texts;

        public static string TextKey(string language, string key) => language.ToLowerInvariant() + "/" + key;

        public string FindText(string language, string key)
        {
            return Texts != null && Texts.TryGetValue(TextKey(language, key), out string text) ? text : null;
        }
    }

    /// <summary>
    /// Data persisted in the world save.
    /// </summary>
    [ProtoContract]
    public class LastSeenData
    {
        [ProtoMember(1)]
        public int Version = 1;

        /// <summary>IGameCalendar.TotalDays when the player was last seen, keyed by PlayerUID.</summary>
        [ProtoMember(2)]
        public Dictionary<string, double> TotalDaysByPlayer = new Dictionary<string, double>();
    }
}
