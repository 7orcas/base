using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

namespace FrontendServer.Base.DebugConsole
{
    public class DebugConsoleService : BaseService
    {
        public DebugConsoleService(
            ConfigService configService)
        {
            _configService = configService;
        }


        public event Action? OnChanged;

        private readonly List<string> _messages = new();

        public IReadOnlyList<string> Messages => _messages;

        public void Log(string component, string message)
        {
            if (!_configService.IsDebugConsole)
                return;

            _messages.Add($"{DateTime.Now:HH:mm:ss.fff} {component, -15} : {message}");
            while (_messages.Count > 100)
                _messages.RemoveAt(0);
            
            OnChanged?.Invoke();
        }

        public async Task Clear()
        {
            _messages.Clear();
            OnChanged?.Invoke();
        }
    }
}
