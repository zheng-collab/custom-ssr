using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;
using Avalonia.VisualTree;
using SecureGateway.Mac;
using SecureGateway.Mac.Platform;
using SecureGateway.Mac.Views;
using SecureGateway.Models;
using SecureGateway.Services;

namespace SecureGateway.Mac.Smoke
{
    /// <summary>
    /// Headless smoke test: instantiates and renders every window of the macOS app without a
    /// display server. The main thread is the UI thread here, so everything is synchronous and
    /// the dispatcher is pumped by hand (awaiting on this thread would deadlock).
    /// </summary>
    internal static class Program
    {
        private static int _failures;

        public static int Main(string[] args)
        {
            var outDir = args.Length > 0 ? args[0] : Path.Combine(Path.GetTempPath(), "sg-mac-smoke");
            Directory.CreateDirectory(outDir);

            AppBuilder.Configure<App>()
                .UseSkia()
                .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
                .SetupWithoutStarting();

            Run(outDir);

            Console.WriteLine(_failures == 0 ? "SMOKE OK" : $"SMOKE FAILED ({_failures} failure(s))");
            return _failures == 0 ? 0 : 1;
        }

        private static void Run(string outDir)
        {
            // English checks first, whatever the machine's language; Chinese is checked at the end.
            SecureGateway.Localization.Loc.Init(SecureGateway.Localization.UiLanguage.English);
            var auth = new AuthService(new MacCredentialStore());

            Check("LoginWindow", () =>
            {
                var w = new LoginWindow(auth);
                w.Show();
                Pump();
                Expect(w.FindControl<TextBox>("TxtEmail") != null, "TxtEmail present");
                Expect(w.FindControl<Button>("BtnSubmit") != null, "BtnSubmit present");
                Snapshot(w, Path.Combine(outDir, "login.png"));

                var vm = (SecureGateway.UI.ViewModels.LoginViewModel)w.DataContext;
                vm.IsResetMode = true;
                Pump();
                Snapshot(w, Path.Combine(outDir, "login-reset.png"));

                vm.IsResetMode = false;
                vm.IsSignUpMode = true;
                Pump();
                Snapshot(w, Path.Combine(outDir, "login-signup.png"));

                // "Connect first" panel for restricted networks.
                vm.IsSignUpMode = false;
                vm.ToggleNetworkHelp();
                Pump();
                Expect(vm.IsNetworkBlocked, "network-help panel toggles on");
                Snapshot(w, Path.Combine(outDir, "login-bootstrap.png"));
                w.Close();
                Pump();
            });

            Check("Two-step verification: password, then the code", () =>
            {
                var server = new FakeAuthServer();
                var shared = typeof(HttpClients).GetField("_shared", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
                var real = shared.GetValue(null);
                shared.SetValue(null, new System.Net.Http.HttpClient(server));
                try
                {
                    var w = new LoginWindow(auth);
                    w.Show();
                    Pump();
                    var vm = (SecureGateway.UI.ViewModels.LoginViewModel)w.DataContext;
                    bool signedIn = false;
                    vm.Authenticated += (_, _) => signedIn = true;
                    void Submit() { var t = vm.SubmitAsync(); for (int i = 0; i < 100 && !t.IsCompleted; i++) Pump(1); Expect(t.IsCompleted, "submit finished"); }

                    vm.Email = "two@test"; vm.Password = "right-password";
                    Submit();
                    Expect(vm.IsCodeMode && !vm.IsMainMode && !signedIn, "right password with an authenticator app: the code is asked, not signed in");
                    Expect(!vm.HasLockoutText && !vm.StatusIsError, "asking for the code is not a failed attempt");
                    Expect(!server.Calls.Any(c => c.Contains("/profiles")), "permissions are not looked up before the code");
                    Pump();
                    Expect(w.FindControl<TextBox>("TxtCode")!.IsEffectivelyVisible && !w.FindControl<Button>("BtnSubmit")!.IsEffectivelyVisible, "code field shown, password form hidden");
                    Snapshot(w, Path.Combine(outDir, "login-code.png"));

                    Submit();
                    Expect(vm.StatusIsError && !server.Calls.Any(c => c.Contains("/verify")), "an empty code is not sent");
                    vm.Code = "000000";
                    Submit();
                    Expect(vm.IsCodeMode && vm.StatusMessage.StartsWith("Invalid TOTP code entered") && vm.HasLockoutText && !signedIn, "wrong code: stays on the code step and counts as an attempt");
                    vm.Email = "one@test";
                    Expect(vm.IsMainMode && !vm.IsCodeMode, "another e-mail during the code step: back to the password");
                    vm.Email = "two@test";
                    Submit();
                    Expect(vm.IsCodeMode, "the code is asked again after the password");
                    vm.Code = "123 456";
                    Submit();
                    Expect(signedIn && server.Calls.Last(c => c.Contains("/profiles")).EndsWith("Bearer " + FakeAuthServer.Token(2)), "right code: signed in with the stepped-up session");
                    w.Close();
                    Pump();

                    AuthResult Direct(string email) => Task.Run(() => auth.SignInAsync(email, "right-password")).GetAwaiter().GetResult();
                    Expect(Direct("one@test").IsSuccess, "no authenticator app: signed in with the password alone, as before");
                    Expect(Direct("setup@test").IsSuccess, "an authenticator app that was never confirmed asks for nothing");
                    Expect(!Task.Run(() => auth.SubmitCodeAsync("123456")).GetAwaiter().GetResult().IsSuccess, "a code without a password step is refused");
                }
                finally
                {
                    Task.Run(() => auth.SignOutAsync()).GetAwaiter().GetResult();
                    shared.SetValue(null, real);
                }
            });

            Check("Share link + QR", () =>
            {
                var ss = new ServerProfile { Name = "Vultr (SS)", Address = "203.0.113.5", Port = 8388,
                    Protocol = ProxyProtocol.Shadowsocks, SsPassword = "Ab+/cd12==", SsEncryption = ShadowsocksEncryption.Aes256Gcm };
                var ssLink = SecureGateway.Utils.ShareLinkParser.ToLink(ss);
                var back = SecureGateway.Utils.ShareLinkParser.Parse(ssLink);
                Expect(back != null && back.Address == ss.Address && back.Port == ss.Port && back.SsPassword == ss.SsPassword
                       && back.SsEncryption == ss.SsEncryption && back.Name == ss.Name, "ss:// link round-trips (" + ssLink[..20] + "…)");

                var vm = new ServerProfile { Name = "Tokyo", Address = "vpn.example.com", Port = 443, Protocol = ProxyProtocol.V2Ray,
                    V2RayUserId = "5e2f0b5c-1234-4a1b-9c2d-abcdef012345", V2RayTransport = V2RayTransport.WebSocket,
                    V2RayPath = "/ws", V2RayTls = true, V2RaySni = "vpn.example.com" };
                var vmLink = SecureGateway.Utils.ShareLinkParser.ToLink(vm);
                var back2 = SecureGateway.Utils.ShareLinkParser.Parse(vmLink);
                Expect(back2 != null && back2.V2RayUserId == vm.V2RayUserId && back2.V2RayTransport == V2RayTransport.WebSocket
                       && back2.V2RayTls && back2.V2RayPath == "/ws" && back2.Port == 443, "vmess:// link round-trips");

                var png = SecureGateway.Utils.QrCode.Png(ssLink);
                Expect(png != null && png.Length > 500 && png[0] == 0x89 && png[1] == (byte)'P', $"QR renders to PNG ({png?.Length ?? 0} bytes)");

                var w = new ShareLinkWindow(ss, ssLink, png);
                w.Show();
                Pump();
                Snapshot(w, Path.Combine(outDir, "share-qr.png"));
                w.Close();
                Pump();
            });

            Check("Bootstrap logic (no network needed)", () =>
            {
                var t1 = SecureGateway.Services.BootstrapConnector.TryConnectAsync("not a link", auth).GetAwaiter().GetResult();
                Expect(t1.connector == null && t1.error.Contains("not a supported"), "rejects a non-link");

                var t2 = SecureGateway.Services.BootstrapConnector.TryConnectAsync("ss://@@@", auth).GetAwaiter().GetResult();
                Expect(t2.connector == null && t2.error.Contains("could not be parsed"), "rejects a malformed link");

                SecureGateway.Services.SharedServerService.ClearCache();
                var t3 = SecureGateway.Services.BootstrapConnector.TryConnectAsync("", auth).GetAwaiter().GetResult();
                Expect(t3.connector == null && (t3.error.Contains("No server is saved") || t3.error.Contains("engine") || t3.error.Contains("v2ray")),
                    "no link + no saved server -> clear error (" + t3.error + ")");

                var ssl = new System.Net.Http.HttpRequestException("The SSL connection could not be established",
                    new System.Security.Authentication.AuthenticationException("boom"));
                Expect(SecureGateway.Services.AuthService.IsNetworkError(ssl), "SSL failure classified as network error");
                Expect(!SecureGateway.Services.AuthService.IsNetworkError(new InvalidOperationException("x")), "logic error not classified as network");

                // Sign-in on a restricted network reads the user id / e-mail from the token locally
                // (the SDK call that used to do this bypasses the tunnel and is reset). A real
                // Supabase access token is a JWT: header.payload.signature, each segment base64url.
                static string B64Url(string s) => Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(s))
                    .TrimEnd('=').Replace('+', '-').Replace('/', '_');
                var jwt = B64Url("{\"alg\":\"HS256\",\"typ\":\"JWT\"}") + "." +
                          B64Url("{\"sub\":\"dca40ddd-b767-4433-8389-656eb0f2d732\",\"email\":\"staff@fourthzodiac.com\",\"role\":\"authenticated\"}") +
                          ".sig_not_verified";
                var (uid, mail) = SecureGateway.Services.AuthService.ReadJwtClaims(jwt);
                Expect(uid == "dca40ddd-b767-4433-8389-656eb0f2d732" && mail == "staff@fourthzodiac.com",
                    "JWT claims read locally (sub + email)");
                var (nuid, nmail) = SecureGateway.Services.AuthService.ReadJwtClaims("not-a-jwt");
                Expect(nuid == null && nmail == null, "garbage token -> no claims, no crash");
            });

            Check("Routing rules (split tunnel)", () =>
            {
                var global = SecureGateway.Core.Engines.V2RayEngine.BuildRoutingRules(new RoutingOptions());
                var globalJson = global.ToString();
                Expect(!globalJson.Contains("geosite:cn") && !globalJson.Contains("geoip:cn"), "Global: no China-direct rules");
                Expect(globalJson.Contains("geosite:private") && globalJson.Contains("geoip:private"), "Global: LAN stays direct");

                var cfg = new AppConfig { ProxyMode = ProxyMode.Rule, DirectDomains = new System.Collections.Generic.List<string>
                    { " https://www.chase.com/login ", "Netflix.com", "*.example.org", "10.0.0.0/8", "203.0.113.7", "geosite:apple", "", "# comment", "netflix.com" } };
                var rule = SecureGateway.Core.Engines.V2RayEngine.BuildRoutingRules(RoutingOptions.From(cfg));
                var ruleJson = rule.ToString();
                Expect(ruleJson.Contains("geosite:cn") && ruleJson.Contains("geoip:cn"), "Rule-Based: China-direct rules present");
                var (domains, ips) = SecureGateway.Core.Engines.V2RayEngine.SplitDirectEntries(cfg.DirectDomains);
                Expect(domains.SequenceEqual(new[] { "domain:www.chase.com", "domain:netflix.com", "domain:example.org", "geosite:apple" }),
                    "bypass list: URLs/wildcards normalised, duplicates dropped (" + string.Join(" ", domains) + ")");
                Expect(ips.SequenceEqual(new[] { "10.0.0.0/8", "203.0.113.7" }), "bypass list: IPs and CIDRs become ip rules");
                // user bypass rules must come before the China rules and after the LAN rules
                int lan = ruleJson.IndexOf("geoip:private"), user = ruleJson.IndexOf("domain:netflix.com"), cn = ruleJson.IndexOf("geosite:cn");
                Expect(lan < user && user < cn, "rule order: LAN -> bypass list -> China");

                Expect(RoutingOptions.From(cfg).Equals(RoutingOptions.From(cfg)), "RoutingOptions equality (same config)");
                Expect(!RoutingOptions.From(cfg).Equals(RoutingOptions.From(new AppConfig { ProxyMode = ProxyMode.Global })), "RoutingOptions inequality (mode changed)");
            });

            Check("Leftover proxy detection", () =>
            {
                Func<int, bool> nothingListens = _ => false, all = _ => true;
                Expect(SecureGateway.Platform.ProxyLeftover.IsStale("127.0.0.1:10809", nothingListens), "127.0.0.1 port with nothing listening = leftover");
                Expect(SecureGateway.Platform.ProxyLeftover.IsStale("localhost:10809", nothingListens), "localhost form recognised");
                Expect(!SecureGateway.Platform.ProxyLeftover.IsStale("127.0.0.1:10809", all), "a local proxy that still answers is left alone");
                Expect(!SecureGateway.Platform.ProxyLeftover.IsStale("proxy.company.com:8080", nothingListens), "company proxy never touched");
                Expect(!SecureGateway.Platform.ProxyLeftover.IsStale("", nothingListens) && !SecureGateway.Platform.ProxyLeftover.IsStale(null, nothingListens), "empty setting ignored");
                Expect(SecureGateway.Platform.ProxyLeftover.LocalPort("http=127.0.0.1:10809;https=127.0.0.1:10809") == 10809, "per-protocol form parsed");
                var info = SecureGateway.Mac.Platform.MacSystemProxyService.ParseProxyInfo("Enabled: Yes\nServer: 127.0.0.1\nPort: 10809\nAuthenticated Proxy Enabled: 0\n");
                Expect(info.enabled && info.server == "127.0.0.1" && info.port == "10809", "macOS networksetup output parsed");
                var off = SecureGateway.Mac.Platform.MacSystemProxyService.ParseProxyInfo("Enabled: No\nServer:\nPort: 0\n");
                Expect(!off.enabled, "macOS disabled proxy parsed");
            });

            Check("ServerEditWindow", () =>
            {
                var w = new ServerEditWindow(new ServerProfile { Name = "Test", Address = "203.0.113.5" });
                w.Show();
                Pump();
                Expect(w.FindControl<ComboBox>("CmbProtocol")?.ItemCount == 2, "protocol combo populated");
                Snapshot(w, Path.Combine(outDir, "server-edit.png"));

                w.FindControl<ComboBox>("CmbProtocol")!.SelectedItem = ProxyProtocol.Shadowsocks;
                Pump();
                Expect(w.FindControl<StackPanel>("ShadowsocksPanel")!.IsVisible, "SS panel shown after protocol switch");
                Snapshot(w, Path.Combine(outDir, "server-edit-ss.png"));
                w.Close();
                Pump();
            });

            Check("MessageWindow", () =>
            {
                var owner = new Window { Width = 300, Height = 200 };
                owner.Show();
                Pump();

                var t = MessageWindow.ShowAsync(owner, "Test", "Hello from the smoke test.", MessageWindow.Kind.Warning);
                Pump();
                var win = owner.OwnedWindows.FirstOrDefault(x => x.Title == "Test");
                Expect(win != null, "message window opened as a dialog");
                Snapshot(win, Path.Combine(outDir, "message.png"));
                win?.Close();
                Pump();
                Expect(t.IsCompleted, "ShowAsync completes when the dialog closes");

                var confirm = MessageWindow.ConfirmAsync(owner, "Confirm", "Delete server 'Test'?");
                Pump();
                var cw = owner.OwnedWindows.FirstOrDefault(x => x.Title == "Confirm");
                Expect(cw != null, "confirm window opened as a dialog");
                Snapshot(cw, Path.Combine(outDir, "confirm.png"));
                cw?.Close();
                Pump();
                Expect(confirm.IsCompleted && confirm.Result == false, "closing confirm without choosing returns false");
                owner.Close();
                Pump();
            });

            Check("MainWindow", () =>
            {
                var w = new MainWindow(auth, (App)Application.Current);
                w.Show();
                Pump(6);
                Expect(w.FindControl<ListBox>("LogListBox") != null, "LogListBox present");
                Expect(w.ViewModel.LogEntries.Count > 0, "log has entries after startup");
                Snapshot(w, Path.Combine(outDir, "main-dashboard.png"));

                var tabs = w.GetVisualDescendants().OfType<TabControl>().FirstOrDefault();
                Expect(tabs != null && tabs.ItemCount == 4, "four tabs");
                if (tabs != null)
                {
                    for (int i = 1; i < tabs.ItemCount; i++)
                    {
                        tabs.SelectedIndex = i;
                        Pump();
                        Snapshot(w, Path.Combine(outDir, $"main-tab{i}.png"));
                    }
                }

                // Home in its other states: with servers, and connected (set directly; no network here).
                var vmw = w.ViewModel;
                Expect(vmw.ConnectButtonText == "Connect" && vmw.StatusHeadline == "Not connected", "idle wording");
                vmw.Servers.Add(new ServerProfile { Name = "Vultr (SS)", Address = "149.248.11.216", Port = 8388, Protocol = ProxyProtocol.Shadowsocks, IsShared = true });
                vmw.Servers.Add(new ServerProfile { Name = "US Office (via NucBox)", Address = "149.248.11.216", Port = 8389, Protocol = ProxyProtocol.Shadowsocks,
                    IsShared = true, Remarks = "exits from the office connection; works while the office box is on" });
                vmw.SelectedServer = vmw.Servers[0];
                Expect(vmw.HasServers, "HasServers follows the list");
                if (tabs != null) tabs.SelectedIndex = 1;
                Pump();
                Snapshot(w, Path.Combine(outDir, "main-servers-filled.png"));
                if (tabs != null) tabs.SelectedIndex = 0;
                vmw.IsConnected = true; vmw.StatusText = "Connected to 149.248.11.216:8388"; vmw.Latency = "182 ms";
                vmw.DownloadSpeed = "12.4 MB"; vmw.UploadSpeed = "1.1 MB"; vmw.ConnectionDuration = "00:14:05";
                Pump();
                Expect(vmw.ConnectButtonText == "Disconnect" && vmw.StatusHeadline == "Connected", "connected wording");
                Expect(w.FindControl<Button>("BtnConnect")?.Classes.Contains("disconnect") == true, "Disconnect button uses the outlined style");
                Expect(w.FindControl<ComboBox>("CmbServer")?.IsEnabled == false, "server picker locked while connected");
                Snapshot(w, Path.Combine(outDir, "main-connected.png"));
                vmw.ProxyMode = SecureGateway.Models.ProxyMode.Global;
                Expect(vmw.ModeDescription.StartsWith("Everything"), "mode description follows the selected mode");
                vmw.ProxyMode = SecureGateway.Models.ProxyMode.Rule;
                vmw.IsConnected = false;
                Pump();

                // Exercise a couple of commands that don't need the network.
                w.ViewModel.ClearLogCommand.Execute(null);
                Expect(w.ViewModel.LogEntries.Count == 0, "Clear Log empties the list");
                Expect(w.ViewModel.ConnectCommand.CanExecute(null) == (w.ViewModel.SelectedServer != null || true), "connect command evaluable");

                w.ShutdownCleanup();
                w.ForceClose();
                Pump();
            });

            Check("Chinese interface: every string has a translation", () =>
            {
                var L = typeof(SecureGateway.Localization.Loc);
                SecureGateway.Localization.Loc.Init(SecureGateway.Localization.UiLanguage.Chinese);
                var root = FindRepoRoot();
                var missing = new System.Collections.Generic.SortedSet<string>();
                bool Translated(string english) => SecureGateway.Localization.Loc.T(english) != english;
                // Interpolated C# strings: holes become sample values, then the pattern must match.
                string Sample(string interpolated) =>
                    System.Text.RegularExpressions.Regex.Replace(interpolated, @"\{[^{}]+\}", "X1").Replace("\\n", "\n");

                int xamlKeys = 0, codeKeys = 0, sinkKeys = 0;
                var xamlFiles = Directory.GetFiles(Path.Combine(root, "src"), "*.xaml", SearchOption.AllDirectories)
                    .Concat(Directory.GetFiles(Path.Combine(root, "src"), "*.axaml", SearchOption.AllDirectories))
                    .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"));
                foreach (var f in xamlFiles)
                    foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(f), @"\{loc:T '([^']*)'\}"))
                    { xamlKeys++; if (!Translated(m.Groups[1].Value)) missing.Add($"{Path.GetFileName(f)}: {m.Groups[1].Value}"); }

                // Loc.T("...") / Loc.T($"...") in code, plus literals handed to the message sinks.
                var sinks = new System.Text.RegularExpressions.Regex(
                    @"(?:Loc\.T\(|StatusText = |ShowError\(|ShowInfo\(|SetBusy\(true, |SetLoading\(true, |AuthResult\.(?:Failure|NetworkFailure|Success)\(|SetStatus\(EngineStatus\.\w+,\s*|ShowMessageAsync\([^,]+,\s*|ShowMessageAsync\(|ConfirmAsync\(|progress\?\.Invoke\(|LockoutText = |BootstrapStatus = )(\$?)""((?:[^""\\]|\\.)*)""(?:\s*\+\s*\$?""((?:[^""\\]|\\.)*)"")*");
                var codeFiles = Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
                    .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.EndsWith("Loc.cs"));
                foreach (var f in codeFiles)
                    foreach (System.Text.RegularExpressions.Match m in sinks.Matches(File.ReadAllText(f)))
                    {
                        // "a" + "b" literals are one message at run time.
                        var text = m.Groups[2].Value + string.Concat(m.Groups[3].Captures.Select(c => c.Value));
                        if (text.Length == 0) continue;
                        // Holes that contain quotes (plural "attempt(s)") cut the literal short; those are
                        // checked with real values below instead.
                        if (text.EndsWith("? ")) continue;
                        if (m.Value.StartsWith("Loc.T(")) codeKeys++; else sinkKeys++;
                        var sample = m.Groups[1].Value == "$" ? Sample(text) : text.Replace("\\n", "\n");
                        if (!Translated(sample)) missing.Add($"{Path.GetFileName(f)}: {text}");
                    }
                Console.WriteLine($"  checked {xamlKeys} window texts, {codeKeys} Loc.T calls, {sinkKeys} message literals");
                foreach (var miss in missing) Console.WriteLine($"  missing: {miss}");
                Expect(missing.Count == 0, $"no untranslated strings ({missing.Count} missing)");

