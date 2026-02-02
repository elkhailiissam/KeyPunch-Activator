using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using KeyPunchActivator.App.Models;

namespace KeyPunchActivator.App.Services
{
    public class ApiService
    {
        private readonly HttpClient _httpClient;
        private readonly CryptoService _cryptoService;
        private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);
        private const string ApiBaseUrl = "https://keypunch-api-96abc2a26dbc.herokuapp.com";

        public ApiService(HttpClient httpClient, CryptoService cryptoService)
        {
            _httpClient = httpClient;
            _httpClient.Timeout = TimeSpan.FromSeconds(30);
            _cryptoService = cryptoService;
        }

        public async Task<KeyDelivery> FetchNextKeyAsync(string apiKey, string? fingerprint, CancellationToken token)
        {
            var url = $"{ApiBaseUrl.TrimEnd('/')}/api/keys/next/encrypted";
            var requestPayload = new
            {
                fingerprint,
                timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(JsonSerializer.Serialize(requestPayload, _jsonOptions), Encoding.UTF8, "application/json"),
            };
            request.Headers.Add("X-API-Key", apiKey);
            request.Headers.Add("X-Client-Version", "2.1-native");

            var response = await _httpClient.SendAsync(request, token);
            var rawContent = await response.Content.ReadAsStringAsync(token);

            if (!response.IsSuccessStatusCode)
            {
                var msg = $"Server rejected request ({(int)response.StatusCode}).";
                try
                {
                    var trimmed = rawContent?.Trim() ?? string.Empty;
                    if (IsLikelyEncrypted(trimmed))
                    {
                        try
                        {
                            var decryptedError = _cryptoService.Decrypt(trimmed, apiKey);
                            var err = JsonSerializer.Deserialize<ErrorResponse>(decryptedError, _jsonOptions);
                            if (!string.IsNullOrWhiteSpace(err?.Error))
                                msg = SanitizeMessage(err.Error!);
                        }
                        catch
                        {
                            var err = JsonSerializer.Deserialize<ErrorResponse>(trimmed, _jsonOptions);
                            if (!string.IsNullOrWhiteSpace(err?.Error))
                                msg = SanitizeMessage(err.Error!);
                        }
                    }
                    else
                    {
                        if (!string.IsNullOrWhiteSpace(rawContent))
                {
                    var err = JsonSerializer.Deserialize<ErrorResponse>(rawContent, _jsonOptions);
                    if (!string.IsNullOrWhiteSpace(err?.Error))
                        msg = SanitizeMessage(err.Error!);
                        }
                    }
                }
                catch
                {
                    var trimmed = rawContent?.Trim() ?? string.Empty;
                    if (IsLikelyEncrypted(trimmed))
                    {
                        try
                        {
                            var decryptedError = _cryptoService.Decrypt(trimmed, apiKey);
                            msg = SanitizeMessage(decryptedError);
                        }
                        catch
                        {
                            if (!string.IsNullOrWhiteSpace(rawContent))
                                msg = SanitizeMessage(rawContent);
                        }
                    }
                    else
                {
                    if (!string.IsNullOrWhiteSpace(rawContent))
                        msg = SanitizeMessage(rawContent);
                    }
                }

                throw new InvalidOperationException(msg);
            }

            if (string.IsNullOrWhiteSpace(rawContent))
            {
                throw new InvalidOperationException("Empty response from API.");
            }

            string decrypted;
            try
            {
                decrypted = _cryptoService.Decrypt(rawContent.Trim(), apiKey);
            }
            catch
            {
                throw new InvalidOperationException("Failed to decrypt server response. Please check your API key or try again.");
            }

            var apiResponse = JsonSerializer.Deserialize<NextKeyResponse>(decrypted, _jsonOptions)
                              ?? throw new InvalidOperationException("Invalid API response.");

            if (!apiResponse.Success || string.IsNullOrWhiteSpace(apiResponse.Key) || string.IsNullOrWhiteSpace(apiResponse.DeliveryToken))
            {
                var message = apiResponse.Error ?? "API denied key request.";
                throw new InvalidOperationException(message);
            }

            DateTime? expiresAt = null;
            if (!string.IsNullOrWhiteSpace(apiResponse.ExpiresAt) &&
                DateTime.TryParse(apiResponse.ExpiresAt, out var parsed))
            {
                expiresAt = parsed.ToLocalTime();
            }

            return new KeyDelivery(
                apiResponse.Key,
                apiResponse.DeliveryToken,
                expiresAt,
                apiResponse.CreditsRemaining);
        }

