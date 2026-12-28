using System.Collections.Generic;
using UnityEngine;

namespace DVCCTV
{
    // All dimensions are in metres. Z=0 is the mount face and the optical axis is -Z.
    internal static class CameraModel
    {
        private static Material enamel, blue, graphite, rubber, steel, bronze, lamp;
        private static Material colourBadge, monoBadge, colourGlass, monoGlass, whiteMark;

        internal static void Build(Transform parent, bool monochrome)
        {
            PrepareMaterials();
            Box(parent, "Mount plate", new Vector3(0, 0, -.007f), new Vector3(.145f, .122f, .014f), .009f, graphite);
            Box(parent, "Gasket", new Vector3(0, 0, -.017f), new Vector3(.130f, .108f, .008f), .003f, rubber);
            foreach (var x in new[] { -.060f, .060f })
            foreach (var y in new[] { -.047f, .047f })
                Ring(parent, "Mount screw", x, y, -.023f, -.017f, .0054f, .0041f, .001f, 8, steel);

            if (monochrome)
                BuildMono(parent);
            else
                BuildColour(parent);

            BatchMaterials(parent);
        }

        private static void BatchMaterials(Transform parent)
        {
            var parts = parent.GetComponentsInChildren<MeshFilter>(true);
            var groups = new Dictionary<Material, List<CombineInstance>>();
            foreach (var part in parts)
            {
                var mat = part.GetComponent<MeshRenderer>().sharedMaterial;
                if (!groups.TryGetValue(mat, out var meshes))
                    groups.Add(mat, meshes = new List<CombineInstance>());
                meshes.Add(new CombineInstance
                {
                    mesh = part.sharedMesh,
                    transform = parent.worldToLocalMatrix * part.transform.localToWorldMatrix
                });
            }
            foreach (var group in groups)
            {
                var mesh = new Mesh { name = group.Key.name };
                mesh.CombineMeshes(group.Value.ToArray());
                Part(parent, mesh.name, mesh, group.Key);
            }
            foreach (var part in parts)
            {
                Object.DestroyImmediate(part.sharedMesh);
                Object.DestroyImmediate(part.gameObject);
            }
        }

        private static void BuildColour(Transform parent)
        {
            Box(parent, "Rear casting", new Vector3(0, 0, -.039f), new Vector3(.136f, .106f, .042f), .009f, blue);
            Box(parent, "Enamel housing", new Vector3(0, 0, -.104f), new Vector3(.143f, .108f, .116f), .009f, enamel);
            Box(parent, "Front gasket", new Vector3(0, 0, -.166f), new Vector3(.130f, .092f, .013f), .005f, rubber);
            Box(parent, "Lens panel", new Vector3(0, 0, -.175f), new Vector3(.123f, .086f, .012f), .006f, graphite);
            Box(parent, "Sunshield crown", new Vector3(0, .060f, -.132f), new Vector3(.170f, .022f, .186f), .007f, blue);
            foreach (var side in new[] { -1, 1 })
            {
                Box(parent, "Sunshield lip", new Vector3(side * .078f, .043f, -.171f),
                    new Vector3(.013f, .030f, .105f), .004f, blue);
                SideBadge(parent, side, .072f, .007f, -.116f, .074f, .031f, colourBadge);
                for (int i = 0; i < 5; i++)
                    Box(parent, "Cooling slot", new Vector3(side * .0718f, -.033f, -.080f - i * .010f),
                        new Vector3(.0018f, .0040f, .0055f), .0006f, rubber);
            }

            Ring(parent, "Anodised lens bezel", 0, 0, -.211f, -.179f, .037f, .028f, .004f, 40, graphite);
            Ring(parent, "Lens trim", 0, 0, -.212f, -.207f, .032f, .028f, .0014f, 40, steel);
            Disc(parent, "Coated colour optics", -.208f, .028f, colourGlass);
            Ring(parent, "Power LED collar", .051f, -.024f, -.184f, -.177f, .005f, .0027f, .001f, 16, steel);
            Ring(parent, "Power LED", .051f, -.024f, -.186f, -.180f, .0027f, 0, .001f, 16, lamp);
        }

