namespace Backend.App.HF.Trial.Ent
{
    public class TrialData
    {
        public long Id { get; set; }
        public long TrialId { get; set; }
        public DateTimeOffset Timestamp { get; set; }

        public string? Results { get; set; }
        public int Ones { get; set; }
        public int Zeros { get; set; }
        public double PercentageOfOnes { get; set; }
        public double ZScore { get; set; }

        public TrialEnt Trial { get; set; }
    }
}
