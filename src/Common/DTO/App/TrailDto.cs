
namespace Common.DTO.App
{
    public class TrialDto : _BaseDto
    {
        public long TrialGroupId { get; set; }
        public int Status { get; set; }
        public string StatusDescription { get; set; }
        public int Trials { get; set; }
        public double Randomness { get; set; }
        public DateTimeOffset? Started { get; set; }
        public DateTimeOffset? Finished { get; set; }
        
        public TrialRunConfigDto trialRunConfigDto { get; set; } 
    }

    public class TrialRunConfigDto
    {
        /// Number of trials to run 
        public int MaxTrials { get; set; } = 300;

        /// Trial frequency in milliseconds
        public int TrialFrequencyMS { get; set; } = 1000;
    }

}
