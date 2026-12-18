using System.Runtime.Intrinsics.Arm;
using GC = Backend.App.HF.GlobalConstantsHF;

namespace Backend.App.HF.Trial
{
    /// <summary>
    /// Utliity functions for trials
    /// </summary>
    /// <author>John Stewart</author>
    /// <created>Nov 2026</created>
    /// <license>**Licence**</license>
    public class TrialUtil
    {

        static public TrialDataPointDto Populate(SessionEntHF session, TrialData dp)
        {
            return new TrialDataPointDto
            {
                PercentageOfOnes = dp.PercentageOfOnes,
                ZScore = Math.Abs(dp.ZScore),
                Timestamp = dp.Timestamp
            };
        }

        static public string GetStatusDescription(SessionEntHF session, int status)
        {
            return status switch
            {
                0 => session.GetLabel("TrialSt" + status, "Pending"),
                1 => session.GetLabel("TrialSt" + status, "Running"),
                2 => session.GetLabel("TrialSt" + status, "Completed"),
                3 => session.GetLabel("TrialSt" + status, "Failed"),
                _ => session.GetLabel("TrialSt" + status, "Unknown")
            };
        }

        static public string CacheKey(long id)
        {
            return GC.CacheKeyTrialPrefix + id;
        }

    }
}
