using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Caching.Memory;
using GC = Backend.App.HF.GlobalConstantsHF;

namespace Backend.App.HF.Trial
{
    /// <summary>
    /// Manage loading and processing trials
    /// </summary>
    /// <author>John Stewart</author>
    /// <created>Nov 2026</created>
    /// <license>**Licence**</license>
    public class TrialService: BaseService, TrialServiceI
    {
        private readonly TrialRepoI _trialRepo;
        private readonly IMemoryCache _memoryCache;
        private readonly IHubContext<TrialHub> _hub;
        private readonly IServiceScopeFactory _scopeFactory;

        public TrialService(IServiceProvider serviceProvider,
            IMemoryCache memoryCache,
            TrialRepoI trialRepo,
            IHubContext<TrialHub> hub,
            IServiceScopeFactory scopeFactory) 
            : base(serviceProvider) 
        { 
            _trialRepo = trialRepo;
            _hub = hub;
            _memoryCache = memoryCache;
            _scopeFactory = scopeFactory;
        }

        /// <summary>
        /// Return a list of trials
        /// </summary>
        /// <param name="session"></param>
        /// <param name="search"></param>
        /// <returns></returns>
        public async Task<List<TrialEnt>> GetTrialList(SessionEntHF session, TrialSearch search)
        {
            return await _trialRepo.GetList(session, search);
        }

        /// <summary>
        /// Populate the dto's for a list of trials
        /// </summary>
        /// <param name="session"></param>
        /// <param name="entities"></param>
        /// <returns></returns>
        public List<TrialDto> Populate(SessionEntHF session, List<TrialEnt> entities)
        {
            var list = new List<TrialDto>();
            foreach (var entity in entities)
                list.Add(Populate(session, entity));

            return list;
        }


        /// <summary>
        /// Return the specific info for the passed in id
        /// </summary>
        /// <param name="trialId"></param>
        /// <returns></returns>
        public async Task<TrialEnt> GetTrialById(long trialId)
        {
            return await _trialRepo.GetById(trialId);
        }

        /// <summary>
        /// Populate a dto for a info
        /// </summary>
        /// <param name="session"></param>
        /// <param name="entity"></param>
        /// <returns></returns>
        public TrialDto Populate(SessionEntHF session, TrialEnt entity)
        {
            var trialRunConfigDto = null as TrialRunConfigDto;
            try
            {
                var trialRunConfig = ((TrialEnc)entity.Encoding).TrialRunConfig;

                trialRunConfigDto = new TrialRunConfigDto
                {
                    MaxTrials = trialRunConfig.MaxTrials,
                    TrialFrequencyMS = trialRunConfig.TrialFrequencyMS
                };
            }
            catch { }

            return new TrialDto
            {
                Id = entity.Id,
                TrialGroupId = entity.TrialGroupId,
                Status = entity.Status,
                StatusDescription = GetStatusDescription(session, entity.Status),
                Trials = entity.Trials,
                Started = entity.Started,
                Finished = entity.Finished,
                Randomness = 0.5,
                Code = entity.Code,
                Description = entity.Description,
                IsActive = entity.IsActive,
                Version = entity.Version,
                Updated = entity.Updated,
                trialRunConfigDto = trialRunConfigDto
            };
        }

        private string GetStatusDescription(SessionEntHF session, int status)
        {
            return status switch
            {
                0 => session.GetLabel("TrialSt" + status, "Pending"),
                1 => session.GetLabel("TrialSt" + status, "Running"),
                2 => session.GetLabel("TrialSt" + status, "Completed"),
                3 => session.GetLabel("TrialSt" + status, "Failed"),
                _ => session.GetLabel("TrialSt" + status, "Unknown")
            };
        }

        /// <summary>
        /// Get info configurations for the client
        /// </summary>
        /// <param name="session"></param>
        /// <returns></returns>
        public async Task<TrialConfigDto> GetConfiguration(SessionEntHF session)
        {
            var config = new TrialConfigDto();
            config.TrialProgressHubUrl = AppSettings.Urls.Api + GC.TrialProgressHub;
            config.TrialProgressChanged = GC.TrialProgressChanged;
            return config;
        }


        /// <summary>
        /// Get info field definitions
        /// </summary>
        /// <param name="session"></param>
        /// <returns></returns>
        public async Task<DefinitionDto> GetDefinition(SessionEntHF session)
        {
            var validator = new TrialVal(session, _trialRepo);
            return validator.GetDefinition();
        }

        /// <summary>
        /// Validate a list of info dtos
        /// </summary>
        /// <param name="session"></param>
        /// <param name="dtos"></param>
        /// <param name="status"></param>
        /// <returns></returns>
        public async Task<List<ValidationDto>> ValidateTrials(SessionEntHF session, List<TrialDto> update, int? status)
        {
            var validator = new TrialVal(session, _trialRepo);
            var vals = new List<ValidationDto>();

            foreach (var dto in update)
            {
                if (dto.IsDelete) continue;

                if (status.HasValue)
                {
                    var count = await _trialRepo.GetCount(session, dto.TrialGroupId, status);
                    if (count > 0)
                    {
                        vals.Add(new ValidationDto
                        {
                            Id = dto.Id,
                            Messages = new List<ValidationMessageDto> {new ValidationMessageDto{
                                IsError = true,
                                Message = session.GetLabel("TrialEr3", "Only one trial can be running at a time")
                            }}
                        });
                        continue;
                    }
                }

                dto.OrgNr = session.OrgNr;

                var val = await validator.Validate(dto);
                if (val != null)
                    vals.Add(val);
            }
            return vals;
        }

