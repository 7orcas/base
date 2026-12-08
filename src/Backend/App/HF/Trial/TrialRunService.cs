using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Caching.Memory;
using GC = Backend.App.HF.GlobalConstantsHF;

namespace Backend.App.HF.Trial
{
    /// <summary>
    /// Running trials
    /// </summary>
    /// <author>John Stewart</author>
    /// <created>Nov 2026</created>
    /// <license>**Licence**</license>
    public class TrialRunService : BaseService, TrialRunServiceI
    {

        private readonly TrialRepoI _trialRepo;
        private readonly IMemoryCache _memoryCache;
        private readonly IHubContext<TrialHub> _hub;
        private readonly IServiceScopeFactory _scopeFactory;

        public TrialRunService(IServiceProvider serviceProvider,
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

        public async Task RunTrial(SessionEntHF session, TrialEnt trial, TrialDto dto)
        {
            var config = ((TrialEnc)trial.Encoding).TrialRunConfig;
            var hubGroup = trial.TrialGroupId.ToString();
            BitStatisticsService _stats = new();

            for (int i = 0; i <= config.MaxTrials; i++)
            {
                if (trial.Status != (int)GC.TrialStatus.Running)
                    break;

                for (int j = 0; j <= 100; j++)
                    _stats.RecordBit(Random.Shared.Next(2));

                _stats.CloseCurrentBucket();
                trial.TrialCount = i;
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
            trialX.TrialCount = trial.TrialCount;
            trialX.Trials = _stats.GetHistory();

            await trialRepo.Update(session, trialX);

            _memoryCache.Remove(TrialUtil.CacheKey(trialX.Id));

            dto.Status = trialX.Status;
            dto.StatusDescription = TrialUtil.GetStatusDescription(session, trialX.Status);
            await _hub.Clients.Group(hubGroup)
                    .SendAsync(GC.TrialProgressChanged, dto);
        }

    }

    public class BitStatisticsService
    {
        private readonly object _lock = new();

        private TrialData _currentBucket = new()
        {
            Updated = DateTimeOffset.UtcNow
        };

        private readonly List<TrialData> _history = new();

        public void RecordBit(int bit)
        {
            lock (_lock)
            {
                if (bit == 1)
                    _currentBucket.Ones++;
                else
                    _currentBucket.Zeros++;
            }
        }

        public void CloseCurrentBucket()
        {
            lock (_lock)
            {
                _history.Add(_currentBucket);

                _currentBucket = new TrialData
                {
                    Updated = DateTimeOffset.UtcNow
                };
            }
        }

        public List<TrialData> GetHistory()
        {
            lock (_lock)
            {
                return _history.ToList();
            }
        }
    }
}
