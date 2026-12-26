using System;
using SecureGateway.Localization;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using Newtonsoft.Json;
using SecureGateway.Services;

namespace SecureGateway.UI.Views
{
    public partial class LoginWindow : Window
    {
        private const int MaxAttempts = 10;
        private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(5);

        private static readonly string LockoutFile = Path.Combine(
            SecureGateway.Platform.AppPaths.DataDir, "lockout.json");

        private readonly AuthService _authService;
        private bool _isSignUpMode;
        private bool _passwordVisible;
        private bool _confirmPasswordVisible;
        private int _failedAttempts;
        private DateTime? _lockoutUntil;
        private DispatcherTimer _countdownTimer;

        public bool IsAuthenticated { get; private set; }

        public LoginWindow(AuthService authService)
        {
            InitializeComponent();
            _authService = authService;
            // The code step belongs to the address whose password was checked: another address starts over.
            TxtEmail.TextChanged += (_, _) => { if (IsCodeMode) { ShowCodePanel(false); TxtStatus.Text = ""; } };

            LoadLockoutState();
            UpdateLockoutUI();

            if (_lockoutUntil.HasValue && _lockoutUntil.Value > DateTime.UtcNow)
                StartCountdownTimer();

            // Pre-fill saved credentials if available
            var saved = _authService.LoadCredentials();
            if (saved != null)
            {
                TxtEmail.Text = saved.Email;
                TxtPassword.Password = saved.Password;
                ChkRememberMe.IsChecked = true;
            }

            TxtEmail.Focus();
        }

        private void OnSignInTabClick(object sender, RoutedEventArgs e)
        {
            _isSignUpMode = false;
            BtnSignInTab.Background = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFrom("#89B4FA")!;
            BtnSignInTab.Foreground = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFrom("#1E1E2E")!;
            BtnSignUpTab.Background = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFrom("#45475A")!;
            BtnSignUpTab.Foreground = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFrom("#A6ADC8")!;
            BtnSubmit.Content = Loc.T("Sign In");
            LblConfirmPassword.Visibility = Visibility.Collapsed;
            GridConfirmPassword.Visibility = Visibility.Collapsed;
            LnkForgotPassword.Visibility = Visibility.Visible;
            if (PanelReset.Visibility == Visibility.Visible) ShowResetPanel(false);
            ShowCodePanel(false);
            TxtStatus.Text = "";
            UpdateLockoutUI();
        }

        private void OnSignUpTabClick(object sender, RoutedEventArgs e)
        {
            _isSignUpMode = true;
            BtnSignUpTab.Background = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFrom("#89B4FA")!;
            BtnSignUpTab.Foreground = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFrom("#1E1E2E")!;
            BtnSignInTab.Background = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFrom("#45475A")!;
            BtnSignInTab.Foreground = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFrom("#A6ADC8")!;
            BtnSubmit.Content = Loc.T("Create Account");
            LblConfirmPassword.Visibility = Visibility.Visible;
            GridConfirmPassword.Visibility = Visibility.Visible;
            LnkForgotPassword.Visibility = Visibility.Collapsed;
            if (PanelReset.Visibility == Visibility.Visible) ShowResetPanel(false);
            ShowCodePanel(false);
            TxtStatus.Text = "";
            UpdateLockoutUI();
        }

        /// <summary>Tunnel started with "connect first", to be adopted by the main window after sign-in.</summary>
        public BootstrapConnector Bootstrap { get; private set; }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            StopCountdownTimer();
            if (!IsAuthenticated && Bootstrap != null)
            {
                var b = Bootstrap;
                Bootstrap = null;
                _ = b.AbandonAsync();
            }
        }

        private void OnNetworkHelpClick(object sender, MouseButtonEventArgs e)
        {
            PanelBootstrap.Visibility = PanelBootstrap.Visibility == Visibility.Visible
                ? Visibility.Collapsed : Visibility.Visible;
        }