        public async Task<ApiReportResponse> ReportUsageAsync(
            string apiKey,
            string key,
            string deliveryToken,
            bool success,
            string? errorCode,
            string? errorMessage,
            CancellationToken token)
        {
            var url = $"{ApiBaseUrl.TrimEnd('/')}/api/keys/report/encrypted";
            var payload = new
            {
                key,
                success,
                deliveryToken,
                errorCode,
                errorMessage,
                timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            };

            var encryptedBody = BuildEncryptedBody(payload, apiKey);
            using var request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(encryptedBody, Encoding.UTF8, "application/json"),
            };
            request.Headers.Add("X-API-Key", apiKey);
            request.Headers.Add("X-Client-Version", "2.1-native");

            var response = await _httpClient.SendAsync(request, token);
            var rawContent = await response.Content.ReadAsStringAsync(token);

            if (!response.IsSuccessStatusCode)
            {
                var trimmed = rawContent?.Trim() ?? string.Empty;
                if (IsLikelyEncrypted(trimmed))
                {
                    try
                    {
                        var decryptedError = _cryptoService.Decrypt(trimmed, apiKey);
                        var err = JsonSerializer.Deserialize<ErrorResponse>(decryptedError, _jsonOptions);
                        if (!string.IsNullOrWhiteSpace(err?.Error))
                        {
                            throw new InvalidOperationException(SanitizeMessage(err.Error));
                        }
                    }
                    catch
                    {
                        throw new InvalidOperationException(
                            "We couldn't sync this activation result with the server. Your Windows status is unchanged, and your API credits will be reconciled on the server side.");
                    }
                }
                else
                {
                    var msg = $"Server rejected report ({(int)response.StatusCode}).";
                    try
                    {
                        if (!string.IsNullOrWhiteSpace(rawContent))
                        {
                            var err = JsonSerializer.Deserialize<ErrorResponse>(rawContent, _jsonOptions);
                            if (!string.IsNullOrWhiteSpace(err?.Error))
                                msg = SanitizeMessage(err.Error!);
                        }
                    }
                    catch
                    {
                        if (!string.IsNullOrWhiteSpace(rawContent))
                            msg = SanitizeMessage(rawContent);
                    }
                    throw new InvalidOperationException(msg);
                }
            }

            if (string.IsNullOrWhiteSpace(rawContent))
            {
                return new ApiReportResponse { Success = true, Status = success ? "success" : "failed" };
            }

            string decrypted;
            try
            {
                decrypted = _cryptoService.Decrypt(rawContent.Trim(), apiKey);
            }
            catch
            {
                return new ApiReportResponse { Success = true, Status = success ? "success" : "failed" };
            }

            var apiResponse = JsonSerializer.Deserialize<ApiReportResponse>(decrypted, _jsonOptions)
                              ?? new ApiReportResponse { Success = true, Status = success ? "success" : "failed" };

