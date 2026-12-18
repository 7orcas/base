namespace Backend.Base.Org
{
    public interface OrgRepoI
    {
        Task<List<OrgEnt>> GetList(bool includeAll);
        Task<OrgEnt?> GetByNr(int nr);
        Task<OrgEnt?> Update(SessionEnt session, OrgDto Org);
        Task<string?> GetCode(int nr);
    }
}
