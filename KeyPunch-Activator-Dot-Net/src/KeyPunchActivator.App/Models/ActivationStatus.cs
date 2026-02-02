namespace KeyPunchActivator.App.Models
{
    public class ActivationStatus
    {
        public bool IsAdmin { get; set; }
        public bool IsWindows11 { get; set; }
        public string ActivationState { get; set; } = "Unknown";
        public string Message { get; set; } = "Ready";
        public string CurrentKey { get; set; } = string.Empty;
        public int Progress { get; set; }
        public string Status { get; set; } = "ready";
    }
}

