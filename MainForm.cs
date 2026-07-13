using System;
using SharpHook;
using SharpHook.Data;

using Form = Eto.Forms.Form;
using UITimer = Eto.Forms.UITimer;
using Bitmap = Eto.Drawing.Bitmap;
using Graphics = Eto.Drawing.Graphics;
using Padding = Eto.Drawing.Padding;
using Font = Eto.Drawing.Font;
using FontStyle = Eto.Drawing.FontStyle;
using Fonts = Eto.Drawing.Fonts;
using Label = Eto.Forms.Label;
using TableLayout = Eto.Forms.TableLayout;
using TableRow = Eto.Forms.TableRow;
using Size = Eto.Drawing.Size;
using Colors = Eto.Drawing.Colors;
using PixelFormat = Eto.Drawing.PixelFormat;
using WindowState = Eto.Forms.WindowState;
using TrayIndicator = Eto.Forms.TrayIndicator;
using ContextMenu = Eto.Forms.ContextMenu;
using ButtonMenuItem = Eto.Forms.ButtonMenuItem;
using Application = Eto.Forms.Application;
using MessageBox = Eto.Forms.MessageBox;
using MessageBoxType = Eto.Forms.MessageBoxType;
using StackLayout = Eto.Forms.StackLayout;
using Orientation = Eto.Forms.Orientation;
using RadioButton = Eto.Forms.RadioButton;
using DropDown = Eto.Forms.DropDown;
using Button = Eto.Forms.Button;
using Dialog = Eto.Forms.Dialog;
using HorizontalAlignment = Eto.Forms.HorizontalAlignment;

namespace devtime
{
    public class MainForm : Form
    {
        private Bitmap? _iconA;
        private Bitmap? _iconB;
        private bool _isIconAActive = true;
        private TrayIndicator? _trayIndicator;
        private TaskPoolGlobalHook? _hook;
        private bool _isMessageBoxOpen = false;
        private bool _isQuitting = false;

        private UITimer? _timer;
        private DateTime? _startTime;
        private int _timerState = 0; // 0 = Cleared/Ready, 1 = Running, 2 = Stopped

        private RadioButton? _radio1;
        private RadioButton? _radio2;
        private DropDown? _dropDown;
        private Button? _settingsButton;
        private Label? _timeLabel;
        private Button? _startButton;

        private bool IsWindowFocused()
        {
            return HasFocus || 
                   (_timeLabel?.HasFocus ?? false) || 
                   (_startButton?.HasFocus ?? false) || 
                   (_settingsButton?.HasFocus ?? false) || 
                   (_dropDown?.HasFocus ?? false) || 
                   (_radio1?.HasFocus ?? false) || 
                   (_radio2?.HasFocus ?? false);
        }

        public MainForm()
        {
            // Set up basic window properties
            Title = "Hello World App";
            ClientSize = new Size(320, 310);
            
            // 1. Radio buttons
            _radio1 = new RadioButton { Text = "Radio 1", Checked = true };
            _radio2 = new RadioButton(_radio1) { Text = "Radio 2" };
            
            var radioLayout = new StackLayout
            {
                Orientation = Orientation.Horizontal,
                Spacing = 10,
                Items = { null, _radio1, _radio2, null }
            };

            // 2. Dropdown
            _dropDown = new DropDown();
            _dropDown.Items.Add("project_a");
            _dropDown.Items.Add("project_b");
            _dropDown.Items.Add("project_ccccc");
            _dropDown.SelectedIndex = 0;

            // 3. Settings button
            _settingsButton = new Button 
            { 
                Text = "Settings",
                Font = Fonts.Sans(12, FontStyle.Bold)
            };
            _settingsButton.Click += (sender, e) =>
            {
                var dialog = new SettingsDialog();
                dialog.ShowModal(this);
            };

            // 4. Large monospace text "00:00"
            _timeLabel = new Label
            {
                Text = "00:00",
                Font = Fonts.Monospace(24, FontStyle.Bold),
                TextAlignment = Eto.Forms.TextAlignment.Center
            };

            // 5. Start button
            _startButton = new Button 
            { 
                Text = "Start",
                Font = Fonts.Sans(12, FontStyle.Bold)
            };

            _timer = new UITimer { Interval = 0.01 }; // 10ms
            _timer.Elapsed += (sender, e) =>
            {
                if (_startTime == null) return;
                var elapsed = DateTime.UtcNow - _startTime.Value;
                if (IsWindowFocused() && Visible)
                {
                    _timeLabel.Text = FormatTime(elapsed);
                }
            };

            _startButton.Click += (sender, e) =>
            {
                if (_timerState == 0) // Cleared/Ready -> Running
                {
                    _startTime = DateTime.UtcNow;
                    _timer.Start();
                    _timerState = 1;
                    _startButton.Text = "Stop";
                }
                else if (_timerState == 1) // Running -> Stopped
                {
                    _timer.Stop();
                    _timerState = 2;
                    _startButton.Text = "Clear";
                    
                    if (_startTime != null)
                    {
                        var elapsed = DateTime.UtcNow - _startTime.Value;
                        _timeLabel.Text = FormatTime(elapsed);
                    }
                }
                else if (_timerState == 2) // Stopped -> Cleared
                {
                    _startTime = null;
                    _timeLabel.Text = "00:00";
                    _timerState = 0;
                    _startButton.Text = "Start";
                }
            };

            // Main layout
            Content = new StackLayout
            {
                Padding = new Padding(20),
                Spacing = 15,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Items = {
                    _timeLabel,
                    radioLayout,
                    _dropDown,
                    _settingsButton,
                    _startButton
                }
            };

            // Initialize Tray Icons
            InitializeIcons();

            // Set up WindowStateChanged handler to detect minimization
            WindowStateChanged += OnWindowStateChanged;

            // Subscribe to macOS close notifications
            if (System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(System.Runtime.InteropServices.OSPlatform.OSX))
            {
                Shown += (sender, e) => SubscribeToMacNotifications();
            }

            // Start the global hotkey hook
            StartHook();
        }

