using System;
using System.IO;
using custom_item_mod;
using DV.CabControls;
using DV.InventorySystem;
using DV.Utils;
using HarmonyLib;
using UnityEngine;
using UnityModManagerNet;
using Object = UnityEngine.Object;

namespace DVCCTV
{
    public sealed class VideoSettings : UnityModManager.ModSettings
    {
        public int ColourHeight = 640;
        public int ColourFps = 18;
        public int MonochromeHeight = 800;
        public int MonochromeFps = 24;

        public override void Save(UnityModManager.ModEntry entry) => Save(this, entry);
    }

    public static class Main
    {
        private static UnityModManager.ModEntry mod;
        private static string inventoryStatus;
        private static VideoSettings videoSettings;
        private static int colourResolutionChoice;
        private static int colourFpsChoice;
        private static int monochromeResolutionChoice;
        private static int monochromeFpsChoice;
        private static readonly int[] Heights = { 240, 480, 640, 800, 1080 };
        private static readonly int[] Rates = { 15, 18, 24, 30 };
        private static readonly string[] Resolutions = Array.ConvertAll(Heights, height => $"{height}p");
        private static readonly string[] FrameRates = Array.ConvertAll(Rates, fps => $"{fps} fps");

        internal static string FfmpegPath { get; private set; }

        internal static bool IsActive => mod != null && mod.Active;

        internal static VideoFormat FeedFormat(bool monochrome) => monochrome
            ? new VideoFormat(videoSettings.MonochromeHeight, videoSettings.MonochromeFps)
            : new VideoFormat(videoSettings.ColourHeight, videoSettings.ColourFps);

        public static bool Load(UnityModManager.ModEntry entry)
        {
            mod = entry;
            var televisionMod = UnityModManager.FindMod("DVTV");
            if (televisionMod == null)
            {
                entry.Logger.Error("DVTV 0.9.8b is required.");
                return false;
            }

            FfmpegPath = Path.GetFullPath(Path.Combine(televisionMod.Path, "ffmpeg.exe"));
            if (!File.Exists(FfmpegPath))
            {
                entry.Logger.Error("DVTV's ffmpeg.exe is missing. Install the DVTV 0.9.0b base before applying the 0.9.8b patch.");
                return false;
            }

            var harmony = new Harmony(entry.Info.Id);
            try
            {
                videoSettings = UnityModManager.ModSettings.Load<VideoSettings>(entry);
                var defaults = new VideoSettings();
                colourResolutionChoice = GetChoice(Heights, videoSettings.ColourHeight, defaults.ColourHeight);
                colourFpsChoice = GetChoice(Rates, videoSettings.ColourFps, defaults.ColourFps);
                monochromeResolutionChoice = GetChoice(Heights, videoSettings.MonochromeHeight, defaults.MonochromeHeight);
                monochromeFpsChoice = GetChoice(Rates, videoSettings.MonochromeFps, defaults.MonochromeFps);
                ApplyVideoChoices();

                var finalizeItems = AccessTools.Method(typeof(ItemModsFinder), "FinalizeItems");
                if (finalizeItems == null)
                    throw new MissingMethodException(nameof(ItemModsFinder), "FinalizeItems");

                var isBroadcast = AccessTools.PropertyGetter(typeof(DVTV.Television), nameof(DVTV.Television.IsBroadcast));
                if (isBroadcast == null)
                    throw new MissingMethodException(nameof(DVTV.Television), "get_IsBroadcast");

                CameraItem.Register();
                harmony.Patch(finalizeItems, prefix: new HarmonyMethod(typeof(Main), nameof(AddCameraItems)));
                harmony.Patch(isBroadcast, postfix: new HarmonyMethod(typeof(CctvReception), nameof(CctvReception.AfterIsBroadcast)));
            }
            catch (Exception ex)
            {
                CustomGadgetBaseMap.UnregisterGadgetImplementation(typeof(CameraProxy));
                harmony.UnpatchAll(entry.Info.Id);
                entry.Logger.LogException("Could not initialize DV CCTV.", ex);
                return false;
            }

            entry.OnGUI = DrawOptions;
            return true;
        }

        private static void AddCameraItems()
        {
            try
            {
                ItemModsFinder.CustomItems.Add(CameraItem.Build(false));
                ItemModsFinder.CustomItems.Add(CameraItem.Build(true));
            }
            catch (Exception ex)
            {
                mod.Logger.LogException("Could not add the CCTV camera to Custom Item Mod.", ex);
            }
        }

