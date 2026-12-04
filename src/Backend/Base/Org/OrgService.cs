using DocumentFormat.OpenXml.Spreadsheet;
using DocumentFormat.OpenXml.Wordprocessing;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Caching.Memory;
using Npgsql;
using Superpower.Model;
using GC = Backend.GlobalConstants;

/// <summary>
/// Organisation methods
/// Created: March 2025
/// [*Licence*]
/// Author: John Stewart
/// </summary>


namespace Backend.Base.Org
{
    public class OrgService: BaseService, OrgServiceI
    {
        private readonly OrgRepoI _orgRepo;
        private readonly LabelServiceI _labelService;
        private readonly IMemoryCache _memoryCache;

        public OrgService(IServiceProvider serviceProvider,
            OrgRepoI orgRepo,
            LabelServiceI labelService,
            IMemoryCache memoryCache) 
            : base(serviceProvider) 
        {
            _orgRepo = orgRepo;
            _labelService = labelService;
            _memoryCache = memoryCache;
        }

        public async Task<DefinitionDto> GetDefinition(SessionEnt session)
        {
            var validator = new OrgVal(session, this);
            return validator.GetDefinition();
        }

        //FIX_ME
        //Needs to have a matrix
        public async Task<List<OrgEnt>> GetOrgList()
        {
            return await _orgRepo.GetList(false);
        }

        public async Task<List<OrgEnt>> GetOrgList(SessionEnt session)
        {
            return await _orgRepo.GetList(session.IsService);
        }

        public OrgDto PopulateList(SessionEnt session, OrgEnt org)
        {
            OrgDto orgDto = new OrgDto()
            {
                Nr = org.Nr,
                Code = org.Code,
                Description = org.Description,
                IsActive = org.IsActive,
            };

            return orgDto;
        }

        public OrgDto PopulateDto(SessionEnt session, OrgEnt org)
        {
            var enc = org.Encoding;
            var langDtos = new List<OrgLangDto>();
            foreach (var lang in enc.Languages)
            {
                langDtos.Add(new OrgLangDto
                {
                    LangCode = lang.LangCode,
                    IsVisible = lang.IsVisible,
                    IsEditable = lang.IsEditable,
                    Audit_Code = lang.LangCode 
                               + AppendAuditCodeActive(lang.IsVisible)
                               + AppendAuditCodeActive(lang.IsEditable)
                });
            }

            var passwordRuleDto = new PasswordRuleDto();
            CopyProperties(enc.PasswordRule, passwordRuleDto);

            var loginAttemptRuleDto = new LoginAttemptRuleDto();
            CopyProperties(enc.LoginAttemptRule, loginAttemptRuleDto);

            var orgDto = new OrgDto() {
                Languages = langDtos,
                PasswordRule = passwordRuleDto,
                LoginAttemptRule = loginAttemptRuleDto
            };

            CopyProperties(org, orgDto);

            if (session is SessionEntHF)
            {
                var encHf = (OrgEncHF)enc;

                var trialRunConfigDto = new TrialRunConfigDtoHF();
                CopyProperties(encHf.TrialConfig, trialRunConfigDto);
                orgDto.TrialRunConfig = trialRunConfigDto;
            }

            return orgDto;
        }

        public async Task<List<ValidationDto>> ValidateOrg(SessionEnt session, List<OrgDto> update)
        {
            var validator = new OrgVal(session, this);
            var vals = new List<ValidationDto>();

            foreach (var dto in update)
            {
                if (dto.IsDelete) continue;

                var ent = await GetOrg(dto.Nr);
                OrgDto? currentDto = PopulateDto(session, ent);

                var val = await validator.Validate(dto, currentDto);
                if (val != null)
                    vals.Add(val);
            }

            return vals;
        }


        public async Task<OrgEnt> GetOrg(int nr)
        {
            var org = _memoryCache.Get<OrgEnt>(GC.CacheKeyOrgPrefix + nr);
            if (org != null) return org;

            try
            {
                await Sql.Run(
                    "SELECT * FROM base.org "
                    + "WHERE nr = @nr ",
                    r => {
                        org = OrgLoad.Load(r);
                        _memoryCache.Set(GC.CacheKeyOrgPrefix + org.Nr, org);
                    },
                    new NpgsqlParameter("@nr", nr)
                );
                                
                return org;
            }
            catch 
            {
                return null;
            }
        }

        public async Task<OrgEnt?> GetOrgOrCreate(SessionEnt session, OrgDto dto)
        {
            //No action required
            if (dto.IsNew() && dto.IsDelete)
                return null;

            if (dto.IsNew() && session.IsService)
                return new OrgEnt();
            else if (dto.IsNew())
                return null; //Not allowed

            return await _orgRepo.GetByNr(dto.Nr);
        }


        public async Task<OrgEnt?> UpdateOrg(SessionEnt session, OrgDto orgDto)
        {
            return await _orgRepo.Update(session, orgDto);
        }

        

        public async Task<string> GetPasswordRules(string langCode, int orgNr)
        {
            var org = await GetOrg(orgNr);
            var val = org.Encoding.PasswordRule;
            var labels = await _labelService.GetLangCodeDic(langCode, org.LangCodeVariant);

            var rules = "";
            if (val.MinLength > 0) rules += "<br>" + GetLabel("LenMin", labels) + "=" + val.MinLength;
            if (val.MaxLength > 0) rules += "<br>" + GetLabel("LenMax", labels) + "=" + val.MaxLength;
            if (val.IsMixedCase) rules += "<br>" + GetLabel("PWmc", labels);
            if (val.IsNumber) rules += "<br>" + GetLabel("PWNum", labels);
            if (val.IsNonLetter) rules += "<br>" + GetLabel("PWSp", labels);

            if (!string.IsNullOrEmpty(rules))
                rules = rules.Substring("<br>".Length);

            return rules;
        }


        public (bool valid, string message) ValidatePassword(string pw, OrgEnt org, Dictionary<string, string>? labels)
        {
            var m = new BaseLabelValidation(labels)
             .Initialize("PW", ": ")
             .SetLabelsLowerCase();

            var val = org.Encoding.PasswordRule;

            if (string.IsNullOrEmpty(pw))
            {
                m.Add("Val0");
                return (false, m.GetMessage());
            }

            if (val.MinLength > 0 && pw.Length < val.MinLength)
                m.Add(GetLabel("LenMin", labels) + "=" + val.MinLength);
            
            if (val.MaxLength > 0 && pw.Length > val.MaxLength)
                m.Add(GetLabel("LenMax", labels) + "=" + val.MaxLength);
            
            if (val.IsMixedCase && (!pw.Any(char.IsUpper) || !pw.Any(char.IsLower)))
                m.Add("PWmc");
            
            if (val.IsNumber && !pw.Any(char.IsDigit))
                m.Add("PWNum");

            if (val.IsNonLetter && !pw.Replace(" ", "").Any(c => !char.IsLetterOrDigit(c)))
                m.Add("PWSp");

            return (m.IsValid(), m.GetMessage());
        }


    }
}
