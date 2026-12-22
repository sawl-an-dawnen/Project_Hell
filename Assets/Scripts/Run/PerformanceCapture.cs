using System;
using System.Globalization;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;

namespace ProjectHell
{
    // Record to preallocated memory; CSV formatting and disk I/O occur only after capture.
    internal sealed class PerformanceCapture
    {
        private const int MaxFrames = 120000;
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
        private static readonly (string Column, string Name, ProfilerCategory Category)[] Metrics =
        {
            ("main_thread", "Main Thread", ProfilerCategory.Internal),
            ("render_thread", "Render Thread", ProfilerCategory.Internal),
            ("gc_allocated", "GC Allocated In Frame", ProfilerCategory.Memory),
            ("gc_used_memory", "GC Used Memory", ProfilerCategory.Memory),
            ("draw_calls", "Draw Calls Count", ProfilerCategory.Render),
            ("batches", "Batches Count", ProfilerCategory.Render),
            ("setpass_calls", "SetPass Calls Count", ProfilerCategory.Render),
            ("terrain_sweep", "ProjectHell.Terrain.Sweep", ProfilerCategory.Scripts),
            ("navigation_waypoint", "ProjectHell.Navigation.NextWaypoint", ProfilerCategory.Scripts),
            ("navigation_build", "ProjectHell.Navigation.BuildRoute", ProfilerCategory.Scripts),
            ("shot_target", "ProjectHell.Combat.FindShotTarget", ProfilerCategory.Scripts),
            ("dodge_search", "ProjectHell.Combat.DodgeSearch", ProfilerCategory.Scripts),
            ("enemy_update", "ProjectHell.Enemy.Update", ProfilerCategory.Scripts),
            ("pickup_update", "ProjectHell.Pickups.Update", ProfilerCategory.Scripts),
            ("hud", "ProjectHell.HUD.OnGUI", ProfilerCategory.Scripts)
        };

        internal enum Phase { Combat, LootBreak, Portals, Shop, Upgrades, Countdown, Menu, Results, PreWave }

        private struct Sample
        {
            internal double Elapsed;
            internal float FrameMs, Scale;
            internal int Frame, Seed, Wave, TeamLevel, Players, Enemies, Projectiles, Pickups, SlowFields, Drops;
            internal int Gc0, Gc1, Gc2;
            internal int ScreenWidth, ScreenHeight, QualityLevel, VSync, TargetFps;
            internal FullScreenMode DisplayMode;
            internal Phase State;
            internal bool Marked, Focused;
            internal double CpuMs, GpuMs, MainMs, RenderMs, PresentWaitMs;
            internal ulong TimingTimestamp;
        }

        private readonly ProfilerRecorder[] recorders = new ProfilerRecorder[Metrics.Length];
        private readonly string[] units = new string[Metrics.Length];
        private readonly FrameTiming[] timings = new FrameTiming[1];
        private Sample[] frames;
        private long[] values;
        private int count, startFrame, marks;
        private double started;
        private ulong previousTimingTimestamp;
        private bool frameTimingEnabled;
        private string metadata, fileStem;
        internal bool Active { get; private set; }
        internal string Status { get; private set; } = "";

