using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using KeyPunchActivator.App.Models;
using Microsoft.Win32;

namespace KeyPunchActivator.App.Services
{
    public class ActivationService
    {
        private readonly Dictionary<string, string> _errorMap;

        public ActivationService()
        {
            _errorMap = BuildErrorMap();
        }

        public Task<bool> IsAdministratorAsync()
        {
            return Task.FromResult(new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator));
        }

        public Task<bool> IsWindows11Async()
        {
            try
            {
                using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
                if (key?.GetValue("CurrentBuild") is string currentBuild &&
                    int.TryParse(currentBuild, out var buildNumber))
                {
                    return Task.FromResult(buildNumber >= 22000);
                }
            }
            catch
            {
            }

            return Task.FromResult(false);
        }

        public async Task<string> GetActivationStateAsync()
        {
            var xprOutput = await RunSlmgrAsync("/xpr");
            var xprLower = xprOutput.ToLowerInvariant();

            if (xprLower.Contains("permanently activated", StringComparison.OrdinalIgnoreCase) ||
                xprLower.Contains("permanently licensed", StringComparison.OrdinalIgnoreCase) ||
                xprLower.Contains("license is permanently activated", StringComparison.OrdinalIgnoreCase))
            {
                return "Activated";
            }

            if (xprLower.Contains("expires", StringComparison.OrdinalIgnoreCase) ||
                xprLower.Contains("expiration", StringComparison.OrdinalIgnoreCase))
            {
                if (xprLower.Contains("2025") || xprLower.Contains("2026") ||
                    xprLower.Contains("2027") || xprLower.Contains("2028") ||
                    xprLower.Contains("2029") || xprLower.Contains("2030"))
                {
                    return "Activated";
                }
                return "Trial/Grace Period";
            }

            var dliOutput = await RunSlmgrAsync("/dli");
            var dliLower = dliOutput.ToLowerInvariant();

            if (dliLower.Contains("license status", StringComparison.OrdinalIgnoreCase))
            {
                if (dliLower.Contains("licensed", StringComparison.OrdinalIgnoreCase) ||
                    dliLower.Contains("activation status: 1", StringComparison.OrdinalIgnoreCase) ||
                    dliLower.Contains("license status: licensed", StringComparison.OrdinalIgnoreCase))
                {
                    return "Activated";
                }
                if (dliLower.Contains("notification", StringComparison.OrdinalIgnoreCase) ||
                    dliLower.Contains("grace period", StringComparison.OrdinalIgnoreCase) ||
                    dliLower.Contains("license status: notification", StringComparison.OrdinalIgnoreCase))
                {
                    return "Trial/Grace Period";
                }
                if (dliLower.Contains("unlicensed", StringComparison.OrdinalIgnoreCase) ||
                    dliLower.Contains("not activated", StringComparison.OrdinalIgnoreCase) ||
                    dliLower.Contains("license status: unlicensed", StringComparison.OrdinalIgnoreCase))
                {
                    return "Not Activated";
                }
            }

            try
            {
                using var key = Registry.LocalMachine.OpenSubKey(
                    @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\SoftwareProtectionPlatform");
                if (key?.GetValue("NotificationRequired") is int notificationRequired)
                {
                    if (notificationRequired == 0)
                    {
                        return "Activated";
                    }
                    return "Trial/Grace Period";
                }
            }
            catch
            {
            }

            var atoOutput = await RunSlmgrAsync("/ato");
            var atoLower = atoOutput.ToLowerInvariant();

            if (atoLower.Contains("already activated", StringComparison.OrdinalIgnoreCase) ||
                atoLower.Contains("activation successful", StringComparison.OrdinalIgnoreCase) ||
                (atoLower.Contains("successfully", StringComparison.OrdinalIgnoreCase) &&
                 !atoLower.Contains("error", StringComparison.OrdinalIgnoreCase)))
            {
                return "Activated";
            }

            return "Unknown";
        }

        public async Task BackupActivationStateAsync()
        {
            var dlv = await RunSlmgrAsync("/dlv");
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var folder = Path.Combine(appData, "KeyPunchActivator", "backups");
            Directory.CreateDirectory(folder);
            var file = Path.Combine(folder, $"activation_backup_{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}.txt");
            await File.WriteAllTextAsync(file, dlv);
        }

        public async Task<(string output, string errorCode, string errorMessage)> InstallKeyAsync(string key, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            var output = await RunSlmgrAsync("/ipk", key);
            var (errorCode, message) = ParseError(output);
            return (output, errorCode, message);
        }

        public async Task<(string output, string errorCode, string errorMessage, bool success)> ActivateAsync(CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            var output = await RunSlmgrAsync("/ato");
            var isSuccess = IsActivationSuccess(output);
            var (errorCode, message) = ParseError(output);
            return (output, errorCode, message, isSuccess);
        }

        public async Task<string> CheckDetailsAsync()
        {
            return await RunSlmgrAsync("/dlv");
        }

        private async Task<string> RunSlmgrAsync(params string[] args)
        {
            var cscript = Path.Combine(GetSystem32Path(), "cscript.exe");
            if (!File.Exists(cscript))
            {
                cscript = "cscript.exe";
            }

            var slmgr = Path.Combine(GetSystem32Path(), "slmgr.vbs");
            if (!File.Exists(slmgr))
            {
                slmgr = "slmgr.vbs";
            }

            var arguments = new List<string> { "//nologo", QuoteIfNeeded(slmgr) };
            foreach (var arg in args)
            {
                arguments.Add(QuoteIfNeeded(arg));
            }

            return await RunCommandAsync(cscript, arguments.ToArray());
        }

        private static string QuoteIfNeeded(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return path;
            
            if (path.Contains(" ") || path.Contains("\"") || path.Contains("'"))
            {
                return $"\"{path.Replace("\"", "\\\"")}\"";
            }
            
