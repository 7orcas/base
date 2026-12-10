using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Base.User.Ent
{
    public class TrialDataConfig : IEntityTypeConfiguration<TrialData>
    {
        public void Configure(EntityTypeBuilder<TrialData> entity)
        {
            entity.ToTable("trialdata", "hf");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(x => x.TrialId).HasColumnName("trialid");
            entity.Property(e => e.Results).HasColumnName("results");
            entity.Property(x => x.Ones).HasColumnName("ones");
            entity.Property(x => x.Zeros).HasColumnName("zeros");
            entity.Property(e => e.PercentageOfOnes).HasColumnName("pones");
            entity.Property(e => e.ZScore).HasColumnName("zscore");
            entity.Property(x => x.Timestamp).HasColumnName("timestamp");
        }
    }
}