        internal void Start(string scene)
        {
            if (Active) return;
            try
            {
                frames = new Sample[MaxFrames];
                values = new long[MaxFrames * Metrics.Length];
                count = 0;
                marks = 0;
                previousTimingTimestamp = 0;
                fileStem = "performance-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff", Invariant);
                frameTimingEnabled = FrameTimingManager.IsFeatureEnabled();
                var info = new StringBuilder()
                    .AppendLine("HEAVENxHELL - Performance Capture")
                    .AppendLine($"Started: {DateTimeOffset.Now:O}")
                    .AppendLine($"Scene: {scene}")
                    .AppendLine($"Unity: {Application.unityVersion}; editor: {Application.isEditor}; debug build: {Debug.isDebugBuild}")
                    .AppendLine($"CPU: {SystemInfo.processorType}; logical cores: {SystemInfo.processorCount}; RAM MB: {SystemInfo.systemMemorySize}")
                    .AppendLine($"GPU: {SystemInfo.graphicsDeviceName}; API: {SystemInfo.graphicsDeviceType}; VRAM MB: {SystemInfo.graphicsMemorySize}")
                    .AppendLine($"Resolution: {Screen.width}x{Screen.height}; refresh Hz: {Screen.currentResolution.refreshRateRatio.value:0.##}; fullscreen: {Screen.fullScreenMode}")
                    .AppendLine($"VSync: {QualitySettings.vSyncCount}; target FPS: {Application.targetFrameRate}; quality: {QualitySettings.names[QualitySettings.GetQualityLevel()]}")
                    .AppendLine($"FrameTimingManager enabled: {frameTimingEnabled}")
                    .AppendLine("Frame intervals and profiler counter values describe the preceding frame; entity counts are sampled at the next Update before simulation.")
                    .AppendLine("FrameTimingManager CPU/GPU timings are asynchronous, not necessarily from the same frame; timestamp identifies each available result.")
                    .AppendLine("Blank = unavailable/no sample. Marker times may overlap (e.g. terrain sweep inside enemy update); do not add them together.")
                    .AppendLine("F8 marks the most recently completed interval when pressed. GC collection counts are cumulative.")
                    .AppendLine("CSV schema version: 2. Screen dimensions, display mode, quality, VSync and target FPS are sampled at the next Update, like entity counts. Editor Game view maximization may change dimensions without changing display mode.")
                    .AppendLine("Counter columns and native units:");
                for (int i = 0; i < Metrics.Length; i++)
                {
                    try
                    {
                        recorders[i] = ProfilerRecorder.StartNew(Metrics[i].Category, Metrics[i].Name, 1,
                            ProfilerRecorderOptions.StartImmediately | ProfilerRecorderOptions.WrapAroundWhenCapacityReached |
                            ProfilerRecorderOptions.SumAllSamplesInFrame);
                        units[i] = recorders[i].Valid ? recorders[i].UnitType.ToString() : "unavailable";
                    }
                    catch (Exception)
                    {
                        units[i] = "unavailable";
                    }
                    info.AppendLine($"{Metrics[i].Column}: {Metrics[i].Name} ({units[i]})");
                }
                metadata = info.ToString();
                started = Time.realtimeSinceStartupAsDouble;
                startFrame = Time.frameCount;
                Active = true;
                Status = "Recording performance (F4 stop, F8 mark)";
            }
            catch (Exception ex)
            {
                DisposeRecorders();
                frames = null;
                values = null;
                Status = "Capture could not start";
                Debug.LogWarning($"Performance capture could not start: {ex.Message}");
            }
        }

