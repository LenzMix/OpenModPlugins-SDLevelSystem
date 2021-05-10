using HarmonyLib;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using OpenMod.API.Eventing;
using OpenMod.API.Permissions;
using OpenMod.API.Persistence;
using OpenMod.Core.Eventing;
using OpenMod.Unturned.Building.Events;
using OpenMod.Unturned.Players.Connections.Events;
using OpenMod.Unturned.Players.Crafting.Events;
using OpenMod.Unturned.Players.Inventory.Events;
using OpenMod.Unturned.Players.Life.Events;
using OpenMod.Unturned.Players.Skills.Events;
using OpenMod.Unturned.Players.Stats.Events;
using OpenMod.Unturned.Players.Useables.Events;
using OpenMod.Unturned.Users;
using SDG.Unturned;
using Steamworks;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MyOpenModPlugin
{
    public class UserConnecterListener : IEventListener<UnturnedPlayerConnectedEvent>
    {
        private readonly MyOpenModPlugin m_MyPlugin;
        private readonly IStringLocalizer m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;
        private readonly IPermissionChecker m_PermissionChecker;
        private readonly IPermissionRoleStore m_PermissionRoles;
        private readonly IDataStore m_DataStore;
        private readonly IConfiguration m_Configuration;
        private readonly CheckerLVL m_checker;

        public UserConnecterListener(CheckerLVL checkerLVL, IConfiguration configuration, IDataStore dataStore, IPermissionRoleStore permissionRoles, IPermissionChecker permissionChecker, IUnturnedUserDirectory unturnedUserDirectory, IStringLocalizer stringLocalizer, MyOpenModPlugin myPlugin, IServiceProvider serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_MyPlugin = myPlugin;
            m_PermissionChecker = permissionChecker;
            m_UnturnedUserDirectory = unturnedUserDirectory;
            m_Configuration = configuration;
            m_PermissionRoles = permissionRoles;
            m_DataStore = dataStore;
            m_checker = checkerLVL;
        }
        [EventListener(Priority = EventListenerPriority.Lowest)]
        public async Task HandleEventAsync(object sender, UnturnedPlayerConnectedEvent @event)
        {
            var data = await m_DataStore.LoadAsync<LevelSystem>("LevelSystemData");
            if (!data.PlayersInfo.Exists(x => x.player == @event.Player.SteamId.m_SteamID))
            {
                data.PlayersInfo.Add(new PlayerInfo
                {
                    player = @event.Player.SteamId.m_SteamID,
                    level = m_Configuration.GetSection("levelstart").Get<int>(),
                    count = new int[0],
                    missions = new bool[0],
                    experience = 0,
                });
                m_DataStore.SaveAsync("LevelSystemData", data).RunSynchronously();
            }
            if (m_Configuration.GetSection("missionsystem:enable").Get<bool>())
            {
                m_checker.CheckMissionGenerate(@event.Player);
            }

        }
    }

    public class UnturnedPlayerstructuredestroy : IEventListener<UnturnedStructureDestroyingEvent>
    {
        private readonly MyOpenModPlugin m_MyPlugin;
        private readonly CheckerLVL m_checker;
        private readonly IStringLocalizer m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;
        private readonly IConfiguration m_Configuration;
        private readonly IPermissionChecker m_PermissionChecker;
        private readonly IPermissionRoleStore m_PermissionRoles;
        private readonly IDataStore m_DataStore;

        public UnturnedPlayerstructuredestroy(CheckerLVL checkerLVL, IConfiguration configuration, IDataStore dataStore, IPermissionRoleStore permissionRoles, IPermissionChecker permissionChecker, IUnturnedUserDirectory unturnedUserDirectory, IStringLocalizer stringLocalizer, MyOpenModPlugin myPlugin, IServiceProvider serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_MyPlugin = myPlugin;
            m_PermissionChecker = permissionChecker;
            m_UnturnedUserDirectory = unturnedUserDirectory;
            m_Configuration = configuration;
            m_PermissionRoles = permissionRoles;
            m_DataStore = dataStore;
            m_checker = checkerLVL;
        }

        [EventListener(Priority = EventListenerPriority.Normal)]
        public async Task HandleEventAsync(object sender, UnturnedStructureDestroyingEvent @event)
        {
            if (m_Configuration.GetSection("experiencesystem:enable").Get<bool>())
            {
                int cost = 0;
                cost = m_Configuration.GetSection("experiencesystem:customexp:structure").Get<int>();
                var data = await m_DataStore.LoadAsync<LevelSystem>("LevelSystemData");
                data.PlayersInfo.Find(x => x.player == @event.InstigatorId.m_SteamID).experience += cost;
                m_DataStore.SaveAsync("LevelSystemData", data).RunSynchronously();
            }
            if (m_Configuration.GetSection("missionsystem:enable").Get<bool>())
            {
                m_checker.CheckMissionGenerate(@event.Instigator);
                var data = await m_DataStore.LoadAsync<LevelSystem>("LevelSystemData");
                int level = data.PlayersInfo.Find(x => x.player == @event.InstigatorId.m_SteamID).level;
                var mission = data.Missions.Find(x => x.level == level);
                if (mission != null)
                {
                    if (mission.Needs.Exists(x => x.type == "structuredestroy"))
                    {
                        int index = mission.Needs.FindIndex(x => x.type == "structuredestroy");
                        data.PlayersInfo.Find(x => x.player == @event.InstigatorId.m_SteamID).count[index]++;
                    }
                }
                m_DataStore.SaveAsync("LevelSystemData", data).RunSynchronously();
            }
            m_checker.CheckMissionWork(@event.Instigator);
        }
    }

    public class UnturnedPlayerBarricadedestroy : IEventListener<UnturnedBarricadeDestroyingEvent>
    {
        private readonly MyOpenModPlugin m_MyPlugin;
        private readonly CheckerLVL m_checker;
        private readonly IStringLocalizer m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;
        private readonly IConfiguration m_Configuration;
        private readonly IPermissionChecker m_PermissionChecker;
        private readonly IPermissionRoleStore m_PermissionRoles;
        private readonly IDataStore m_DataStore;

        public UnturnedPlayerBarricadedestroy(CheckerLVL checkerLVL, IConfiguration configuration, IDataStore dataStore, IPermissionRoleStore permissionRoles, IPermissionChecker permissionChecker, IUnturnedUserDirectory unturnedUserDirectory, IStringLocalizer stringLocalizer, MyOpenModPlugin myPlugin, IServiceProvider serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_MyPlugin = myPlugin;
            m_PermissionChecker = permissionChecker;
            m_UnturnedUserDirectory = unturnedUserDirectory;
            m_Configuration = configuration;
            m_PermissionRoles = permissionRoles;
            m_DataStore = dataStore;
            m_checker = checkerLVL;
        }

        [EventListener(Priority = EventListenerPriority.Normal)]
        public async Task HandleEventAsync(object sender, UnturnedBarricadeDestroyingEvent @event)
        {
            if (m_Configuration.GetSection("experiencesystem:enable").Get<bool>())
            {
                int cost = 0;
                cost = m_Configuration.GetSection("experiencesystem:customexp:barricade").Get<int>();
                var data = await m_DataStore.LoadAsync<LevelSystem>("LevelSystemData");
                data.PlayersInfo.Find(x => x.player == @event.InstigatorId.m_SteamID).experience += cost;
                m_DataStore.SaveAsync("LevelSystemData", data).RunSynchronously();
            }
            if (m_Configuration.GetSection("missionsystem:enable").Get<bool>())
            {
                m_checker.CheckMissionGenerate(@event.Instigator);
                var data = await m_DataStore.LoadAsync<LevelSystem>("LevelSystemData");
                int level = data.PlayersInfo.Find(x => x.player == @event.InstigatorId.m_SteamID).level;
                var mission = data.Missions.Find(x => x.level == level);
                if (mission != null)
                {
                    if (mission.Needs.Exists(x => x.type == "barricadedestroy"))
                    {
                        int index = mission.Needs.FindIndex(x => x.type == "barricadedestroy");
                        data.PlayersInfo.Find(x => x.player == @event.InstigatorId.m_SteamID).count[index]++;
                    }
                }
                m_DataStore.SaveAsync("LevelSystemData", data).RunSynchronously();
            }
            m_checker.CheckMissionWork(@event.Instigator);
        }
    }

    public class UnturnedPlayerAid : IEventListener<UnturnedPlayerPerformingAidEvent>
    {
        private readonly MyOpenModPlugin m_MyPlugin;
        private readonly CheckerLVL m_checker;
        private readonly IStringLocalizer m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;
        private readonly IConfiguration m_Configuration;
        private readonly IPermissionChecker m_PermissionChecker;
        private readonly IPermissionRoleStore m_PermissionRoles;
        private readonly IDataStore m_DataStore;

        public UnturnedPlayerAid(CheckerLVL checkerLVL, IConfiguration configuration, IDataStore dataStore, IPermissionRoleStore permissionRoles, IPermissionChecker permissionChecker, IUnturnedUserDirectory unturnedUserDirectory, IStringLocalizer stringLocalizer, MyOpenModPlugin myPlugin, IServiceProvider serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_MyPlugin = myPlugin;
            m_PermissionChecker = permissionChecker;
            m_UnturnedUserDirectory = unturnedUserDirectory;
            m_Configuration = configuration;
            m_PermissionRoles = permissionRoles;
            m_DataStore = dataStore;
            m_checker = checkerLVL;
        }

        [EventListener(Priority = EventListenerPriority.Normal)]
        public async Task HandleEventAsync(object sender, UnturnedPlayerPerformingAidEvent @event)
        {
            if (m_Configuration.GetSection("experiencesystem:enable").Get<bool>())
            {
                int cost = 0;
                cost = m_Configuration.GetSection("experiencesystem:customexp:aid").Get<int>();
                var data = await m_DataStore.LoadAsync<LevelSystem>("LevelSystemData");
                data.PlayersInfo.Find(x => x.player == @event.Player.SteamId.m_SteamID).experience += cost;
                m_DataStore.SaveAsync("LevelSystemData", data).RunSynchronously();
            }
            if (m_Configuration.GetSection("missionsystem:enable").Get<bool>())
            {
                m_checker.CheckMissionGenerate(@event.Player);
                var data = await m_DataStore.LoadAsync<LevelSystem>("LevelSystemData");
                int level = data.PlayersInfo.Find(x => x.player == @event.Player.SteamId.m_SteamID).level;
                var mission = data.Missions.Find(x => x.level == level);
                if (mission != null)
                {
                    if (mission.Needs.Exists(x => x.type == "healplayer"))
                    {
                        int index = mission.Needs.FindIndex(x => x.type == "healplayer");
                        data.PlayersInfo.Find(x => x.player == @event.Player.SteamId.m_SteamID).count[index]++;
                    }
                }
                m_DataStore.SaveAsync("LevelSystemData", data).RunSynchronously();
            }
            m_checker.CheckMissionWork(@event.Player);
        }
    }

    public class UnturnedPlayerExp : IEventListener<UnturnedPlayerExperienceUpdatedEvent>
    {
        private readonly MyOpenModPlugin m_MyPlugin;
        private readonly CheckerLVL m_checker;
        private readonly IStringLocalizer m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;
        private readonly IConfiguration m_Configuration;
        private readonly IPermissionChecker m_PermissionChecker;
        private readonly IPermissionRoleStore m_PermissionRoles;
        private readonly IDataStore m_DataStore;

        public UnturnedPlayerExp(CheckerLVL checkerLVL, IConfiguration configuration, IDataStore dataStore, IPermissionRoleStore permissionRoles, IPermissionChecker permissionChecker, IUnturnedUserDirectory unturnedUserDirectory, IStringLocalizer stringLocalizer, MyOpenModPlugin myPlugin, IServiceProvider serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_MyPlugin = myPlugin;
            m_PermissionChecker = permissionChecker;
            m_UnturnedUserDirectory = unturnedUserDirectory;
            m_Configuration = configuration;
            m_PermissionRoles = permissionRoles;
            m_DataStore = dataStore;
            m_checker = checkerLVL;
        }

        [EventListener(Priority = EventListenerPriority.Normal)]
        public async Task HandleEventAsync(object sender, UnturnedPlayerExperienceUpdatedEvent @event)
        {
            /*if (m_Configuration.GetSection("experiencesystem:enable").Get<bool>())
            {
                int cost = 0;
                cost = m_Configuration.GetSection("experiencesystem:customexp:aid").Get<int>();
                var data = await m_DataStore.LoadAsync<LevelSystem>("LevelSystemData");
                data.PlayersInfo.Find(x => x.player == @event.Player.SteamId.m_SteamID).experience += cost;
            }*/
            if (m_Configuration.GetSection("missionsystem:enable").Get<bool>())
            {
                m_checker.CheckMissionGenerate(@event.Player);
                var data = await m_DataStore.LoadAsync<LevelSystem>("LevelSystemData");
                int level = data.PlayersInfo.Find(x => x.player == @event.Player.SteamId.m_SteamID).level;
                var mission = data.Missions.Find(x => x.level == level);
                if (mission != null)
                {
                    if (mission.Needs.Exists(x => x.type == "exp"))
                    {
                        int index = mission.Needs.FindIndex(x => x.type == "exp");
                        data.PlayersInfo.Find(x => x.player == @event.Player.SteamId.m_SteamID).count[index] += (int)@event.Experience;
                    }
                }
                m_DataStore.SaveAsync("LevelSystemData", data).RunSynchronously();
            }
            m_checker.CheckMissionWork(@event.Player);
        }
    }

    public class UnturnedPlayerCraft : IEventListener<UnturnedPlayerCraftingEvent>
    {
        private readonly MyOpenModPlugin m_MyPlugin;
        private readonly CheckerLVL m_checker;
        private readonly IStringLocalizer m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;
        private readonly IConfiguration m_Configuration;
        private readonly IPermissionChecker m_PermissionChecker;
        private readonly IPermissionRoleStore m_PermissionRoles;
        private readonly IDataStore m_DataStore;

        public UnturnedPlayerCraft(CheckerLVL checkerLVL, IConfiguration configuration, IDataStore dataStore, IPermissionRoleStore permissionRoles, IPermissionChecker permissionChecker, IUnturnedUserDirectory unturnedUserDirectory, IStringLocalizer stringLocalizer, MyOpenModPlugin myPlugin, IServiceProvider serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_MyPlugin = myPlugin;
            m_PermissionChecker = permissionChecker;
            m_UnturnedUserDirectory = unturnedUserDirectory;
            m_Configuration = configuration;
            m_PermissionRoles = permissionRoles;
            m_DataStore = dataStore;
            m_checker = checkerLVL;
        }

        [EventListener(Priority = EventListenerPriority.Normal)]
        public async Task HandleEventAsync(object sender, UnturnedPlayerCraftingEvent @event)
        {
            if (m_Configuration.GetSection("experiencesystem:enable").Get<bool>())
            {
                int cost = 0;
                cost = m_Configuration.GetSection("experiencesystem:customexp:craft").Get<int>();
                var data = await m_DataStore.LoadAsync<LevelSystem>("LevelSystemData");
                data.PlayersInfo.Find(x => x.player == @event.Player.SteamId.m_SteamID).experience += cost;
                m_DataStore.SaveAsync("LevelSystemData", data).RunSynchronously();
            }
            if (m_Configuration.GetSection("missionsystem:enable").Get<bool>())
            {
                m_checker.CheckMissionGenerate(@event.Player);
                var data = await m_DataStore.LoadAsync<LevelSystem>("LevelSystemData");
                int level = data.PlayersInfo.Find(x => x.player == @event.Player.SteamId.m_SteamID).level;
                var mission = data.Missions.Find(x => x.level == level);
                if (mission != null)
                {
                    if (mission.Needs.Exists(x => x.type == "craft" && x.helpid == @event.ItemId))
                    {
                        int index = mission.Needs.FindIndex(x => x.type == "craft");
                        data.PlayersInfo.Find(x => x.player == @event.Player.SteamId.m_SteamID).count[index]++;
                    }
                }
                m_DataStore.SaveAsync("LevelSystemData", data).RunSynchronously();
            }
            m_checker.CheckMissionWork(@event.Player);
        }
    }


    public class UnturnedPlayerTake : IEventListener<UnturnedPlayerTakingItemEvent>
    {
        private readonly MyOpenModPlugin m_MyPlugin;
        private readonly CheckerLVL m_checker;
        private readonly IStringLocalizer m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;
        private readonly IConfiguration m_Configuration;
        private readonly IPermissionChecker m_PermissionChecker;
        private readonly IPermissionRoleStore m_PermissionRoles;
        private readonly IDataStore m_DataStore;

        public UnturnedPlayerTake(CheckerLVL checkerLVL, IConfiguration configuration, IDataStore dataStore, IPermissionRoleStore permissionRoles, IPermissionChecker permissionChecker, IUnturnedUserDirectory unturnedUserDirectory, IStringLocalizer stringLocalizer, MyOpenModPlugin myPlugin, IServiceProvider serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_MyPlugin = myPlugin;
            m_PermissionChecker = permissionChecker;
            m_UnturnedUserDirectory = unturnedUserDirectory;
            m_Configuration = configuration;
            m_PermissionRoles = permissionRoles;
            m_DataStore = dataStore;
            m_checker = checkerLVL;
        }

        [EventListener(Priority = EventListenerPriority.Normal)]
        public async Task HandleEventAsync(object sender, UnturnedPlayerTakingItemEvent @event)
        {
            if (@event.ItemData.isDropped) return;
            if (m_Configuration.GetSection("experiencesystem:enable").Get<bool>())
            {
                int cost = 0;
                cost = m_Configuration.GetSection("experiencesystem:customexp:item").Get<int>();
                var data = await m_DataStore.LoadAsync<LevelSystem>("LevelSystemData");
                data.PlayersInfo.Find(x => x.player == @event.Player.SteamId.m_SteamID).experience += cost;
                m_DataStore.SaveAsync("LevelSystemData", data).RunSynchronously();
            }
            if (m_Configuration.GetSection("missionsystem:enable").Get<bool>())
            {
                m_checker.CheckMissionGenerate(@event.Player);
                var data = await m_DataStore.LoadAsync<LevelSystem>("LevelSystemData");
                int level = data.PlayersInfo.Find(x => x.player == @event.Player.SteamId.m_SteamID).level;
                var mission = data.Missions.Find(x => x.level == level);
                if (mission != null)
                {
                    if (mission.Needs.Exists(x => x.type == "finditem" && x.helpid == @event.ItemData.item.id))
                    {
                        int index = mission.Needs.FindIndex(x => x.type == "finditem");
                        data.PlayersInfo.Find(x => x.player == @event.Player.SteamId.m_SteamID).count[index]++;
                    }
                    if (mission.Needs.Exists(x => x.type == "items"))
                    {
                        int index = mission.Needs.FindIndex(x => x.type == "items");
                        data.PlayersInfo.Find(x => x.player == @event.Player.SteamId.m_SteamID).count[index]++;
                    }
                }
                m_DataStore.SaveAsync("LevelSystemData", data).RunSynchronously();
            }
            m_checker.CheckMissionWork(@event.Player);
        }
    }

    public class UnturnedPlayerDamage : IEventListener<UnturnedPlayerDamagedEvent>
    {
        private readonly MyOpenModPlugin m_MyPlugin;
        private readonly CheckerLVL m_checker;
        private readonly IStringLocalizer m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;
        private readonly IConfiguration m_Configuration;
        private readonly IPermissionChecker m_PermissionChecker;
        private readonly IPermissionRoleStore m_PermissionRoles;
        private readonly IDataStore m_DataStore;

        public UnturnedPlayerDamage(CheckerLVL checkerLVL, IConfiguration configuration, IDataStore dataStore, IPermissionRoleStore permissionRoles, IPermissionChecker permissionChecker, IUnturnedUserDirectory unturnedUserDirectory, IStringLocalizer stringLocalizer, MyOpenModPlugin myPlugin, IServiceProvider serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_MyPlugin = myPlugin;
            m_PermissionChecker = permissionChecker;
            m_UnturnedUserDirectory = unturnedUserDirectory;
            m_Configuration = configuration;
            m_PermissionRoles = permissionRoles;
            m_DataStore = dataStore;
            m_checker = checkerLVL;
        }

        [EventListener(Priority = EventListenerPriority.Normal)]
        public async Task HandleEventAsync(object sender, UnturnedPlayerDamagedEvent @event)
        {
            if (!@event.Player.Player.life.isDead) return;
            if (m_Configuration.GetSection("experiencesystem:enable").Get<bool>())
            {
                int cost = 0;
                if (@event.Limb == ELimb.SKULL) cost = m_Configuration.GetSection("experiencesystem:customexp:playerhead").Get<int>();
                else cost = m_Configuration.GetSection("experiencesystem:customexp:player").Get<int>();
                var data = await m_DataStore.LoadAsync<LevelSystem>("LevelSystemData");
                data.PlayersInfo.Find(x => x.player == @event.Killer.m_SteamID).experience += cost;
                m_DataStore.SaveAsync("LevelSystemData", data).RunSynchronously();
            }
            if (m_Configuration.GetSection("missionsystem:enable").Get<bool>())
            {
                m_checker.CheckMissionGenerate(@event.Player);
                var data = await m_DataStore.LoadAsync<LevelSystem>("LevelSystemData");
                int level = data.PlayersInfo.Find(x => x.player == @event.Killer.m_SteamID).level;
                var mission = data.Missions.Find(x => x.level == level);
                if (mission != null)
                {
                    if (mission.Needs.Exists(x => x.type == "killplayer"))
                    {
                        int index = mission.Needs.FindIndex(x => x.type == "killplayer");
                        data.PlayersInfo.Find(x => x.player == @event.Killer.m_SteamID).count[index]++;
                    }
                    if (mission.Needs.Exists(x => x.type == "killhead") && @event.Limb == ELimb.SKULL)
                    {
                        int index = mission.Needs.FindIndex(x => x.type == "killhead");
                        data.PlayersInfo.Find(x => x.player == @event.Killer.m_SteamID).count[index]++;
                    }
                }
                m_DataStore.SaveAsync("LevelSystemData", data).RunSynchronously();
            }
            m_checker.CheckMissionWork(@event.Player);
        }
    }

    public class UnturnedPlayerFood : IEventListener<UnturnedPlayerFoodUpdatedEvent>
    {
        private readonly MyOpenModPlugin m_MyPlugin;
        private readonly CheckerLVL m_checker;
        private readonly IStringLocalizer m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;
        private readonly IConfiguration m_Configuration;
        private readonly IPermissionChecker m_PermissionChecker;
        private readonly IPermissionRoleStore m_PermissionRoles;
        private readonly IDataStore m_DataStore;

        public UnturnedPlayerFood(CheckerLVL checkerLVL, IConfiguration configuration, IDataStore dataStore, IPermissionRoleStore permissionRoles, IPermissionChecker permissionChecker, IUnturnedUserDirectory unturnedUserDirectory, IStringLocalizer stringLocalizer, MyOpenModPlugin myPlugin, IServiceProvider serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_MyPlugin = myPlugin;
            m_PermissionChecker = permissionChecker;
            m_UnturnedUserDirectory = unturnedUserDirectory;
            m_Configuration = configuration;
            m_PermissionRoles = permissionRoles;
            m_DataStore = dataStore;
            m_checker = checkerLVL;
        }

        [EventListener(Priority = EventListenerPriority.Normal)]
        public async Task HandleEventAsync(object sender, UnturnedPlayerFoodUpdatedEvent @event)
        {
            if (@event.Food < 0) return;
            if (m_Configuration.GetSection("experiencesystem:enable").Get<bool>())
            {
                int cost = 0;
                cost = m_Configuration.GetSection("experiencesystem:customexp:food").Get<int>();
                var data = await m_DataStore.LoadAsync<LevelSystem>("LevelSystemData");
                data.PlayersInfo.Find(x => x.player == @event.Player.SteamId.m_SteamID).experience += cost;
                m_DataStore.SaveAsync("LevelSystemData", data).RunSynchronously();
            }
            if (m_Configuration.GetSection("missionsystem:enable").Get<bool>())
            {
                m_checker.CheckMissionGenerate(@event.Player);
                var data = await m_DataStore.LoadAsync<LevelSystem>("LevelSystemData");
                int level = data.PlayersInfo.Find(x => x.player == @event.Player.SteamId.m_SteamID).level;
                var mission = data.Missions.Find(x => x.level == level);
                if (mission != null)
                {
                    if (mission.Needs.Exists(x => x.type == "eat"))
                    {
                        int index = mission.Needs.FindIndex(x => x.type == "eat");
                        data.PlayersInfo.Find(x => x.player == @event.Player.SteamId.m_SteamID).count[index]++;
                    }
                }
                m_DataStore.SaveAsync("LevelSystemData", data).RunSynchronously();
            }
            m_checker.CheckMissionWork(@event.Player);
        }
    }

    public class UnturnedPlayerWater : IEventListener<UnturnedPlayerWaterUpdatedEvent>
    {
        private readonly MyOpenModPlugin m_MyPlugin;
        private readonly CheckerLVL m_checker;
        private readonly IStringLocalizer m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;
        private readonly IConfiguration m_Configuration;
        private readonly IPermissionChecker m_PermissionChecker;
        private readonly IPermissionRoleStore m_PermissionRoles;
        private readonly IDataStore m_DataStore;

        public UnturnedPlayerWater(CheckerLVL checkerLVL, IConfiguration configuration, IDataStore dataStore, IPermissionRoleStore permissionRoles, IPermissionChecker permissionChecker, IUnturnedUserDirectory unturnedUserDirectory, IStringLocalizer stringLocalizer, MyOpenModPlugin myPlugin, IServiceProvider serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_MyPlugin = myPlugin;
            m_PermissionChecker = permissionChecker;
            m_UnturnedUserDirectory = unturnedUserDirectory;
            m_Configuration = configuration;
            m_PermissionRoles = permissionRoles;
            m_DataStore = dataStore;
            m_checker = checkerLVL;
        }

        [EventListener(Priority = EventListenerPriority.Normal)]
        public async Task HandleEventAsync(object sender, UnturnedPlayerWaterUpdatedEvent @event)
        {
            if (@event.Water < 0) return;
            if (m_Configuration.GetSection("experiencesystem:enable").Get<bool>())
            {
                int cost = 0;
                cost = m_Configuration.GetSection("experiencesystem:customexp:water").Get<int>();
                var data = await m_DataStore.LoadAsync<LevelSystem>("LevelSystemData");
                data.PlayersInfo.Find(x => x.player == @event.Player.SteamId.m_SteamID).experience += cost;
                m_DataStore.SaveAsync("LevelSystemData", data).RunSynchronously();
            }
            if (m_Configuration.GetSection("missionsystem:enable").Get<bool>())
            {
                m_checker.CheckMissionGenerate(@event.Player);
                var data = await m_DataStore.LoadAsync<LevelSystem>("LevelSystemData");
                int level = data.PlayersInfo.Find(x => x.player == @event.Player.SteamId.m_SteamID).level;
                var mission = data.Missions.Find(x => x.level == level);
                if (mission != null)
                {
                    if (mission.Needs.Exists(x => x.type == "drink"))
                    {
                        int index = mission.Needs.FindIndex(x => x.type == "drink");
                        data.PlayersInfo.Find(x => x.player == @event.Player.SteamId.m_SteamID).count[index]++;
                    }
                }
                m_DataStore.SaveAsync("LevelSystemData", data).RunSynchronously();
            }
            m_checker.CheckMissionWork(@event.Player);
        }
    }


    /*[HarmonyPatch(typeof(PlayerQuests), "askDamage")]
    public class PlayerQuest_trackZombieKill_Patch
    {
        private readonly IConfiguration m_Configuration;
        private readonly IStringLocalizer m_StringLocalizer;
        private readonly IPermissionRegistry m_PermissionRegistry;
        private readonly IDataStore m_DataStore;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;
        private readonly ILogger<MyOpenModPlugin> m_Logger;

        public PlayerQuest_trackZombieKill_Patch(
            IConfiguration configuration,
            IDataStore dataStore,
            IStringLocalizer stringLocalizer,
            IPermissionRegistry permissionRegistry,
            IUnturnedUserDirectory unturnedUserDirectory,
            ILogger<MyOpenModPlugin> logger,
            IServiceProvider serviceProvider)
        {
            m_PermissionRegistry = permissionRegistry;
            m_Configuration = configuration;
            m_StringLocalizer = stringLocalizer;
            m_Logger = logger;
            m_UnturnedUserDirectory = unturnedUserDirectory;
            m_DataStore = dataStore;
        }

        [HarmonyPostfix]
        public bool _Postfix(bool trackKill)
        {
            if (trackKill)
            {
                for (int i = 0; i < Provider.clients.Count; i++)
                {
                    SteamPlayer steamPlayer = Provider.clients[i];
                    if (!(steamPlayer.player == null) && !(steamPlayer.player.movement == null) && !(steamPlayer.player.life == null) && !steamPlayer.player.life.isDead )
                    {
                        steamPlayer.player.skills.tellExperience(steamPlayer.playerID.steamID, steamPlayer.player.skills.experience + )
                    }
                }
            }
        }
    }*/
}
