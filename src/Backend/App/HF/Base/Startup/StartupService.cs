using GC = Backend.App.HF.GlobalConstantsHF;


/// <summary>
/// Load organisation configurations on startup
/// Created: June 2025
/// [*Licence*]
/// Author: John Stewart
/// </summary>

namespace Backend.App.HF.Base.Startup
{
    public class StartupService : BaseService, StartupServiceI
    {
        public StartupService(IServiceProvider serviceProvider)
            : base(serviceProvider)  {  }


        /// <summary>
        /// Flag Running trials as Failed
        /// </summary>
        /// <returns></returns>
        public async Task Startup()
        {
            await Sql.ExecuteAsync(
                    "UPDATE hf.trial " +
                    "SET Status = " + (int)GC.TrialStatus.Failed + " " +
                    "WHERE Status = " + (int)GC.TrialStatus.Running + " "                   
                );
        }

    }
}
