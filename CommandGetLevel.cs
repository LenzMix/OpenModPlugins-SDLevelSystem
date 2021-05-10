using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using OpenMod.API.Commands;
using OpenMod.API.Permissions;
using OpenMod.API.Persistence;
using OpenMod.API.Users;
using OpenMod.Core.Commands;
using OpenMod.Extensions.Games.Abstractions.Players;
using OpenMod.Unturned.Users;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MyOpenModPlugin
{
    [Command("getlevel")]
    [CommandDescription("Check level of player")]
    [CommandSyntax("<player>")]
    public class CommandGetLevel : Command
    {
        private readonly MyOpenModPlugin m_MyPlugin;
        private readonly IStringLocalizer m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;
        private readonly IUserManager m_userManager;
        private readonly IDataStore m_DataStore;
        private readonly IConfiguration m_Configuration;

        public CommandGetLevel(
            IDataStore dataStore,
            IStringLocalizer stringLocalizer,
            MyOpenModPlugin myPlugin,
            IUnturnedUserDirectory unturnedUserDirectory,
            IConfiguration configuration,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_UnturnedUserDirectory = unturnedUserDirectory;
            m_MyPlugin = myPlugin;
            m_DataStore = dataStore;
            m_Configuration = configuration;
        }

        protected override async Task OnExecuteAsync()
        {
            if (await CheckPermissionAsync("getlevel") != PermissionGrantResult.Grant)
            {
                throw new NotEnoughPermissionException((OpenMod.API.Commands.ICommandContext)this, "getlevel");
            }
            var amount = Context.Parameters.Count;
            if (Context.Parameters.Count > 0)
            {
                if (await CheckPermissionAsync("getlevel.other") != PermissionGrantResult.Grant) throw new UserFriendlyException(m_StringLocalizer["command:getlevelother"]);
                UnturnedUser player = m_UnturnedUserDirectory.FindUser(await Context.Parameters.GetAsync<string>(0), UserSearchMode.FindByNameOrId);
                if (player == null) throw new UserFriendlyException(m_StringLocalizer["command:noplayer"]);
                var data = await m_DataStore.LoadAsync<LevelSystem>("LevelSystemData");
                PlayerInfo playerinfo = data.PlayersInfo.Find(x => x.player == player.Player.SteamId.m_SteamID);
                await ((IPlayerUser)player).PrintMessageAsync(m_StringLocalizer["command:infoother1", new { Player = player.DisplayName, Level = playerinfo.level }]);
                if (m_Configuration.GetSection("missionsystem:enable").Get<bool>())
                {
                    var missions = data.Missions.Find(x => x.level == playerinfo.level);
                    if (missions != null)
                    {
                        int counter = 0;
                        foreach (bool i in playerinfo.missions) if (i == true) counter++;
                        await ((IPlayerUser)Context.Actor).PrintMessageAsync(m_StringLocalizer["command:infoother2", new { CurMission = counter, MaxMission = missions.Needs.Count }]);
                    }
                }
                if (m_Configuration.GetSection("experiencesystem:enable").Get<bool>())
                {
                    if (m_Configuration.GetSection("experiencesystem:customexplevel").Get<bool>())
                    {
                        var explevel = data.CustomExp.Find(x => x.level == playerinfo.level);
                        if (explevel != null)
                        {
                            await ((IPlayerUser)Context.Actor).PrintMessageAsync(m_StringLocalizer["command:infoother3", new { CurExp = playerinfo.experience, MaxExp = explevel.exp }]);
                        }
                    }
                    else
                    {
                        int maxexp = m_Configuration.GetSection("experiencesystem:expmultiple").Get<int>() * playerinfo.level;
                        await ((IPlayerUser)Context.Actor).PrintMessageAsync(m_StringLocalizer["command:infoother3", new { CurExp = playerinfo.experience, MaxExp = maxexp }]);
                    }
                }
                await m_DataStore.SaveAsync("LevelSystemData", data);
            }
            else
            {
                UnturnedUser player = (UnturnedUser)Context.Actor;
                var data = await m_DataStore.LoadAsync<LevelSystem>("LevelSystemData");
                PlayerInfo playerinfo = data.PlayersInfo.Find(x => x.player == player.Player.SteamId.m_SteamID);
                await ((IPlayerUser)player).PrintMessageAsync(m_StringLocalizer["command:infoother1", new { Player = player.DisplayName, Level = playerinfo.level }]);
                if (m_Configuration.GetSection("missionsystem:enable").Get<bool>())
                {
                    var missions = data.Missions.Find(x => x.level == playerinfo.level);
                    if (missions != null)
                    {
                        int counter = 0;
                        foreach (bool i in playerinfo.missions) if (i == true) counter++;
                        await ((IPlayerUser)player).PrintMessageAsync(m_StringLocalizer["command:infoother2", new { CurMission = counter, MaxMission = missions.Needs.Count }]);
                    }
                }
                if (m_Configuration.GetSection("experiencesystem:enable").Get<bool>())
                {
                    if (m_Configuration.GetSection("experiencesystem:customexplevel").Get<bool>())
                    {
                        var explevel = data.CustomExp.Find(x => x.level == playerinfo.level);
                        if (explevel != null)
                        {
                            await ((IPlayerUser)player).PrintMessageAsync(m_StringLocalizer["command:infoother3", new { CurExp = playerinfo.experience, MaxExp = explevel.exp }]);
                        }
                    }
                    else
                    {
                        int maxexp = m_Configuration.GetSection("experiencesystem:expmultiple").Get<int>() * playerinfo.level;
                        await ((IPlayerUser)player).PrintMessageAsync(m_StringLocalizer["command:infoother3", new { CurExp = playerinfo.experience, MaxExp = maxexp }]);
                    }
                }
                await m_DataStore.SaveAsync("LevelSystemData", data);
            }
        }
    }
}
