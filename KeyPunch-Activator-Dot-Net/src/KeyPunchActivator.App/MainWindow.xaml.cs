using KeyPunchActivator.App.Dialogs;
using KeyPunchActivator.App.Models;
using KeyPunchActivator.App.Services;
using KeyPunchActivator.App.Utilities;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Input;

namespace KeyPunchActivator.App
{
    public partial class MainWindow : Window
    {
        private readonly ConfigService _configService = new();
        private readonly CryptoService _cryptoService = new();
        private readonly ActivationService _activationService = new();
        private readonly ApiService _apiService;
        private AppConfig _config;
        private ActivationStatus _status = new();
        private CancellationTokenSource? _activationCts;
        private bool _isActivating;
        private readonly string _deviceFingerprint;
        private KeyDelivery? _currentDelivery;
        private bool _isKeyVisible = false;
        private TextBox? _apiKeyTextBox;
        private Border? _apiKeyBorder;

        public MainWindow()
        {
            try
        {
            InitializeComponent();
            SetWindowIcon();
            SetResponsiveWindowSize();
            
            _apiService = new ApiService(new HttpClient(), _cryptoService);
            _config = _configService.Load();
            _deviceFingerprint = DeviceFingerprint.Generate();
            
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var folder = Path.Combine(appData, "KeyPunchActivator");
            Directory.CreateDirectory(folder);
                
                if (ApiKeyBox != null)
            ApiKeyBox.Password = _config.ApiKey;
                
                UpdateApiKeyPreview();
                this.Show();
                this.Activate();
                
            _ = InitializeAsync();
            _ = RefreshCreditsAsync();
            }
            catch (Exception ex)
            {
                ShowErrorDialog("Initialization Error", $"Failed to initialize application: {ex.Message}");
                throw;
            }
        }

        private void SetWindowIcon()
        {
            try
            {
                var iconUri = new Uri("pack://application:,,,/Assets/app-icon.png");
                var bitmapFrame = BitmapFrame.Create(iconUri);
                Icon = bitmapFrame;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to set window icon: {ex.Message}");
            }
        }

        private void SetResponsiveWindowSize()
        {
            try
            {
                var screenWidth = SystemParameters.PrimaryScreenWidth;
                var screenHeight = SystemParameters.PrimaryScreenHeight;

                var baseWidth = 1200.0;
                var baseHeight = 700.0;
                var baseScreenWidth = 1920.0;
                var baseScreenHeight = 1080.0;

                var widthScale = screenWidth / baseScreenWidth;
                var heightScale = screenHeight / baseScreenHeight;
                var scale = Math.Min(widthScale, heightScale);

                var targetWidth = baseWidth * scale;
                var targetHeight = baseHeight * scale;

                var finalWidth = Math.Max(1100, Math.Min(targetWidth, screenWidth * 0.95));
                var finalHeight = Math.Max(650, Math.Min(targetHeight, screenHeight * 0.95));
                
                this.Width = finalWidth;
                this.Height = finalHeight;
                this.MinWidth = finalWidth * 0.8;
                this.MinHeight = finalHeight * 0.8;
            }
            catch
            {
                this.Width = 1200;
                this.Height = 700;
                this.MinWidth = 1200;
                this.MinHeight = 700;
            }
        }

        private async Task InitializeAsync()
        {
            await RefreshStatusAsync();
        }

        private async Task RefreshCreditsAsync()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(_config.ApiKey))
                {
                    Dispatcher.Invoke(() =>
                    {
                        if (CreditsText != null)
                        {
                            CreditsText.Text = "—";
                        }
                    });
                    return;
                }

