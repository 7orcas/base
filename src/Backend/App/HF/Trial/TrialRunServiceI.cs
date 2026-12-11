using Microsoft.Extensions.Caching.Memory;

namespace Backend.App.HF.Trial
{
    public interface TrialRunServiceI
    {
        Task RunTrial(SessionEntHF session, TrialEnt trial, TrialDto dto);
        Task<bool> IsTrialRunning(SessionEntHF session, long trialId);
    }
}
