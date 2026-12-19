namespace DVCCTV
{
    internal readonly struct VideoFormat
    {
        internal readonly int Width;
        internal readonly int Height;
        internal readonly int FramesPerSecond;

        internal int FrameBytes => Width * Height * 4;

        internal VideoFormat(int height, int framesPerSecond)
        {
            Height = height;
            // Round the 4:3 width to an even sample count for YUV 4:2:0.
            Width = 2 * ((2 * height + 1) / 3);
            FramesPerSecond = framesPerSecond;
        }

        public override string ToString() => $"{Width}×{Height} at {FramesPerSecond} fps";
    }
}
