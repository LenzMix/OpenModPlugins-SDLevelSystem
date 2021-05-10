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
    [Command("setlevel")]
    [CommandDescription("Set level of player")]
    [CommandSyntax("<count of level> <player>")]
    public class CommandSetLevel : Command
    {
        private readonly MyOpenModPlugin m_MyPlugin;
        private readonly CheckerLVL m_checker;
        private readonly IStringLocalizer m_StringLocalizer;
        private readonly IUnturnedUserDirectory m_UnturnedUserDirectory;
        private readonly IUserManager m_userManager;
        private readonly IDataStore m_DataStore;
        private readonly IConfiguration m_Configuration;

        public CommandSetLevel(
            IDataStore dataStore,
            IStringLocalizer stringLocalizer,
            CheckerLVL checker,
            MyOpenModPlugin myPlugin,
            IUnturnedUserDirectory unturnedUserDirectory,
            IConfiguration configuration,
            IServiceProvider serviceProvider) : base(serviceProvider)
        {
            m_StringLocalizer = stringLocalizer;
            m_UnturnedUserDirectory = unturnedUserDirectory;
            m_MyPlugin = myPlugin;
            m_DataStore = dataStore;
            m_checker = checker;
            m_Configuration = configuration;
        }

        protected override async Task OnExecuteAsync()
        {
            if (await CheckPermissionAsync("setlevel") != PermissionGrantResult.Grant)
            {
                throw new NotEnoughPermissionException((OpenMod.API.Commands.ICommandContext)this, "setlevel");
            }
            var amount = Context.Parameters.Count;
            if (Context.Parameters.Count == 0)
            {
                throw new UserFriendlyException(m_StringLocalizer["command:noset"]);
            }
            else if (Context.Parameters.Count == 1)
            {
                var data = await m_DataStore.LoadAsync<LevelSystem>("LevelSystemData");
                var newlevel = await Context.Parameters.GetAsync<int>(0);
                if (newlevel < 1) throw new UserFriendlyException(m_StringLocalizer["command:lowlevel"]);
                PlayerInfo playerinfo = data.PlayersInfo.Find(x => x.player == ((UnturnedUser)Context.Actor).SteamId.m_SteamID);
                if (newlevel > m_Configuration.GetSection("levelmax").Get<int>()) throw new UserFriendlyException(m_StringLocalizer["command:maxlevel", new { MaxLevel = m_Configuration.GetSection("levelmax").Get<int>() }]);
                m_checker.LevelSet(((UnturnedUser)Context.Actor).Player,newlevel);
                await ((IPlayerUser)Context.Actor).PrintMessageAsync(m_StringLocalizer["command:setlevel", new { Level = playerinfo.level }]);
            }
            else
            {
                var data = await m_DataStore.LoadAsync<LevelSystem>("LevelSystemData");
                if (await CheckPermissionAsync("setlevel.other") != PermissionGrantResult.Grant) throw new UserFriendlyException(m_StringLocalizer["command:setlevelother"]);
                UnturnedUser player = m_UnturnedUserDirectory.FindUser(await Context.Parameters.GetAsync<string>(1), UserSearchMode.FindByNameOrId);
                var newlevel = await Context.Parameters.GetAsync<int>(0);
                if (newlevel < 1) throw new UserFriendlyException(m_StringLocalizer["command:lowlevel"]);
                if (player == null) throw new UserFriendlyException(m_StringLocalizer["command:noplayer"]);
                PlayerInfo playerinfo = data.PlayersInfo.Find(x => x.player == player.SteamId.m_SteamID);
                if (playerinfo.level + newlevel > m_Configuration.GetSection("levelmax").Get<int>()) throw new UserFriendlyException(m_StringLocalizer["command:maxlevelother", new { MaxLevel = m_Configuration.GetSection("levelmax").Get<int>() }]);
                m_checker.LevelSet(player.Player, newlevel);
                await ((IPlayerUser)Context.Actor).PrintMessageAsync(m_StringLocalizer["command:setlevel2", new { Player = player.DisplayName, Level = playerinfo.level }]);
                await ((IPlayerUser)player).PrintMessageAsync(m_StringLocalizer["command:setlevel", new { Level = playerinfo.level }]);
            }
        }
    }
}
