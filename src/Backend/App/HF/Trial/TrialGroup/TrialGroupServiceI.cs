using Backend.App.HF.Trial.TrialGroup.Ent;

namespace Backend.App.HF.Trial.TrialGroup
{
    public interface TrialGroupServiceI
    {
        Task<List<TrialGroupEnt>> GetTrialGroupList(SessionEntHF session, TrialGroupSearch search);
        Task<TrialGroupEnt> GetTrialGroupById(long trialGroupId);
        Task<TrialGroupEnt?> GetTrialGroupOrCreate(SessionEntHF session, TrialGroupDto dto);
        Task<TrialGroupEnt> UpdateTrialGroup(SessionEntHF session, TrialGroupEnt trialGroup, TrialGroupDto dto);
        Task<TrialGroupDto?> NewTrialGroup(SessionEntHF session);
        Task<List<TrialGroupMemberEnt>> GetTrialGroupMembers(SessionEntHF session, long trialGroupId);

        Task<DefinitionDto> GetDefinition(SessionEntHF session);
        Task<List<ValidationDto>> ValidateTrialGroups(SessionEntHF session, List<TrialGroupDto> update);


        Task<List<TrialGroupDto>> Populate(SessionEntHF session, List<TrialGroupEnt> entities);
        Task<TrialGroupDto> Populate(SessionEntHF session, TrialGroupEnt entity);
        List<TrialGroupMemberDto> Populate(SessionEntHF session, List<TrialGroupMemberEnt> entities);

    }
}
