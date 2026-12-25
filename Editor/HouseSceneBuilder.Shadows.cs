using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TwoHearts.EditorTools
{
    // Bayang bagi benda yang tidak bergerak digabungkan menjadi satu jaringan untuk setiap bilik.
    // Tanpa ini, setiap bahan dilukis semula bagi enam muka setiap lampu, dan itulah kerja paling berat untuk komputer pemain.
    public static partial class HouseSceneBuilder
    {
        private const string ShadowFolder = Root + "/Environment/Shadows";

        private static readonly string[] StillProps = { "TvSet", "BowlInside", "DiningSet", "KitchenShelf", "PendantLamp", "TableDecor", "ClockBody" };

        private class ShadowPart
        {
            public readonly List<Vector3> vertices = new List<Vector3>();
            public readonly List<Vector3> normals = new List<Vector3>();
            public readonly List<int> triangles = new List<int>();
            public readonly Dictionary<ShadowVertex, int> known = new Dictionary<ShadowVertex, int>();
            public int layer;
            public bool twoSided;
        }

        // Titik yang sama kedudukan dan arahnya dikongsi, kerana bayang tidak memerlukan UV.
        private struct ShadowVertex : System.IEquatable<ShadowVertex>
        {
            private readonly int _x, _y, _z, _n;
            public ShadowVertex(Vector3 p, Vector3 n)
            {
                _x = Mathf.RoundToInt(p.x * 4000f);
                _y = Mathf.RoundToInt(p.y * 4000f);
                _z = Mathf.RoundToInt(p.z * 4000f);
                _n = Mathf.RoundToInt(n.x * 6f) * 169 + Mathf.RoundToInt(n.y * 6f) * 13 + Mathf.RoundToInt(n.z * 6f);
            }
            public bool Equals(ShadowVertex o) { return _x == o._x && _y == o._y && _z == o._z && _n == o._n; }
            public override int GetHashCode() { return ((_x * 73856093) ^ (_y * 19349663) ^ (_z * 83492791)) + _n; }
        }

        private static void MergeShadows(string scene, params string[] rootNames)
        {
            Directory.CreateDirectory(ShadowFolder);
            Dictionary<string, ShadowPart> parts = new Dictionary<string, ShadowPart>();
            foreach (string rootName in rootNames)
            {
                GameObject root = GameObject.Find(rootName);
                if (root == null) continue;
                foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>())
                {
                    // Antara barang kecil, hanya yang tidak pernah bergerak digabungkan. Jarum jam dan ikan kekal sendiri.
                    if (rootName == "LivingDetails" && System.Array.IndexOf(StillProps, r.name) < 0) continue;
                    MeshFilter filter = r.GetComponent<MeshFilter>();
                    bool two = r.shadowCastingMode == ShadowCastingMode.TwoSided;
                    // Langsir bergerak, jadi bayangnya sendiri dikekalkan.
                    if (!r.enabled || (!two && r.shadowCastingMode != ShadowCastingMode.On) || filter == null || filter.sharedMesh == null || r.name.Contains("Curtain")) continue;
                    string key = scene + "_" + rootName.Replace("Model", "") + RoomOf(r.name) + (two ? "_Two" : "");
                    ShadowPart part;
                    if (!parts.TryGetValue(key, out part)) parts[key] = part = new ShadowPart { layer = r.gameObject.layer, twoSided = two };
                    Append(part, filter.sharedMesh, r.transform.localToWorldMatrix, r.sharedMaterials);
                    r.shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            Transform group = new GameObject("Shadows").transform;
            foreach (KeyValuePair<string, ShadowPart> p in parts)
            {
                if (p.Value.triangles.Count == 0) continue;
                GameObject go = new GameObject("Shadow_" + p.Key);
                go.transform.SetParent(group, false);
                go.layer = p.Value.layer;
                go.AddComponent<MeshFilter>().sharedMesh = SaveShadow(p.Key, p.Value);
                MeshRenderer r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = ShadowMaterial(p.Value.twoSided);
                r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                r.receiveShadows = false;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
        }

        // Nama jaringan berakhir dengan nama bilik, contohnya HouseShellLiving.
        private static readonly string[] Rooms = { "Living", "Bedroom", "Kitchen", "Hall", "Study" };
        private static string RoomOf(string mesh)
        {
            foreach (string room in Rooms) if (mesh.EndsWith(room)) return "_" + room;
            return "";
        }

        private static void Append(ShadowPart part, Mesh mesh, Matrix4x4 place, Material[] materials)
        {
            using (Mesh.MeshDataArray all = MeshUtility.AcquireReadOnlyMeshData(mesh))
            {
                Mesh.MeshData data = all[0];
                NativeArray<Vector3> v = new NativeArray<Vector3>(data.vertexCount, Allocator.Temp), n = new NativeArray<Vector3>(data.vertexCount, Allocator.Temp);
                data.GetVertices(v);
                data.GetNormals(n);
                for (int s = 0; s < data.subMeshCount; s++)
                {
                    Material m = materials[Mathf.Min(s, materials.Length - 1)];
                    if (m == null || m.renderQueue > 2500 || m.shader.name.StartsWith("Unlit")) continue;
                    NativeArray<int> index = new NativeArray<int>(data.GetSubMesh(s).indexCount, Allocator.Temp);
                    data.GetIndices(index, s);
                    for (int i = 0; i + 2 < index.Length; i += 3)
                    {
                        int a = Shared(part, place, v[index[i]], n[index[i]]), b = Shared(part, place, v[index[i + 1]], n[index[i + 1]]), c = Shared(part, place, v[index[i + 2]], n[index[i + 2]]);
                        if (a == b || b == c || a == c) continue;
                        part.triangles.Add(a);
                        part.triangles.Add(b);
                        part.triangles.Add(c);
                    }
                    index.Dispose();
                }
                v.Dispose();
                n.Dispose();
            }
        }

        private static int Shared(ShadowPart part, Matrix4x4 place, Vector3 vertex, Vector3 normal)
        {
            Vector3 p = place.MultiplyPoint3x4(vertex), d = place.MultiplyVector(normal).normalized;
            ShadowVertex key = new ShadowVertex(p, d);
            int at;
            if (part.known.TryGetValue(key, out at)) return at;
            part.known[key] = at = part.vertices.Count;
            part.vertices.Add(p);
            part.normals.Add(d);
            return at;
        }

        private static Mesh SaveShadow(string key, ShadowPart part)
        {
            string path = ShadowFolder + "/" + key + ".asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool fresh = mesh == null;
            if (fresh) mesh = new Mesh();
            mesh.Clear();
            mesh.name = key;
            mesh.indexFormat = part.vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(part.vertices);
            mesh.SetNormals(part.normals);
            mesh.SetTriangles(part.triangles, 0);
            mesh.RecalculateBounds();
            MeshUtility.Optimize(mesh);
            if (fresh) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static Material ShadowMaterial(bool twoSided)
        {
            string path = ShadowFolder + "/Caster" + (twoSided ? "TwoSided" : "") + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find("TwoHearts/ShadowProxy"));
            m.SetFloat("_Cull", twoSided ? 0f : 2f);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
    }
}
