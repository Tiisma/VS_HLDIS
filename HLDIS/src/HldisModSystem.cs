using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace HLDIS
{
    /// <summary>
    /// Server: stores the in-game date each player was last seen and sends the elapsed time when they enter the game.
    /// Client: translates the message into the player's language and shows it in chat.
    /// </summary>
    public class HldisModSystem : ModSystem
    {
        public const string ChannelName = "hldis";
        public const string SaveKey = "hldis-lastseen";

        /// <summary>Server side only; read from ModConfig when the server starts.</summary>
        public HldisConfig Config;

        ICoreServerAPI sapi;
        DisplaySettings displaySettings;
        IServerNetworkChannel serverChannel;
        LastSeenData lastSeen = new LastSeenData();
        // Players who entered the game this session; only their dates get updated.
        readonly HashSet<string> activePlayers = new HashSet<string>();

        ICoreClientAPI capi;

        public override void StartServerSide(ICoreServerAPI api)
        {
            sapi = api;
            Config = HldisConfig.Load(api);
            displaySettings = Config.ToDisplaySettings();
            foreach (string key in Config.UnknownTextKeys(WakeUpMessage.TextKeys.ToHashSet()))
            {
                api.Logger.Warning("[hldis] ModConfig/{0}: unknown text \"{1}\" is ignored.", HldisConfig.FileName, key);
            }

            serverChannel = api.Network.RegisterChannel(ChannelName).RegisterMessageType<WakeUpPacket>();

            api.Event.SaveGameLoaded += OnSaveGameLoaded;
            api.Event.GameWorldSave += OnGameWorldSave;
            api.Event.PlayerNowPlaying += OnPlayerNowPlaying;
            api.Event.PlayerDisconnect += OnPlayerDisconnect;
        }

        public override void StartClientSide(ICoreClientAPI api)
        {
            capi = api;
            api.Network.RegisterChannel(ChannelName)
                .RegisterMessageType<WakeUpPacket>()
                .SetMessageHandler<WakeUpPacket>(OnWakeUp);
        }

        void OnSaveGameLoaded()
        {
            lastSeen = sapi.WorldManager.SaveGame.GetData<LastSeenData>(SaveKey) ?? new LastSeenData();
            lastSeen.TotalDaysByPlayer ??= new Dictionary<string, double>();
        }

        void OnGameWorldSave()
        {
            double now = sapi.World.Calendar.TotalDays;
            foreach (string uid in activePlayers)
            {
                lastSeen.TotalDaysByPlayer[uid] = now;
            }
            sapi.WorldManager.SaveGame.StoreData(SaveKey, lastSeen);
        }

        void OnPlayerNowPlaying(IServerPlayer player)
        {
            IGameCalendar calendar = sapi.World.Calendar;
            double now = calendar.TotalDays;
            bool hasPrevious = lastSeen.TotalDaysByPlayer.TryGetValue(player.PlayerUID, out double previous);

            activePlayers.Add(player.PlayerUID);
            lastSeen.TotalDaysByPlayer[player.PlayerUID] = now;

            double elapsedDays = hasPrevious ? Math.Max(0, now - previous) : 0;
            if (hasPrevious ? elapsedDays < Config.MinimumDaysAway : !Config.ShowFirstVisitMessage) return;

            BlockPos pos = player.Entity?.Pos.AsBlockPos ?? sapi.World.DefaultSpawnPosition.AsBlockPos;

            serverChannel.SendPacket(new WakeUpPacket
            {
                HasPreviousVisit = hasPrevious,
                ElapsedDays = elapsedDays,
                SeasonRel = calendar.GetSeasonRel(pos),
                DaysPerMonth = calendar.DaysPerMonth,
                Settings = displaySettings
            }, player);
        }

        void OnPlayerDisconnect(IServerPlayer player)
        {
            // A player who disconnects before entering the game keeps their previous date.
            if (!activePlayers.Remove(player.PlayerUID)) return;
            lastSeen.TotalDaysByPlayer[player.PlayerUID] = sapi.World.Calendar.TotalDays;
        }

        void OnWakeUp(WakeUpPacket packet)
        {
            WakeUpMessage message = new WakeUpMessage(packet, Lang.CurrentLocale, key => Lang.GetUnformatted("hldis:" + key));
            capi.ShowChatMessage(message.Compose(capi.World.Player?.PlayerName ?? ""));
        }
    }
}
