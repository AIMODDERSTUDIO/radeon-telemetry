/* SPDX-License-Identifier: GPL-3.0-only | Copyright (c) 2026 AI Modder Studio */
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using Forms = System.Windows.Forms;

namespace AmdTelemetry
{
    internal static class WorkspaceSettings
    {
        private const string WorkspaceUri = "https://frosty-workspace.invalid/index.html";
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = 8192 };
        private static bool isOpen;

        internal static bool TryOpen()
        {
            if (isOpen) return true;
            var owner = Application.Current.Windows.OfType<Window>().FirstOrDefault(window => window.IsVisible
                && window.GetType().FullName == "FrostyModManager.Windows.DesktopWorkspaceWindow");
            var view = owner == null ? null : owner.Content as WebView2;
            var core = view == null ? null : view.CoreWebView2;
            if (core == null || core.Source != WorkspaceUri) return false;
            Open(owner, core);
            return true;
        }

        private static async void Open(Window owner, CoreWebView2 core)
        {
            string channel = "frosty-amd-settings:" + Guid.NewGuid().ToString("N") + ":";
            EventHandler<CoreWebView2WebMessageReceivedEventArgs> receive = null;
            EventHandler<CoreWebView2NavigationStartingEventArgs> navigating = null;
            EventHandler closing = null;
            Action detach = () =>
            {
                core.WebMessageReceived -= receive;
                core.NavigationStarting -= navigating;
                owner.Closed -= closing;
                isOpen = false;
            };
            navigating = (_, __) => detach();
            closing = (_, __) => detach();
            receive = (_, message) =>
            {
                if (message.Source != WorkspaceUri || core.Source != WorkspaceUri) return;
                string text;
                try { text = message.TryGetWebMessageAsString(); }
                catch (ArgumentException) { return; }
                if (!text.StartsWith(channel, StringComparison.Ordinal)) return;
                string command = text.Substring(channel.Length);
                if (command == "close") { detach(); return; }
                if (!command.StartsWith("save:", StringComparison.Ordinal)) return;
                try
                {
                    Save(Json.Deserialize<Dictionary<string, object>>(command.Substring(5)), owner);
                    core.PostWebMessageAsString(channel + "saved");
                }
                catch (Exception error) when (error is ArgumentException || error is InvalidOperationException
                    || error is IOException || error is UnauthorizedAccessException)
                {
                    core.PostWebMessageAsString(channel + "save-failed");
                }
            };

            isOpen = true;
            core.WebMessageReceived += receive;
            core.NavigationStarting += navigating;
            owner.Closed += closing;
            try
            {
                var prefs = new OverlayPreferences(OverlayPreferences.UserPath);
                using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("TelemetrySettingsDialog"))
                using (var script = new StreamReader(stream))
                {
                    string state = Json.Serialize(new
                    {
                        size = (int)prefs.Size,
                        layout = (int)prefs.Layout,
                        position = PositionIndex(prefs.Anchor),
                        counters = prefs.VisibleCounters,
                        autoStart = prefs.AutoStart,
                        boldLabels = prefs.BoldLabels,
                        fullscreen = prefs.Fullscreen,
                        showBackground = prefs.ShowBackground,
                        opacity = prefs.BackgroundOpacity,
                        textColor = Hex(prefs.TextColor),
                        accentColor = Hex(prefs.AccentColor),
                        backgroundColor = Hex(prefs.BackgroundColor)
                    });
                    string result = await core.ExecuteScriptAsync(script.ReadToEnd()
                        .Replace("__TELEMETRY_CHANNEL__", Json.Serialize(channel))
                        .Replace("__TELEMETRY_SETTINGS__", state));
                    if (result != "true") throw new InvalidOperationException("Frosty could not open the telemetry dialog.");
                }
            }
            catch (Exception error)
            {
                detach();
                if (owner.IsVisible)
                    MessageBox.Show(owner, error.Message, "AMD Telemetry", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static void Save(Dictionary<string, object> values, Window owner)
        {
            var prefs = new OverlayPreferences(OverlayPreferences.UserPath);
            int position = Number(values, "position", 0, 9);
            bool fullscreen = Field<bool>(values, "fullscreen");
            prefs.Size = (OverlayPreferences.OverlaySize)Number(values, "size", 0, 2);
            prefs.Layout = (OverlayPreferences.OverlayLayout)Number(values, "layout", 0, 1);
            if (position < 9) prefs.Anchor = PositionAt(position);
            if (fullscreen && !prefs.Fullscreen && String.IsNullOrEmpty(prefs.Display))
                prefs.Display = Forms.Screen.FromHandle(new WindowInteropHelper(owner).Handle).DeviceName;
            prefs.Fullscreen = fullscreen;
            prefs.VisibleCounters = Number(values, "counters", 1, 15);
            prefs.AutoStart = Field<bool>(values, "autoStart");
            prefs.BoldLabels = Field<bool>(values, "boldLabels");
            prefs.ShowBackground = Field<bool>(values, "showBackground");
            prefs.BackgroundOpacity = Number(values, "opacity", 0, 100);
            prefs.TextColor = ReadColor(values, "textColor");
            prefs.AccentColor = ReadColor(values, "accentColor");
            prefs.BackgroundColor = ReadColor(values, "backgroundColor");
            prefs.Save();
        }

        private static T Field<T>(Dictionary<string, object> values, string key)
        {
            object value;
            if (values == null || !values.TryGetValue(key, out value) || !(value is T))
                throw new ArgumentException("Invalid telemetry setting.");
            return (T)value;
        }

        private static int Number(Dictionary<string, object> values, string key, int min, int max)
        {
            int value = Field<int>(values, key);
            if (value < min || value > max) throw new ArgumentException("Telemetry setting is out of range.");
            return value;
        }

        private static Color ReadColor(Dictionary<string, object> values, string key)
        {
            string value = Field<string>(values, key);
            int color;
            if (value.Length != 7 || value[0] != '#' ||
                !Int32.TryParse(value.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out color))
                throw new ArgumentException("Invalid telemetry color.");
            return Color.FromArgb(255, (color >> 16) & 255, (color >> 8) & 255, color & 255);
        }

        private static string Hex(Color color) => "#" + (color.ToArgb() & 0xffffff).ToString("X6", CultureInfo.InvariantCulture);
        private static PointF PositionAt(int index) => new PointF((index % 3) * .5f, (index / 3) * .5f);

        private static int PositionIndex(PointF anchor)
        {
            for (int index = 0; index < 9; index++)
                if (anchor == PositionAt(index)) return index;
            return 9;
        }
    }
}