        private async void OnBootstrapClick(object sender, RoutedEventArgs e)
        {
            if (Bootstrap != null)
            {
                await Bootstrap.AbandonAsync();
                Bootstrap = null;
            }

            SetLoading(true, "Connecting through server...");
            TxtBootstrapStatus.Text = "";
            var (connector, error) = await BootstrapConnector.TryConnectAsync(
                TxtServerLink.Text, _authService,
                msg => Dispatcher.Invoke(() => TxtBootstrapStatus.Text = Loc.T(msg)));
            SetLoading(false);

            if (connector == null)
            {
                TxtBootstrapStatus.Text = "";
                ShowError(error);
                return;
            }

            Bootstrap = connector;
            TxtBootstrapStatus.Text = Loc.T($"Tunnel up via {connector.Original.Name}. Signing in through it...");

            if (_authService.HasOfflineSession && await _authService.EnsureSessionAsync())
            {
                IsAuthenticated = true;
                DialogResult = true;
                Close();
                return;
            }

            if (!string.IsNullOrWhiteSpace(TxtEmail.Text) && !string.IsNullOrEmpty(GetPassword()))
                OnSubmitClick(sender, e);
            else
                ShowInfo("Connected through the server. Enter your e-mail and password to sign in.");
        }

        private void OnForgotPasswordClick(object sender, MouseButtonEventArgs e)
        {
            if (AuthService.UsesWebPasswordReset)
            {
                if (AuthService.OpenPasswordResetPage())
                    ShowInfo($"Opened {AuthService.PasswordResetUrl} in your browser.\nReset your password there, then sign in here.");
                else
                    ShowError($"Could not open the browser. Visit {AuthService.PasswordResetUrl} to reset your password.");
                return;
            }

            ShowResetPanel(true);
        }

        private void OnBackToSignInClick(object sender, MouseButtonEventArgs e)
        {
            ShowCodePanel(false);
            ShowResetPanel(false);
        }

        private bool IsCodeMode => PanelCode.Visibility == Visibility.Visible;

        /// <summary>The password was right; the account has two-step verification on and waits for the code.</summary>
        private void ShowCodePanel(bool show)
        {
            PanelMain.Visibility = show ? Visibility.Collapsed : Visibility.Visible;
            PanelCode.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            TxtCode.Text = "";
            if (show) TxtCode.Focus();
        }

        private void ShowResetPanel(bool show)
        {
            PanelMain.Visibility = show ? Visibility.Collapsed : Visibility.Visible;
            PanelReset.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            TxtStatus.Text = "";

            if (show)
            {
                TxtResetCode.Text = "";
                TxtNewPassword.Password = "";
                TxtEmail.IsEnabled = true;
                if (string.IsNullOrWhiteSpace(TxtEmail.Text)) TxtEmail.Focus();
                else TxtResetCode.Focus();
            }
            else
            {
                UpdateLockoutUI();
                TxtPassword.Focus();
            }
        }

