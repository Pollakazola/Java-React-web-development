using System;
using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Threading;
using Vortice.XInput;

using ControllerMouseClamp.Config;
using ControllerMouseClamp.Input;
using ControllerMouseClamp.Native;

namespace ControllerMouseClamp
{
    internal static class Program
    {
        // Store references to custom and previous cursors
        static System.Windows.Forms.Cursor? defaultCursor;
        static System.Windows.Forms.Cursor? dotCursor;
        static bool customCursorActive = false;

        static void SetDotCursor()
        {
            if (!customCursorActive)
            {
                defaultCursor = System.Windows.Forms.Cursor.Current;
                dotCursor = new System.Windows.Forms.Cursor("no cursor.cur");
                System.Windows.Forms.Cursor.Current = dotCursor;
                customCursorActive = true;
            }
        }

        static void RestoreDefaultCursor()
        {
            if (customCursorActive && defaultCursor != null)
            {
                System.Windows.Forms.Cursor.Current = defaultCursor;
                dotCursor?.Dispose();
                dotCursor = null;
                customCursorActive = false;
            }
        }

        static volatile bool enabled = true;
        static volatile bool running = true;
        static volatile bool controllerConnected = false;

        static Settings settings = Settings.LoadOrCreate();

        static void Main()
        {
            Console.Title = "Controller Mouse Clamp";
            PrintStartup();

            // Set up Ctrl+C handler for clean exit
            Console.CancelKeyPress += (s, e) =>
            {
                e.Cancel = true;
                running = false;
            };

            var input = new XInputReader();
            var sw = Stopwatch.StartNew();
            double prevTime = sw.Elapsed.TotalSeconds;

            while (running)
            {
                double loopStart = sw.Elapsed.TotalSeconds;

                // Hotkey checks (non-blocking, global)
                if (WinApi.IsKeyPressed(settings.HotkeyToggle))
                {
                    enabled = !enabled;
                    PrintStatus();
                    // Hide or show the cursor when the program is engaged/disengaged
                    if (enabled)
                        SetDotCursor();
                    else
                        RestoreDefaultCursor();
                    Thread.Sleep(200); // debounce
                }
                if (WinApi.IsKeyPressed(settings.HotkeyEmergency))
                {
                    enabled = false;
                    CenterCursor();
                    Console.WriteLine("EMERGENCY DISABLE: System disabled, cursor recentered.");
                    Thread.Sleep(400);
                }

                // Controller input
                var state = input.GetState();
                if (!state.connected)
                {
                    if (controllerConnected)
                    {
                        Console.WriteLine("Controller disconnected. Waiting for reconnect...");
                        controllerConnected = false;
                    }
                }
                else
                {
                    if (!controllerConnected)
                    {
                        Console.WriteLine("Controller connected.");
                        controllerConnected = true;
                    }
                }

                double now = sw.Elapsed.TotalSeconds;
                double dt = Math.Min(now - prevTime, 0.1); // clamp (avoid big jumps)
                prevTime = now;

                if (enabled && state.connected)
                {
                    // Process stick input
                    var stick = state.leftStick;
                    double mag = stick.Length();
                    Vector2 move = Vector2.Zero;
                    if (mag > settings.Deadzone)
                    {
                        double intensity = (mag - settings.Deadzone) / (1.0 - settings.Deadzone);
                        if (settings.UseCubicCurve)
                            intensity = Math.Pow(intensity, 3);
                        var norm = Vector2.Normalize(stick);
                        move = norm * (float)(settings.Sensitivity * intensity * dt);
                    }

                    int dx = (int)Math.Round(move.X);
                    int dy = (int)Math.Round(-move.Y);

                    if (dx != 0 || dy != 0)
                        WinApi.MoveMouseRelative(dx, dy);

                    ClampCursorToCircle();

                }

                // Perform at target updateHz, but don't peg CPU
                double frameTime = 1.0 / settings.UpdateHz;
                double elapsed = sw.Elapsed.TotalSeconds - loopStart;
                int sleepMs = Math.Max(0, (int)((frameTime - elapsed) * 1000));
                if (sleepMs > 0)
                    Thread.Sleep(sleepMs);
                else
                    Thread.Yield();
            }
            Console.WriteLine("\nExiting. Goodbye!");
        }

        static void ClampCursorToCircle()
        {
            var radius = settings.RadiusPx;
            WinApi.GetCursorPos(out var curPos);

            // Determine active screen
            var screen = System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point(curPos.X, curPos.Y));
            var centerX = screen.Bounds.X + screen.Bounds.Width / 2;
            var centerY = screen.Bounds.Y + screen.Bounds.Height / 2;

            int dx = curPos.X - centerX;
            int dy = curPos.Y - centerY;
            double dist = Math.Sqrt(dx * dx + dy * dy);

            if (dist > radius)
            {
                double angle = Math.Atan2(dy, dx);
                int newX = centerX + (int)(radius * Math.Cos(angle));
                int newY = centerY + (int)(radius * Math.Sin(angle));
                WinApi.SetCursorPos(newX, newY);
            }
        }

        static void CenterCursor()
        {
            // Recenter to the center of active monitor
            WinApi.GetCursorPos(out var curPos);
            var screen = System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point(curPos.X, curPos.Y));
            var centerX = screen.Bounds.X + screen.Bounds.Width / 2;
            var centerY = screen.Bounds.Y + screen.Bounds.Height / 2;
            WinApi.SetCursorPos(centerX, centerY);
        }

        static void PrintStatus()
        {
            Console.WriteLine($"[{DateTime.Now:T}] System {(enabled ? "ENABLED" : "DISABLED")}");
        }

        static void PrintStartup()
        {
            Console.WriteLine(@"------------------ Controller Mouse Clamp ------------------");
            Console.WriteLine("  - XInput:      Vortice.XInput");
            Console.WriteLine("  - Mouse API:   WinAPI SendInput, SetCursorPos");
            Console.WriteLine("  - Clamp:       Circular @ center of active monitor");
            Console.WriteLine($"  - Hotkey:      Enable/Disable = {settings.HotkeyToggle}   Emergency = {settings.HotkeyEmergency}");
            Console.WriteLine("  - Settings:");
            Console.WriteLine($"      radiusPx = {settings.RadiusPx}");
            Console.WriteLine($"      sensitivity = {settings.Sensitivity}");
            Console.WriteLine($"      deadzone = {settings.Deadzone}");
            Console.WriteLine($"      useCubicCurve = {settings.UseCubicCurve}");
            Console.WriteLine($"      updateHz = {settings.UpdateHz}");
            Console.WriteLine("----------------------------------------------------------\n");
            PrintStatus();
            Console.WriteLine("Press Ctrl+C to exit.\n");
        }
    }
}

