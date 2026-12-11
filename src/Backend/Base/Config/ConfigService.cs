using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.IdentityModel.Tokens;
using GC = Backend.GlobalConstants;

/// <summary>
/// Organisational and User configurations
/// Controls processing and client displays
/// Created: 
/// [*Licence*]
/// Author: John Stewart
/// </summary>

namespace Backend.Base.Config
{
    public class ConfigService : BaseService, ConfigServiceI
    {
        private readonly UserCacheServiceI _userCacheService;
        private readonly IMemoryCache _memoryCache;

        public ConfigService(IServiceProvider serviceProvider,
            IMemoryCache memoryCache,
            UserCacheServiceI cacheService) 
            : base(serviceProvider)
        {
            _memoryCache = memoryCache;
            _userCacheService = cacheService;
        }

        public async Task<DefinitionDto> GetDefinition(SessionEnt session)
        {
            var validator = new ConfigVal(session, this);
            return validator.GetDefinition();
        }

        /// <summary>
        /// Created at Login Time
        /// </summary>
        /// <param name="userAccount"></param>
        /// <param name="org"></param>
        /// <param name="requestedLangCode"></param>
        /// <returns></returns>
        public ConfigUser CreateUserConfig(LoginAccountEnt userAccount, OrgEnt org, string? requestedLangCode)
        {
            var orgConfig = _memoryCache.Get<ConfigOrg>(GC.CacheKeyOrgConfigPrefix + org.Nr);

            var userLangCode = ValidateLanguageCode.Validate(userAccount, orgConfig, requestedLangCode);

            var userConfig = new ConfigUser()
            {
                orgNr = org.Nr,
                LangCodeCurrent = userLangCode,
                Languages = CreateClientLanguages(userAccount, orgConfig, userLangCode),
            };

            return userConfig;
        }
               

        /// <summary>
        /// Get list of language codes the client is able to view and edit
        /// </summary>
        /// <param name="userAccount"></param>
        /// <param name="orgConfig"></param>
        /// <param name="userLangCode"></param>
        /// <returns></returns>
        private List<ConfigLanguage> CreateClientLanguages(LoginAccountEnt userAccount, ConfigOrg orgConfig, string userLangCode)
        {
            var langList = new List<ConfigLanguage>();

            //if (!userAccount.IsAdmin) return langList;
            //if (!userAccount.IsService() && !orgConfig.IsLangCodeEditable) return langList;

            foreach (var cl in orgConfig.Languages)
            {
                if (!cl.IsVisible) continue;

                var up = userAccount.IsService() || userAccount.IsAdmin;
                //if (!up && cl.LangCode.Equals(userLangCode)) up = cl.IsEditable;

                langList.Add(new ConfigLanguage
                {
                    LangCode = cl.LangCode,
                    Description = cl.Description,
                    Flag = cl.Flag,
                    IsVisible = true, //userAccount.IsService() || cl.IsVisible,
                    IsEditable = up && cl.IsEditable
                });
            }

            //Sort list
            langList = langList.OrderByDescending(x => x.LangCode).ToList();
            var dl = langList.Find(x => x.LangCode == userLangCode);
            
            var langListX = new List<ConfigLanguage>();
            if (dl != null) 
                langListX.Add(dl);

            foreach (var l in langList)
                if (l.LangCode != userLangCode)
                    langListX.Add(l);

            return langListX;
        }

        public async Task<ConfigDto> PopulateDto(SessionEnt session)
        {
            var org = session.Org;
            var orgConfig = _memoryCache.Get<ConfigOrg>(GC.CacheKeyOrgConfigPrefix + org.Nr);

            //Is there a cached version of the config for this user?
            var configDto = await _userCacheService.GetCache<ConfigDto>(session, GetUserCacheKey(org.Nr));

            //Service defaults
            var forceConsoleDebug = configDto == null && session.IsService;

            configDto ??= ConfigDto.CreateEmpty();

            if (forceConsoleDebug)
                configDto.User.IsDebugConsole = true;

            var langCodeCurrent = session.LangCodeCurrent;
            if (!string.IsNullOrEmpty(configDto.Label.LangCode))
                langCodeCurrent = configDto.Label.LangCode;
            langCodeCurrent = ValidateLanguageCode.Validate(session, orgConfig, langCodeCurrent);

            var langs = new List<LanguageConfigDto>();
            foreach (var lang in session.Languages)
            {
                langs.Add(new LanguageConfigDto
                {
                    LangCode = lang.LangCode,
                    Description = lang.Description,
                    Flag = lang.Flag,
                    IsUpdateable = lang.IsEditable,
                });
            }

            configDto.UniqueUserId = session.UserAccountId + 987123564;
            configDto.UniqueSessionId = UniqueSessionId.GetId();

            configDto.Org.Nr = session.Org.Nr;
            configDto.Org.Code = session.Org.Code;
            configDto.Org.Description = session.Org.Description;
            configDto.Org.Icon = session.Org.Icon;

            configDto.User.Username = session.Username;
            configDto.User.IsService = session.IsService;
            configDto.User.IsAdmin = session.IsAdmin;
                
            configDto.Languages = langs.ToArray();

            configDto.Label.LangCode = langCodeCurrent;
            configDto.Label.Variant = org.LangCodeVariant;
            configDto.Label.ShowTooltip = true;
            configDto.Label.IsAdmin = session.IsAdmin && configDto.Label.IsAdmin;
            configDto.Label.HighlightNoKey = configDto.Label.HighlightNoKey;
            
            return configDto;
        }

        public string GetUserCacheKey(int orgNr) => "UserConfig_" + orgNr;
        

    }
}
