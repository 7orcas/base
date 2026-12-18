using Backend.App.HF.Base.Startup;
using hf = Backend.App.HF.Base;

namespace Backend.Program.App.HF
{
    public class ZServicesApp
    {
        /// <summary>
        /// App Services
        /// </summary>
        /// <param name="builder"></param>
        static public void Configure(WebApplicationBuilder builder)
        {
            builder.Services.AddSingleton<StartupServiceI, StartupService>();

            builder.Services.AddScoped<hf.Urls.UrlsServiceI, hf.Urls.UrlsService>();
            builder.Services.AddScoped<hf.Menu.MenuServiceI, hf.Menu.MenuService>();
            builder.Services.AddScoped<hf.Session.SessionServiceI, hf.Session.SessionService>();

            builder.Services.AddScoped<TrialServiceI, TrialService>();
            builder.Services.AddScoped<TrialGroupServiceI, TrialGroupService>();
            builder.Services.AddScoped<TrialRunServiceI, TrialRunService>();
            //INSERT_GENERATED_CODE_HERE
        }

        /// <summary>
        /// Call the initialisation service methods
        /// </summary>
        static public void RunOnStartup(WebApplication app)
        {
            var startupService = app.Services.GetRequiredService<StartupServiceI>();
            startupService.Startup();
        }
    }
}