        private void OnResetKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
                OnApplyResetClick(sender, e);
        }

        private async void OnSendResetClick(object sender, RoutedEventArgs e)
        {
            var email = TxtEmail.Text.Trim();
            if (string.IsNullOrEmpty(email) || !email.Contains('@'))
            {
                ShowError("Enter your account e-mail address above first.");
                TxtEmail.Focus();
                return;
            }

            SetLoading(true, "Sending reset code...");
            var result = await _authService.RequestPasswordResetAsync(email);
            SetLoading(false);

            if (result.IsSuccess)
            {
                ShowInfo(result.Message + "\nEnter the code below along with your new password.");
                TxtResetCode.Focus();
            }
            else
            {
                ShowError(result.Message);
            }
        }

        private async void OnApplyResetClick(object sender, RoutedEventArgs e)
        {
            var email = TxtEmail.Text.Trim();
            var code = TxtResetCode.Text.Trim();
            var newPassword = TxtNewPassword.Password;

            if (string.IsNullOrEmpty(email)) { ShowError("Enter your account e-mail address above."); TxtEmail.Focus(); return; }
            if (string.IsNullOrEmpty(code)) { ShowError("Enter the reset code, or paste the reset link from the e-mail."); TxtResetCode.Focus(); return; }
            if (newPassword.Length < 6) { ShowError("New password must be at least 6 characters."); TxtNewPassword.Focus(); return; }

            SetLoading(true, "Updating password...");
            var result = await _authService.ResetPasswordWithCodeAsync(email, code, newPassword);
            SetLoading(false);

            if (!result.IsSuccess)
            {
                ShowError(result.Message);
                return;
            }

            // A successful reset proves ownership of the account — clear any lockout.
            _failedAttempts = 0;
            _lockoutUntil = null;
            SaveLockoutState();
            StopCountdownTimer();

            ShowResetPanel(false);
            TxtPassword.Password = "";
            TxtPasswordVisible.Text = "";
            ChkRememberMe.IsChecked = false;
            ShowInfo(result.Message);
        }

        private void OnTogglePasswordClick(object sender, RoutedEventArgs e)
        {
            _passwordVisible = !_passwordVisible;
            if (_passwordVisible)
            {
                TxtPasswordVisible.Text = TxtPassword.Password;
                TxtPassword.Visibility = Visibility.Collapsed;
                TxtPasswordVisible.Visibility = Visibility.Visible;
                IconTogglePassword.Text = "\uED1A"; // hide icon
                TxtPasswordVisible.Focus();
                TxtPasswordVisible.CaretIndex = TxtPasswordVisible.Text.Length;
            }
            else
            {
                TxtPassword.Password = TxtPasswordVisible.Text;
                TxtPasswordVisible.Visibility = Visibility.Collapsed;
                TxtPassword.Visibility = Visibility.Visible;
                IconTogglePassword.Text = "\uE7B3"; // eye icon
                TxtPassword.Focus();
            }
        }

        private void OnToggleConfirmPasswordClick(object sender, RoutedEventArgs e)
        {
            _confirmPasswordVisible = !_confirmPasswordVisible;
            if (_confirmPasswordVisible)
            {
                TxtConfirmPasswordVisible.Text = TxtConfirmPassword.Password;
                TxtConfirmPassword.Visibility = Visibility.Collapsed;
                TxtConfirmPasswordVisible.Visibility = Visibility.Visible;
                IconToggleConfirmPassword.Text = "\uED1A";
                TxtConfirmPasswordVisible.Focus();
                TxtConfirmPasswordVisible.CaretIndex = TxtConfirmPasswordVisible.Text.Length;
            }
            else
            {
                TxtConfirmPassword.Password = TxtConfirmPasswordVisible.Text;
                TxtConfirmPasswordVisible.Visibility = Visibility.Collapsed;
                TxtConfirmPassword.Visibility = Visibility.Visible;
                IconToggleConfirmPassword.Text = "\uE7B3";
                TxtConfirmPassword.Focus();
            }
        }

        private string GetPassword()
        {
            return _passwordVisible ? TxtPasswordVisible.Text : TxtPassword.Password;
        }

        private string GetConfirmPassword()
        {
            return _confirmPasswordVisible ? TxtConfirmPasswordVisible.Text : TxtConfirmPassword.Password;
        }

        private void OnInputKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
                OnSubmitClick(sender, e);
        }

        private async void OnSubmitClick(object sender, RoutedEventArgs e)
        {
            // Check lockout
            if (IsLockedOut())
            {
                ShowLockoutMessage();
                return;
            }

            var email = TxtEmail.Text.Trim();
            var password = GetPassword();

            // Validation
            if (string.IsNullOrEmpty(email))
            {
                ShowError("Please enter your email address.");
                return;
            }

            if (string.IsNullOrEmpty(password))
            {
                ShowError("Please enter your password.");
                return;
            }

            if (password.Length < 6)
            {
                ShowError("Password must be at least 6 characters.");
                return;
            }

            if (_isSignUpMode)
            {
                var confirmPassword = GetConfirmPassword();
                if (password != confirmPassword)
                {
                    ShowError("Passwords do not match.");
                    return;
                }
            }

            if (IsCodeMode && string.IsNullOrWhiteSpace(TxtCode.Text))
            {
                ShowError("Enter the 6-digit code from your authenticator app.");
                return;
            }

            // Disable UI during auth
            SetLoading(true);
            TxtStatus.Text = "";

            AuthResult result;
            if (IsCodeMode)
            {
                result = await _authService.SubmitCodeAsync(TxtCode.Text);
            }
            else if (_isSignUpMode)
            {
                result = await _authService.SignUpAsync(email, password);
            }
            else
            {
                bool rememberMe = ChkRememberMe.IsChecked == true;
                result = await _authService.SignInAsync(email, password, rememberMe);
            }

            SetLoading(false);

            if (result.IsSuccess)
            {
                if (result.RequiresConfirmation)
                {
                    ShowInfo(result.Message);
                    OnSignInTabClick(sender, e);
                }
                else
                {
                    // Successful login — reset lockout state
                    _failedAttempts = 0;
                    _lockoutUntil = null;
                    SaveLockoutState();
                    StopCountdownTimer();

                    IsAuthenticated = true;
                    DialogResult = true;
                    Close();
                }
            }
            else if (result.RequiresCode)
            {
                ShowCodePanel(true);
                ShowInfo(result.Message);
            }
            else if (result.IsNetworkError)
            {
                // Login server unreachable — not a wrong password, never counts toward the lockout.
                ShowError(result.Message);
                PanelBootstrap.Visibility = Visibility.Visible;
                UpdateLockoutUI();
            }
            else
            {
                // Count failed sign-in attempts (not sign-up failures)
                if (!_isSignUpMode)
                {
                    _failedAttempts++;
                    SaveLockoutState();

                    if (_failedAttempts >= MaxAttempts)
                    {
                        _lockoutUntil = DateTime.UtcNow.Add(LockoutDuration);
                        SaveLockoutState();
                        StartCountdownTimer();
                        ShowLockoutMessage();
                        UpdateLockoutUI();
                        return;
                    }

                    int remaining = MaxAttempts - _failedAttempts;
                    ShowError($"{result.Message}\n{remaining} attempt{(remaining == 1 ? "" : "s")} remaining before lockout.");
                }
                else
                {
                    ShowError(result.Message);
                }

                UpdateLockoutUI();
            }
        }

        private bool IsLockedOut()
        {
            if (!_lockoutUntil.HasValue)
                return false;

            if (DateTime.UtcNow >= _lockoutUntil.Value)
            {
                // Lockout expired — reset
                _failedAttempts = 0;
                _lockoutUntil = null;
                SaveLockoutState();
                StopCountdownTimer();
                UpdateLockoutUI();
                return false;
            }

            return true;
        }

        private void ShowLockoutMessage()
        {
            if (_lockoutUntil.HasValue)
            {
                var remaining = _lockoutUntil.Value - DateTime.UtcNow;
                if (remaining.TotalSeconds > 0)
                {
                    int mins = (int)remaining.TotalMinutes;
                    int secs = remaining.Seconds;
                    ShowError($"Too many failed attempts. Account locked.\nTry again in {mins}:{secs:D2}.");
                }
            }
        }

        private void UpdateLockoutUI()
        {
            bool locked = IsLockedOut();

            BtnSubmit.IsEnabled = !locked;
            BtnVerify.IsEnabled = !locked;
            TxtCode.IsEnabled = !locked;
            TxtEmail.IsEnabled = !locked;
            TxtPassword.IsEnabled = !locked;
            TxtConfirmPassword.IsEnabled = !locked;

            if (locked)
            {
                ShowLockoutMessage();
                TxtLockoutBar.Visibility = Visibility.Visible;
            }
            else
            {
                TxtLockoutBar.Visibility = Visibility.Collapsed;

                // Show attempt counter if there have been failures
                if (_failedAttempts > 0 && !_isSignUpMode)
                {
                    int remaining = MaxAttempts - _failedAttempts;
                    TxtLockoutBar.Text = Loc.T($"{remaining} attempt{(remaining == 1 ? "" : "s")} remaining");
                    TxtLockoutBar.Foreground = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFrom("#FAB387")!;
                    TxtLockoutBar.Visibility = Visibility.Visible;
                }
            }
        }

        private void StartCountdownTimer()
        {
            StopCountdownTimer();
            _countdownTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _countdownTimer.Tick += (s, e) =>
            {
                if (!IsLockedOut())
                {
                    StopCountdownTimer();
                    TxtStatus.Text = "";
                    UpdateLockoutUI();
                    ShowInfo("Lockout expired. You may try again.");
                }
                else
                {
                    ShowLockoutMessage();
                }
            };
            _countdownTimer.Start();
        }

        private void StopCountdownTimer()
        {
            _countdownTimer?.Stop();
            _countdownTimer = null;
        }

        private void LoadLockoutState()
        {
            try
            {
                if (!File.Exists(LockoutFile)) return;

                var json = File.ReadAllText(LockoutFile);
                var state = JsonConvert.DeserializeObject<LockoutState>(json);
                if (state == null) return;

                _failedAttempts = state.FailedAttempts;

                if (!string.IsNullOrEmpty(state.LockoutUntilUtc))
                {
                    if (DateTime.TryParse(state.LockoutUntilUtc, null,
                        System.Globalization.DateTimeStyles.RoundtripKind, out var parsed))
                    {
                        _lockoutUntil = parsed;
                    }
                }

                // If lockout has expired, reset
                if (_lockoutUntil.HasValue && DateTime.UtcNow >= _lockoutUntil.Value)
                {
                    _failedAttempts = 0;
                    _lockoutUntil = null;
                    SaveLockoutState();
                }
            }
            catch
            {
                _failedAttempts = 0;
                _lockoutUntil = null;
            }
        }

        private void SaveLockoutState()
        {
            try
            {
                var dir = Path.GetDirectoryName(LockoutFile);
                if (dir != null) Directory.CreateDirectory(dir);

                var state = new LockoutState
                {
                    FailedAttempts = _failedAttempts,
                    LockoutUntilUtc = _lockoutUntil?.ToString("o") ?? ""
                };

                File.WriteAllText(LockoutFile, JsonConvert.SerializeObject(state));
            }
            catch { }
        }

        private void ShowError(string message)
        {
            TxtStatus.Foreground = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFrom("#F38BA8")!;
            TxtStatus.Text = Loc.T(message);   // messages here and from AuthService are English
        }

        private void ShowInfo(string message)
        {
            TxtStatus.Foreground = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFrom("#A6E3A1")!;
            TxtStatus.Text = Loc.T(message);
        }

        private void SetLoading(bool loading, string message = "Authenticating...")
        {
            BtnSubmit.IsEnabled = !loading;
            BtnVerify.IsEnabled = !loading;
            TxtCode.IsEnabled = !loading;
            TxtEmail.IsEnabled = !loading;
            TxtPassword.IsEnabled = !loading;
            TxtConfirmPassword.IsEnabled = !loading;
            BtnSendReset.IsEnabled = !loading;
            BtnApplyReset.IsEnabled = !loading;
            TxtResetCode.IsEnabled = !loading;
            TxtNewPassword.IsEnabled = !loading;
            BtnBootstrap.IsEnabled = !loading;
            TxtServerLink.IsEnabled = !loading;
            TxtLoading.Text = Loc.T(message);
            TxtLoading.Visibility = loading ? Visibility.Visible : Visibility.Collapsed;
        }

        private class LockoutState
        {
            public int FailedAttempts { get; set; }
            public string LockoutUntilUtc { get; set; } = "";
        }
    }
}
