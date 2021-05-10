using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using OpenMod.API.Commands;
using OpenMod.API.Eventing;
using OpenMod.API.Permissions;
using OpenMod.API.Persistence;
using OpenMod.API.Users;
using OpenMod.Core.Console;
using OpenMod.Core.Helpers;
using OpenMod.Extensions.Games.Abstractions.Players;
using OpenMod.Unturned.Players;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MyOpenModPlugin
{
    public class CheckerLVL
    {
        private readonly IConfiguration m_Configuration;
        private readonly IStringLocalizer m_StringLocalizer;
        private readonly IPermissionRegistry m_PermissionRegistry;
        private readonly IDataStore m_DataStore;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;
        private readonly IUserManager m_UserManager;
        private readonly IEventBus m_EventBus;
        private readonly ILogger<MyOpenModPlugin> m_Logger;
        private readonly ICommandExecutor m_Console;
        private readonly IConsoleActorAccessor m_ConsoleActorAccessor;

        public List<string> Missions = new List<string>
        {
            "eat","drink","heal","killplayer","killhead","healplayer","structuredestroy","barricadedestroy","exp","heal","craft","items","finditem"
        };

        public CheckerLVL(
            IConfiguration configuration,
            IDataStore dataStore,
            IStringLocalizer stringLocalizer,
            IPermissionRegistry permissionRegistry,
            IUnturnedUserDirectory unturnedUserDirectory,
            ILogger<MyOpenModPlugin> logger,
            IUserManager userManager,
            ICommandExecutor console,
            IConsoleActorAccessor caa,
            IServiceProvider serviceProvider)
        {
            m_PermissionRegistry = permissionRegistry;
            m_Configuration = configuration;
            m_StringLocalizer = stringLocalizer;
            m_Logger = logger;
            m_UserManager = userManager;
            m_UnturnedUserDirectory = unturnedUserDirectory;
            m_DataStore = dataStore;
            m_Console = console;
            m_ConsoleActorAccessor = caa;
        }

        public async void Reward(UnturnedPlayer user)
        {
            var data = m_DataStore.LoadAsync<LevelSystem>("LevelSystemData").Result;
            var lvl = data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).level;
            if (!data.Rewards.Exists(x => x.level == lvl)) return;
            var rew = data.Rewards.Find(x => x.level == lvl);
            foreach (string command in rew.rewards)
            {
                string update = command.Replace("%Player%", user.SteamId.m_SteamID.ToString());
                update = update.Replace("%LevelOld%", lvl.ToString());
                update = update.Replace("%LevelNew%", (lvl+1).ToString());
                var actor = m_ConsoleActorAccessor.Actor;
                var args = ArgumentsParser.ParseArguments(update);
                AsyncHelper.Schedule("Console command execution",
                () => m_Console.ExecuteAsync(actor, args, string.Empty));
            }
        }

        public async void LevelUP(UnturnedPlayer user)
        {
            var data = m_DataStore.LoadAsync<LevelSystem>("LevelSystemData").Result;
            Reward(user);
            int exp = 0;
            if (m_Configuration.GetSection("experiencesystem:enable").Get<bool>())
            {
                if (!m_Configuration.GetSection("experiencesystem:customexplevel").Get<bool>() && data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).experience >= data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).level * m_Configuration.GetSection("experiencesystem:expmultiple").Get<int>()) { exp = data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).experience - data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).level * m_Configuration.GetSection("experiencesystem:expmultiple").Get<int>(); };
                if (m_Configuration.GetSection("experiencesystem:customexplevel").Get<bool>() && data.CustomExp.Exists(x => data.PlayersInfo.Find(x2 => x2.player == user.SteamId.m_SteamID).level == x.level) && data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).experience >= data.CustomExp.Find(x => x.level == data.PlayersInfo.Find(x2 => x2.player == user.SteamId.m_SteamID).level).exp) { exp = data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).experience - data.CustomExp.Find(x => x.level == data.PlayersInfo.Find(x2 => x2.player == user.SteamId.m_SteamID).level).exp; };
            }
            data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).level++;
            data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).experience = exp;
            data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).count = new int[0];
            data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).missions = new bool[0];
            if (m_Configuration.GetSection("anouncelevelup").Get<bool>()) await m_UserManager.BroadcastAsync(m_StringLocalizer["announce", new { Player = user.SteamPlayer.playerID.characterName, Level = data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).level }], System.Drawing.Color.Yellow);
            await m_DataStore.SaveAsync("LevelSystemData", data);
            await ((IPlayerUser)user).PrintMessageAsync(m_StringLocalizer["levelup", new { Level = data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).level }], System.Drawing.Color.Yellow);
            m_Logger.LogInformation($"Player {user.SteamPlayer.playerID.characterName} get new level: {data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).level}") ;
            CheckMissionGenerate(user);
        }

        public async void LevelUPMore(UnturnedPlayer user, int up)
        {
            var data = m_DataStore.LoadAsync<LevelSystem>("LevelSystemData").Result;
            for (int i = 0; i < up; i++)
            {
                Reward(user);
                data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).level++;
            }
            data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).experience = 0;
            data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).count = new int[0];
            data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).missions = new bool[0];
            if (m_Configuration.GetSection("anouncelevelup").Get<bool>()) await m_UserManager.BroadcastAsync(m_StringLocalizer["announce", new { Player = user.SteamPlayer.playerID.characterName, Level = data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).level }], System.Drawing.Color.Yellow);
            await m_DataStore.SaveAsync("LevelSystemData", data);
            await ((IPlayerUser)user).PrintMessageAsync(m_StringLocalizer["levelup", new { Level = data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).level }], System.Drawing.Color.Yellow);
            m_Logger.LogInformation($"Player {user.SteamPlayer.playerID.characterName} get new level: {data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).level}");
            CheckMissionGenerate(user);
        }

        public async void LevelSet(UnturnedPlayer user, int up)
        {
            var data = m_DataStore.LoadAsync<LevelSystem>("LevelSystemData").Result;
            data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).level = up;
            data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).experience = 0;
            data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).count = new int[0];
            data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).missions = new bool[0];
            if (m_Configuration.GetSection("anouncelevelup").Get<bool>()) await m_UserManager.BroadcastAsync(m_StringLocalizer["announce", new { Player = user.SteamPlayer.playerID.characterName, Level = data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).level }], System.Drawing.Color.Yellow);
            await m_DataStore.SaveAsync("LevelSystemData", data);
            await ((IPlayerUser)user).PrintMessageAsync(m_StringLocalizer["levelup", new { Level = data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).level }], System.Drawing.Color.Yellow);
            m_Logger.LogInformation($"Player {user.SteamPlayer.playerID.characterName} get new level: {data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).level}");
            CheckMissionGenerate(user);
        }

        public void CheckLevelUP(UnturnedPlayer user)
        {
            var data = m_DataStore.LoadAsync<LevelSystem>("LevelSystemData").Result;
            int level = data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).level;
            if (level >= m_Configuration.GetSection("levelmax").Get<int>()) return;
            var mission = data.Missions.Find(x => x.level == level);
            if (m_Configuration.GetSection("experiencesystem:enable").Get<bool>())
            {
                if (!m_Configuration.GetSection("experiencesystem:customexplevel").Get<bool>() && data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).experience >= level * m_Configuration.GetSection("experiencesystem:expmultiple").Get<int>()) { LevelUP(user); return; };
                if (m_Configuration.GetSection("experiencesystem:customexplevel").Get<bool>() && data.CustomExp.Exists(x => x.level == level) && data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).experience >= data.CustomExp.Find(x => x.level == level).exp) { LevelUP(user); return; };
            }
            if (m_Configuration.GetSection("missionsystem:enable").Get<bool>() && data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).missions.Length > 0 && !data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).missions.Contains(false)) { LevelUP(user); return; };
        }

        public async void CheckMissionGenerate(UnturnedPlayer user)
        {
            if (m_Configuration.GetSection("missionsystem:enable").Get<bool>()) {
                var data = m_DataStore.LoadAsync<LevelSystem>("LevelSystemData").Result;
                int level = data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).level;
                if (level >= m_Configuration.GetSection("levelmax").Get<int>()) return;
                if (!data.Missions.Exists(x => x.level == level)) { CheckMissionWork(user); return; }
                var mission = data.Missions.Find(x => x.level == level);
                int count = mission.Needs.Count;
                if (count == 0) { CheckMissionWork(user); return; }
                data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).missions = new bool[count];
                data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).count = new int[count];
                for (int i = 0; i < count; i++)
                {
                    data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).missions[i] = false;
                    data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).count[i] = 0;
                }
                await m_DataStore.SaveAsync("LevelSystemData", data);
            }
            CheckMissionWork(user);
        }

        public async void CheckMissionWork(UnturnedPlayer user)
        {
            if (m_Configuration.GetSection("missionsystem:enable").Get<bool>())
            {
                var data = m_DataStore.LoadAsync<LevelSystem>("LevelSystemData").Result;
                int level = data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).level;
                if (level >= m_Configuration.GetSection("levelmax").Get<int>()) return;
                if (!data.Missions.Exists(x => x.level == level)) { CheckLevelUP(user); return; }
                var mission = data.Missions.Find(x => x.level == level);
                int count = mission.Needs.Count;
                if (count == 0) { CheckLevelUP(user); return; }
                for (int i = 0; i < count; i++)
                {
                    if (!Missions.Contains(mission.Needs[i].type) || data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).count[i] >= mission.Needs[i].count)
                        data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID).missions[i] = true;
                }
                await m_DataStore.SaveAsync("LevelSystemData", data);
            }
            CheckLevelUP(user);
        }

        public void SendUI(UnturnedPlayer user)
        {
            var data = m_DataStore.LoadAsync<LevelSystem>("LevelSystemData").Result;
            var pi = data.PlayersInfo.Find(x => x.player == user.SteamId.m_SteamID);
            EffectManager.sendUIEffect(m_Configuration.GetSection("UI:level").Get<ushort>(), 391, Provider.findTransportConnection(user.SteamId), true, pi.level.ToString());
        }
    }
}