        internal void Record(Phase phase, int seed, int wave, int level, int players, int enemies,
            int projectiles, int pickups, int slowFields, int drops, bool marked)
        {
            if (!Active || Time.frameCount <= startFrame + 1) return;
            if (count >= MaxFrames) { Stop(); return; }

            ref Sample sample = ref frames[count];
            sample.Elapsed = Time.realtimeSinceStartupAsDouble - started;
            sample.Frame = Time.frameCount - 1;
            sample.FrameMs = Time.unscaledDeltaTime * 1000f;
            sample.Scale = Time.timeScale;
            sample.State = phase;
            sample.Seed = seed;
            sample.Wave = wave;
            sample.TeamLevel = level;
            sample.Players = players;
            sample.Enemies = enemies;
            sample.Projectiles = projectiles;
            sample.Pickups = pickups;
            sample.SlowFields = slowFields;
            sample.Drops = drops;
            sample.Gc0 = GC.CollectionCount(0);
            sample.Gc1 = GC.MaxGeneration >= 1 ? GC.CollectionCount(1) : -1;
            sample.Gc2 = GC.MaxGeneration >= 2 ? GC.CollectionCount(2) : -1;
            sample.Marked = marked;
            if (marked)
                Status = $"Recording: mark {++marks} saved (F4 stop, F8 mark)";
            sample.Focused = Application.isFocused;
            sample.ScreenWidth = Screen.width;
            sample.ScreenHeight = Screen.height;
            sample.DisplayMode = Screen.fullScreenMode;
            sample.QualityLevel = QualitySettings.GetQualityLevel();
            sample.VSync = QualitySettings.vSyncCount;
            sample.TargetFps = Application.targetFrameRate;
            if (frameTimingEnabled)
            {
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timings) > 0 &&
                    timings[0].frameStartTimestamp != previousTimingTimestamp)
                {
                    FrameTiming timing = timings[0];
                    sample.TimingTimestamp = previousTimingTimestamp = timing.frameStartTimestamp;
                    sample.CpuMs = timing.cpuFrameTime;
                    sample.GpuMs = timing.gpuFrameTime;
                    sample.MainMs = timing.cpuMainThreadFrameTime;
                    sample.RenderMs = timing.cpuRenderThreadFrameTime;
                    sample.PresentWaitMs = timing.cpuMainThreadPresentWaitTime;
                }
            }
            int offset = count * Metrics.Length;
            for (int i = 0; i < Metrics.Length; i++)
                values[offset + i] = recorders[i].Valid && recorders[i].Count > 0 ? recorders[i].LastValue : -1;
            count++;
            if (count >= MaxFrames) Stop();
        }

        internal void Stop()
        {
            if (!Active) return;
            Active = false;
            DisposeRecorders();
            try
            {
                string directory = Application.isEditor
                    ? Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "PerformanceCaptures")
                    : Path.Combine(Application.persistentDataPath, "PerformanceCaptures");
                Directory.CreateDirectory(directory);
                string csv = Path.Combine(directory, fileStem + ".csv");
                using (var writer = new StreamWriter(csv, false, new UTF8Encoding(false)))
                {
                    writer.Write("elapsed_s,frame,frame_ms,time_scale,phase,seed,wave,team_level,players,enemies,projectiles,pickups,slow_fields,dropped_weapons,gc_gen0,gc_gen1,gc_gen2,marked,focused,timing_timestamp,timing_cpu_ms,timing_gpu_ms,timing_main_ms,timing_render_ms,timing_present_wait_ms");
                    foreach (var metric in Metrics) writer.Write("," + metric.Column);
                    writer.Write(",screen_width,screen_height,display_mode,quality_level,vsync,target_fps");
                    writer.WriteLine();
                    for (int row = 0; row < count; row++) WriteSample(writer, row);
                }
                File.WriteAllText(Path.Combine(directory, fileStem + ".txt"), metadata + $"Frames captured: {count}\nMarked intervals: {marks}\nCSV: {fileStem}.csv\n");
                Status = $"Saved {count:N0} frames (F4 new capture)";
                Debug.Log($"Performance capture saved: {csv}");
                frames = null;
                values = null;
            }
            catch (Exception ex)
            {
                Status = "Capture save failed; F4 to retry";
                Debug.LogError($"Performance capture save failed: {ex.Message}");
            }
        }

        internal void Toggle(string scene)
        {
            // If a save failed, keep the captured samples for a retry instead of overwriting them.
            if (!Active && frames != null && values != null)
            {
                Active = true;
                Stop();
            }
            else if (Active) Stop();
            else Start(scene);
        }

        private void DisposeRecorders()
        {
            for (int i = 0; i < recorders.Length; i++)
            {
                if (recorders[i].Valid) recorders[i].Dispose();
                recorders[i] = default;
            }
        }

        private void WriteSample(StreamWriter writer, int row)
        {
            Sample s = frames[row];
            writer.Write(FormattableString.Invariant($"{s.Elapsed:F6},{s.Frame},{s.FrameMs:F4},{s.Scale:F3},{s.State},{s.Seed},{s.Wave},{s.TeamLevel},{s.Players},{s.Enemies},{s.Projectiles},{s.Pickups},{s.SlowFields},{s.Drops},{s.Gc0},{s.Gc1},{s.Gc2},{(s.Marked ? 1 : 0)},{(s.Focused ? 1 : 0)},"));
            if (s.TimingTimestamp != 0)
            {
                writer.Write(s.TimingTimestamp.ToString(Invariant));
                WriteTiming(writer, s.CpuMs);
                WriteTiming(writer, s.GpuMs);
                WriteTiming(writer, s.MainMs);
                WriteTiming(writer, s.RenderMs);
                WriteTiming(writer, s.PresentWaitMs, true);
            }
            else writer.Write(",,,,,");
            int offset = row * Metrics.Length;
            for (int i = 0; i < Metrics.Length; i++)
            {
                writer.Write(',');
                if (values[offset + i] >= 0) writer.Write(values[offset + i].ToString(Invariant));
            }
            writer.Write(FormattableString.Invariant($",{s.ScreenWidth},{s.ScreenHeight},{s.DisplayMode},{s.QualityLevel},{s.VSync},{s.TargetFps}"));
            writer.WriteLine();
        }

        private static void WriteTiming(StreamWriter writer, double value, bool allowZero = false)
        {
            writer.Write(',');
            if (value > 0 || allowZero && value == 0) writer.Write(value.ToString("F4", Invariant));
        }
    }
}
