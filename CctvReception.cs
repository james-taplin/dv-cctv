using System;
using DVTV;

namespace DVCCTV
{
    internal static class CctvReception
    {
        internal static bool IsRequested(bool monochrome)
        {
            // Source is set before the first picture. Waiting for playback would deadlock tuning.
            var sets = TvSet.All;
            string channel = FfmpegFeed.ChannelUrl(monochrome);
            for (int i = 0; i < sets.Count; i++)
            {
                var set = sets[i];
                if (!set) continue;
                var tv = set.Tv;
                if (tv && tv.isActiveAndEnabled && tv.PowerOn &&
                    string.Equals(tv.Source, channel, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        // DVTV uses this classification for simulated reception and its signal readout.
        internal static void AfterIsBroadcast(Television __instance, ref bool __result)
        {
            if (!__result)
                return;

            string source = __instance.Source;
            if (string.Equals(source, FfmpegFeed.ChannelUrl(false), StringComparison.OrdinalIgnoreCase) ||
                string.Equals(source, FfmpegFeed.ChannelUrl(true), StringComparison.OrdinalIgnoreCase))
                __result = false;
        }
    }
}