        /// <summary>
        /// Return the specific info for the passed in dto, or create a new one if it doesn't exist
        /// </summary>
        /// <param name="session"></param>
        /// <param name="dto"></param>
        /// <returns></returns>
        public async Task<TrialEnt?> GetTrialOrCreate(SessionEntHF session, TrialDto dto)
        {
            //No action required
            if (dto.IsNew() && dto.IsDelete)
                return null;

            if (dto.IsNew())
                return new TrialEnt { 
                    OrgNr = session.OrgNr,
                    Code = dto.Code,
                    Description = dto.Description,
                    IsActive = dto.IsActive,
                };


            return await _trialRepo.GetById(dto.Id);
        }

        /// <summary>
        /// Update, create and delete a Trial
        /// </summary>
        /// <param name="session"></param>
        /// <param name="trial"></param>
        /// <param name="dto"></param>
        /// <returns></returns>
        public async Task<TrialEnt> UpdateTrial(SessionEntHF session, TrialEnt trial, TrialDto dto)
        {
            return await _trialRepo.Update(session, trial, dto);
        }

        /// <summary>
        /// Get a new Trial entity with default values
        /// Note it is not saved to the database yet, it is just a template for creating a new Trial dto
        /// </summary>
        /// <param name="session"></param>
        /// <param name="trialGroupId"></param>
        /// <returns></returns>
        public async Task<TrialDto?> NewTrial(SessionEntHF session, long trialGroupId)
        {

            var count = await _trialRepo.GetCount(session, trialGroupId, null);
            var code = session.GetLabel("Trial", "Trial") + " " + ++count;
            var org = session.Org as OrgEntHF;
            var enc = org.Encoding;
            var encHf = (OrgEncHF)enc;
            var trialConfig = encHf.TrialConfig;

            var trialRunConfig = new TrialRunConfig
            {
                MaxTrials = trialConfig.MaxTrials,
                TrialFrequencyMS = trialConfig.TrialFrequencyMS
            };
            var encode = new TrialEnc
            {
                TrialRunConfig = trialRunConfig
            };

            var ent = new TrialEnt()
            {
                Id = GetTempId(),
                TrialGroupId = trialGroupId,
                Status = (int)GC.TrialStatus.Pending,
                OrgNr = session.Org.Nr,
                Code = code,
                Description = "",
                IsActive = true,
                Version = GC.NewRecordVersion,
                Encoding = encode
            };

            return Populate(session, ent);
        }

        public async Task<TrialEnt> StartTrial(SessionEntHF session, TrialDto dto)
        {

            var configDto = dto.trialRunConfigDto;

            var trialRunConfig = new TrialRunConfig
            {
                MaxTrials = configDto.MaxTrials,
                TrialFrequencyMS = configDto.TrialFrequencyMS
            };
            var encode = new TrialEnc
            {
                TrialRunConfig = trialRunConfig
            };

            var trial = new TrialEnt() {
                Id = GetTempId(),
                TrialGroupId = dto.TrialGroupId,
                OrgNr = session.Org.Nr,
                Code = dto.Code,
                Description = dto.Description,
                IsActive = true,
                Status = (int)GC.TrialStatus.Running,
                Started = DateTime.UtcNow,
                Trials = 0,
                Encoding = encode
            };

            trial = await _trialRepo.Update(session, trial);
            dto.Id = trial.Id;

            await _trialRepo.UpdateStatus(session, trial.Id, trial.Status);
            dto.Status = trial.Status;
            dto.StatusDescription = GetStatusDescription(session, trial.Status);

            _ = Task.Run(() => RunTrial(session, trial, dto, _memoryCache));

            _memoryCache.Set(Key(trial.Id), trial);
            return trial;
        }

        public async Task<bool> CancelTrial(SessionEntHF session, TrialDto dto)
        {
            var trial = _memoryCache.Get<TrialEnt>(Key(dto.Id));

            if (trial == null)
                return false;

            trial.Status = (int)GC.TrialStatus.Completed;
            return true;
        }

        private async Task RunTrial(SessionEntHF session, TrialEnt trial, TrialDto dto, IMemoryCache memoryCache)
        {
            var config = ((TrialEnc)trial.Encoding).TrialRunConfig;
            var hubGroup = trial.TrialGroupId.ToString();

            for (int i = 0; i <= config.MaxTrials; i++)
            {
                if (trial.Status != (int)GC.TrialStatus.Running)
                    break;

                trial.Trials = i;
                dto.Trials = i;

                await _hub.Clients.Group(hubGroup)
                    .SendAsync(GC.TrialProgressChanged, dto);

                await Task.Delay(config.TrialFrequencyMS);
            }
                        
            using var scope = _scopeFactory.CreateScope();
            var trialRepo = scope.ServiceProvider.GetRequiredService<TrialRepoI>();
            var trialX = await trialRepo.GetById(trial.Id);
            trialX.Status = (int)GC.TrialStatus.Completed;
            trialX.Finished = DateTime.UtcNow;
            trialX.Trials = trial.Trials;

            await trialRepo.Update(session, trialX);
            memoryCache.Remove(Key(trialX.Id));

            dto.Status = trialX.Status;
            dto.StatusDescription = GetStatusDescription(session, trialX.Status);
            await _hub.Clients.Group(hubGroup)
                    .SendAsync(GC.TrialProgressChanged, dto);
        }


        private string Key(long id)
        {
            return GC.CacheKeyTrialPrefix + id;
        }

    }
}