        private void InitializeIcons()
        {
            try
            {
                var assembly = typeof(MainForm).Assembly;
                
                string? resGreen = FindResourceName("tray-green.png");
                if (resGreen != null)
                {
                    Console.WriteLine($"Loading Icon A from embedded resource: {resGreen}");
                    _iconA = Bitmap.FromResource(resGreen, assembly);
                }
                else
                {
                    Console.WriteLine("Error: Could not find embedded resource for tray-green.png");
                }

                string? resRed = FindResourceName("tray-red.png");
                if (resRed != null)
                {
                    Console.WriteLine($"Loading Icon B from embedded resource: {resRed}");
                    _iconB = Bitmap.FromResource(resRed, assembly);
                }
                else
                {
                    Console.WriteLine("Error: Could not find embedded resource for tray-red.png");
                }

                // Load and set the main window icon
                string? resIcon = FindResourceName("icon.png");
                if (resIcon != null)
                {
                    Console.WriteLine($"Loading Window Icon from embedded resource: {resIcon}");
                    Icon = Eto.Drawing.Icon.FromResource(resIcon, assembly);
                }
                else
                {
                    Console.WriteLine("Error: Could not find embedded resource for icon.png");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading tray icons from resource: {ex}");
            }
        }

        private string? FindResourceName(string filename)
        {
            var assembly = typeof(MainForm).Assembly;
            foreach (var name in assembly.GetManifestResourceNames())
            {
                if (name.EndsWith(filename, StringComparison.OrdinalIgnoreCase))
                {
                    return name;
                }
            }
            return null;
        }

        private bool IsWayland()
        {
            try
            {
                var xdg = Environment.GetEnvironmentVariable("XDG_SESSION_TYPE");
                if (string.Equals(xdg, "wayland", StringComparison.OrdinalIgnoreCase))
                    return true;
                
                var waylandDisplay = Environment.GetEnvironmentVariable("WAYLAND_DISPLAY");
                return !string.IsNullOrEmpty(waylandDisplay);
            }
            catch
            {
                return false;
            }
        }

        private void SetMacDockIconVisible(bool visible)
        {
            try
            {
                Type? appType = null;
                Type? policyEnumType = null;

                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    string name = asm.FullName ?? "";
                    if (name.Contains("MonoMac") || name.Contains("Eto.Mac"))
                    {
                        try
                        {
                            var t = asm.GetType("MonoMac.AppKit.NSApplication");
                            if (t != null)
                            {
                                appType = t;
                            }
                            var p = asm.GetType("MonoMac.AppKit.NSApplicationActivationPolicy");
                            if (p != null)
                            {
                                policyEnumType = p;
                            }
                        }
                        catch {}
                    }
                }

                if (appType == null)
                {
                    appType = Type.GetType("MonoMac.AppKit.NSApplication, MonoMac")
                              ?? Type.GetType("AppKit.NSApplication, Xamarin.Mac")
                              ?? Type.GetType("AppKit.NSApplication, Microsoft.macOS")
                              ?? Type.GetType("AppKit.NSApplication");
                }

                if (policyEnumType == null)
                {
                    policyEnumType = Type.GetType("MonoMac.AppKit.NSApplicationActivationPolicy, MonoMac")
                                     ?? Type.GetType("AppKit.NSApplicationActivationPolicy, Xamarin.Mac")
                                     ?? Type.GetType("AppKit.NSApplicationActivationPolicy, Microsoft.macOS")
                                     ?? Type.GetType("AppKit.NSApplicationActivationPolicy");
                }

                if (appType != null && policyEnumType != null)
                {
                    var sharedAppProp = appType.GetProperty("SharedApplication", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                    if (sharedAppProp != null)
                    {
                        var sharedApp = sharedAppProp.GetValue(null);
                        if (sharedApp != null)
                        {
                            var policyProp = sharedApp.GetType().GetProperty("ActivationPolicy");
                            if (policyProp != null)
                            {
                                string policyName = visible ? "Regular" : "Accessory";
                                var policyValue = Enum.Parse(policyEnumType, policyName);
                                policyProp.SetValue(sharedApp, policyValue);
                            }

                            if (visible)
                            {
                                var activateMethod = sharedApp.GetType().GetMethod("Activate", new Type[] { typeof(bool) });
                                if (activateMethod != null)
                                {
                                    activateMethod.Invoke(sharedApp, new object[] { true });
                                }
                            }
                        }
                    }
                }
            }
            catch {}
        }

        private void OnWindowStateChanged(object? sender, EventArgs e)
        {
            if (WindowState == WindowState.Minimized)
            {
                ShowTrayIcon();
                if (System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(System.Runtime.InteropServices.OSPlatform.OSX))
                {
                    Application.Instance.AsyncInvoke(() =>
                    {
                        SetMacDockIconVisible(false);
                    });
                }
                else
                {
                    Visible = false;
                    if (System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(System.Runtime.InteropServices.OSPlatform.Linux) && !IsWayland())
                    {
                        WindowState = WindowState.Normal;
                    }
                }
            }
        }

        private void ShowTrayIcon()
        {
            if (_trayIndicator == null)
            {
                _trayIndicator = new TrayIndicator
                {
                    Title = "Hello World App"
                };

                // Left click on tray icon restores the window
                _trayIndicator.Activated += (s, e) =>
                {
                    Application.Instance.AsyncInvoke(() =>
                    {
                        RestoreWindow();
                    });
                };

                // Context Menu on right click
                var menu = new ContextMenu();
                
                var restoreItem = new ButtonMenuItem { Text = "Restore" };
                restoreItem.Click += (s, e) => RestoreWindow();
                
                var quitItem = new ButtonMenuItem { Text = "Quit" };
                quitItem.Click += (s, e) =>
                {
                    _isQuitting = true;
                    Application.Instance.Quit();
                };

                menu.Items.Add(restoreItem);
                menu.Items.Add(quitItem);
                _trayIndicator.Menu = menu;
            }

            // Always start with Icon A (green) when minimized
            _isIconAActive = true;
            _trayIndicator.Image = _iconA;
            _trayIndicator.Show();
        }

        private void HideTrayIcon()
        {
            Console.WriteLine($"HideTrayIcon: _trayIndicator is null? {_trayIndicator == null}");
            if (_trayIndicator != null)
            {
                _trayIndicator.Hide();
            }
        }

        private void ToggleTrayIcon()
        {
            if (_trayIndicator != null)
            {
                _isIconAActive = !_isIconAActive;
                _trayIndicator.Image = _isIconAActive ? _iconA : _iconB;
            }
        }

        private void RestoreWindow()
        {
            if (System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(System.Runtime.InteropServices.OSPlatform.OSX))
            {
                SetMacDockIconVisible(true);
                if (WindowState == WindowState.Minimized)
                {
                    WindowState = WindowState.Normal;
                }
                else
                {
                    Visible = true;
                    ActivateMacWindow();
                }
            }
            else if (System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(System.Runtime.InteropServices.OSPlatform.Linux) && !IsWayland())
            {
                Visible = true;
                BringToFront();
            }
            else
            {
                WindowState = WindowState.Normal;
                Visible = true;
                BringToFront();
            }
            HideTrayIcon();
        }

        private void ActivateMacWindow()
        {
            try
            {
                Type? appType = null;
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    string name = asm.FullName ?? "";
                    if (name.Contains("MonoMac") || name.Contains("Eto.Mac"))
                    {
                        try
                        {
                            var t = asm.GetType("MonoMac.AppKit.NSApplication");
                            if (t != null)
                            {
                                appType = t;
                            }
                        }
                        catch {}
                    }
                }

                if (appType == null)
                {
                    appType = Type.GetType("MonoMac.AppKit.NSApplication, MonoMac")
                              ?? Type.GetType("AppKit.NSApplication, Xamarin.Mac")
                              ?? Type.GetType("AppKit.NSApplication, Microsoft.macOS")
                              ?? Type.GetType("AppKit.NSApplication");
                }

                if (appType != null)
                {
                    var sharedAppProp = appType.GetProperty("SharedApplication", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                    if (sharedAppProp != null)
                    {
                        var sharedApp = sharedAppProp.GetValue(null);
                        if (sharedApp != null)
                        {
                            var activateMethod = sharedApp.GetType().GetMethod("Activate", new Type[] { typeof(bool) })
                                                 ?? sharedApp.GetType().GetMethod("ActivateIgnoringOtherApps", new Type[] { typeof(bool) });
                            if (activateMethod != null)
                            {
                                activateMethod.Invoke(sharedApp, new object[] { true });
                                Console.WriteLine($"[MAC-DEBUG] NSApplication.{activateMethod.Name}(true) invoked.");
                            }
                            else
                            {
                                Console.WriteLine("[MAC-DEBUG] Neither Activate nor ActivateIgnoringOtherApps found on NSApplication.");
                            }
                        }
                    }
                }

                var nativeWindow = this.ControlObject;
                if (nativeWindow != null)
                {
                    var nsObjectType = Type.GetType("MonoMac.Foundation.NSObject, MonoMac") ?? typeof(object);
                    var makeKeyMethod = nativeWindow.GetType().GetMethod("MakeKeyAndOrderFront", new Type[] { nsObjectType });
                    if (makeKeyMethod != null)
                    {
                        makeKeyMethod.Invoke(nativeWindow, new object[] { null! });
                        Console.WriteLine("[MAC-DEBUG] NSWindow.MakeKeyAndOrderFront(null) invoked.");
                    }

                    var orderFrontMethod = nativeWindow.GetType().GetMethod("OrderFrontRegardless");
                    if (orderFrontMethod != null)
                    {
                        orderFrontMethod.Invoke(nativeWindow, null);
                        Console.WriteLine("[MAC-DEBUG] NSWindow.OrderFrontRegardless() invoked.");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[MAC-DEBUG] Exception in ActivateMacWindow: {ex}");
            }
        }

        private void StartHook()
        {
            try
            {
                _hook = new TaskPoolGlobalHook();
                _hook.KeyPressed += OnKeyPressed;
                _hook.RunAsync();
                Console.WriteLine("Global hotkey hook started successfully.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to start global hook: {ex}");
            }
        }

        private void StopHook()
        {
            if (_hook != null)
            {
                _hook.KeyPressed -= OnKeyPressed;
                _hook.Dispose();
                _hook = null;
                Console.WriteLine("Global hotkey hook stopped.");
            }
        }

        private void OnKeyPressed(object? sender, KeyboardHookEventArgs e)
        {
            var keyCode = e.Data.KeyCode;
            if (IsTargetKey(keyCode))
            {
                // Safely invoke MessageBox on UI thread
                Application.Instance.AsyncInvoke(() =>
                {
                    if (_isMessageBoxOpen) return;
                    _isMessageBoxOpen = true;

                    try
                    {
                        // If minimized to tray (meaning window is not visible)
                        if (!Visible)
                        {
                            ToggleTrayIcon();
                            MessageBox.Show("Triggered!", MessageBoxType.Information);
                        }
                        else
                        {
                            MessageBox.Show(this, "Triggered!", MessageBoxType.Information);
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error showing message box: {ex}");
                    }
                    finally
                    {
                        _isMessageBoxOpen = false;
                    }
                });
            }
        }

        private bool IsTargetKey(KeyCode keyCode)
        {
            switch (keyCode)
            {
                case KeyCode.VcF1:
                case KeyCode.VcF2:
                case KeyCode.VcF3:
                case KeyCode.VcF4:
                case KeyCode.VcF5:
                case KeyCode.VcF6:
                case KeyCode.VcF7:
                case KeyCode.VcF8:
                case KeyCode.VcF9:
                case KeyCode.VcF10:
                case KeyCode.VcF11:
                case KeyCode.VcF12:
                case KeyCode.VcMediaPlay:
                    return true;
                default:
                    return false;
            }
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            if (_isQuitting)
            {
                base.OnClosing(e);
                return;
            }

            e.Cancel = true;
            try
            {
                ShowTrayIcon();
                if (System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(System.Runtime.InteropServices.OSPlatform.OSX))
                {
                    Application.Instance.AsyncInvoke(() =>
                    {
                        Visible = false;
                        SetMacDockIconVisible(false);
                    });
                }
                else
                {
                    Visible = false;
                }
            }
            catch (Exception ex)
            {
                e.Cancel = false;
                Console.WriteLine($"Failed to hide to tray on close: {ex}");
            }

            base.OnClosing(e);
        }

        private void SubscribeToMacNotifications()
        {
            try
            {
                var notificationCenterType = Type.GetType("MonoMac.Foundation.NSNotificationCenter, MonoMac");
                if (notificationCenterType == null) return;

                var defaultCenterProp = notificationCenterType.GetProperty("DefaultCenter", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                if (defaultCenterProp == null) return;

                var defaultCenter = defaultCenterProp.GetValue(null);
                if (defaultCenter == null) return;

                var nativeWindow = this.ControlObject;
                if (nativeWindow == null) return;

                var nsNotificationType = Type.GetType("MonoMac.Foundation.NSNotification, MonoMac");
                if (nsNotificationType == null) return;

                var actionType = typeof(Action<>).MakeGenericType(nsNotificationType);
                var handlerMethod = typeof(MainForm).GetMethod("OnMacWindowNotification", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (handlerMethod == null) return;

                var handlerDelegate = Delegate.CreateDelegate(actionType, this, handlerMethod);
                var addObserverMethod = defaultCenter.GetType().GetMethod("AddObserver", new Type[] { typeof(string), actionType });
                if (addObserverMethod != null)
                {
                    addObserverMethod.Invoke(defaultCenter, new object[] { "NSWindowWillCloseNotification", handlerDelegate });
                    addObserverMethod.Invoke(defaultCenter, new object[] { "NSWindowDidDeminiaturizeNotification", handlerDelegate });
                }
            }
            catch {}
        }

        private void OnMacWindowNotification(object notification)
        {
            try
            {
                var nameProp = notification.GetType().GetProperty("Name");
                if (nameProp == null) return;
                string? name = nameProp.GetValue(notification) as string;

                var objProp = notification.GetType().GetProperty("Object");
                if (objProp != null)
                {
                    var senderWindow = objProp.GetValue(notification);
                    var nativeWindow = this.ControlObject;
                    if (senderWindow == nativeWindow && nativeWindow != null)
                    {
                        if (name == "NSWindowWillCloseNotification")
                        {
                            Application.Instance.AsyncInvoke(() =>
                            {
                                ShowTrayIcon();
                                SetMacDockIconVisible(false);
                            });
                        }
                        else if (name == "NSWindowDidDeminiaturizeNotification")
                        {
                            Application.Instance.AsyncInvoke(() =>
                            {
                                ActivateMacWindow();
                            });
                        }
                    }
                }
            }
            catch {}
        }



        private string FormatTime(TimeSpan elapsed)
        {
            int totalMinutes = (int)elapsed.TotalMinutes;
            int seconds = elapsed.Seconds;
            return $"{totalMinutes:D2}:{seconds:D2}";
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            
            // Clean up resources on exit
            _timer?.Stop();
            _timer = null;
            
            // Clean up resources on exit
            StopHook();
            HideTrayIcon();
            if (_trayIndicator != null)
            {
                _trayIndicator.Dispose();
                _trayIndicator = null;
            }
            _iconA?.Dispose();
            _iconB?.Dispose();
        }
    }

    public class SettingsDialog : Dialog
    {
        public SettingsDialog()
        {
            Title = "Settings";
            ClientSize = new Size(250, 150);

            var label = new Label
            {
                Text = "hey",
                Font = Fonts.Sans(12),
                TextAlignment = Eto.Forms.TextAlignment.Center,
                VerticalAlignment = Eto.Forms.VerticalAlignment.Center
            };

            var saveButton = new Button { Text = "Save" };
            saveButton.Click += (sender, e) => Close();

            var cancelButton = new Button { Text = "Cancel" };
            cancelButton.Click += (sender, e) => Close();

            var buttonLayout = new StackLayout
            {
                Orientation = Orientation.Horizontal,
                Spacing = 10,
                Items = { saveButton, cancelButton }
            };

            Content = new StackLayout
            {
                Padding = new Padding(15),
                Spacing = 15,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                Items = {
                    label,
                    buttonLayout
                }
            };
        }
    }
}