            return path;
        }

        private static async Task<string> RunCommandAsync(string fileName, params string[] args)
        {
            var psi = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = string.Join(" ", args),
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            var output = new StringBuilder();

            using var process = new Process { StartInfo = psi };
            try
            {
                process.Start();
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                if (ex.Message.Contains("script engine", StringComparison.OrdinalIgnoreCase) ||
                    ex.Message.Contains(".vbs", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(
                        "Windows Script Host (WSH) is disabled. This application requires WSH to activate Windows. " +
                        "Windows Sandbox and some restricted environments disable WSH for security. " +
                        "Please run this application on a standard Windows installation.");
                }
                throw;
            }

            var stdOutTask = process.StandardOutput.ReadToEndAsync();
            var stdErrTask = process.StandardError.ReadToEndAsync();

            await Task.WhenAll(stdOutTask, stdErrTask);
            await process.WaitForExitAsync();

            output.Append(stdOutTask.Result);
            if (!string.IsNullOrWhiteSpace(stdErrTask.Result))
            {
                output.AppendLine(stdErrTask.Result);
            }

            var result = output.ToString();
            
            if (result.Contains("script engine", StringComparison.OrdinalIgnoreCase) ||
                result.Contains("no script engine for file extension", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "Windows Script Host (WSH) is disabled. This application requires WSH to activate Windows. " +
                    "Windows Sandbox and some restricted environments disable WSH for security. " +
                    "Please run this application on a standard Windows installation.");
            }

            return result;
        }

        private static string GetSystem32Path()
        {
            var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            if (string.IsNullOrWhiteSpace(windows))
            {
                windows = @"C:\Windows";
            }
            return Path.Combine(windows, "System32");
        }

        private (string code, string message) ParseError(string output)
        {
            foreach (var kvp in _errorMap)
            {
                if (output.Contains(kvp.Key, StringComparison.OrdinalIgnoreCase))
                {
                    return (kvp.Key, kvp.Value);
                }
            }

            var match = Regex.Match(output, @"0x[C-Fc-f0-9]{8}");
            if (match.Success)
            {
                return (match.Value, output.Trim());
            }

            return (string.Empty, output.Trim());
        }

        private static bool IsActivationSuccess(string output)
        {
            var lower = output.ToLowerInvariant();
            return lower.Contains("successfully") ||
                   lower.Contains("activation successful") ||
                   lower.Contains("already activated");
        }

        private static Dictionary<string, string> BuildErrorMap()
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["0xC004C003"] = "Invalid product key",
                ["0xC004C004"] = "Invalid product key",
                ["0xC004C008"] = "Product key already used",
                ["0xC004C060"] = "Invalid product key",
                ["0xC004F050"] = "Service unavailable",
                ["0xC004F074"] = "KMS server unavailable",
                ["0xC004F038"] = "KMS activation failed",
                ["0xC004F025"] = "Key cannot be used on this device",
                ["0xC004E003"] = "Activation server blocked the key",
                ["0x8007007B"] = "KMS activation misconfigured or system file issue. Try using a retail product key instead of KMS, or run 'sfc /scannow' to repair system files.",
                ["script engine"] = "Windows Script Host (WSH) is disabled. This application requires WSH to activate Windows. Windows Sandbox and some restricted environments disable WSH for security. Please run this application on a standard Windows installation.",
            };
        }
    }
}