                var credits = await _apiService.FetchCreditsAsync(_config.ApiKey, CancellationToken.None);
                Dispatcher.Invoke(() =>
                {
                    if (CreditsText != null)
                    {
                        CreditsText.Text = credits > 0 ? credits.ToString() : "0";
                    }
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"RefreshCreditsAsync error: {ex.Message}");
                Dispatcher.Invoke(() =>
                {
                    if (CreditsText != null)
                    {
                        CreditsText.Text = "—";
                    }
                });
            }
        }

        private async Task RefreshStatusAsync()
        {
            try
            {
                var isAdminTask = _activationService.IsAdministratorAsync();
                var isWin11Task = _activationService.IsWindows11Async();
                var activationTask = _activationService.GetActivationStateAsync();

                await Task.WhenAll(isAdminTask, isWin11Task, activationTask);

                _status.IsAdmin = isAdminTask.Result;
                _status.IsWindows11 = isWin11Task.Result;
                _status.ActivationState = activationTask.Result;
                
                if (_status.Status != "success")
                {
                    _status.Message = "Ready";
                    _status.Status = "ready";
                }

                Dispatcher.Invoke(UpdateStatusUI);
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() =>
                {
                    System.Diagnostics.Debug.WriteLine($"Status check failed: {ex.Message}");
                });
            }
        }

        private void UpdateStatusUI()
        {
            if (WindowsVersionText != null)
            {
                WindowsVersionText.Text = _status.IsWindows11 ? "Version 23H2 • OS Build 22631.3007" : "Unsupported Version";
            }

            if (StatusBadge != null)
            {
                var isActivated = _status.ActivationState == "Activated";
                StatusBadge.Background = isActivated 
                    ? new SolidColorBrush(Color.FromArgb(26, 16, 185, 129))
                    : new SolidColorBrush(Color.FromArgb(26, 245, 158, 11));
                StatusBadge.BorderBrush = isActivated
                    ? new SolidColorBrush(Color.FromArgb(51, 16, 185, 129))
                    : new SolidColorBrush(Color.FromArgb(51, 245, 158, 11));
                
                StatusBadge.Child = null;
                var stackPanel = new StackPanel { Orientation = Orientation.Horizontal };
                var iconText = new TextBlock 
                { 
                    Text = isActivated ? "✓" : "⚠", 
                    FontSize = 14, 
                    Margin = new Thickness(0, 0, 8, 0) 
                };
                var statusText = new TextBlock 
                { 
                    Text = isActivated ? "Active" : "Not Active",
                    FontSize = 14,
                    FontWeight = FontWeights.SemiBold,
                    FontFamily = new FontFamily("Segoe UI"),
                    Foreground = isActivated
                        ? new SolidColorBrush(Color.FromRgb(16, 185, 129))
                        : new SolidColorBrush(Color.FromRgb(245, 158, 11))
                };
                stackPanel.Children.Add(iconText);
                stackPanel.Children.Add(statusText);
                StatusBadge.Child = stackPanel;
            }

            if (ActivateButton != null)
            {
                ActivateButton.Content = "Activate Windows";
            ActivateButton.IsEnabled = !_isActivating && _status.IsWindows11;
                ActivateButton.Visibility = (_isActivating || _status.Status == "success") ? Visibility.Collapsed : Visibility.Visible;
            }
            var hasApiKey = !string.IsNullOrWhiteSpace(_config.ApiKey);
            
            if (KeyInputSection != null)
            {
                KeyInputSection.Visibility = (!hasApiKey && !_isActivating && _status.Status != "success") ? Visibility.Visible : Visibility.Collapsed;
            }
            
            if (ApiKeyNotConfiguredMessage != null)
            {
                ApiKeyNotConfiguredMessage.Visibility = (!hasApiKey && !_isActivating && _status.Status != "success") ? Visibility.Visible : Visibility.Collapsed;
            }
            if (LicenseText != null)
            {
                LicenseText.Visibility = (_isActivating || _status.Status == "success") ? Visibility.Collapsed : Visibility.Visible;
            }
            var isSuccess = _status.Status == "success";
            
            if (ProgressArea != null)
            {
                ProgressArea.Visibility = (_isActivating && !isSuccess) ? Visibility.Visible : Visibility.Collapsed;
            }
            if (SuccessSection != null)
            {
                SuccessSection.Visibility = isSuccess ? Visibility.Visible : Visibility.Collapsed;
            }
            
            if (UsedKeyText != null)
            {
                UsedKeyText.Text = _status.CurrentKey ?? string.Empty;
            }
        }

        private void UpdateApiKeyPreview()
        {
            try
            {
                if (ApiKeyPreviewText != null && _config != null)
                {
                    var apiKey = _config.ApiKey;
                    if (string.IsNullOrWhiteSpace(apiKey) || apiKey.Length < 4)
                    {
                        ApiKeyPreviewText.Text = "••••••••";
                    }
                    else
                    {
                        ApiKeyPreviewText.Text = $"••••{apiKey.Substring(Math.Max(0, apiKey.Length - 4))}";
                    }
                }
            }
            catch
            {
            }
        }

        private void TitleBar_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
            {
                DragMove();
            }
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void MaximizeButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void BackToDashboard_Click(object sender, RoutedEventArgs e)
        {
            _status.Status = "ready";
            UpdateStatusUI();
        }

        private void DashboardBtn_Click(object sender, RoutedEventArgs e)
        {
            if (sender is ToggleButton btn && btn.IsChecked == true)
                ShowView("dashboard");
        }

        private void SettingsBtn_Click(object sender, RoutedEventArgs e)
        {
            if (sender is ToggleButton btn && btn.IsChecked == true)
                ShowView("settings");
        }

        private async void LogsBtn_Click(object sender, RoutedEventArgs e)
        {
            if (sender is ToggleButton btn && btn.IsChecked == true)
            {
                ShowView("logs");
                await LoadLogsAsync();
            }
        }

        private void SupportBtn_Click(object sender, RoutedEventArgs e)
        {
            if (sender is ToggleButton btn && btn.IsChecked == true)
                ShowView("support");
        }

        private void ShowView(string view)
        {
            DashboardBtn.IsChecked = view == "dashboard";
            SettingsBtn.IsChecked = view == "settings";
            LogsBtn.IsChecked = view == "logs";
            SupportBtn.IsChecked = view == "support";

            UIElement targetView = view switch
            {
                "dashboard" => DashboardView,
                "settings" => SettingsView,
                "logs" => LogsView,
                "support" => SupportView,
                _ => DashboardView
            };

            UIElement[] views = new UIElement[] { DashboardView, SettingsView, LogsView, SupportView };
            
            foreach (var v in views)
            {
                if (v == targetView)
                {
                    v.Visibility = Visibility.Visible;
                    v.Opacity = 0;
                    var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(200));
                    v.BeginAnimation(UIElement.OpacityProperty, fadeIn);
                }
                else if (v.Visibility == Visibility.Visible)
                {
                    var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(150));
                    fadeOut.Completed += (s, e) => v.Visibility = Visibility.Collapsed;
                    v.BeginAnimation(UIElement.OpacityProperty, fadeOut);
                }
            }
            
            if (view == "dashboard")
            {
                _ = RefreshCreditsAsync();
            }
        }

        private async void RefreshStatus_Click(object sender, RoutedEventArgs e) => await RefreshStatusAsync();

        private async void ActivateButton_Click(object sender, RoutedEventArgs e)
        {
            if (_isActivating)
            {
                return;
            }


            if (!_status.IsWindows11)
            {
                ShowErrorDialog("Unsupported OS", "This activator is optimized for Windows 11 Pro.");
                return;
            }

            if (string.IsNullOrWhiteSpace(_config.ApiKey))
            {
                ShowErrorDialog("API Key Missing", "Configure your API key in Settings first.");
                ShowView("settings");
                return;
            }

            _isActivating = true;
            _status.Status = "running";
            UpdateStatusUI();
            
            _activationCts?.Dispose();
            _activationCts = new CancellationTokenSource();

            try
            {
                await _activationService.BackupActivationStateAsync();
                _status.Status = "running";
                _status.Message = "Secure key received. Starting activation.";
                UpdateStatusUI();

                await RunActivationSequenceAsync(_activationCts.Token);
            }
            catch (Exception ex)
            {
                _status.Status = "error";
                var sanitizedMessage = SanitizeErrorMessage(ex.Message);
                _status.Message = $"Activation failed: {sanitizedMessage}";
                UpdateStatusUI();
                ShowErrorDialog("Activation Error", sanitizedMessage);
            }
            finally
            {
                _isActivating = false;
                
                if (_status.Status != "success")
                {
                    _status.Status = "ready";
                }
                
                _activationCts?.Dispose();
                _activationCts = null;
                
                if (_status.Status != "success")
                {
                    Dispatcher.Invoke(() =>
                    {
                        UpdateStatusUI();
                    });
                    
                    await RefreshStatusAsync();
                }
                else
                {
                    Dispatcher.Invoke(() =>
                    {
                        UpdateStatusUI();
                    });
                    
                    await RefreshCreditsAsync();
                    await LoadLogsAsync();
                }
            }
        }

        private async Task RunActivationSequenceAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                var delivery = await _apiService.FetchNextKeyAsync(_config.ApiKey, _deviceFingerprint, token);

                _currentDelivery = delivery;
                _status.CurrentKey = delivery.Key;
                
                _status.Message = "Installing key...";
                UpdateStatusUI();

                var installResult = await _activationService.InstallKeyAsync(delivery.Key, token);
                var activationOutput = string.Empty;
                var resolvedErrorCode = installResult.errorCode;
                var resolvedErrorMessage = installResult.errorMessage;
                var activationSuccess = false;

                var installFailed = !string.IsNullOrWhiteSpace(installResult.errorCode) &&
                    !installResult.errorMessage.Contains("success", StringComparison.OrdinalIgnoreCase);

                if (!installFailed)
                {
                    await Task.Delay(2000, token);
                    _status.Message = "Activating key...";
                    UpdateStatusUI();

                    var activationResult = await _activationService.ActivateAsync(token);
                    activationOutput = activationResult.output;
                    activationSuccess = activationResult.success;
                    resolvedErrorCode = activationResult.errorCode ?? resolvedErrorCode;
                    resolvedErrorMessage = activationResult.errorMessage ?? resolvedErrorMessage;
                }

                await ReportDeliveryAsync(delivery, activationSuccess, resolvedErrorCode, resolvedErrorMessage, token);

                AddLog(
                    delivery.Key,
                    installResult.output,
                    activationOutput,
                    resolvedErrorCode ?? string.Empty,
                    resolvedErrorMessage ?? string.Empty,
                    activationSuccess);

                if (activationSuccess)
                {
                    _status.Status = "success";
                    _status.ActivationState = "Activated";
                    _status.Message = "Windows activated successfully!";
                    _isActivating = false;
                    
                    Dispatcher.Invoke(() =>
                    {
                        UpdateStatusUI();
                    });
                    
                    return;
                }

                _status.Message = "Key failed. Requesting a new key...";
                UpdateStatusUI();
                await Task.Delay(_config.RateLimitMilliseconds, token);
            }

            throw new OperationCanceledException();
        }

        private async void AddLog(string key, string install, string activate, string errorCode, string errorMessage, bool success)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(_config.ApiKey) && _currentDelivery != null)
                {
                    try
                    {
                        var status = success ? "SUCCESS" : "FAILED";
                        await _apiService.StoreLogAsync(
                            _config.ApiKey,
                            key,
                            status,
                            install ?? string.Empty,
                            activate ?? string.Empty,
                            errorCode,
                            errorMessage,
                            _deviceFingerprint,
                            _currentDelivery.DeliveryToken,
                            CancellationToken.None);
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"AddLog error: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"AddLog error: {ex.Message}");
            }
        }

        private async Task ReportDeliveryAsync(KeyDelivery delivery, bool success, string? errorCode, string? errorMessage, CancellationToken token)
        {
            try
            {
                await _apiService.ReportUsageAsync(
                    _config.ApiKey,
                    delivery.Key,
                    delivery.DeliveryToken,
                    success,
                    errorCode,
                    errorMessage,
                    token);
                
                await RefreshCreditsAsync();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ReportDeliveryAsync error: {ex}");

                Dispatcher.Invoke(() =>
                {
                    ShowErrorDialog(
                        "Reporting Error",
                        "We couldn't sync this activation result with the server. " +
                        "Your Windows status is unchanged, and your API credits will be reconciled on the server side.");
                });
            }
        }


        private async void SaveApiKey_Click(object sender, RoutedEventArgs e)
        {
            string apiKey;
            if (_isKeyVisible && _apiKeyTextBox != null)
            {
                apiKey = _apiKeyTextBox.Text.Trim();
            }
            else
            {
                apiKey = ApiKeyBox.Password.Trim();
            }

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                ShowErrorDialog("Invalid API Key", "Please enter a valid API key.");
                return;
            }
            
            if (SaveButton != null)
            {
                SaveButton.IsEnabled = false;
                SaveButton.Content = "Validating...";
            }

            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                var credits = await _apiService.FetchCreditsAsync(apiKey, cts.Token);
                
                _config.ApiKey = apiKey;
                _configService.Save(_config);
                UpdateApiKeyPreview();
                UpdateStatusUI();
                
                await RefreshCreditsAsync();
                await LoadLogsAsync();
                
                if (SaveButton != null)
                {
                    var originalContent = SaveButton.Content;
                    SaveButton.Content = "Saved";
                    SaveButton.Background = new SolidColorBrush(Color.FromRgb(16, 185, 129));
                    
                    var timer = new System.Windows.Threading.DispatcherTimer();
                    timer.Interval = TimeSpan.FromSeconds(2);
                    timer.Tick += (s, args) =>
                    {
                        timer.Stop();
                        SaveButton.Content = originalContent;
                        SaveButton.Background = new SolidColorBrush(Color.FromRgb(59, 130, 246));
                        SaveButton.IsEnabled = true;
                    };
                    timer.Start();
                }
            }
            catch (OperationCanceledException)
            {
                ShowErrorDialog("API Key Validation Failed", "Request timed out. Please check your internet connection and try again.");
                if (SaveButton != null)
                {
                    SaveButton.Content = "Save Changes";
                    SaveButton.Background = new SolidColorBrush(Color.FromRgb(59, 130, 246));
                    SaveButton.IsEnabled = true;
                }
            }
            catch (Exception ex)
            {
                ShowErrorDialog("API Key Validation Failed", $"Failed to validate API key: {SanitizeErrorMessage(ex.Message)}");
                if (SaveButton != null)
                {
                    SaveButton.Content = "Save Changes";
                    SaveButton.Background = new SolidColorBrush(Color.FromRgb(59, 130, 246));
                    SaveButton.IsEnabled = true;
                }
            }
        }

        private void ToggleKeyVisibility_Click(object sender, RoutedEventArgs e)
        {
            if (_apiKeyBorder == null && ApiKeyBox?.Parent is Border border)
            {
                _apiKeyBorder = border;
            }

            if (_apiKeyBorder == null) return;

            _isKeyVisible = !_isKeyVisible;
            
            if (ToggleKeyVisibilityBtn != null)
            {
                ToggleKeyVisibilityBtn.Content = _isKeyVisible ? "🙈" : "👁";
            }
            
            if (_isKeyVisible)
            {
                if (_apiKeyTextBox == null)
                {
                        _apiKeyTextBox = new TextBox
                        {
                            Background = Brushes.Transparent,
                            BorderThickness = new Thickness(0),
                            Padding = new Thickness(16, 12, 16, 12),
                            FontFamily = new FontFamily("Consolas"),
                        FontSize = 14,
                        Foreground = new SolidColorBrush(Color.FromRgb(243, 244, 246))
                        };
                    }
                    
                if (ApiKeyBox != null)
                {
                    _apiKeyTextBox.Text = ApiKeyBox.Password;
                }
                
                _apiKeyBorder.Child = _apiKeyTextBox;
                    _apiKeyTextBox.Focus();
                }
                else
                {
                if (_apiKeyTextBox != null && ApiKeyBox != null)
                    {
                        ApiKeyBox.Password = _apiKeyTextBox.Text;
                    }
                
                if (ApiKeyBox != null)
                {
                    _apiKeyBorder.Child = ApiKeyBox;
                    ApiKeyBox.Focus();
                }
            }
        }


        private void CopyUsedKey_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(_status.CurrentKey))
            {
                Clipboard.SetText(_status.CurrentKey);
                if (sender is Button button)
                {
                    var originalContent = button.Content;
                    button.Content = "Copied!";
                    var timer = new System.Windows.Threading.DispatcherTimer();
                    timer.Interval = TimeSpan.FromSeconds(2);
                    timer.Tick += (s, args) =>
                    {
                        timer.Stop();
                        button.Content = originalContent;
                    };
                    timer.Start();
                }
            }
        }

        private void ShowErrorDialog(string title, string message)
        {
            var dialog = new ErrorDialog(this, title, SanitizeErrorMessage(message));
            dialog.ShowDialog();
        }

        private static string SanitizeErrorMessage(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
                return "An error occurred. Please try again.";

            var lower = message.ToLowerInvariant();
            if (lower.Contains("no such host") || 
                lower.Contains("could not resolve") ||
                lower.Contains("name resolution") ||
                lower.Contains("dns"))
            {
                return "Unable to connect to the activation server. Please check your internet connection and try again.";
            }

            if (lower.Contains("timeout") || lower.Contains("timed out"))
            {
                return "The connection timed out. Please try again.";
            }

            var result = message;

            result = Regex.Replace(result, @"https?://[^\s\)]+", "***", RegexOptions.IgnoreCase);
            result = Regex.Replace(result, @"\([^)]*[a-zA-Z0-9\-]+\.herokuapp\.com[^)]*\)", "(***)", RegexOptions.IgnoreCase);
            result = Regex.Replace(result, @"[a-zA-Z0-9\-]+\.herokuapp\.com[^\s\)]*", "***", RegexOptions.IgnoreCase);
            result = Regex.Replace(result, @"\([^)]*[a-zA-Z0-9\-]+\.com[^)]*\)", "(***)", RegexOptions.IgnoreCase);
            result = Regex.Replace(result, @"[a-zA-Z0-9\-]+\.com[^\s\)]*", "***", RegexOptions.IgnoreCase);
            result = Regex.Replace(result, @"\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}(:\d+)?", "***");
            result = Regex.Replace(result, @"[a-f0-9]{32,}", "***", RegexOptions.IgnoreCase);

            if (result.Contains("***"))
            {
                if (result.Trim() == "***" || result.Trim().StartsWith("***") || result.Trim() == "(***)")
                {
                    return "A connection error occurred. Please check your internet connection and try again.";
                }
                result = result.Replace("***", "[server]");
            }

            return result;
        }

        private async Task LoadLogsAsync()
        {
            try
            {
                if (LogsContentPanel == null) return;

                Dispatcher.Invoke(() => LogsContentPanel.Children.Clear());

                var allLogs = new List<LogEntry>();

                if (!string.IsNullOrWhiteSpace(_config.ApiKey))
                {
                    try
                    {
                        var apiLogs = await _apiService.FetchLogsAsync(_config.ApiKey, _deviceFingerprint, CancellationToken.None);
                        allLogs.AddRange(apiLogs);
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Failed to fetch logs from API: {ex.Message}");
                    }
                }

                allLogs = allLogs.OrderByDescending(l => l.Timestamp).ToList();

                Dispatcher.Invoke(() =>
                {
                    if (allLogs.Count == 0)
                    {
                        if (NoLogsText != null)
                        {
                            NoLogsText.Visibility = Visibility.Visible;
                        }
                        return;
                    }

                    if (NoLogsText != null)
                    {
                        NoLogsText.Visibility = Visibility.Collapsed;
                    }

                    foreach (var log in allLogs)
                    {
                        try
                        {
                            var logCard = CreateLogCard(log);
                            if (logCard != null)
                            {
                                LogsContentPanel.Children.Add(logCard);
                            }
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"Error creating log card: {ex.Message}");
                        }
                    }
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"LoadLogsAsync error: {ex.Message}");
                Dispatcher.Invoke(() =>
                {
                    if (NoLogsText != null)
                    {
                        NoLogsText.Text = "Unable to load logs.";
                        NoLogsText.Visibility = Visibility.Visible;
                    }
                });
            }
        }

        private Border CreateLogCard(LogEntry log)
        {
            var status = log.Status ?? "FAILED";
            var statusIcon = status == "SUCCESS" ? "✓" : "⚠";

            var hasActualError = status == "FAILED" && 
                (!string.IsNullOrWhiteSpace(log.ErrorCode) || 
                 (!string.IsNullOrWhiteSpace(log.ErrorMessage) && 
                  !log.ErrorMessage.Contains("successfully", StringComparison.OrdinalIgnoreCase) &&
                  !log.ErrorMessage.Contains("activated successfully", StringComparison.OrdinalIgnoreCase)));

            var logCard = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(8, 255, 255, 255)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(51, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(24, 24, 24, 14),
                Margin = new Thickness(0, 0, 0, 16),
                Effect = new DropShadowEffect
                {
                    Color = Colors.Black,
                    BlurRadius = 24,
                    ShadowDepth = 0,
                    Opacity = 0.14
                }
            };

            logCard.PreviewMouseWheel += (s, e) =>
            {
                if (LogsContentScrollViewer != null && e.Delta != 0)
                {
                    var scrollViewer = LogsContentScrollViewer;
                    var delta = e.Delta > 0 ? -120.0 : 120.0;
                    var newOffset = scrollViewer.VerticalOffset + delta;
                    scrollViewer.ScrollToVerticalOffset(Math.Max(0, Math.Min(newOffset, scrollViewer.ScrollableHeight)));
                    e.Handled = true;
                }
            };

            var cardContent = new StackPanel();

            var headerPanel = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            headerPanel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Auto) });
            headerPanel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerPanel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Auto) });

            var statusBadge = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(26, (byte)(status == "SUCCESS" ? 34 : 245), (byte)(status == "SUCCESS" ? 197 : 158), (byte)(status == "SUCCESS" ? 94 : 11))),
                BorderBrush = new SolidColorBrush(Color.FromArgb(51, (byte)(status == "SUCCESS" ? 34 : 245), (byte)(status == "SUCCESS" ? 197 : 158), (byte)(status == "SUCCESS" ? 94 : 11))),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(12, 6, 12, 6),
                Margin = new Thickness(0, 0, 6, 0)
            };
            Grid.SetColumn(statusBadge, 0);
            var statusStack = new StackPanel { Orientation = Orientation.Horizontal };
            statusStack.Children.Add(new TextBlock
            {
                Text = statusIcon,
                FontSize = 14,
                Margin = new Thickness(0, 0, 6, 0),
                VerticalAlignment = VerticalAlignment.Center
            });
            statusStack.Children.Add(new TextBlock
            {
                Text = status,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                FontFamily = new FontFamily("Segoe UI"),
                Foreground = new SolidColorBrush(status == "SUCCESS" 
                    ? Color.FromRgb((byte)27, (byte)158, (byte)75) 
                    : Color.FromRgb((byte)245, (byte)158, (byte)11)),
                VerticalAlignment = VerticalAlignment.Center
            });
            statusBadge.Child = statusStack;
            headerPanel.Children.Add(statusBadge);

            headerPanel.Children.Add(new TextBlock
            {
                Text = log.Timestamp.ToString("yyyy-MM-dd HH:mm:ss"),
                FontSize = 12,
                FontFamily = new FontFamily("Segoe UI"),
                Foreground = new SolidColorBrush(Color.FromRgb(156, 163, 175)),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(12, 0, 12, 0)
            });
            Grid.SetColumn(headerPanel.Children[headerPanel.Children.Count - 1], 1);

            if (!string.IsNullOrWhiteSpace(log.LogId) && !string.IsNullOrWhiteSpace(_config.ApiKey))
            {
                var reportButton = new Button
                {
                    Content = "Report",
                    Style = (Style)FindResource("ModernButton"),
                    Padding = new Thickness(16, 8, 16, 8),
                    FontSize = 12,
                    Margin = new Thickness(12, 0, 0, 0),
                    Tag = log.LogId
                };
                var darkerBlue = new SolidColorBrush(Color.FromRgb(53, 117, 230));
                reportButton.Background = darkerBlue;
                reportButton.Click += async (s, e) =>
                {
                    if (s is Button btn && btn.Tag is string logId)
                    {
                        await ReportLogAsync(logId);
                    }
                };
                Grid.SetColumn(reportButton, 2);
                headerPanel.Children.Add(reportButton);
            }

            cardContent.Children.Add(headerPanel);

            if (!string.IsNullOrWhiteSpace(log.Key))
            {
                var keyPanel = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
                keyPanel.Children.Add(new TextBlock
                {
                    Text = "Key:",
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold,
                    FontFamily = new FontFamily("Segoe UI"),
                    Foreground = new SolidColorBrush(Color.FromRgb(156, 163, 175)),
                    Margin = new Thickness(0, 0, 0, 4)
                });
                keyPanel.Children.Add(new TextBlock
                {
                    Text = log.Key,
                    FontFamily = new FontFamily("Consolas"),
                    FontSize = 13,
                    Foreground = new SolidColorBrush(Color.FromRgb(243, 244, 246))
                });
                cardContent.Children.Add(keyPanel);
            }

            if (status == "SUCCESS" && !string.IsNullOrWhiteSpace(log.ActivateOutput))
            {
                var successPanel = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
                successPanel.Children.Add(new TextBlock
                {
                    Text = "Activation Output:",
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold,
                    FontFamily = new FontFamily("Segoe UI"),
                    Foreground = new SolidColorBrush(Color.FromRgb(156, 163, 175)),
                    Margin = new Thickness(0, 0, 0, 4)
                });
                successPanel.Children.Add(new TextBlock
                {
                    Text = log.ActivateOutput,
                    FontSize = 12,
                    FontFamily = new FontFamily("Segoe UI"),
                    Foreground = new SolidColorBrush(Color.FromRgb(34, 197, 94)),
                    TextWrapping = TextWrapping.Wrap
                });
                cardContent.Children.Add(successPanel);
            }

            if (hasActualError)
            {
                var errorPanel = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
                if (!string.IsNullOrWhiteSpace(log.ErrorCode) && log.ErrorCode != log.ActivateOutput)
                {
                    errorPanel.Children.Add(new TextBlock
                    {
                        Text = $"Error Code: {log.ErrorCode}",
                        FontSize = 12,
                        FontFamily = new FontFamily("Segoe UI"),
                        Foreground = new SolidColorBrush(Color.FromRgb(248, 113, 113)),
                        Margin = new Thickness(0, 0, 0, 4)
                    });
                }
                if (!string.IsNullOrWhiteSpace(log.ErrorMessage) && 
                    log.ErrorMessage != log.ActivateOutput &&
                    !log.ErrorMessage.Contains("successfully", StringComparison.OrdinalIgnoreCase) &&
                    !log.ErrorMessage.Contains("activated successfully", StringComparison.OrdinalIgnoreCase))
                {
                    errorPanel.Children.Add(new TextBlock
                    {
                        Text = $"Error: {log.ErrorMessage}",
                        FontSize = 12,
                        FontFamily = new FontFamily("Segoe UI"),
                        Foreground = new SolidColorBrush(Color.FromRgb(248, 113, 113)),
                        TextWrapping = TextWrapping.Wrap
                    });
                }
                if (errorPanel.Children.Count > 0)
                {
                    cardContent.Children.Add(errorPanel);
                }
            }

            logCard.Child = cardContent;
            return logCard;
        }

        private async void ClearLogsButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                await LoadLogsAsync();
            }
            catch (Exception ex)
            {
                ShowErrorDialog("Error", $"Failed to refresh logs: {SanitizeErrorMessage(ex.Message)}");
            }
        }

        private void OpenSupportEmail_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "mailto:support@key-punch.com",
                    UseShellExecute = true
                });
            }
            catch
            {
            }
        }

        private void LogsContentScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (sender is ScrollViewer scrollViewer && e.Delta != 0)
            {
                var newOffset = scrollViewer.VerticalOffset - (e.Delta / 3.0);
                scrollViewer.ScrollToVerticalOffset(Math.Max(0, Math.Min(newOffset, scrollViewer.ScrollableHeight)));
                e.Handled = true;
            }
        }

        private async Task ReportLogAsync(string logId)
        {
            if (string.IsNullOrWhiteSpace(_config.ApiKey))
            {
                ShowErrorDialog("API Key Required", "Please configure your API key in Settings first.");
                return;
            }

            var dialog = new ReportDialog(this);
            if (dialog.ShowDialog() == true && dialog.WasSubmitted)
            {
                try
                {
                    var success = await _apiService.ReportLogAsync(
                        _config.ApiKey,
                        logId,
                        dialog.SelectedReason,
                        dialog.Description,
                        CancellationToken.None);

                    if (success)
                    {
                        var successDialog = new ErrorDialog(this, "Report Submitted", "Thank you for reporting this issue. We'll review it shortly.");
                        successDialog.ShowDialog();
                    }
                    else
                    {
                        ShowErrorDialog("Report Failed", "Failed to submit report. Please try again.");
                    }
                }
                catch (Exception ex)
                {
                    ShowErrorDialog("Error", $"Failed to submit report: {SanitizeErrorMessage(ex.Message)}");
                }
            }
        }
    }
}