        private static void BuildMono(Transform parent)
        {
            Box(parent, "Steel pedestal", new Vector3(0, -.033f, -.046f), new Vector3(.100f, .055f, .062f), .007f, graphite);
            Ring(parent, "Rear service cap", 0, 0, -.069f, -.028f, .052f, 0, .005f, 36, bronze);
            Ring(parent, "Black barrel", 0, 0, -.159f, -.056f, .055f, 0, .008f, 40, graphite);
            Ring(parent, "Barrel end ring", 0, 0, -.164f, -.147f, .056f, .044f, .002f, 40, steel);
            Ring(parent, "Focus collar", 0, 0, -.203f, -.159f, .052f, .035f, .002f, 40, graphite);
            for (int i = 0; i < 28; i++)
            {
                float angle = 2f * Mathf.PI * i / 28f;
                float x = Mathf.Cos(angle), y = Mathf.Sin(angle);
                var tooth = Box(parent, "Focus grip", new Vector3(x * .052f, y * .052f, -.182f),
                    new Vector3(.0048f, .007f, .032f), .0012f, graphite);
                tooth.localRotation = Quaternion.Euler(0, 0, angle * Mathf.Rad2Deg - 90f);
            }

            Ring(parent, "Bronze retaining ring", 0, 0, -.218f, -.200f, .049f, .035f, .003f, 40, bronze);
            Ring(parent, "Inner baffle", 0, 0, -.214f, -.202f, .036f, .027f, .0015f, 40, rubber);
            Disc(parent, "Coated monochrome optics", -.210f, .027f, monoGlass);
            foreach (var side in new[] { -1, 1 })
            {
                Box(parent, "Serial plate", new Vector3(side * .054f, 0, -.104f),
                    new Vector3(.006f, .042f, .067f), .0025f, bronze);
                SideBadge(parent, side, .0572f, 0, -.104f, .059f, .035f, monoBadge);
            }
            for (int i = -2; i <= 2; i++)
                Box(parent, "Focus mark", new Vector3(i * .007f, .056f, -.173f),
                    new Vector3(.0014f, .0015f, i == 0 ? .009f : .005f), .0005f, whiteMark);
        }

        private static void PrepareMaterials()
        {
            if (enamel != null)
                return;

            // Keep the original average tint without a repeating coordinate pattern.
            var noise = new System.Random(904);
            var grain = Texture("Powder coat grain", 128, 128, (x, y) =>
            {
                byte value = (byte)noise.Next(237, 243);
                return new Color32(value, value, value, 255);
            });
            enamel = Material("Warm enamel", new Color32(220, 217, 188, 255), .37f, 0f, grain);
            blue = Material("Petrol blue powder coat", new Color32(25, 76, 97, 255), .43f, .12f, grain);
            graphite = Material("Graphite die-cast alloy", new Color32(63, 66, 67, 255), .37f, .22f, grain);
            rubber = Material("Rubber and optical baffle", new Color32(22, 25, 27, 255), .12f);
            steel = Material("Satin steel", new Color32(141, 155, 159, 255), .55f, .55f, grain);
            bronze = Material("Dark bronze", new Color32(143, 111, 67, 255), .49f, .43f, grain);
            lamp = Material("Amber indicator", new Color32(255, 154, 37, 255), .55f);
            lamp.EnableKeyword("_EMISSION");
            lamp.SetColor("_EmissionColor", new Color(.38f, .15f, .02f));
            whiteMark = Material("Ivory scale marks", new Color32(219, 206, 151, 255), .22f);
            colourBadge = Badge("Colour badge", "COLOUR", "CCTV 04", new Color32(19, 62, 82, 255),
                new Color32(242, 237, 210, 255), true);
            monoBadge = Badge("Monochrome badge", "MONO", "CCTV 02", new Color32(37, 37, 33, 255),
                new Color32(231, 204, 149, 255), false);
            colourGlass = Optics("Blue-violet lens coating", new Color32(49, 157, 173, 255),
                new Color32(98, 53, 139, 255));
            monoGlass = Optics("Amber-green lens coating", new Color32(127, 151, 78, 255),
                new Color32(166, 96, 46, 255));
        }

