using System;
using System.IO;
using System.Reflection;
using custom_item_mod;
using DV.Customization.Gadgets;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DVCCTV
{
    public sealed class CameraProxy : custom_item_components.GadgetBase
    {
        [SerializeField] internal bool Monochrome;
    }

    internal static class CameraItem
    {
        internal const string ColourName = "CCTV Camera (Colour)";
        internal const string MonochromeName = "CCTV Camera (Black & White)";
        private static readonly Vector3 BoundsCenter = new Vector3(0f, 0f, -0.115f);
        private static readonly Vector3 BoundsSize = new Vector3(0.18f, 0.15f, 0.23f);
        private static FieldInfo highlightMeshes;

        internal static void Register()
        {
            highlightMeshes = AccessTools.Field(typeof(GadgetBase), "highlightMeshes")
                ?? throw new MissingFieldException(nameof(GadgetBase), "highlightMeshes");
            CustomGadgetBaseMap.RegisterGadgetImplementation(typeof(CameraProxy), typeof(CctvCamera), ConfigureGadget);
        }

        internal static CustomItem Build(bool monochrome)
        {
            var holder = new GameObject("DVCCTV_PrefabHolder");
            holder.SetActive(false);

            try
            {
                var item = new GameObject(monochrome ? "DVCCTV_MonochromeCamera" : "DVCCTV_ColourCamera");
                item.transform.SetParent(holder.transform, false);
                var model = new GameObject("CameraModel");
                model.transform.SetParent(item.transform, false);
                CameraModel.Build(model.transform, monochrome);

                // GadgetItem instantiates the mounted gadget separately. A gadget collider
                // inside the loose item would let the empty hand try to remove an unlinked camera.
                var gadget = Object.Instantiate(model, holder.transform, false);
                gadget.name = "CameraGadget";
                var proxy = gadget.AddComponent<CameraProxy>();
                proxy.Monochrome = monochrome;
                proxy.boundsCenter = BoundsCenter;
                proxy.boundsSize = BoundsSize;
                proxy.requiredMountPoints = 0;
                proxy.removalMethod = custom_item_components.GadgetBase.GadgetRemovalMethod.Any;
                item.AddComponent<custom_item_components.GadgetItem>().gadget = proxy;
                AddCollider(item);

                var info = new CustomItemInfo
                {
                    Name = monochrome ? MonochromeName : ColourName,
                    Description = "Tool-free camera. Fit it to a surface and tune DVTV to " + FfmpegFeed.ChannelUrl(monochrome) + ".",
                    Amount = 1,
                    Price = 300,
                    ShelfBounds = new Vector3(0.20f, 0.16f, 0.25f)
                };
                CreateIcons(monochrome, out var icon, out var dropped);
                var camera = new CustomItem(info, item, icon, dropped);
                // The external gadget reference survives item cloning. Keep its template
                // alongside the item under Custom Item Mod's inactive prefab root.
                gadget.transform.SetParent(camera.ItemPrefab.transform.parent, false);
                PlaceShelfPreview(camera);
                return camera;
            }
            finally
            {
                // Custom Item Mod clones both the item and its shelf preview during construction.
                Object.Destroy(holder);
            }
        }

        private static void PlaceShelfPreview(CustomItem camera)
        {
            // Custom Item Mod creates the preview before adding the scanner.
            var shelf = camera.ShopData.shelfItem.transform;
            var preview = shelf.GetChild(0);
            preview.localRotation = Quaternion.Euler(0f, 180f, 0f);
            preview.localPosition = Vector3.zero;

            // CameraModel batches every material in the same local coordinate system.
            var parts = preview.GetComponentsInChildren<MeshFilter>(true);
            var visible = parts[0].sharedMesh.bounds;
            for (int i = 1; i < parts.Length; i++)
                visible.Encapsulate(parts[i].sharedMesh.bounds);

            // A half turn reverses X and Z while preserving the extents.
            visible.center = preview.localRotation * visible.center;

            // The shelf lip is at Z = 0, with stock extending into negative Z.
            preview.localPosition = new Vector3(-visible.center.x, -visible.min.y, -0.025f - visible.max.z);
        }

        private static void ConfigureGadget(custom_item_components.GadgetBase source, ref GadgetBase target)
        {
            ((CctvCamera)target).Monochrome = ((CameraProxy)source).Monochrome;
            AddCollider(target.gameObject);
            highlightMeshes.SetValue(target, target.GetComponentsInChildren<MeshFilter>(true));
        }

        private static void AddCollider(GameObject target)
        {
            var box = target.AddComponent<BoxCollider>();
            box.center = BoundsCenter;
            box.size = BoundsSize;
        }

        private static void CreateIcons(bool monochrome, out Sprite standard, out Sprite dropped)
        {
            var file = monochrome ? "black-and-white-camera.png" : "colour-camera.png";
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            using (var stream = typeof(CameraItem).Assembly.GetManifestResourceStream("DVCCTV.Icons." + file))
            using (var reader = new BinaryReader(stream ?? throw new FileNotFoundException(file)))
            {
                if (!texture.LoadImage(reader.ReadBytes((int)stream.Length)))
                    throw new InvalidDataException("Invalid camera icon " + file);
            }

            // Match Rail-Rider's faded greyscale slot for a dropped item.
            var pixels = texture.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                var p = pixels[i];
                var grey = (byte)((30 * p.r + 59 * p.g + 11 * p.b) / 100);
                pixels[i] = new Color32(grey, grey, grey, (byte)(p.a * 0.4f));
            }
            var faded = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false);
            faded.SetPixels32(pixels);
            faded.Apply(false, true);

            var rect = new Rect(0, 0, texture.width, texture.height);
            var pivot = new Vector2(0.5f, 0.5f);
            standard = Sprite.Create(texture, rect, pivot);
            dropped = Sprite.Create(faded, rect, pivot);
        }
    }
}
