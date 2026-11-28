using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace CoffeeMV
{
    [Serializable]
    public class ShotCamFrameV4Runtime
    {
        public int f;
        public float t;
        public string shot;
        public float[] cam_pos;
        public float[] cam_tgt;
        public float cam_focal;
        public float dissolve_w;
        public bool use_alt_b;
        public float[] cam2_pos;
        public float[] cam2_tgt;
        public float cam2_focal;
    }

    [Serializable]
    public class ShotsV4RootRuntime
    {
        public int fps;
        public float t0;
        public float t1;
        public ShotCamFrameV4Runtime[] frames;
    }

    [Serializable]
    public class LightingV4Frame
    {
        public int f;
        public float t;
        public float hero_key;
        public float hero_rim;
        public float beam_scale;
        public float edison_em;
        public float hall_dim;
        public float[] key_rgb; // [r, g, b] in 0..1
        public float[] rim_rgb; // [r, g, b] in 0..1
    }

    [Serializable]
    public class LightingV4Root
    {
        public int fps;
        public float t0;
        public float t1;
        public LightingV4Frame[] frames;
    }

    /// <summary>
    /// Full-Film & Pilot Play Mode Native Frame Recorder (v4.4):
    /// - Drives SingDriver.previewTime + CoffeePilotDriverV4.Apply(t) + per-frame dynamic rhythm lighting (lighting_v4.json)
    /// - Config-driven dual-track cross-zone dissolves (use_alt_b) for S15->S16, S23->S24, S31->S32 (plus Pilot S4->S5)
    /// - Per-act 15-tick (0.50s) SpringBone warmup & jump-preview SpringBone reset + 10-tick settle
    /// - Restores all lights/materials cleanly in finally{} and exits Play Mode automatically.
    /// </summary>
    public class CoffeePlayRecorderV4 : MonoBehaviour
    {
        public const string PrefRecordKey = "CoffeeMV_V4_Record";
        public const string PrefModeKey = "CoffeeMV_V4_Mode"; // "preview", "full", "l2_preaudit", "calib_peak"
        public const string PrefWorkDirKey = "CoffeeMV_V4_WorkDir";
        public const string PrefFrameStartKey = "CoffeeMV_V4_FrameStart";
        public const string PrefFrameEndKey = "CoffeeMV_V4_FrameEnd";
        public const string PrefWidthKey = "CoffeeMV_V4_Width";
        public const string PrefHeightKey = "CoffeeMV_V4_Height";
        public const string PrefPreviewIdxFileKey = "CoffeeMV_V4_PreviewIdxFile";

        public static string WorkDir => System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath, "..", "..", "work/pilot_v4"));
        public static string DoneFile => System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath, "..", "..", "work/pilot_v4/render_v4_done.txt"));

        static Vector3 V3(float[] a) => new Vector3(a[0], a[1], a[2]);
        static Color C3(float[] a, Color fallback) => (a != null && a.Length >= 3) ? new Color(a[0], a[1], a[2], 1f) : fallback;

        static void ConfigureCam(Camera cam, Vector3 pos, Vector3 tgt, float focalMm)
        {
            cam.orthographic = false;
            cam.usePhysicalProperties = true;
            cam.sensorSize = new Vector2(36f, 20.25f);
            cam.focalLength = focalMm;
            cam.nearClipPlane = 0.04f;
            cam.farClipPlane = 60f;
            cam.transform.position = pos;
            Vector3 dir = tgt - pos;
            if (dir.sqrMagnitude > 1e-6f) cam.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
        }

        static Color32[] RenderToPixels(Camera cam, RenderTexture rt, int w, int h)
        {
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            var px = tex.GetPixels32();
            Destroy(tex);
            return px;
        }

        static void WritePixelsPng(Color32[] px, int w, int h, string outPath)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.SetPixels32(px);
            tex.Apply();
            File.WriteAllBytes(outPath, tex.EncodeToPNG());
            Destroy(tex);
        }

        static void TryResetVrmSpringBones(Component singDriver)
        {
            if (singDriver == null) return;
            try
            {
                var comps = singDriver.GetComponents<Component>();
                foreach (var c in comps)
                {
                    if (c == null || !c.GetType().Name.Contains("Vrm10Instance")) continue;
                    var rtProp = c.GetType().GetProperty("Runtime", BindingFlags.Public | BindingFlags.Instance);
                    var rtObj = rtProp?.GetValue(c);
                    var sbProp = rtObj?.GetType().GetProperty("SpringBone", BindingFlags.Public | BindingFlags.Instance);
                    var sbObj = sbProp?.GetValue(rtObj);
                    var restoreM = sbObj?.GetType().GetMethod("RestoreInitialTransform", BindingFlags.Public | BindingFlags.Instance);
                    restoreM?.Invoke(sbObj, null);
                    break;
                }
            }
            catch { /* safe fallback: 10 settle ticks handle smoothing */ }
        }

        class DynamicLightRig
        {
            public Light heroKey, heroRim;
            public float heroKeyBaseI, heroRimBaseI;
            public Color heroKeyBaseC, heroRimBaseC;

            public List<(Light l, float baseI)> hallLights = new List<(Light, float)>();
            public float baseAmbient;

            public List<(Material mat, Color baseColor)> beamMats = new List<(Material, Color)>();
            public Material poolMat;
            public Color poolBaseColor;

            public Material edisonMat;
            public Color edisonBaseEmission;
            public Color edisonUnitColor = new Color(1.0f, 0.78f, 0.38f);

            public bool active;

            public void Bind()
            {
                var stage = GameObject.Find("MV_Stage")?.transform;
                var fr = stage?.Find("FrenchStage_North");
                if (fr == null) return;

                heroKey = fr.Find("StageSpot_HeroKey")?.GetComponent<Light>();
                heroRim = fr.Find("StageSpot_HeroRim")?.GetComponent<Light>();
                if (heroKey != null) { heroKeyBaseI = heroKey.intensity; heroKeyBaseC = heroKey.color; }
                if (heroRim != null) { heroRimBaseI = heroRim.intensity; heroRimBaseC = heroRim.color; }

                for (int si = 0; si < 6; si++)
                {
                    var mr = fr.Find($"StageVolumetric_Shell{si}")?.GetComponent<MeshRenderer>();
                    if (mr != null && mr.sharedMaterial != null)
                        beamMats.Add((mr.sharedMaterial, mr.sharedMaterial.GetColor("_BaseColor")));
                }
                var poolMr = fr.Find("StageFloor_SpotPool")?.GetComponent<MeshRenderer>();
                if (poolMr != null && poolMr.sharedMaterial != null)
                {
                    poolMat = poolMr.sharedMaterial;
                    poolBaseColor = poolMat.GetColor("_BaseColor");
                }
                var bulbMr = fr.Find("bulb_globe_0")?.GetComponent<MeshRenderer>();
                if (bulbMr != null && bulbMr.sharedMaterial != null)
                {
                    edisonMat = bulbMr.sharedMaterial;
                    if (edisonMat.HasProperty("_EmissionColor"))
                        edisonBaseEmission = edisonMat.GetColor("_EmissionColor");
                }

                // Collect all non-FrenchStage lights as hall lights (already dimmed to ~0.65 baseline in scene)
                foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                {
                    if (l == null || !l.gameObject.activeInHierarchy) continue;
                    if (l.transform.IsChildOf(fr)) continue;
                    hallLights.Add((l, l.intensity));
                }
                baseAmbient = RenderSettings.ambientIntensity;
                active = true;
            }

            public void Apply(LightingV4Frame lf)
            {
                if (!active || lf == null) return;
                if (heroKey != null)
                {
                    heroKey.intensity = lf.hero_key;
                    heroKey.color = C3(lf.key_rgb, heroKeyBaseC);
                }
                if (heroRim != null)
                {
                    heroRim.intensity = lf.hero_rim;
                    heroRim.color = C3(lf.rim_rgb, heroRimBaseC);
                }
                float bScale = Mathf.Clamp(lf.beam_scale, 0.35f, 1.35f);
                foreach (var (mat, baseC) in beamMats)
                    mat.SetColor("_BaseColor", new Color(baseC.r, baseC.g, baseC.b, Mathf.Clamp01(baseC.a * bScale)));
                if (poolMat != null)
                    poolMat.SetColor("_BaseColor", new Color(poolBaseColor.r, poolBaseColor.g, poolBaseColor.b, Mathf.Clamp01(poolBaseColor.a * bScale)));
                if (edisonMat != null && edisonMat.HasProperty("_EmissionColor"))
                    edisonMat.SetColor("_EmissionColor", edisonUnitColor * Mathf.Max(0.4f, lf.edison_em));

                // Scene hall baseline corresponds to hall_dim=0.65 (Pilot v4.3 reference)
                float hallRatio = Mathf.Clamp(lf.hall_dim / 0.65f, 0.55f, 1.25f);
                foreach (var (l, baseI) in hallLights)
                    if (l != null) l.intensity = baseI * hallRatio;
                RenderSettings.ambientIntensity = baseAmbient * hallRatio;
            }

            public void Restore()
            {
                if (!active) return;
                if (heroKey != null) { heroKey.intensity = heroKeyBaseI; heroKey.color = heroKeyBaseC; }
                if (heroRim != null) { heroRim.intensity = heroRimBaseI; heroRim.color = heroRimBaseC; }
                foreach (var (mat, baseC) in beamMats)
                    if (mat != null) mat.SetColor("_BaseColor", baseC);
                if (poolMat != null) poolMat.SetColor("_BaseColor", poolBaseColor);
                if (edisonMat != null && edisonMat.HasProperty("_EmissionColor"))
                    edisonMat.SetColor("_EmissionColor", edisonBaseEmission);
                foreach (var (l, baseI) in hallLights)
                    if (l != null) l.intensity = baseI;
                RenderSettings.ambientIntensity = baseAmbient;
            }
        }

