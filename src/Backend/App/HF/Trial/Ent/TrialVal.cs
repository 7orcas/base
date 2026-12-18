using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using System.Reflection.Emit;

namespace Backend.App.HF.Trial.Ent
{
    public class TrialVal : BaseValidation <TrialDto>
    {

        private TrialRepoI _trialRepo;

        public TrialVal(SessionEntHF session, 
            TrialRepoI trialRepo)
            : base(session)
        {
            _trialRepo = trialRepo;
        }

        protected override void Configure()
        {
            Add(nameof(TrialDto.Code), "Code")
                .setMaxLength(40);

            Add(nameof(TrialDto.Description), "Desc")
                .resetIsRequired()
                .setMaxLength(1000);

            Add(nameof(TrialDto.trialRunConfigDto.MaxTrials), "TrialMx")
                .setMinValue(0)
                .setMaxValue(session.IsService ? 10000 : 1000);

            Add(nameof(TrialDto.trialRunConfigDto.MaxMinutes), "TrialMnx")
                .setMinValue(0)
                .setMaxValue(session.IsService ? 130 : 120);

            Add(nameof(TrialDto.trialRunConfigDto.TrialFrequencyMS), "TrialFreq")
                .setMinValue(session.IsService? 10 : 1000)
                .setMaxValue(10000);

            Add(nameof(TrialDto.trialRunConfigDto.NumberFlipsPerTrial), "TrialFlp")
                .setMinValue(1)
                .setMaxValue(200);

        }

        protected override async Task<bool> IsUniqueOrg(TrialDto dto, string name, object value)
        {
            var entity = await _trialRepo.GetByCode(dto.Code, dto.OrgNr);
            return entity == null;
        }

    }
}
