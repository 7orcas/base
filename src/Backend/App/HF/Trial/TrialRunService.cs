using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Caching.Memory;
using System.Runtime.Intrinsics.Arm;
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

        public async Task<bool> IsTrialRunning(SessionEntHF session, long trialId)
        {
            var trial = _memoryCache.Get<TrialEnt>(TrialUtil.CacheKey(trialId));

            if (trial == null)
                return false;

            return trial.Status == (int)GC.TrialStatus.Running;
        }

        public async Task RunTrial(SessionEntHF session, TrialEnt trial, TrialDto dto)
        {
            var config = ((TrialEnc)trial.Encoding).TrialRunConfig;
            var hubGroup = trial.TrialGroupId.ToString();

            int i = 0;
            DateTime startTime = DateTime.Now;
            var noEnd = config.MaxTrials == 0 && config.MaxMinutes == 0;

            object _lock = new();
            while(true)
            {
                i++;

                if (config.MaxTrials > 0 && config.MaxTrials < i)
                    break;

                if (config.MaxMinutes > 0 && (DateTime.Now - startTime).TotalMinutes >= config.MaxMinutes)
                    break;

                if (trial.Status != (int)GC.TrialStatus.Running)
                    break;

                var dataPoint = new TrialData
                {
                    TrialId = trial.Id,
                    Timestamp = DateTimeOffset.UtcNow,
                    Results = "",
                    Ones = 0,
                    Zeros = 0
                };
                trial.Trials.Add(dataPoint);

                for (int j = 0; j <= config.NumberFlipsPerTrial; j++)
                {
                    lock (_lock)
                    {
                        var t = Random.Shared.Next(2);
                        
                        if (!noEnd)
                            dataPoint.Results += t.ToString();
                        
                        if (t == 1)
                            dataPoint.Ones++;
                        else
                            dataPoint.Zeros++;
                    }
                }

                trial.TrialCount = i;
                dto.TrialCount = i;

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
            trialX.Trials = trial.Trials;
            CalculateStatistics(trialX);

            await trialRepo.Update(session, trialX);

            _memoryCache.Remove(TrialUtil.CacheKey(trialX.Id));

            dto.Status = trialX.Status;
            dto.StatusDescription = TrialUtil.GetStatusDescription(session, trialX.Status);
            await _hub.Clients.Group(hubGroup)
                    .SendAsync(GC.TrialProgressChanged, dto);
        }

        private void CalculateStatistics(TrialEnt trial)
        {
            var totalOnes = 0;
            var totalZeros = 0;

            foreach(var dp in trial.Trials)
            {
                totalOnes += dp.Ones;
                totalZeros += dp.Zeros;
                dp.PercentageOfOnes = CalculatePercentageOfOnes(dp.Ones, dp.Zeros);
                dp.ZScore = CalculateZScore(dp.Ones, dp.Zeros);
            }

            trial.PercentageOfOnes = CalculatePercentageOfOnes(totalOnes, totalZeros);
            trial.ZScore = CalculateZScore(totalOnes, totalZeros);
        }

        private double CalculatePercentageOfOnes(int ones, int zeros)
        {
            int n = ones + zeros;
            if (n == 0)
                return 0;

            return n > 0 ? ((double)ones / n) * 100: 0;
        }

        private double CalculateZScore(int ones, int zeros)
        {
            int n = ones + zeros;
            if (n == 0)
                return 0;

            double percentage = (double)ones / n;
            double standardError = 0.5 / Math.Sqrt(n);
            return (percentage - 0.5) / standardError;
        }

        //??? what does this mean?
        public static (double ZScore, bool IsSignificant) RunsTest(List<int> values)
        {
            if (values == null || values.Count < 2)
                return (0, false);

            if (values.Any(v => v != 0 && v != 1))
                throw new ArgumentException("Values must be 0 or 1.");

            int n1 = values.Count(v => v == 1);
            int n0 = values.Count - n1;

            if (n0 == 0 || n1 == 0)
                return (0, true);

            // Count runs
            int runs = 1;

            for (int i = 1; i < values.Count; i++)
            {
                if (values[i] != values[i - 1])
                    runs++;
            }

            double n = values.Count;

            // Expected number of runs
            double expectedRuns = 1.0 + (2.0 * n0 * n1) / n;

            // Variance of runs
            double variance =
                (2.0 * n0 * n1 *
                (2.0 * n0 * n1 - n)) /
                (n * n * (n - 1.0));

            if (variance <= 0)
                return (0, false);

            // Calculate Z-score
            double zScore =
                (runs - expectedRuns) / Math.Sqrt(variance);

            // 95% confidence, two-tailed test
            bool significant = Math.Abs(zScore) >= 1.96;

            return (zScore, significant);
        }


    }
}
