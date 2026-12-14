
namespace Common.DTO.App
{
    public class TrialDto : _BaseDto
    {
        public long TrialGroupId { get; set; }
        public int Status { get; set; }
        public string StatusDescription { get; set; }
        public DateTimeOffset? Started { get; set; }
        public DateTimeOffset? Finished { get; set; }

        public int TrialCount { get; set; }
        public int HubCount { get; set; } = 0; // Number of updates sent to the hub
        public double PercentageOfOnes { get; set; }
        public double ZScore { get; set; }


        public List<TrialDataPointDto> trialDataPoints { get; set; } 

        public TrialRunConfigDto trialRunConfigDto { get; set; } 
    }

    public class TrialRunConfigDto
    {
        /// Number of minutes to run (limit, not if 0 then ignored)
        public int MaxMinutes { get; set; } = 30;

        /// Number of trials to run (limit, not if 0 then ignored)
        public int MaxTrials { get; set; } = 0;

        /// Trial frequency in milliseconds
        public int TrialFrequencyMS { get; set; } = 1000;

        /// Default number of flips (random generation) per trial
        public int NumberFlipsPerTrial { get; set; } = 200;
    }

    public class TrialDataPointDto
    {
        public double PercentageOfOnes { get; set; }
        public double ZScore { get; set; }

        /// Trial frequency in milliseconds
        public DateTimeOffset? Timestamp { get; set; }
    }

}
