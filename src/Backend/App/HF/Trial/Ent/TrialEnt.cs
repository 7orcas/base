

using System.ComponentModel.DataAnnotations.Schema;

/// <summary>
/// Trial Entity
/// Created: Nov 2026
/// [*Licence*]
/// Author: John Stewart
/// </summary>

namespace Backend.App.HF.Trial.Ent
{
    public class TrialEnt : BaseEntity <TrialEnt>, VersionI
    {
        public TrialEnt() { }

        public long TrialGroupId { get; set; }
        public int Status { get; set; }
        public DateTimeOffset? Started { get; set; }
        public DateTimeOffset? Finished { get; set; }

        public int TrialCount { get; set; }
        public int Ones { get; set; }
        public int Zeros { get; set; }
        public double PercentageOfOnes { get; set; }
        public double ZScore { get; set; }

        public ICollection<TrialData> Trials { get; set; } = new List<TrialData>();

        [NotMapped]
        public TrialEnc Encoding { get; set; }

        public override void Decode()
        {
            Encoding = Decode<TrialEnc>();
        }
        public override void Encode()
        {
            Encode(Encoding);
        }
        
    }
}
