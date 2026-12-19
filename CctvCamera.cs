using System;
using DV.Customization.Gadgets;
using UnityEngine;
using UnityEngine.Rendering;

namespace DVCCTV
{
    public sealed class CctvCamera : GadgetBase
    {
        private const float RetrySeconds = 5f;
        private static readonly CctvCamera[] activeCameras = new CctvCamera[2];
        [SerializeField] internal bool Monochrome;

        private int ChannelIndex => Monochrome ? 1 : 0;
        private Camera lens;
        private RenderTexture renderTarget;
        private Texture2D readback;
        private const int MaxPending = 2;
        private ReadbackBatch batch;
        private bool asyncFailed;
        private FfmpegFeed feed;
        private VideoFormat activeFormat;
        private float nextFrame;
        private float nextStart;
        private string lastFailure;

        private void LateUpdate()
        {
            if (!IsLinked || !Main.IsActive || UnloadWatcher.isUnloading ||
                !CctvReception.IsRequested(Monochrome))
            {
                if (activeCameras[ChannelIndex] == this)
                    StopFeed();
                return;
            }

            var active = activeCameras[ChannelIndex];
            if (active != null && active != this)
                return;

            var requested = Main.FeedFormat(Monochrome);
            if (feed != null && (requested.Height != activeFormat.Height ||
                                 requested.FramesPerSecond != activeFormat.FramesPerSecond))
                StopFeed();

            float now = Time.unscaledTime;
            if (now < nextStart)
                return;

            try
            {
                if (feed == null)
                    StartFeed(now, requested);

                if (feed.Failure != null)
                {
                    ScheduleRetry(now, feed.Failure);
                    return;
                }

                if (now < nextFrame || !feed.WantsFrame || batch?.Pending >= MaxPending)
                    return;

                nextFrame = Mathf.Max(nextFrame + 1f / activeFormat.FramesPerSecond, now);
                CaptureFrame();
            }
            catch (Exception ex)
            {
                ScheduleRetry(now, ex.Message);
            }
        }

        private void StartFeed(float now, VideoFormat format)
        {
            activeCameras[ChannelIndex] = this;
            activeFormat = format;
            renderTarget = new RenderTexture(format.Width, format.Height, 24, RenderTextureFormat.ARGB32);
            if (!renderTarget.Create())
                throw new InvalidOperationException("Unable to allocate the CCTV render texture.");

            var viewpoint = new GameObject("CCTV viewpoint");
            viewpoint.transform.SetParent(transform, false);
            viewpoint.transform.localPosition = new Vector3(0f, 0f, -0.23f);
            viewpoint.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            lens = viewpoint.AddComponent<Camera>();
            lens.enabled = false;
            lens.stereoTargetEye = StereoTargetEyeMask.None;
            lens.targetTexture = renderTarget;
            lens.nearClipPlane = 0.05f;
            lens.farClipPlane = 250f;
            lens.fieldOfView = 55f;
            lens.aspect = 4f / 3f;
            lens.allowHDR = false;
            lens.allowMSAA = false;

            feed = new FfmpegFeed(Main.FfmpegPath, Monochrome, format);
            nextFrame = now;
            if (!asyncFailed && SystemInfo.supportsAsyncGPUReadback)
                EnableAsyncCapture();
            string mode = batch != null ? "async" : "synchronous";
            Main.Log($"Mounted camera started at {FfmpegFeed.ChannelUrl(Monochrome)}, {format}, {mode} readback");
        }

        private sealed class ReadbackBatch
        {
            internal int Pending;
            internal Action<AsyncGPUReadbackRequest> Complete;
        }

        private void EnableAsyncCapture()
        {
            // Each feed owns its callback and texture, even across a rapid retune.
            var target = renderTarget;
            var current = batch = new ReadbackBatch();
            current.Complete = request =>
            {
                current.Pending--;
                if (batch != current)
                {
                    if (current.Pending == 0 && target)
                    {
                        target.Release();
                        Destroy(target);
                    }
                    return;
                }

                if (asyncFailed) return;
                try
                {
                    if (request.hasError)
                        UseFallback("GPU request failed");
                    else
                        feed.Submit(request.GetData<byte>());
                }
                catch (Exception ex)
                {
                    UseFallback(ex.Message);
                }
            };
        }

        private void UseFallback(string reason)
        {
            asyncFailed = true;
            Main.Warn("Using synchronous CCTV readback. " + reason);
        }

        private void CaptureFrame()
        {
            var previous = RenderTexture.active;
            try
            {
                lens.Render();
                if (batch != null && !asyncFailed)
                {
                    batch.Pending++;
                    try
                    {
                        AsyncGPUReadback.Request(renderTarget, 0, TextureFormat.RGBA32, batch.Complete);
                    }
                    catch (Exception ex)
                    {
                        batch.Pending--;
                        UseFallback(ex.Message);
                    }
                    return;
                }

                if (!readback)
                    readback = new Texture2D(activeFormat.Width, activeFormat.Height, TextureFormat.RGBA32, false);
                RenderTexture.active = renderTarget;
                readback.ReadPixels(new Rect(0, 0, activeFormat.Width, activeFormat.Height), 0, 0, false);
                feed.Submit(readback.GetRawTextureData<byte>());
            }
            finally
            {
                RenderTexture.active = previous;
            }
        }

        private void ScheduleRetry(float now, string message)
        {
            if (lastFailure != message)
                Main.Warn("CCTV feed interrupted. " + message);
            lastFailure = message;
            StopFeed();
            nextStart = now + RetrySeconds;
        }

        protected override void OnBeforeUnlinked()
        {
            StopFeed();
            nextStart = 0f;
            lastFailure = null;
            base.OnBeforeUnlinked();
        }

        private void OnDisable() => StopFeed();

        private void OnApplicationQuit() => StopFeed();

        private void StopFeed()
        {
            var encoder = feed;
            feed = null;
            encoder?.Dispose();

            if (lens != null)
            {
                lens.targetTexture = null;
                Destroy(lens.gameObject);
                lens = null;
            }

            // The final outstanding callback releases a retired texture without a GPU wait.
            if (renderTarget != null && (batch == null || batch.Pending == 0))
            {
                renderTarget.Release();
                Destroy(renderTarget);
            }
            renderTarget = null;
            batch = null;

            if (readback != null)
            {
                Destroy(readback);
                readback = null;
            }

            if (encoder != null)
                Main.Log($"Mounted camera stopped at {FfmpegFeed.ChannelUrl(Monochrome)}");
            if (activeCameras[ChannelIndex] == this)
                activeCameras[ChannelIndex] = null;
        }
    }
}