        private static Material Material(string name, Color colour, float gloss, float metal = 0, Texture2D texture = null)
        {
            var material = new Material(Shader.Find("Standard")) { name = name, color = colour, mainTexture = texture };
            material.SetFloat("_Glossiness", gloss);
            material.SetFloat("_Metallic", metal);
            return material;
        }

        private static Texture2D Texture(string name, int width, int height, System.Func<int, int, Color32> sample)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = sample(x, y);
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        private static Material Optics(string name, Color tint, Color coating)
        {
            var map = Texture(name, 128, 128, (x, y) =>
            {
                var p = new Vector2((x - 63.5f) / 64f, (y - 63.5f) / 64f);
                float r = p.magnitude;
                float highlight = Mathf.Exp(-((p - new Vector2(-.28f, .32f)).sqrMagnitude) * 17f);
                float ring = Mathf.Exp(-Mathf.Pow((r - .74f) * 18f, 2f));
                return (Color32)(Color.Lerp(tint, coating, r) * (.22f + .56f * highlight + .36f * ring));
            });
            return Material(name, Color.white, .91f, .18f, map);
        }

        private static Material Badge(string name, string title, string type, Color32 background, Color32 ink, bool colour)
        {
            var map = Texture(name, 256, 96, (x, y) =>
            {
                if (x < 4 || x >= 252 || y < 4 || y >= 92)
                    return ink;
                if (TextPixel(title, x - 17, y - 43, 6) || TextPixel(type, x - 18, y - 14, 3))
                    return ink;
                if (colour && x >= 196 && x < 240 && y >= 15 && y < 32)
                    return x < 210 ? new Color32(218, 92, 72, 255) :
                        x < 225 ? new Color32(242, 189, 83, 255) : new Color32(98, 181, 194, 255);
                return background;
            });
            return Material(name, Color.white, .29f, 0, map);
        }

        private static bool TextPixel(string text, int x, int y, int scale)
        {
            if (x < 0 || x >= text.Length * scale * 6 || y < 0 || y >= 7 * scale || x / scale % 6 == 5)
                return false;
            int column = x / scale % 6, row = 6 - y / scale;
            return (Glyphs[text[x / scale / 6]][row] & (16 >> column)) != 0;
        }

        private static readonly Dictionary<char, byte[]> Glyphs = new Dictionary<char, byte[]>
        {
            [' '] = new byte[7], ['C'] = new byte[] { 14, 17, 16, 16, 16, 17, 14 },
            ['O'] = new byte[] { 14, 17, 17, 17, 17, 17, 14 }, ['L'] = new byte[] { 16, 16, 16, 16, 16, 16, 31 },
            ['U'] = new byte[] { 17, 17, 17, 17, 17, 17, 14 }, ['R'] = new byte[] { 30, 17, 17, 30, 20, 18, 17 },
            ['M'] = new byte[] { 17, 27, 21, 21, 17, 17, 17 }, ['N'] = new byte[] { 17, 25, 21, 19, 17, 17, 17 },
            ['T'] = new byte[] { 31, 4, 4, 4, 4, 4, 4 }, ['V'] = new byte[] { 17, 17, 17, 17, 17, 10, 4 },
            ['0'] = new byte[] { 14, 17, 19, 21, 25, 17, 14 }, ['2'] = new byte[] { 14, 17, 1, 2, 4, 8, 31 },
            ['4'] = new byte[] { 2, 6, 10, 18, 31, 2, 2 }
        };

