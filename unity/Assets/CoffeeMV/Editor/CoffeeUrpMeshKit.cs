using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CoffeeMV.Editor
{
    /// <summary>
    /// Procedural chamfered cardstock / architectural mesh builders + persistent asset bundling,
    /// Poly Haven URP Lit material wiring, and world-bounds grounding helpers.
    /// </summary>
    public static class CoffeeUrpMeshKit
    {
        public const string RootAssetDir = "Assets/CoffeeMV";
        public const string GenMeshDir = RootAssetDir + "/Meshes/Generated";
        public const string GenMatPhDir = RootAssetDir + "/Materials/PolyHaven";
        public const string GenMatPaperDir = RootAssetDir + "/Materials/Paper";
        public const string PaperTexRoot = RootAssetDir + "/Textures/Paper";
        public const string PhTexRoot = RootAssetDir + "/PolyHaven/Textures";
        public const string PhModelRoot = RootAssetDir + "/PolyHaven/Models";

        static readonly Dictionary<string, Material> matCache = new Dictionary<string, Material>();

        public static void EnsureDir(string assetDir)
        {
            if (AssetDatabase.IsValidFolder(assetDir)) return;
            var norm = assetDir.Replace('\\', '/').TrimEnd('/');
            var parent = Path.GetDirectoryName(norm)?.Replace('\\', '/');
            var leaf = Path.GetFileName(norm);
            if (!string.IsNullOrEmpty(parent)) EnsureDir(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        public static void ClearCaches() => matCache.Clear();

        /// <summary>Bundles generated meshes into a single .asset container so Unity never loses procedural meshes on scene save/reload.</summary>
        public sealed class MeshBundle
        {
            readonly string assetPath;
            readonly List<Mesh> meshes = new List<Mesh>();

            public MeshBundle(string bundleName)
            {
                EnsureDir(GenMeshDir);
                assetPath = $"{GenMeshDir}/{bundleName}.asset";
                if (AssetDatabase.LoadMainAssetAtPath(assetPath) != null)
                    AssetDatabase.DeleteAsset(assetPath);
            }

            public Mesh Register(Mesh m)
            {
                meshes.Add(m);
                return m;
            }

            public void SaveAll()
            {
                if (meshes.Count == 0) return;
                AssetDatabase.CreateAsset(meshes[0], assetPath);
                for (int i = 1; i < meshes.Count; i++)
                    AssetDatabase.AddObjectToAsset(meshes[i], assetPath);
                EditorUtility.SetDirty(meshes[0]);
                AssetDatabase.SaveAssets();
            }
        }

        // ------------------------------------------------------------------ Textures & Materials
        public static Texture2D LoadTex(string path, bool isNormal = false, bool isLinear = false, bool repeat = true, int maxSize = 2048)
        {
            if (!File.Exists(path)) return null;
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null)
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                ti = AssetImporter.GetAtPath(path) as TextureImporter;
            }
            if (ti == null) return null;

            bool dirty = false;
            var wantType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (ti.textureType != wantType) { ti.textureType = wantType; dirty = true; }
            var wantWrap = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            if (ti.wrapMode != wantWrap) { ti.wrapMode = wantWrap; dirty = true; }
            if (ti.maxTextureSize != maxSize) { ti.maxTextureSize = maxSize; dirty = true; }
            if (!isNormal && ti.sRGBTexture == isLinear) { ti.sRGBTexture = !isLinear; dirty = true; }
            if (ti.anisoLevel != 8) { ti.anisoLevel = 8; dirty = true; }
            if (dirty) ti.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material SaveMat(string matPath, Material m)
        {
            EnsureDir(Path.GetDirectoryName(matPath).Replace('\\', '/'));
            var old = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (old != null)
            {
                old.shader = m.shader;
                old.CopyPropertiesFromMaterial(m);
                old.shaderKeywords = m.shaderKeywords;
                old.renderQueue = m.renderQueue;
                old.globalIlluminationFlags = m.globalIlluminationFlags;
                EditorUtility.SetDirty(old);
                UnityEngine.Object.DestroyImmediate(m);
                return old;
            }
            AssetDatabase.CreateAsset(m, matPath);
            return m;
        }

        public static Shader UrpLitShader()
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) throw new InvalidOperationException("Cannot find Universal Render Pipeline/Lit shader");
            return sh;
        }

        /// <summary>Creates a persistent URP/Lit material from a Poly Haven texture folder + prefix (e.g. 'bar_chair_round_01' or 'vintage_cabinet_01_a').</summary>
        public static Material BuildPhMaterial(string key, string texDir, string prefix, Vector2? tiling = null, bool isGlass = false, Color? baseTint = null)
        {
            string cacheKey = $"ph:{key}:{isGlass}";
            if (matCache.TryGetValue(cacheKey, out var cached) && cached != null) return cached;

            string FindFirst(params string[] patterns)
            {
                if (!Directory.Exists(texDir)) return null;
                foreach (var pat in patterns)
                {
                    var hits = Directory.GetFiles(texDir, pat);
                    if (hits.Length > 0) return hits[0].Replace('\\', '/');
                }
                return null;
            }

            string diffPath = FindFirst($"{prefix}_diff_2k.*", $"{prefix}_diff_*.*");
            string norPath = FindFirst($"{prefix}_nor_gl_2k.*", $"{prefix}_nor_gl_*.*");
            string mgPath = FindFirst($"{prefix}_metgloss_2k.png", $"{prefix}_metgloss*.png");
            string aoPath = FindFirst($"{prefix}_ao_2k.jpg", $"{prefix}_ao*.jpg", $"{prefix}_ao*.png");

            var m = new Material(UrpLitShader());
            Vector2 tile = tiling ?? Vector2.one;

            if (isGlass)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = 3000;
                m.SetColor("_BaseColor", new Color(0.88f, 0.94f, 0.96f, 0.24f));
                m.SetFloat("_Metallic", 0f);
                m.SetFloat("_Smoothness", 0.92f);
            }
            else
            {
                m.SetColor("_BaseColor", baseTint ?? Color.white);
                var diffTex = diffPath != null ? LoadTex(diffPath, false, false, true, 2048) : null;
                if (diffTex != null)
                {
                    m.SetTexture("_BaseMap", diffTex);
                    m.SetTextureScale("_BaseMap", tile);
                }

                var norTex = norPath != null ? LoadTex(norPath, true, true, true, 2048) : null;
                if (norTex != null)
                {
                    m.SetTexture("_BumpMap", norTex);
                    m.SetTextureScale("_BumpMap", tile);
                    m.SetFloat("_BumpScale", 0.9f);
                    m.EnableKeyword("_NORMALMAP");
                }

                var mgTex = mgPath != null ? LoadTex(mgPath, false, true, true, 2048) : null;
                if (mgTex != null)
                {
                    m.SetTexture("_MetallicGlossMap", mgTex);
                    m.SetTextureScale("_MetallicGlossMap", tile);
                    m.SetFloat("_Metallic", 1f);
                    m.SetFloat("_Smoothness", 1f);
                    m.EnableKeyword("_METALLICSPECGLOSSMAP");
                }
                else
                {
                    m.SetFloat("_Metallic", 0f);
                    m.SetFloat("_Smoothness", 0.35f);
                }

                var aoTex = aoPath != null ? LoadTex(aoPath, false, true, true, 2048) : null;
                if (aoTex != null)
                {
                    m.SetTexture("_OcclusionMap", aoTex);
                    m.SetTextureScale("_OcclusionMap", tile);
                    m.SetFloat("_OcclusionStrength", 0.85f);
                }
            }

            string matPath = $"{GenMatPhDir}/{key}.mat";
            var saved = SaveMat(matPath, m);
            matCache[cacheKey] = saved;
            return saved;
        }

        /// <summary>Creates a solid URP/Lit material (e.g. brass, glaze, coffee liquid).</summary>
        public static Material SolidMat(string assetSubDir, string name, Color color, float metallic = 0f, float smoothness = 0.5f, bool transparent = false, float alpha = 1f)
        {
            string key = $"solid:{assetSubDir}/{name}";
            if (matCache.TryGetValue(key, out var cached) && cached != null) return cached;

            var m = new Material(UrpLitShader());
            var c = new Color(color.r, color.g, color.b, transparent ? alpha : 1f);
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            if (transparent)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = 3000;
            }
            var saved = SaveMat($"{RootAssetDir}/Materials/{assetSubDir}/{name}.mat", m);
            matCache[key] = saved;
            return saved;
        }

        /// <summary>Paper/cardboard URP material matching ikiteita dual-scale paper grain craft.</summary>
        public static Material CardM(string name, Color tint, float smooth = 0.09f, int kind = 0)
        {
            string cacheKey = $"card:{name}";
            if (matCache.TryGetValue(cacheKey, out var cached) && cached != null) return cached;

            string folder, basePrefix;
            if (kind == 1) { folder = PaperTexRoot + "/paper006"; basePrefix = "Paper006_2K-JPG_"; }
            else if (kind == 2) { folder = PaperTexRoot + "/cardboard004"; basePrefix = "Cardboard004_2K-JPG_"; }
            else { folder = PaperTexRoot + "/paper001"; basePrefix = "Paper001_2K-JPG_"; }

            var m = new Material(UrpLitShader());
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", smooth);
            var colT = LoadTex($"{folder}/{basePrefix}Color.jpg", false, false, true, 2048);
            var norT = LoadTex($"{folder}/{basePrefix}NormalGL.jpg", true, true, true, 2048);
            var detT = LoadTex($"{PaperTexRoot}/paper006/Paper006_2K-JPG_NormalGL.jpg", true, true, true, 2048);

            if (colT != null) m.SetTexture("_BaseMap", colT);
            if (norT != null)
            {
                m.SetTexture("_BumpMap", norT);
                m.SetFloat("_BumpScale", kind == 0 ? 0.52f : 0.48f);
                m.EnableKeyword("_NORMALMAP");
            }
            if (detT != null)
            {
                m.SetTexture("_DetailNormalMap", detT);
                m.SetTextureScale("_DetailAlbedoMap", new Vector2(10f, 10f));
                m.SetFloat("_DetailNormalMapScale", 0.16f);
                m.EnableKeyword("_DETAIL_MULX2");
            }

            var saved = SaveMat($"{GenMatPaperDir}/{name}.mat", m);
            matCache[cacheKey] = saved;
            return saved;
        }

        // ------------------------------------------------------------------ Procedural Geometry
        public const float PAPER_TILE = 0.6f;

        public static GameObject ChamferBox(MeshBundle bundle, string name, Transform parent, Vector3 c, Vector3 s, Material mat, Vector3 euler = default, float chamfer = -1f, float tile = PAPER_TILE, bool twoSided = false)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = c;
            g.transform.localEulerAngles = euler;

            var h = s * 0.5f;
            float mn = Mathf.Min(s.x, Mathf.Min(s.y, s.z));
            float ch = chamfer >= 0f ? chamfer : (mn >= 0.010f ? Mathf.Min(0.003f, mn * 0.25f) : 0f);

            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            Vector3[] AX = { Vector3.right, Vector3.up, Vector3.forward };
            Vector3[] UU = { Vector3.forward, Vector3.right, Vector3.right };
            Vector3[] VV = { Vector3.up, Vector3.forward, Vector3.up };

            Vector3 P(int a, int sx, int sy, int sz)
            {
                var q = new Vector3(sx * (h.x - ch), sy * (h.y - ch), sz * (h.z - ch));
                q[a] = (a == 0 ? sx : a == 1 ? sy : sz) * h[a];
                return q;
            }
            void Poly(int a, Vector3 outward, params Vector3[] q)
            {
                Vector3 nrm = Vector3.Cross(q[1] - q[0], q[2] - q[0]).normalized;
                bool flip = Vector3.Dot(nrm, outward) < 0f;
                if (flip) nrm = -nrm;
                int i0 = v.Count;
                foreach (var p in q)
                {
                    v.Add(p);
                    n.Add(nrm);
                    uv.Add(new Vector2(Vector3.Dot(p + c, UU[a]), Vector3.Dot(p + c, VV[a])) / tile);
                }
                for (int k = 1; k + 1 < q.Length; k++)
                {
                    if (flip) { t.Add(i0); t.Add(i0 + k + 1); t.Add(i0 + k); }
                    else { t.Add(i0); t.Add(i0 + k); t.Add(i0 + k + 1); }
                }
            }
            int[] S(int a, int sa, int b, int sb, int cc, int sc)
            {
                var r = new int[3];
                r[a] = sa; r[b] = sb; r[cc] = sc;
                return r;
            }

            for (int a = 0; a < 3; a++)
            {
                int b = (a + 1) % 3, cc = (a + 2) % 3;
                foreach (int sa in new[] { -1, 1 })
                {
                    var q = new List<Vector3>();
                    foreach (var (sb, sc) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) })
                    {
                        var r = S(a, sa, b, sb, cc, sc);
                        q.Add(P(a, r[0], r[1], r[2]));
                    }
                    Poly(a, AX[a] * sa, q.ToArray());
                }
                if (ch <= 0f) continue;
                foreach (int sa in new[] { -1, 1 })
                    foreach (int sb in new[] { -1, 1 })
                    {
                        var r0 = S(a, sa, b, sb, cc, -1);
                        var r1 = S(a, sa, b, sb, cc, 1);
                        Poly(a, AX[a] * sa + AX[b] * sb, P(a, r0[0], r0[1], r0[2]), P(a, r1[0], r1[1], r1[2]), P(b, r1[0], r1[1], r1[2]), P(b, r0[0], r0[1], r0[2]));
                    }
            }
            if (ch > 0f)
                foreach (int sx in new[] { -1, 1 })
                    foreach (int sy in new[] { -1, 1 })
                        foreach (int sz in new[] { -1, 1 })
                            Poly(0, new Vector3(sx, sy, sz), P(0, sx, sy, sz), P(1, sx, sy, sz), P(2, sx, sy, sz));

            var mesh = new Mesh { name = name };
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            bundle?.Register(mesh);

            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = g.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = twoSided ? UnityEngine.Rendering.ShadowCastingMode.TwoSided : UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = true;
            return g;
        }

        public static GameObject Tri3(MeshBundle bundle, string name, Transform parent, Vector3 a, Vector3 b, Vector3 c, float thick, Material mat)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            Vector3 nrm = Vector3.Cross(b - a, c - a).normalized;
            if (nrm.sqrMagnitude < 1e-8f) nrm = Vector3.back;
            Vector3 off = nrm * (thick * 0.5f);
            Vector3[] f = { a + off, b + off, c + off };
            Vector3[] k = { a - off, b - off, c - off };

            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            void AddTri(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 wn)
            {
                if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), wn) < 0f) (p1, p2) = (p2, p1);
                int i = verts.Count;
                verts.Add(p0); verts.Add(p1); verts.Add(p2);
                norms.Add(wn); norms.Add(wn); norms.Add(wn);
                uvs.Add(new Vector2(p0.x, p0.y) / PAPER_TILE);
                uvs.Add(new Vector2(p1.x, p1.y) / PAPER_TILE);
                uvs.Add(new Vector2(p2.x, p2.y) / PAPER_TILE);
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
            }
            void AddQuad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 outwardHint)
            {
                Vector3 wn = Vector3.Cross(p1 - p0, p2 - p0).normalized;
                if (Vector3.Dot(wn, outwardHint) < 0f) wn = -wn;
                AddTri(p0, p1, p2, wn);
                AddTri(p0, p2, p3, wn);
            }

            AddTri(f[0], f[1], f[2], nrm);
            AddTri(k[0], k[1], k[2], -nrm);
            Vector3 cent = (a + b + c) / 3f;
            for (int e = 0; e < 3; e++)
            {
                int en = (e + 1) % 3;
                Vector3 outH = ((a + b) * 0.5f - cent).normalized;
                if (e == 1) outH = ((b + c) * 0.5f - cent).normalized;
                else if (e == 2) outH = ((c + a) * 0.5f - cent).normalized;
                AddQuad(f[e], f[en], k[en], k[e], outH);
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            bundle?.Register(mesh);

            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = g.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            return g;
        }

        public static GameObject Cyl(MeshBundle bundle, string name, Transform parent, Vector3 c, float radius, float height, Material mat, Vector3 euler = default, int segs = 20)
        {
            var prof = new List<Vector2>
            {
                new Vector2(0f, -height * 0.5f),
                new Vector2(radius, -height * 0.5f),
                new Vector2(radius, height * 0.5f),
                new Vector2(0f, height * 0.5f)
            };
            var m = BuildLatheMesh(prof, segs, false, name);
            bundle?.Register(m);
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = c;
            g.transform.localEulerAngles = euler;
            g.AddComponent<MeshFilter>().sharedMesh = m;
            g.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return g;
        }

        public static GameObject Rod(MeshBundle bundle, string name, Transform parent, Vector3 a, Vector3 b, float radius, Material mat, int segs = 12)
        {
            float len = Vector3.Distance(a, b);
            var g = Cyl(bundle, name, parent, (a + b) * 0.5f, radius, len, mat, default, segs);
            if (len > 1e-5f) g.transform.localRotation = Quaternion.FromToRotation(Vector3.up, (b - a).normalized);
            return g;
        }

        public static GameObject LathePart(MeshBundle bundle, string name, Transform parent, IList<Vector2> prof, int segs, bool smooth, Material mat, Vector3 localPos = default, Vector3 localEuler = default)
        {
            var m = BuildLatheMesh(prof, segs, smooth, name);
            bundle?.Register(m);
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localEulerAngles = localEuler;
            g.AddComponent<MeshFilter>().sharedMesh = m;
            g.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return g;
        }

        public static Mesh BuildLatheMesh(IList<Vector2> prof, int segs, bool smooth, string name)
        {
            var v = new List<Vector3>();
            var nm = new List<Vector3>();
            var uv = new List<Vector2>();
            var tri = new List<int>();
            int bands = prof.Count - 1;
            Vector2 BandN(int b)
            {
                Vector2 d = (prof[b + 1] - prof[b]).normalized;
                return new Vector2(d.y, -d.x);
            }
            var acc = new float[prof.Count];
            float len = 0f;
            for (int i = 0; i < prof.Count; i++) { acc[i] = len; if (i < bands) len += Vector2.Distance(prof[i], prof[i + 1]); }

            void Ring(Vector2 p, Vector2 n2, float vv)
            {
                for (int s = 0; s <= segs; s++)
                {
                    float th = s * Mathf.PI * 2f / segs, c = Mathf.Cos(th), sn = Mathf.Sin(th);
                    v.Add(new Vector3(p.x * c, p.y, p.x * sn));
                    nm.Add(new Vector3(n2.x * c, n2.y, n2.x * sn).normalized);
                    uv.Add(new Vector2(s / (float)segs, len > 0f ? vv : 0f));
                }
            }
            void Quads(int ringA, int ringB)
            {
                for (int s = 0; s < segs; s++)
                {
                    int a = ringA * (segs + 1) + s, b = a + 1, c = ringB * (segs + 1) + s, d = c + 1;
                    tri.Add(a); tri.Add(c); tri.Add(b);
                    tri.Add(b); tri.Add(c); tri.Add(d);
                }
            }

            if (smooth)
            {
                for (int i = 0; i < prof.Count; i++)
                {
                    Vector2 n2 = i == 0 ? BandN(0) : i == bands ? BandN(bands - 1) : (BandN(i - 1) + BandN(i)).normalized;
                    Ring(prof[i], n2, len > 0 ? acc[i] / len : 0f);
                }
                for (int b = 0; b < bands; b++) Quads(b, b + 1);
            }
            else
            {
                for (int b = 0; b < bands; b++)
                {
                    if ((prof[b + 1] - prof[b]).sqrMagnitude < 1e-12f) continue;
                    Vector2 n2 = BandN(b);
                    int r0 = v.Count / (segs + 1);
                    Ring(prof[b], n2, len > 0 ? acc[b] / len : 0f);
                    Ring(prof[b + 1], n2, len > 0 ? acc[b + 1] / len : 0f);
                    Quads(r0, r0 + 1);
                }
            }
            var m = new Mesh { name = name };
            m.SetVertices(v);
            m.SetNormals(nm);
            m.SetUVs(0, uv);
            m.SetTriangles(tri, 0);
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }

        // ------------------------------------------------------------------ Poly Haven FBX Placement & Bounds
        public static Bounds WorldBoundsOf(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            bool has = false;
            Bounds b = default;
            foreach (var r in rs)
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (!has) { b = r.bounds; has = true; }
                else b.Encapsulate(r.bounds);
            }
            return b;
        }

        /// <summary>Loads Poly Haven FBX, binds URP Lit materials for every texture prefix, scales uniformly to targetHeight (if > 0), and snaps bottom-center cleanly.</summary>
        public static GameObject PlacePolyHavenModel(string modelId, Transform parent, Vector3 bottomCenter, float rotYDeg, float targetHeightM, string instanceName = null)
        {
            string fbxPath = $"{PhModelRoot}/{modelId}/{modelId}_2k.fbx";
            string texDir = $"{PhModelRoot}/{modelId}/textures";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (prefab == null) throw new FileNotFoundException($"Missing Poly Haven FBX: {fbxPath}");

            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = instanceName ?? modelId;
            go.transform.SetParent(parent, false);
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.Euler(0f, rotYDeg, 0f);
            go.transform.localScale = Vector3.one;

            // Discover all texture prefixes present in textures folder
            var prefixes = new List<string>();
            if (Directory.Exists(texDir))
            {
                foreach (var fp in Directory.GetFiles(texDir, "*_diff_*.*"))
                {
                    string fn = Path.GetFileName(fp);
                    int idx = fn.IndexOf("_diff_", StringComparison.OrdinalIgnoreCase);
                    if (idx > 0) prefixes.Add(fn.Substring(0, idx));
                }
            }
            prefixes.Sort((a, b) => b.Length.CompareTo(a.Length)); // longest match first

            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var orig = r.sharedMaterials;
                var next = new Material[orig.Length];
                for (int i = 0; i < orig.Length; i++)
                {
                    string slotName = orig[i] != null ? orig[i].name : "";
                    string matchedPrefix = prefixes.Count > 0 ? prefixes[prefixes.Count - 1] : modelId;
                    foreach (var p in prefixes)
                    {
                        if (slotName.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0) { matchedPrefix = p; break; }
                        // handle common suffixes like "_a", "_b", "_board", "_frame", "_glass"
                        int us = p.LastIndexOf('_');
                        string tail = us > 0 ? p.Substring(us) : p;
                        if (tail.Length >= 2 && slotName.IndexOf(tail, StringComparison.OrdinalIgnoreCase) >= 0) { matchedPrefix = p; break; }
                    }
                    bool isGlass = matchedPrefix.EndsWith("_glass", StringComparison.OrdinalIgnoreCase) || slotName.IndexOf("glass", StringComparison.OrdinalIgnoreCase) >= 0;
                    string matKey = isGlass ? $"{modelId}_{matchedPrefix}_glass" : $"{modelId}_{matchedPrefix}";
                    next[i] = BuildPhMaterial(matKey, texDir, matchedPrefix, Vector2.one, isGlass);
                }
                r.sharedMaterials = next;
            }

            if (targetHeightM > 0f)
            {
                var b0 = WorldBoundsOf(go);
                if (b0.size.y > 1e-4f)
                {
                    float s = targetHeightM / b0.size.y;
                    go.transform.localScale = Vector3.one * s;
                }
            }

            var b1 = WorldBoundsOf(go);
            Vector3 curBottomCenter = new Vector3(b1.center.x, b1.min.y, b1.center.z);
            go.transform.position += (bottomCenter - curBottomCenter);
            return go;
        }
    }
}
