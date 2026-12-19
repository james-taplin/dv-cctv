using System;
using System.Diagnostics;
using System.Threading;
using Unity.Collections;

namespace DVCCTV
{
    internal sealed class FfmpegFeed : IDisposable
    {
        internal static string ChannelUrl(bool monochrome) => monochrome ? "udp://127.0.0.1:49177" : "udp://127.0.0.1:49176";

        // ReadPixels starts at the bottom row. MPEG-TS carries short GOPs for late tuning.
        private static string Arguments(bool monochrome, VideoFormat format) =>
            "-hide_banner -loglevel error -nostdin " +
            $"-f rawvideo -pixel_format rgba -video_size {format.Width}x{format.Height} -framerate {format.FramesPerSecond} -i pipe:0 " +
            "-an -vf " + (monochrome ? "vflip,hue=s=0" : "vflip") +
            $" -c:v mpeg2video -pix_fmt yuv420p -aspect 4:3 -threads 1 -g {format.FramesPerSecond * 2 / 5} -bf 0 -q:v 5 " +
            "-muxdelay 0 -muxpreload 0 -flush_packets 1 -f mpegts " + ChannelUrl(monochrome) + "?pkt_size=1316";

        private readonly object gate = new object();
        private Process process;
        private readonly int frameBytes;
        private byte[] pending;
        private byte[] writing;
        private bool hasFrame;
        private bool stopping;
        private string failure;
        private string encoderError;

        internal FfmpegFeed(string executable, bool monochrome, VideoFormat format)
        {
            frameBytes = format.FrameBytes;
            pending = new byte[frameBytes];
            writing = new byte[frameBytes];
            process = new Process
            {
                StartInfo = new ProcessStartInfo(executable, Arguments(monochrome, format))
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardInput = true,
                    RedirectStandardError = true
                }
            };
            process.ErrorDataReceived += (_, e) =>
            {
                if (!string.IsNullOrWhiteSpace(e.Data))
                    Volatile.Write(ref encoderError, e.Data);
            };

            try
            {
                process.Start();
                process.BeginErrorReadLine();
                new Thread(WriteFrames) { IsBackground = true, Name = "DV CCTV FFmpeg pipe" }.Start();
            }
            catch
            {
                CloseProcess();
                throw;
            }
        }

        internal string Failure => Volatile.Read(ref failure);

        internal bool WantsFrame
        {
            get { lock (gate) return !hasFrame && !stopping; }
        }

        internal void Submit(NativeArray<byte> rgba)
        {
            lock (gate)
            {
                if (hasFrame || stopping)
                    return;

                // Unity owns the data only for the duration of the readback callback.
                rgba.CopyTo(pending);
                hasFrame = true;
                Monitor.Pulse(gate);
            }
        }

        private void WriteFrames()
        {
            try
            {
                var stdin = process.StandardInput.BaseStream;
                while (true)
                {
                    lock (gate)
                    {
                        while (!hasFrame && !stopping)
                            Monitor.Wait(gate);
                        if (stopping)
                            return;

                        var buffer = writing;
                        writing = pending;
                        pending = buffer;
                        hasFrame = false;
                    }

                    // FFmpeg can block on its pipe. Unity only copies into the single queued frame.
                    stdin.Write(writing, 0, frameBytes);
                }
            }
            catch (Exception ex)
            {
                lock (gate)
                {
                    if (!stopping)
                        Volatile.Write(ref failure, Volatile.Read(ref encoderError) ?? ex.Message);
                }
            }
            finally
            {
                lock (gate)
                {
                    stopping = true;
                    CloseProcess();
                }
            }
        }

        public void Dispose()
        {
            lock (gate)
            {
                stopping = true;
                Monitor.Pulse(gate);
                // Closing a pipe from another thread can block behind Write. Stop the child to unblock it.
                if (process != null)
                    KillProcess();
            }
        }

        private void CloseProcess()
        {
            KillProcess();
            process.Dispose();
            process = null;
        }

        private void KillProcess()
        {
            try
            {
                if (!process.HasExited)
                    process.Kill();
            }
            catch (InvalidOperationException) { }
            catch (System.ComponentModel.Win32Exception) { }
        }
    }
}