        private static Transform Box(Transform parent, string name, Vector3 centre, Vector3 size, float bevel, Material mat)
        {
            var half = size / 2f;
            var rings = new Vector3[4][];
            for (int i = 0; i < 4; i++)
            {
                bool end = i == 0 || i == 3;
                float x = half.x - (end ? bevel * .52f : 0), y = half.y - (end ? bevel * .52f : 0);
                float b = bevel * (end ? .60f : 1f);
                float z = i < 2 ? -half.z : half.z;
                if (!end) z += i == 1 ? bevel : -bevel;
                rings[i] = new[] { new Vector3(x-b,y,z), new Vector3(-x+b,y,z), new Vector3(-x,y-b,z),
                    new Vector3(-x,-y+b,z), new Vector3(-x+b,-y,z), new Vector3(x-b,-y,z),
                    new Vector3(x,-y+b,z), new Vector3(x,y-b,z) };
            }

            var geometry = new Geometry();
            geometry.Cap(rings[0], true);
            geometry.Cap(rings[3], false);
            for (int i = 1; i < rings.Length; i++)
                geometry.Join(rings[i - 1], rings[i]);
            var part = Part(parent, name, geometry.Mesh(name), mat);
            part.localPosition = centre;
            return part;
        }

        private static void Ring(Transform parent, string name, float x, float y, float front, float back,
            float outer, float inner, float bevel, int count, Material mat)
        {
            var t = new Geometry();
            var frontLip = Circle(outer - bevel, front, count);
            var frontWall = Circle(outer, front + bevel, count);
            var backWall = Circle(outer, back - bevel, count);
            var backLip = Circle(outer - bevel, back, count);
            t.Join(frontLip, frontWall);
            t.Join(frontWall, backWall);
            t.Join(backWall, backLip);
            if (inner == 0)
            {
                t.Cap(frontLip, true);
                t.Cap(backLip, false);
            }
            else
            {
                var frontHole = Circle(inner, front, count);
                var backHole = Circle(inner, back, count);
                t.Join(frontHole, frontLip);
                t.Join(backLip, backHole);
                t.Join(backHole, frontHole);
            }
            Part(parent, name, t.Mesh(name), mat).localPosition = new Vector3(x, y, 0);
        }

        private static Vector3[] Circle(float radius, float z, int count)
        {
            var vertices = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                float angle = i * (2f * Mathf.PI / count);
                vertices[i] = new Vector3(radius * Mathf.Cos(angle), radius * Mathf.Sin(angle), z);
            }
            return vertices;
        }

        private static void Disc(Transform parent, string name, float z, float radius, Material mat)
        {
            var t = new Geometry();
            t.Cap(Circle(radius, z, 40), true);
            var mesh = t.Mesh(name);
            Vector3[] verts = mesh.vertices;
            var uv = new Vector2[verts.Length];
            for (int i = 0; i < uv.Length; i++)
                uv[i] = new Vector2(.5f - verts[i].x / (2 * radius), .5f + verts[i].y / (2 * radius));
            mesh.uv = uv;
            Part(parent, name, mesh, mat);
        }

        private static void SideBadge(Transform parent, int side, float x, float y, float z, float w, float h, Material mat)
        {
            float left = z - side * w * .5f, right = z + side * w * .5f;
            var g = new Geometry();
            g.Face(new Vector3(side * x, y-h/2, left), new Vector3(side * x, y+h/2, left),
                new Vector3(side * x, y+h/2, right), new Vector3(side * x, y-h/2, right));
            Part(parent, "Printed identification plate", g.Mesh("Identification plate"), mat);
        }

        private static Transform Part(Transform parent, string name, Mesh mesh, Material mat)
        {
            var part = new GameObject(name);
            part.transform.SetParent(parent, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return part.transform;
        }

        private sealed class Geometry
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<int> triangles = new List<int>();
            private readonly List<Vector2> uv = new List<Vector2>();

            internal void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int n = vertices.Count;
                vertices.AddRange(new[] { a, b, c, d });
                uv.AddRange(new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right });
                triangles.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
            }

            internal void Join(Vector3[] a, Vector3[] b)
            {
                for (int i = 0; i < a.Length; i++)
                {
                    int next = (i + 1) % a.Length;
                    Face(a[i], a[next], b[next], b[i]);
                }
            }

            internal void Cap(Vector3[] ring, bool front)
            {
                int n = vertices.Count;
                vertices.AddRange(ring);
                for (int i = 0; i < ring.Length; i++) uv.Add(Vector2.zero);
                for (int i = 1; i < ring.Length - 1; i++)
                    triangles.AddRange(front ? new[] { n, n + i + 1, n + i } : new[] { n, n + i, n + i + 1 });
            }

            internal Mesh Mesh(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
