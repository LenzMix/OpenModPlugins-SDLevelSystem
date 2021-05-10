using System;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Cysharp.Threading.Tasks;
using OpenMod.Unturned.Plugins;
using OpenMod.API.Plugins;
using OpenMod.Core.Commands;
using System.Threading.Tasks;
using OpenMod.API.Permissions;
using OpenMod.API.Commands;
using OpenMod.API.Persistence;
using System.Collections.Generic;
using OpenMod.Unturned.Users;
using OpenMod.API.Users;
using OpenMod.Extensions.Games.Abstractions.Players;
using HarmonyLib;
using SDG.Unturned;
using Steamworks;
using OpenMod.Unturned.Players;
using OpenMod.API.Eventing;

// For more, visit https://openmod.github.io/openmod-docs/development-guide/making-your-first-plugin/

[assembly: PluginMetadata("SodaDevs.LevelSystem", DisplayName = "SDLevelSystem")]
namespace MyOpenModPlugin
{
    public class MyOpenModPlugin : OpenModUnturnedPlugin
    {
        private readonly IConfiguration m_Configuration;
        private readonly IStringLocalizer m_StringLocalizer;
        private readonly IPermissionRegistry m_PermissionRegistry;
        private readonly IDataStore m_DataStore;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;
        private readonly IEventBus m_EventBus;
        private readonly ILogger<MyOpenModPlugin> m_Logger;

        public MyOpenModPlugin(
            IConfiguration configuration,
            IDataStore dataStore,
            IStringLocalizer stringLocalizer,
            IPermissionRegistry permissionRegistry,
            IUnturnedUserDirectory unturnedUserDirectory,
            IEventBus eventBus,
            ILogger<MyOpenModPlugin> logger, 
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_PermissionRegistry = permissionRegistry;
            m_Configuration = configuration;
            m_StringLocalizer = stringLocalizer;
            m_Logger = logger;
            m_UnturnedUserDirectory = unturnedUserDirectory;
            m_DataStore = dataStore;
        }

        protected override async UniTask OnLoadAsync()
        {
            // await UniTask.SwitchToMainThread(); uncomment if you have to access Unturned or UnityEngine APIs
            m_Logger.LogInformation("------------------------------------------------------------");
            m_Logger.LogInformation("|                                                          |");
            m_Logger.LogInformation("|                 Imperial Plugins Version                 |");
            m_Logger.LogInformation("|                   SodaDevs: LevelSystem                  |");
            m_Logger.LogInformation("|                      OpenMod Plugin                      |");
            m_Logger.LogInformation("|                                                          |");
            m_Logger.LogInformation("------------------------------------------------------------");
            m_Logger.LogInformation("Version: 1.0.0.0");
            try
            {
                m_PermissionRegistry.RegisterPermission(this, "getlevel", "Get your level to chat");
                m_PermissionRegistry.RegisterPermission(this, "getlevel.other", "Get level from other player");
                m_PermissionRegistry.RegisterPermission(this, "uplevel", "Up your level");
                m_PermissionRegistry.RegisterPermission(this, "uplevel.other", "Up other level");
                m_PermissionRegistry.RegisterPermission(this, "setlevel", "Set your level");
                m_PermissionRegistry.RegisterPermission(this, "setlevel.other", "Set other level");
                m_PermissionRegistry.RegisterPermission(this, "givelevelexp", "Give experiece for you");
                m_PermissionRegistry.RegisterPermission(this, "givelevelexp.other", "Give experience for other player");
            }
            catch
            {
                m_Logger.LogInformation("Something wrong with permission adding. Maybe it already registered....");
            }
            if (!await m_DataStore.ExistsAsync("LevelSystemData"))
            {
                m_Logger.LogInformation("Data file not found! Creating new...");
                await SeedData();
            }

            // await UniTask.SwitchToThreadPool(); // you can switch back to a different thread
        }

        protected override async UniTask OnUnloadAsync()
        {
            // await UniTask.SwitchToMainThread(); uncomment if you have to access Unturned or UnityEngine APIs
        }

        private async Task SeedData()
        {
            await m_DataStore.SaveAsync("LevelSystemData", new LevelSystem
            {
                Missions = new List<Mission>
                {
                    new Mission
                    {
                        level = 2,
                        Needs = new List<Need>
                        {
                            new Need
                            {
                                type = "drink",
                                count = 10
                            },
                            new Need
                            {
                                type = "eat",
                                count = 10
                            },
                            new Need
                            {
                                type = "killzombie",
                                count = 10
                            },
                            new Need
                            {
                                type = "killplayer",
                                count = 10
                            },
                            new Need
                            {
                                type = "killhead",
                                count = 10
                            },
                            new Need
                            {
                                type = "healplayer",
                                count = 10
                            },
                            new Need
                            {
                                type = "structuredestroy",
                                count = 10
                            },
                            new Need
                            {
                                type = "barricadedestroy",
                                count = 10
                            },
                            new Need
                            {
                                type = "vehicledestroy",
                                count = 10
                            },
                            new Need
                            {
                                type = "exp",
                                count = 10000
                            },
                            new Need
                            {
                                type = "heal",
                                count = 10
                            },
                            new Need
                            {
                                type = "items",
                                count = 100
                            },
                            new Need
                            {
                                type = "craft",
                                count = 10,
                                helpid = 363,
                            },
                            new Need
                            {
                                type = "finditem",
                                count = 10,
                                helpid = 232,
                            },
                        }
                    }
                },
                Rewards = new List<Reward>
                {
                    new Reward
                    {
                        level = 2,
                        rewards = new List<string> {"exp %playerid% 22000", "i %playerid% 13 1", "SOME COMMAND here like a reward"}
                    }
                },
                CustomExp = new List<ExpLevel>
                {
                    new ExpLevel
                    {
                        level = 1,
                        exp = 10000,
                    },
                    new ExpLevel
                    {
                        level = 2,
                        exp = 16000,
                    }
                },
                PlayersInfo = new List<PlayerInfo> { }
            });
        }
    }
    public class LevelSystem
    {
        public List<Reward> Rewards;
        public List<Mission> Missions;
        public List<ExpLevel> CustomExp;
        public List<PlayerInfo> PlayersInfo;
    }

    public class ExpLevel
    {
        public int level;
        public int exp;
    }

    public class Reward
    {
        public int level;
        public List<string> rewards;
    }

    public class Mission
    {
        public int level;
        public List<Need> Needs;
    }

    public class Need
    {
        public string type;
        public int count;
        public ushort? helpid;
    }

    public class PlayerInfo
    {
        public ulong player;
        public int level;
        public int experience;
        public bool[] missions;
        public int[] count;
    }
}
