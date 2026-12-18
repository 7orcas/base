using GC = Backend.GlobalConstants;

/// <summary>
/// User login entity to an organisation id
/// Users can have access to different organisations (each org must have a separate user account)
/// Created: June 2025
/// [*Licence*]
/// Author: John Stewart
/// </summary>

namespace Backend.Base.Login.Ent
{
    public class LoginAccountEnt : BaseEncode
    {
        public long Id { get; set; }
        public long LoginId { get; set; }
        public int OrgNr { get; set; }
        public int? Classification {  get; set; }
        public DateTimeOffset? Lastlogin { get; set; }
        public bool IsActive { get; set; }
        public bool IsAdmin { get; set; }

        public string Username { get; set; }
        public override void Decode() { }
        public override void Encode() { }

        public List<PermissionCrudEnt> Permissions { get; set; }

        public LoginEnt Login { get; set; }

        public bool IsService() => LoginId == GC.ServiceLoginId;
        
    }
}
