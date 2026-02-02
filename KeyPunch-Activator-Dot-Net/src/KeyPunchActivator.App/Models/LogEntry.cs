using System;

namespace KeyPunchActivator.App.Models
{
    public class LogEntry
    {
        public string? LogId { get; set; }
        public string? Key { get; set; }
        public string? Status { get; set; }
        public string? InstallOutput { get; set; }
        public string? ActivateOutput { get; set; }
        public string? ErrorCode { get; set; }
        public string? ErrorMessage { get; set; }
        public DateTime Timestamp { get; set; }
    }
}

