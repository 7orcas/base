using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;

namespace Backend.App.HF.Trial.Ent
{
    [Keyless]
    public class TrialEnc
    {
        /// <summary>
        /// Default trial configuration
        /// </summary>
        [NotMapped]
        public TrialRunConfig TrialRunConfig { get; set; } = new TrialRunConfig();
    }
}