            return apiResponse;
        }

        public async Task<int> FetchCreditsAsync(string apiKey, CancellationToken token)
        {
            try
            {
                var url = $"{ApiBaseUrl.TrimEnd('/')}/api/stats/credits";
                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                request.Headers.Add("X-API-Key", apiKey);
                request.Headers.Add("X-Client-Version", "2.1-native");

                var response = await _httpClient.SendAsync(request, token);
                var rawContent = await response.Content.ReadAsStringAsync(token);

                if (!response.IsSuccessStatusCode)
                {
                    return 0;
                }

                if (string.IsNullOrWhiteSpace(rawContent))
                {
                    return 0;
                }

                var apiResponse = JsonSerializer.Deserialize<CreditsResponse>(rawContent, _jsonOptions);
                return apiResponse?.Credits ?? 0;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"FetchCreditsAsync error: {ex.Message}");
                return 0;
            }
        }

        public async Task<bool> StoreLogAsync(
            string apiKey,
            string productKey,
            string status,
            string installOutput,
            string activateOutput,
            string? errorCode,
            string? errorMessage,
            string deviceFingerprint,
            string? deliveryToken,
            CancellationToken token)
        {
            try
            {
                var url = $"{ApiBaseUrl.TrimEnd('/')}/api/logs/store/encrypted";
                var payload = new
                {
                    productKey,
                    status,
                    installOutput,
                    activateOutput,
                    errorCode = errorCode ?? string.Empty,
                    errorMessage = errorMessage ?? string.Empty,
                    deviceFingerprint,
                    deliveryToken = deliveryToken ?? string.Empty,
                    timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                };

                var encryptedBody = BuildEncryptedBody(payload, apiKey);
                using var request = new HttpRequestMessage(HttpMethod.Post, url)
                {
                    Content = new StringContent(encryptedBody, Encoding.UTF8, "application/json"),
                };
                request.Headers.Add("X-API-Key", apiKey);
                request.Headers.Add("X-Client-Version", "2.1-native");

                var response = await _httpClient.SendAsync(request, token);
                var rawContent = await response.Content.ReadAsStringAsync(token);

                if (!response.IsSuccessStatusCode)
                {
                    return false;
                }

                if (string.IsNullOrWhiteSpace(rawContent))
                {
                    return false;
                }

                string decrypted;
                try
                {
                    decrypted = _cryptoService.Decrypt(rawContent.Trim(), apiKey);
                }
                catch (Exception decryptEx)
                {
                    System.Diagnostics.Debug.WriteLine($"StoreLogAsync: Decryption failed: {decryptEx.Message}");
                    return false;
                }

                if (string.IsNullOrWhiteSpace(decrypted))
                {
                    return false;
                }

                var apiResponse = JsonSerializer.Deserialize<LogStoreResponse>(decrypted, _jsonOptions);
                return apiResponse?.Success ?? false;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"StoreLogAsync error: {ex.Message}");
                return false;
            }
        }

        public async Task<List<LogEntry>> FetchLogsAsync(string apiKey, string? deviceFingerprint, CancellationToken token)
        {
            try
            {
                var url = $"{ApiBaseUrl.TrimEnd('/')}/api/logs/fetch/encrypted";
                var payload = new
                {
                    deviceFingerprint = deviceFingerprint ?? string.Empty,
                    limit = 100,
                    timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                };

                var encryptedBody = BuildEncryptedBody(payload, apiKey);
                using var request = new HttpRequestMessage(HttpMethod.Post, url)
                {
                    Content = new StringContent(encryptedBody, Encoding.UTF8, "application/json"),
                };
                request.Headers.Add("X-API-Key", apiKey);
                request.Headers.Add("X-Client-Version", "2.1-native");

                var response = await _httpClient.SendAsync(request, token);
                var rawContent = await response.Content.ReadAsStringAsync(token);

                if (!response.IsSuccessStatusCode)
                {
                    return new List<LogEntry>();
                }

                if (string.IsNullOrWhiteSpace(rawContent))
                {
                    return new List<LogEntry>();
                }

                string decrypted;
                try
                {
                    decrypted = _cryptoService.Decrypt(rawContent.Trim(), apiKey);
                }
                catch
                {
                    return new List<LogEntry>();
                }

                var apiResponse = JsonSerializer.Deserialize<LogsFetchResponse>(decrypted, _jsonOptions);
                if (apiResponse?.Success == true && apiResponse.Logs != null)
                {
                    return apiResponse.Logs.Select(log => new LogEntry
                    {
                        LogId = log.LogId,
                        Key = log.Key,
                        Status = log.Status,
                        InstallOutput = log.InstallOutput,
                        ActivateOutput = log.ActivateOutput,
                        ErrorCode = log.ErrorCode,
                        ErrorMessage = log.ErrorMessage,
                        Timestamp = DateTime.TryParse(log.Timestamp, out var ts) ? ts : DateTime.Now
                    }).ToList();
                }

                return new List<LogEntry>();
            }
            catch
            {
                return new List<LogEntry>();
            }
        }

        public async Task<bool> ReportLogAsync(
            string apiKey,
            string logId,
            string reason,
            string? description,
            CancellationToken token)
        {
            try
            {
                var url = $"{ApiBaseUrl.TrimEnd('/')}/api/logs/report/encrypted";
                var payload = new
                {
                    logId,
                    reason,
                    description = description ?? string.Empty,
                    timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                };

                var encryptedBody = BuildEncryptedBody(payload, apiKey);
                using var request = new HttpRequestMessage(HttpMethod.Post, url)
                {
                    Content = new StringContent(encryptedBody, Encoding.UTF8, "application/json"),
                };
                request.Headers.Add("X-API-Key", apiKey);
                request.Headers.Add("X-Client-Version", "2.1-native");

                var response = await _httpClient.SendAsync(request, token);
                var rawContent = await response.Content.ReadAsStringAsync(token);

                if (!response.IsSuccessStatusCode)
                {
                    return false;
                }

                if (string.IsNullOrWhiteSpace(rawContent))
                {
                    return false;
                }

                string decrypted;
                try
                {
                    decrypted = _cryptoService.Decrypt(rawContent.Trim(), apiKey);
                }
                catch
                {
                    return false;
                }

                var apiResponse = JsonSerializer.Deserialize<LogReportResponse>(decrypted, _jsonOptions);
                return apiResponse?.Success ?? false;
            }
            catch
            {
                return false;
            }
        }

        private string BuildEncryptedBody(object payload, string apiKey)
        {
            var json = JsonSerializer.Serialize(payload, _jsonOptions);
            var encrypted = _cryptoService.Encrypt(json, apiKey);
            var wrapper = JsonSerializer.Serialize(new { data = encrypted }, _jsonOptions);
            return wrapper;
        }

        private sealed class NextKeyResponse
        {
            public bool Success { get; set; }
            public string? Key { get; set; }
            public string? DeliveryToken { get; set; }
            public string? Error { get; set; }
            public string? Code { get; set; }
            public string? ExpiresAt { get; set; }
            public int CreditsRemaining { get; set; }
        }

        public sealed class ApiReportResponse
        {
            public bool Success { get; set; }
            public string? Status { get; set; }
            public string? Error { get; set; }
            public string? Code { get; set; }
            public int CreditsRemaining { get; set; }
        }

        private sealed class ErrorResponse
        {
            public string? Error { get; set; }
        }

        private sealed class CreditsResponse
        {
            public bool Success { get; set; }
            public int Credits { get; set; }
        }

        private sealed class LogStoreResponse
        {
            public bool Success { get; set; }
            public string? LogId { get; set; }
        }

        private sealed class LogsFetchResponse
        {
            public bool Success { get; set; }
            public List<LogEntryDto>? Logs { get; set; }
            public int Count { get; set; }
        }

        private sealed class LogEntryDto
        {
            public string? LogId { get; set; }
            public string? Key { get; set; }
            public string? Status { get; set; }
            public string? InstallOutput { get; set; }
            public string? ActivateOutput { get; set; }
            public string? ErrorCode { get; set; }
            public string? ErrorMessage { get; set; }
            public string? Timestamp { get; set; }
        }

        private sealed class LogReportResponse
        {
            public bool Success { get; set; }
            public string? ReportId { get; set; }
        }

        private static bool IsLikelyEncrypted(string input)
        {
            if (string.IsNullOrWhiteSpace(input) || input.Length < 50)
                return false;

            var withoutWhitespace = input.Replace("\r", "").Replace("\n", "").Replace(" ", "");
            if (withoutWhitespace.Length < 50)
                return false;

            var base64Chars = 0;
            foreach (var c in withoutWhitespace)
            {
                if (char.IsLetterOrDigit(c) || c == '+' || c == '/' || c == '=')
                    base64Chars++;
            }

            return (double)base64Chars / withoutWhitespace.Length > 0.8 && withoutWhitespace.Length > 100;
        }

        private static string SanitizeMessage(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return "The server returned an error.";

            var trimmed = input.Trim();

            if (trimmed.StartsWith("<!DOCTYPE", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("<html", StringComparison.OrdinalIgnoreCase) ||
                trimmed.Contains("</html>", StringComparison.OrdinalIgnoreCase) ||
                trimmed.Contains("<pre>", StringComparison.OrdinalIgnoreCase))
            {
                return "The server returned an unexpected response. Please try again or contact support.";
            }

            var lower = trimmed.ToLowerInvariant();
            if (lower.Contains("credit") && (lower.Contains("insufficient") || lower.Contains("out") || lower.Contains("zero") || lower.Contains("0")))
            {
                return "You have run out of credits. Please purchase more credits to continue activating Windows.";
            }

            if (IsLikelyEncrypted(trimmed))
            {
                return "The server returned an unreadable error message. Please try again or contact support.";
            }

            trimmed = RemoveSensitiveInfo(trimmed);

            return trimmed;
        }

        private static string RemoveSensitiveInfo(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
                return message;

            var result = message;

            result = Regex.Replace(result, @"https?://[^\s\)]+", "***", RegexOptions.IgnoreCase);
            result = Regex.Replace(result, @"[a-zA-Z0-9\-]+\.herokuapp\.com[^\s\)]*", "***", RegexOptions.IgnoreCase);
            result = Regex.Replace(result, @"[a-zA-Z0-9\-]+\.com[^\s\)]*", "***", RegexOptions.IgnoreCase);
            result = Regex.Replace(result, @"\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}(:\d+)?", "***");
            result = Regex.Replace(result, @"[a-f0-9]{32,}", "***", RegexOptions.IgnoreCase);

            if (result.Contains("***"))
            {
                if (result.Trim() == "***" || result.Trim().StartsWith("***"))
                {
                    return "A connection error occurred. Please check your internet connection and try again.";
                }
            }

            if (result.ToLowerInvariant().Contains("no such host") || 
                result.ToLowerInvariant().Contains("could not resolve") ||
                result.ToLowerInvariant().Contains("name resolution"))
            {
                return "Unable to connect to the activation server. Please check your internet connection and try again.";
            }

            if (result.ToLowerInvariant().Contains("timeout") || result.ToLowerInvariant().Contains("timed out"))
            {
                return "The connection timed out. Please try again.";
            }

            return result;
        }
    }
}