        private static void DrawOptions(UnityModManager.ModEntry entry)
        {
            DrawVideoChoices("Colour camera", FeedFormat(false), ref colourResolutionChoice, ref colourFpsChoice);
            DrawVideoChoices("Black-and-white camera", FeedFormat(true), ref monochromeResolutionChoice, ref monochromeFpsChoice);

            bool changed = videoSettings.ColourHeight != Heights[colourResolutionChoice] ||
                           videoSettings.ColourFps != Rates[colourFpsChoice] ||
                           videoSettings.MonochromeHeight != Heights[monochromeResolutionChoice] ||
                           videoSettings.MonochromeFps != Rates[monochromeFpsChoice];
            if (changed && GUILayout.Button("Apply video settings"))
            {
                ApplyVideoChoices();
                videoSettings.Save(entry);
            }
            GUILayout.Space(8f);

            if (GUILayout.Button("Add colour camera"))
                inventoryStatus = GiveCamera(CameraItem.ColourName);
            if (GUILayout.Button("Add black-and-white camera"))
                inventoryStatus = GiveCamera(CameraItem.MonochromeName);
            if (GUILayout.Button("Add full-size DVTV set"))
                inventoryStatus = GiveItem("full-size DVTV set", () => DVTV.ModItems.Template(DVTV.TvKind.Crt.PrefabName));
            if (!string.IsNullOrEmpty(inventoryStatus))
                GUILayout.Label(inventoryStatus);
        }

        private static int GetChoice(int[] options, int value, int defaultValue)
        {
            int index = Array.IndexOf(options, value);
            return index >= 0 ? index : Array.IndexOf(options, defaultValue);
        }

        private static void ApplyVideoChoices()
        {
            videoSettings.ColourHeight = Heights[colourResolutionChoice];
            videoSettings.ColourFps = Rates[colourFpsChoice];
            videoSettings.MonochromeHeight = Heights[monochromeResolutionChoice];
            videoSettings.MonochromeFps = Rates[monochromeFpsChoice];
        }

        private static void DrawVideoChoices(string label, VideoFormat current, ref int resolution, ref int fps)
        {
            GUILayout.Label($"{label}: {current}");
            GUILayout.BeginHorizontal();
            GUILayout.Label("Resolution", GUILayout.Width(80f));
            resolution = GUILayout.Toolbar(resolution, Resolutions);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Frame rate", GUILayout.Width(80f));
            fps = GUILayout.Toolbar(fps, FrameRates);
            GUILayout.EndHorizontal();
        }

        private static string GiveCamera(string itemName) =>
            // Custom Item Mod resolves the non-generic Resources.Load overload.
            GiveItem(itemName, () => Resources.Load("custom_item_mod/" + itemName + "/prefab") as GameObject);

        private static string GiveItem(string itemName, Func<GameObject> findPrefab)
        {
            if (!WorldStreamingInit.IsLoaded || UnloadWatcher.isUnloading || !PlayerManager.PlayerTransform)
                return "Load a game first.";

            var inventory = SingletonBehaviour<Inventory>.Instance;
            if (!inventory)
                return "Player inventory is unavailable.";

            GameObject item = null;
            bool inserted = false;
            try
            {
                var prefab = findPrefab();
                if (!prefab)
                    return itemName + " is unavailable. Check the DV CCTV and DVTV logs.";

                item = Object.Instantiate(prefab, PlayerManager.PlayerTransform.position, Quaternion.identity);
                if (!item.activeSelf)
                    item.SetActive(true);
                var spec = item.GetComponent<InventoryItemSpec>();
                if (!spec || !item.GetComponent<ItemBase>())
                    return "Could not initialize " + itemName + ".";
                if (!inventory.CanAddItem(item))
                    return "Make room in your inventory first.";

                spec.BelongsToPlayer = true;
                inventory.AddItemToInventory(item, false);
                inserted = inventory.Contains(item, includeDropped: false);
                return inserted ? "Added " + itemName + "." : "Inventory could not accept " + itemName + ".";
            }
            catch (Exception ex)
            {
                inserted = item && inventory.Contains(item, includeDropped: false);
                mod.Logger.LogException("Could not give " + itemName + ".", ex);
                return inserted ? "Added " + itemName + "." : "Could not add " + itemName + ". Check the DV CCTV log.";
            }
            finally
            {
                if (item && !inserted)
                    Object.Destroy(item);
            }
        }

        internal static void Log(string message) => mod.Logger.Log(message);

        internal static void Warn(string message) => mod.Logger.Warning(message);
    }
}