#if UNITY_EDITOR
        void Start()
        {
            if (!EditorPrefs.GetBool(PrefRecordKey, false)) return;
            string mode = EditorPrefs.GetString(PrefModeKey, "full");
            string workDir = EditorPrefs.GetString(PrefWorkDirKey, WorkDir);
            if (string.IsNullOrEmpty(workDir)) workDir = WorkDir;
            int fStart = EditorPrefs.GetInt(PrefFrameStartKey, -1);
            int fEnd = EditorPrefs.GetInt(PrefFrameEndKey, -1);
            int wPref = EditorPrefs.GetInt(PrefWidthKey, 0);
            int hPref = EditorPrefs.GetInt(PrefHeightKey, 0);
            string idxFile = EditorPrefs.GetString(PrefPreviewIdxFileKey, "");

            EditorPrefs.SetBool(PrefRecordKey, false); // consume immediately so manual Play never re-triggers
            StartCoroutine(RecordRoutine(mode, workDir, fStart, fEnd, wPref, hPref, idxFile));
        }

        IEnumerator RecordRoutine(string mode, string workDir, int fStart, int fEnd, int wPref, int hPref, string idxFile)
        {
            bool isPreview = (mode == "preview" || mode == "l2_preaudit" || mode == "calib_peak");
            int W = wPref > 0 ? wPref : (isPreview && mode != "calib_peak" ? 1280 : 1920);
            int H = hPref > 0 ? hPref : (isPreview && mode != "calib_peak" ? 720 : 1080);

            string subFolder = mode == "l2_preaudit" ? "l2_preaudit"
                             : mode == "calib_peak" ? "calib_peak"
                             : mode == "preview" ? "preview"
                             : "frames_1080p";
            string outDir = Path.Combine(workDir, subFolder);
            string donePath = Path.Combine(workDir, "render_v4_done.txt");
            Directory.CreateDirectory(outDir);

            GameObject camGo = null;
            RenderTexture rt = null;
            var lightRig = new DynamicLightRig();
            var sw = System.Diagnostics.Stopwatch.StartNew();
            int written = 0;
            string status = "OK";

            try
            {
                SingDriver d = null;
                CoffeePilotDriverV4 p = null;
                ShotsV4RootRuntime shots = null;
                LightingV4Root lighting = null;
                var indices = new List<int>();
                Camera cam = null;

                try
                {
                    d = FindFirstObjectByType<SingDriver>();
                    p = FindFirstObjectByType<CoffeePilotDriverV4>();
                    if (d == null || p == null) throw new InvalidOperationException("Missing SingDriver or CoffeePilotDriverV4");

                    d.lipPath = Path.Combine(workDir, "face_v4.json");
                    d.lipJson = null;
                    d.MissingShapesFresh();
                    d.keyClipPath = Path.Combine(workDir, "key_v4.bin");
                    d.keyOn = true;
                    d.ReloadKeyClip();
                    d.usePreviewTime = true;
                    d.mouth = 1f;
                    d.motion = 1f;

                    p.LoadJson(Path.Combine(workDir, "paper_v4.json"));
                    shots = JsonUtility.FromJson<ShotsV4RootRuntime>(File.ReadAllText(Path.Combine(workDir, "shots_v4.json"), Encoding.UTF8));

                    string lightPath = Path.Combine(workDir, "lighting_v4.json");
                    if (File.Exists(lightPath))
                    {
                        lighting = JsonUtility.FromJson<LightingV4Root>(File.ReadAllText(lightPath, Encoding.UTF8));
                        lightRig.Bind();
                    }

                    if (!string.IsNullOrEmpty(idxFile) && File.Exists(idxFile))
                    {
                        foreach (var raw in File.ReadAllLines(idxFile))
                        {
                            var line = raw.Trim();
                            if (string.IsNullOrEmpty(line) || line.StartsWith("#")) continue;
                            if (int.TryParse(line, out int fi) && fi >= 0 && fi < shots.frames.Length)
                                indices.Add(fi);
                        }
                    }
                    else if (mode == "preview")
                    {
                        foreach (int idx in new[] { 24, 60, 118, 176, 212, 236, 260, 310, 348 })
                            if (idx >= 0 && idx < shots.frames.Length) indices.Add(idx);
                    }
                    else
                    {
                        int a = fStart >= 0 ? Mathf.Clamp(fStart, 0, shots.frames.Length - 1) : 0;
                        int b = fEnd >= 0 ? Mathf.Clamp(fEnd, a, shots.frames.Length - 1) : (shots.frames.Length - 1);
                        for (int i = a; i <= b; i++) indices.Add(i);
                    }
                    if (indices.Count == 0) throw new InvalidOperationException("No frame indices to render");

                    camGo = new GameObject("__PilotV4PlayCam");
                    cam = camGo.AddComponent<Camera>();
                    rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                }
                catch (Exception ex)
                {
                    status = "ERROR_INIT: " + ex.Message;
                    Debug.LogError("[CoffeePlayRecorderV4] " + ex);
                    yield break;
                }

                void ApplyLightingForIdx(int frameIdx)
                {
                    if (lighting != null && lighting.frames != null && lighting.frames.Length > 0)
                    {
                        int li = Mathf.Clamp(frameIdx, 0, lighting.frames.Length - 1);
                        lightRig.Apply(lighting.frames[li]);
                    }
                }

                // Continuous mode: 15-tick (0.50s) SpringBone warmup leading seamlessly into first frame of act (no RestoreInitialTransform to avoid skirt-flip impulse!)
                if (!isPreview)
                {
                    int firstIdx = indices[0];
                    var sf0 = shots.frames[firstIdx];
                    float tStart = sf0.t;
                    float tWarm0 = Mathf.Max(0f, tStart - 0.50f);
                    for (int w = 0; w < 15; w++)
                    {
                        float tw = Mathf.Lerp(tWarm0, tStart, w / 14f);
                        int wIdx = Mathf.Clamp(Mathf.RoundToInt((tw - shots.t0) * shots.fps), 0, shots.frames.Length - 1);
                        d.previewTime = tw;
                        d.hasViewer = true; d.viewerW = V3(shots.frames[wIdx].cam_pos);
                        p.Apply(tw);
                        ApplyLightingForIdx(wIdx);
                        yield return new WaitForEndOfFrame();
                    }
                }

                int prevIdx = -999;
                foreach (int idx in indices)
                {
                    var sf = shots.frames[idx];
                    Vector3 cPos = V3(sf.cam_pos);
                    Vector3 cTgt = V3(sf.cam_tgt);

                    if (isPreview)
                    {
                        // Jump-preview (L2 / calib_peak): settle 10 ticks smoothly without RestoreInitialTransform so skirt drapes naturally!
                        bool jumped = (prevIdx < 0) || (Mathf.Abs(idx - prevIdx) > 8);
                        int settleTicks = jumped ? 10 : 3;
                        for (int tk = 0; tk < settleTicks; tk++)
                        {
                            d.previewTime = sf.t;
                            d.hasViewer = true; d.viewerW = cPos;
                            p.Apply(sf.t);
                            ApplyLightingForIdx(idx);
                            yield return new WaitForEndOfFrame();
                        }
                    }
                    else
                    {
                        d.previewTime = sf.t;
                        d.hasViewer = true; d.viewerW = cPos;
                        p.Apply(sf.t);
                        ApplyLightingForIdx(idx);
                        yield return new WaitForEndOfFrame();
                    }
                    prevIdx = idx;

                    try
                    {
                        ConfigureCam(cam, cPos, cTgt, sf.cam_focal);
                        var pxA = RenderToPixels(cam, rt, W, H);

                        if (!isPreview && sf.dissolve_w > 0.001f && sf.cam2_pos != null && sf.cam2_pos.Length >= 3)
                        {
                            bool useAlt = sf.use_alt_b || (sf.shot != null && sf.shot.Contains("V4_S4->V4_S5"));
                            if (useAlt) p.Apply(sf.t, true);
                            ConfigureCam(cam, V3(sf.cam2_pos), V3(sf.cam2_tgt), sf.cam2_focal);
                            var pxB = RenderToPixels(cam, rt, W, H);
                            if (useAlt) p.Apply(sf.t, false);
                            float wB = Mathf.Clamp01(sf.dissolve_w);
                            float wA = 1f - wB;
                            for (int i = 0; i < pxA.Length; i++)
                            {
                                pxA[i] = new Color32(
                                    (byte)Mathf.RoundToInt(pxA[i].r * wA + pxB[i].r * wB),
                                    (byte)Mathf.RoundToInt(pxA[i].g * wA + pxB[i].g * wB),
                                    (byte)Mathf.RoundToInt(pxA[i].b * wA + pxB[i].b * wB),
                                    255);
                            }
                        }

                        string safeShot = (sf.shot ?? "S").Replace("->", "_to_").Replace("/", "_");
                        string fname = isPreview ? $"prev_f{sf.f:D4}_{safeShot}.png" : $"f{sf.f:D4}.png";
                        WritePixelsPng(pxA, W, H, Path.Combine(outDir, fname));
                        written++;
                    }
                    catch (Exception ex)
                    {
                        status = $"ERROR_F{sf.f}: " + ex.Message;
                        Debug.LogError("[CoffeePlayRecorderV4] " + ex);
                        yield break;
                    }
                }
            }
            finally
            {
                lightRig.Restore();
                if (rt != null) { rt.Release(); Destroy(rt); }
                if (camGo != null) Destroy(camGo);
                sw.Stop();
                File.WriteAllText(donePath, $"status={status}\nmode={mode}\nworkDir={workDir}\nrange={fStart}..{fEnd}\nframes={written}\nelapsed={sw.Elapsed.TotalSeconds:F1}s\n");
                Debug.Log($"[CoffeePlayRecorderV4] DONE: mode={mode} frames={written} elapsed={sw.Elapsed.TotalSeconds:F1}s status={status}");
                EditorApplication.isPlaying = false;
            }
        }
#endif
    }
}
