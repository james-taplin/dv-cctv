using System;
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
                var gadget = new GameObject("CameraGadget");
                gadget.transform.SetParent(item.transform, false);

                CameraModel.Build(gadget.transform, monochrome);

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
                var icon = CreateIcon(monochrome);
                var camera = new CustomItem(info, item, icon, icon);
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

        private static Sprite CreateIcon(bool monochrome)
        {
            const int size = 32;
            var pixels = new Color32[size * size];
            var body = monochrome ? new Color32(70, 73, 76, 255) : new Color32(220, 217, 188, 255);
            var trim = monochrome ? new Color32(154, 114, 67, 255) : new Color32(25, 76, 97, 255);
            var glass = monochrome ? new Color32(144, 160, 96, 255) : new Color32(81, 156, 183, 255);
            for (int y = 8; y <= 24; y++)
            for (int x = 3; x <= 28; x++)
            {
                if (monochrome)
                {
                    if (x > 8 && (y < 10 || y > 22))
                        continue;
                    pixels[y * size + x] = x < 7 || x is 23 or 24 ? trim : x >= 25 && y >= 13 && y <= 19 ? glass : body;
                }
                else
                {
                    pixels[y * size + x] = y >= 21 || x < 7 ? trim : x >= 24 && y >= 12 && y <= 18 ? glass : body;
                }
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }
    }
}
