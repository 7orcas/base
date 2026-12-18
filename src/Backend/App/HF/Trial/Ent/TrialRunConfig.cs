namespace Backend.App.HF.Trial.Ent
{
    public class TrialRunConfig
    {
        /// Number of minutes to run (limit, not if 0 then ignored)
        public int MaxMinutes { get; set; } = 30;

        /// Number of trials to run (limit, not if 0 then ignored)
        public int MaxTrials { get; set; } = 0;

        /// Trial frequency in milliseconds, default is 1000ms (1 second)
        public int TrialFrequencyMS { get; set; } = 1000;

        /// Default number of flips (random generation) per trial
        public int NumberFlipsPerTrial { get; set; } = 200;

        /// Default minimum hub update frequency in seconds, default is 2 seconds
        public int MinHubUpdateFrequency { get; set; } = 2;

    }
}
