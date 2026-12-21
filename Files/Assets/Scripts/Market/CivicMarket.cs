using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace VRCommunityReintegration.Metrics
{
    public sealed class CivicMarket : MonoBehaviour
    {
        private readonly Mesh[] meshes = new Mesh[18];
        private Texture2D atlas;
        private Material surface;
        private MeshRenderer original;
        private readonly Transform[] counters = new Transform[4];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= Install;
            SceneManager.sceneLoaded += Install;
        }

        private static void Install(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "Main Hub") return;
            foreach (var root in scene.GetRootGameObjects())
            {
                var park = root.name == "Civic Park" ? root.transform : root.transform.Find("Civic Park");
                if (park == null) continue;
                var existing = park.Find("Market");
                if (existing == null || park.GetComponentInChildren<CivicMarket>() != null) continue;
                var old = existing.GetComponent<MeshRenderer>();
                if (old == null || !old.enabled) return;
                var group = new GameObject("Civic Market");
                group.transform.SetParent(park, false);
                var kit = group.AddComponent<CivicMarket>();
                try
                {
                    kit.Build();
                    kit.original = old;
                    old.enabled = false;
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    Destroy(group);
                }
                return;
            }
        }

        private void Build()
        {
            var file = Resources.Load<TextAsset>("CivicStalls");
            if (!file) throw new IOException("Missing CivicStalls.bytes");
            using var stream = new MemoryStream(file.bytes);
            using var reader = new BinaryReader(new GZipStream(stream, CompressionMode.Decompress));
            atlas = new Texture2D(2, 2, TextureFormat.RGBA32, true);
            if (!atlas.LoadImage(reader.ReadBytes(reader.ReadInt32()), true)) throw new IOException("Invalid stall texture");
            atlas.wrapMode = TextureWrapMode.Clamp;
            atlas.anisoLevel = 4;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null || !shader.isSupported) throw new IOException("Missing URP Lit shader");
            surface = new Material(shader) { name = "Civic Market atlas" };
            surface.SetTexture("_BaseMap", atlas);
            surface.SetFloat("_Smoothness", 0.12f);
            for (int i = 0; i < meshes.Length; i++) meshes[i] = ReadModel(reader, i);
            // Two pairs facing a shared east-west aisle. Keep the park approach open.
            for (int i = 0; i < 4; i++)
            {
                var stall = Prop(i, ((Stall)(i + 1)).ToString(), transform);
                stall.localPosition = new Vector3(i == 0 || i == 3 ? -8.84f : -13.32f, .038f, i < 2 ? 26.8f : 21.2f);
                stall.localRotation = Quaternion.Euler(0, i < 2 ? 0 : 180, 0);
                counters[i] = stall;
            }
            var hands = gameObject.AddComponent<MarketInteraction>();
            hands.Configure(this, counters);
            gameObject.AddComponent<ParkNavigation>().Configure(this);
        }

        internal Transform Prop(int index, string label, Transform parent)
        {
            var obj = new GameObject(label);
            obj.transform.SetParent(parent, false);
            obj.AddComponent<MeshFilter>().sharedMesh = meshes[index];
            obj.AddComponent<MeshRenderer>().sharedMaterial = surface;
            return obj.transform;
        }

        // Packed convex polygons. Flip the authored depth axis and reverse the winding.
        private static Mesh ReadModel(BinaryReader input, int index)
        {
            int count = input.ReadInt32();
            var points = new System.Collections.Generic.List<Vector3>(count * 4);
            var uv = new System.Collections.Generic.List<Vector2>(count * 4);
            var triangles = new System.Collections.Generic.List<int>(count * 6);
            for (int f = 0; f < count; f++)
            {
                int first = points.Count, n = input.ReadByte();
                for (int j = 0; j < n; j++)
                {
                    points.Add(new Vector3(input.ReadInt16(), input.ReadInt16(), -input.ReadInt16()) * .0001f);
                    uv.Add(new Vector2(input.ReadUInt16(), input.ReadUInt16()) / 65535f);
                    if (j < 2) continue;
                    triangles.Add(first);
                    triangles.Add(first + j);
                    triangles.Add(first + j - 1);
                }
            }
            var mesh = new Mesh { name = "Civic Market " + index };
            mesh.SetVertices(points);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }

        private void OnDestroy()
        {
            if (original != null) original.enabled = true;
            foreach (var m in meshes) if (m != null) Destroy(m);
            if (surface != null) Destroy(surface);
            if (atlas != null) Destroy(atlas);
        }
    }
}
