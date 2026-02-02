using System.Text.Json.Serialization;

namespace KeyPunchActivator.App.Models
{
    public class AppConfig
    {
        [JsonPropertyName("api_key")]
        public string ApiKey { get; set; } = string.Empty;

        [JsonPropertyName("request_timeout_seconds")]
        public int RequestTimeoutSeconds { get; set; } = 30;

        [JsonPropertyName("rate_limit_ms")]
        public int RateLimitMilliseconds { get; set; } = 1000;
    }
}

