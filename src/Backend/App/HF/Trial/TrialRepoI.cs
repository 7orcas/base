namespace Backend.App.HF.Trial
{
    public interface TrialRepoI
    {

        Task<List<TrialEnt>> GetList(SessionEntHF session, TrialSearch search);
        Task<TrialEnt?> GetById(long trialId);
        Task<TrialEnt?> GetByCode(string code, int orgNr);
        Task<int> GetCount(SessionEntHF session, long trialGroupId, int? status);

        Task<TrialEnt> Update(SessionEntHF session, TrialEnt trial, TrialDto dto);
        Task<TrialEnt> Update(SessionEntHF session, TrialEnt trial);
        Task UpdateStatus(SessionEntHF session, long trialId, int status);
    }
}
