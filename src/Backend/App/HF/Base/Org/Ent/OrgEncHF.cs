using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;

/// <summary>
/// Encoded class of Organisation entity
/// Created: June 2025
/// [*Licence*]
/// Author: John Stewart
/// </summary>

namespace Backend.Base.Org.Ent
{
    [Keyless]
    public class OrgEncHF : OrgEnc
    {

        /// <summary>
        /// Default trial configuration
        /// </summary>
        [NotMapped]
        public TrialRunConfig TrialConfig { get; set; } = new TrialRunConfig();

    }


}
