namespace Backend.App.HF.Trial.Ent
{
    public class TrialData
    {
        public long Id { get; set; }
        public long TrialId { get; set; }
        public int Ones { get; set; }
        public int Zeros { get; set; }
        public DateTimeOffset Updated { get; set; }
        
        public TrialEnt Trial { get; set; }
    }
}
