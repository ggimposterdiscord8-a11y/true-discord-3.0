using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace TrueDiscord.Diagnostics
{
    /// <summary>
    /// On-demand, local-only diagnostics for the native app and its WebView2 process group.
    /// It does not inspect page content, cookies, tokens, messages, or network traffic.
    /// </summary>
    internal sealed class DiagnosticsService
    {
        private readonly Stopwatch _initialization = new Stopwatch();
        private readonly Stopwatch _navigation = new Stopwatch();
        private readonly Stopwatch _restore = new Stopwatch();
        private TimeSpan? _lastInitialization;
        private TimeSpan? _lastNavigation;
        private TimeSpan? _lastRestore;
        private bool? _lastNavigationSucceeded;
        private readonly object _sync = new object();

        public void InitializationStarted()
        {
            lock (_sync) _initialization.Restart();
        }

        public void InitializationCompleted()
        {
            lock (_sync)
            {
                if (_initialization.IsRunning)
                {
                    _lastInitialization = _initialization.Elapsed;
                    _initialization.Stop();
                }
            }
        }

        public void InitializationFailed()
        {
            lock (_sync)
            {
                if (_initialization.IsRunning)
                {
                    _lastInitialization = _initialization.Elapsed;
                    _initialization.Stop();
                }
            }
        }

        public void NavigationStarted()
        {
            lock (_sync) _navigation.Restart();
        }

        public void NavigationCompleted(bool succeeded)
        {
            lock (_sync)
            {
                if (_navigation.IsRunning)
                {
                    _lastNavigation = _navigation.Elapsed;
                    _navigation.Stop();
                }
                _lastNavigationSucceeded = succeeded;
            }
        }

        public void RestoreStarted()
        {
            lock (_sync) _restore.Restart();
        }

        public void RestoreCompleted()
        {
            lock (_sync)
            {
                if (_restore.IsRunning)
                {
                    _lastRestore = _restore.Elapsed;
                    _restore.Stop();
                }
            }
        }

        public string GetTimingReport()
        {
            lock (_sync)
            {
                return string.Join(Environment.NewLine, new[]
                {
                    "WebView2 initialization: " + Format(_lastInitialization),
                    "Last navigation completion: " + Format(_lastNavigation) +
                        (_lastNavigationSucceeded.HasValue ? (_lastNavigationSucceeded.Value ? " (success)" : " (failed)") : ""),
                    "Last tray/window restore path: " + Format(_lastRestore)
                });
            }
        }

        /// <summary>
        /// Samples the supplied process IDs twice. CPU is normalized to total logical-machine capacity.
        /// Process IDs should include the native app and IDs returned by CoreWebView2Environment.GetProcessInfos().
        /// </summary>
        public async Task<DiagnosticsSnapshot> CaptureAsync(
            IEnumerable<int> processIds,
            string mode,
            bool webViewSuspended,
            CancellationToken cancellationToken = default(CancellationToken))
        {
            int[] ids = (processIds ?? Enumerable.Empty<int>())
                .Where(id => id > 0)
                .Distinct()
                .ToArray();

            Stopwatch wall = Stopwatch.StartNew();
            ProcessSample first = ReadProcesses(ids);
            await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken).ConfigureAwait(false);
            ProcessSample second = ReadProcesses(ids);
            wall.Stop();

            double cpuPercent = 0;
            if (wall.Elapsed.TotalMilliseconds > 0)
            {
                double cpuDeltaMs = Math.Max(0, (second.TotalCpu - first.TotalCpu).TotalMilliseconds);
                cpuPercent = cpuDeltaMs / wall.Elapsed.TotalMilliseconds / Math.Max(1, Environment.ProcessorCount) * 100.0;
            }

            return new DiagnosticsSnapshot
            {
                CapturedAtLocal = DateTime.Now,
                Mode = mode ?? "Unknown",
                WebViewSuspended = webViewSuspended,
                ProcessCount = second.ProcessCount,
                CpuPercentOfTotalMachine = cpuPercent,
                WorkingSetBytes = second.WorkingSetBytes,
                PrivateBytes = second.PrivateBytes,
                SampleDuration = wall.Elapsed,
                TimingReport = GetTimingReport()
            };
        }

        private static ProcessSample ReadProcesses(IEnumerable<int> ids)
        {
            var sample = new ProcessSample();
            foreach (int id in ids)
            {
                try
                {
                    using (Process process = Process.GetProcessById(id))
                    {
                        process.Refresh();
                        sample.TotalCpu += process.TotalProcessorTime;
                        sample.WorkingSetBytes += Math.Max(0, process.WorkingSet64);
                        sample.PrivateBytes += Math.Max(0, process.PrivateMemorySize64);
                        sample.ProcessCount++;
                    }
                }
                catch (ArgumentException) { /* Process exited between WebView2 enumeration and sampling. */ }
                catch (InvalidOperationException) { /* Process exited while being sampled. */ }
                catch (System.ComponentModel.Win32Exception) { /* Process metrics unavailable due to permissions/race. */ }
            }
            return sample;
        }

        private static string Format(TimeSpan? value)
        {
            return value.HasValue ? value.Value.TotalMilliseconds.ToString("F0") + " ms" : "Not measured yet";
        }

        private sealed class ProcessSample
        {
            public TimeSpan TotalCpu;
            public long WorkingSetBytes;
            public long PrivateBytes;
            public int ProcessCount;
        }
    }

    internal sealed class DiagnosticsSnapshot
    {
        public DateTime CapturedAtLocal { get; set; }
        public string Mode { get; set; }
        public bool WebViewSuspended { get; set; }
        public int ProcessCount { get; set; }
        public double CpuPercentOfTotalMachine { get; set; }
        public long WorkingSetBytes { get; set; }
        public long PrivateBytes { get; set; }
        public TimeSpan SampleDuration { get; set; }
        public string TimingReport { get; set; }

        public string ToReport()
        {
            var text = new StringBuilder();
            text.AppendLine("TRUE DISCORD — LOCAL PERFORMANCE DIAGNOSTICS");
            text.AppendLine("Captured: " + CapturedAtLocal.ToString("yyyy-MM-dd HH:mm:ss zzz"));
            text.AppendLine("Mode: " + Mode);
            text.AppendLine("WebView2 state: " + (WebViewSuspended ? "Suspended" : "Running / not reported suspended"));
            text.AppendLine("Processes sampled: " + ProcessCount);
            text.AppendLine("CPU (percentage of total logical-machine capacity, ~1 second): " + CpuPercentOfTotalMachine.ToString("F2") + "%");
            text.AppendLine("Process-group working set: " + ToMiB(WorkingSetBytes) + " MiB");
            text.AppendLine("Process-group private bytes: " + ToMiB(PrivateBytes) + " MiB");
            text.AppendLine("Sample duration: " + SampleDuration.TotalMilliseconds.ToString("F0") + " ms");
            text.AppendLine();
            text.AppendLine("TIMINGS");
            text.AppendLine(TimingReport ?? "No timing data available.");
            text.AppendLine();
            text.AppendLine("Privacy: This report contains process performance and timing data only. It does not read Discord messages, credentials, tokens, cookies, or page contents.");
            text.AppendLine("Note: GPU utilization and frame presentation are not measured by this service. Use Windows Task Manager GPU engine columns or a graphics profiler for those measurements.");
            return text.ToString();
        }

        private static string ToMiB(long bytes)
        {
            return (bytes / 1024.0 / 1024.0).ToString("F1");
        }
    }
}
