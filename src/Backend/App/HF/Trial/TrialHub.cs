using Microsoft.AspNetCore.SignalR;

namespace Backend.App.HF.Trial
{
    public class TrialHub : Hub
    {
        public async Task Subscribe(string trialGroupId)
        {
            await Groups.AddToGroupAsync(
                Context.ConnectionId,
                trialGroupId);
        }
    }
}