                // Patterns: names stay, the words around them translate, nested messages translate too.
                Expect(SecureGateway.Localization.Loc.T("Delete server 'Vultr (SS)'?") == "删除服务器“Vultr (SS)”？", "pattern with a name");
                Expect(SecureGateway.Localization.Loc.T("Connected to 149.248.11.216:8388 via Shadowsocks (Aes256Gcm)") == "已通过 Shadowsocks (Aes256Gcm) 连接到 149.248.11.216:8388",
                       "longest pattern wins (" + SecureGateway.Localization.Loc.T("Connected to 149.248.11.216:8388 via Shadowsocks (Aes256Gcm)") + ")");
                Expect(SecureGateway.Localization.Loc.T("Invalid login credentials\n2 attempts remaining before lockout.") == "邮箱或密码错误\n还剩 2 次尝试机会，之后将被锁定。", "nested message translated");
                Expect(SecureGateway.Localization.Loc.T("some unknown engine text") == "some unknown engine text", "unknown text falls back to English");
                Expect(SecureGateway.Localization.Loc.T("1 attempt remaining") == "还剩 1 次尝试机会" &&
                       SecureGateway.Localization.Loc.T("3 attempts remaining") == "还剩 3 次尝试机会", "attempts remaining, singular and plural");
            });

            Check("Chinese interface renders", () =>
            {
                SecureGateway.Localization.Loc.Init(SecureGateway.Localization.UiLanguage.Chinese);
                var w = new MainWindow(auth, (App)Application.Current);
                w.Show();
                Pump(6);
                var vm = w.ViewModel;
                vm.Servers.Add(new ServerProfile { Name = "Vultr (SS)", Address = "149.248.11.216", Port = 8388, Protocol = ProxyProtocol.Shadowsocks, IsShared = true });
                vm.SelectedServer = vm.Servers[0];
                vm.StatusText = "Disconnected";
                Pump();
                Expect(vm.ConnectButtonText == "连接" && vm.StatusHeadline == "未连接", "Home wording in Chinese");
                Expect(vm.StatusDetail == "", "repeated status hidden in Chinese too");
                Snapshot(w, Path.Combine(outDir, "zh-home.png"));
                var tabs = w.GetVisualDescendants().OfType<TabControl>().FirstOrDefault();
                if (tabs != null)
                {
                    tabs.SelectedIndex = 1; Pump(); Snapshot(w, Path.Combine(outDir, "zh-servers.png"));
                    tabs.SelectedIndex = 2; Pump(); Snapshot(w, Path.Combine(outDir, "zh-settings.png"));
                }
                vm.IsConnected = true; vm.StatusText = "Connected to 149.248.11.216:8388 via Shadowsocks (Aes256Gcm)";
                if (tabs != null) tabs.SelectedIndex = 0;
                Pump();
                Expect(vm.StatusDetail.StartsWith("已通过"), "engine status translated");
                Snapshot(w, Path.Combine(outDir, "zh-connected.png"));
                vm.IsConnected = false;
                w.ShutdownCleanup(); w.ForceClose(); Pump();

                var login = new LoginWindow(auth);
                login.Show(); Pump();
                Snapshot(login, Path.Combine(outDir, "zh-login.png"));
                login.Close(); Pump();
                SecureGateway.Localization.Loc.Init(SecureGateway.Localization.UiLanguage.English);
            });
        }

        /// <summary>The login server's answers for one sign-in (made-up accounts, code 123456).</summary>
        private class FakeAuthServer : System.Net.Http.HttpMessageHandler
        {
            public readonly System.Collections.Generic.List<string> Calls = new();

            public static string Token(int step) =>
                "h." + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($"{{\"sub\":\"u1\",\"email\":\"two@test\",\"aal\":\"aal{step}\"}}")).TrimEnd('=') + ".s";

            protected override async Task<System.Net.Http.HttpResponseMessage> SendAsync(System.Net.Http.HttpRequestMessage request, CancellationToken ct)
            {
                var path = request.RequestUri!.PathAndQuery;
                var body = request.Content == null ? "" : await request.Content.ReadAsStringAsync(ct);
                lock (Calls) Calls.Add($"{path} {request.Headers.Authorization}");
                string Session(int step, string factors) => $"{{\"access_token\":\"{Token(step)}\",\"refresh_token\":\"r{step}\",\"user\":{{\"id\":\"u1\"{factors}}}}}";
                string Factor(string status) => $",\"factors\":[{{\"id\":\"f1\",\"factor_type\":\"totp\",\"status\":\"{status}\"}}]";
                bool first = request.Headers.Authorization?.Parameter == Token(1);

                if (path.Contains("grant_type=password"))
                    return Json(200, Session(1, body.Contains("two@test") ? Factor("verified") : body.Contains("setup@test") ? Factor("unverified") : ""));
                if (path.EndsWith("/factors/f1/challenge") && first) return Json(200, "{\"id\":\"c1\"}");
                if (path.EndsWith("/factors/f1/verify") && first && body.Contains("\"challenge_id\":\"c1\""))
                    return body.Contains("\"code\":\"123456\"") ? Json(200, Session(2, "")) : Json(422, "{\"code\":422,\"error_code\":\"mfa_verification_failed\",\"msg\":\"Invalid TOTP code entered\"}");
                if (path.Contains("/rest/v1/profiles")) return Json(200, "[{\"permissions\":[\"gateway.access\"]}]");
                return Json(404, "{}");
            }

            private static System.Net.Http.HttpResponseMessage Json(int status, string body) =>
                new((System.Net.HttpStatusCode)status) { Content = new System.Net.Http.StringContent(body, System.Text.Encoding.UTF8, "application/json") };
        }

        private static string FindRepoRoot()
        {
            var d = new DirectoryInfo(AppContext.BaseDirectory);
            while (d != null && !File.Exists(Path.Combine(d.FullName, "SecureGateway.sln"))) d = d.Parent;
            return d?.FullName ?? Directory.GetCurrentDirectory();
        }

        private static void Pump(int cycles = 3)
        {
            for (int i = 0; i < cycles; i++)
            {
                Thread.Sleep(40);
                Dispatcher.UIThread.RunJobs();
                AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            }
        }

        private static void Snapshot(Window w, string path)
        {
            if (w == null) return;
            try
            {
                using var frame = w.CaptureRenderedFrame();
                if (frame == null) { Console.WriteLine($"  (no frame for {Path.GetFileName(path)})"); return; }
                using (var fs = File.Create(path))
                    frame.Save(fs);
                var size = new FileInfo(path).Length;
                Console.WriteLine($"  snapshot {Path.GetFileName(path)} {frame.PixelSize.Width}x{frame.PixelSize.Height} ({size / 1024} KB)");
                if (size < 1024) { Console.WriteLine("  FAIL snapshot file is empty"); _failures++; }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  snapshot failed: {ex.Message}");
            }
        }

        private static void Expect(bool condition, string what)
        {
            Console.WriteLine($"  {(condition ? "ok  " : "FAIL")} {what}");
            if (!condition) _failures++;
        }

        private static void Check(string name, Action body)
        {
            Console.WriteLine($"[{name}]");
            try { body(); }
            catch (Exception ex)
            {
                _failures++;
                Console.WriteLine($"  EXCEPTION: {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
            }
        }
    }
}
