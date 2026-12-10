namespace Backend.App.HF.Trial
{
    public interface TrialServiceI
    {
        Task<List<TrialEnt>> GetTrialList(SessionEntHF session, TrialSearch search);
        Task<TrialEnt> GetTrialById(long trialId);
        Task<TrialEnt?> GetTrialOrCreate(SessionEntHF session, TrialDto dto);
        Task<TrialEnt> UpdateTrial(SessionEntHF session, TrialEnt trial, TrialDto dto);
        Task<TrialDto?> NewTrial(SessionEntHF session, long trialGroupId);


        Task<TrialConfigDto> GetConfiguration(SessionEntHF session);
        Task<DefinitionDto> GetDefinition(SessionEntHF session);
        Task<List<ValidationDto>> ValidateTrials(SessionEntHF session, List<TrialDto> update, int? status);


        List<TrialDto> Populate(SessionEntHF session, List<TrialEnt> entities);
        TrialDto Populate(SessionEntHF session, TrialEnt entity, bool loadDataPoints = false);


        Task<TrialEnt> StartTrial(SessionEntHF session, TrialDto dto);
        Task<bool> CancelTrial(SessionEntHF session, TrialDto dto);

    }
}
