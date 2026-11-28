using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace CoffeeMV
{
    [Serializable]
    public class ShotCamFrameV5
    {
        public int f;
        public float t;
        public string shot;
        public int cadence;          // 12 or 24
        public float[] cam_pos;
        public float[] cam_tgt;
        public float cam_focal;
        public float dissolve_w;     // 0..1 cross-dissolve into Track B
        public int cadence_b;        // 12 or 24 for Track B
        public bool use_alt_b;
        public int paper_idx_a = -1; // clamped Layer A frame index during dissolve (prevents mid-dissolve pop/vanish!)
        public int paper_idx_b = -1; // clamped Layer B frame index during dissolve
        public float[] cam2_pos;
        public float[] cam2_tgt;
        public float cam2_focal;

        // Full-Film 60-Shot Extensions (all default 0/false/null -> 100% backward-compatible!)
        public float fade_black;       // 0..1 fade to/from black (S01 12f fade-in, S60 18f fade-out)
        public bool st4_rim_mode;      // ST4 golden backlit rim silhouette (S13, S46)
        public bool st4_rim_mode_b;    // ST4 rim mode for Track B of dissolve
        public float dof_focus_dist;   // >0 activates URP Bokeh DoF (ST6 S24/S55, ST7 S32/S50)
        public float dof_aperture;
        public float dof_focus_dist_b; // Track B DoF during dissolve
        public float dof_aperture_b;
        public float[] lin_look_tgt;   // optional world gaze target for 3D Lin (e.g. SE booth in S55, S59!)

        // Music-Driven Multi-Angle Strictly Soft-Warm Stage & Cafe Sweep Lighting
        // Format: [r, g, b, intensity] or [r, g, b, intensity, spotAngleDeg, aimX, aimY, aimZ] (push/pull/pan/tilt!)
        public float[] lk_key;
        public float[] lk_left;
        public float[] lk_right;
        public float[] lk_rim;
        public float[] lk_foot;
        public float[] lk_cafe_a;
        public float[] lk_cafe_b;
        public float hall_mult;
        public float[] lk_key_b;
        public float[] lk_left_b;
        public float[] lk_right_b;
        public float[] lk_rim_b;
        public float[] lk_foot_b;
        public float[] lk_cafe_a_b;
        public float[] lk_cafe_b_b;
        public float hall_mult_b;
    }

    [Serializable]
    public class ShotsV5Root
    {
        public int fps;
        public float t0;
        public float t1;
        public ShotCamFrameV5[] frames;
    }

    /// <summary>
    /// Isolated v5 Play Mode Frame Recorder (Unified 60-Shot Full Film):
    /// - Enforces verified MSAA 8x by binding CoffeeMV_V5_RPAsset.asset (msaaSampleCount = 8)
    ///   and RenderTexture(W, H, 24, ARGB32) { antiAliasing = 8 } with cam.allowMSAA = true.
    /// - Enforces strict global even-frame (f - (f % 2)) sample-and-hold on 12-fps shots while
    ///   advancing 3D Lin + VRM SpringBone continuously at 24fps (zero SpringBone stutter & zero frozen Lin!).
    /// - Supports ST4 backlit rim mode, URP Bokeh DoF (ST6/ST7), custom 3D Lin gaze targets (S55/S59), and fade_black (S01/S60).
    /// </summary>
    public class CoffeePlayRecorderV5 : MonoBehaviour
    {
        public const string PrefRecordKey = "CoffeeMV_V5_Record";
        public const string PrefWorkDirKey = "CoffeeMV_V5_WorkDir";
        public const string PrefWidthKey = "CoffeeMV_V5_Width";
        public const string PrefHeightKey = "CoffeeMV_V5_Height";
        public const string PrefUseSingDriverKey = "CoffeeMV_V5_UseSing";
        public const string V5RpAssetPath = "Assets/CoffeeMV/Settings/CoffeeMV_V5_RPAsset.asset";
        const float FloorY = -6.8168f;

        static Vector3 V3(float[] a) => new Vector3(a[0], a[1], a[2]);

        static void ConfigureCam(Camera cam, Vector3 pos, Vector3 tgt, float focalMm)
        {
            cam.orthographic = false;
            cam.usePhysicalProperties = true;
            cam.sensorSize = new Vector2(36f, 20.25f);
            cam.focalLength = focalMm;
            cam.nearClipPlane = 0.04f;
            cam.farClipPlane = 60f;
            cam.allowMSAA = true;
            cam.allowHDR = true;
            cam.transform.position = pos;
            Vector3 dir = tgt - pos;
            if (dir.sqrMagnitude > 1e-6f) cam.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
        }

        static Color32[] RenderToPixels(Camera cam, RenderTexture rt, int w, int h)
        {
            VolumeManager.instance.Update(cam.transform, ~0);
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

#if UNITY_EDITOR
        void Start()
        {
            if (!EditorPrefs.GetBool(PrefRecordKey, false)) return;
            string workDir = EditorPrefs.GetString(PrefWorkDirKey, System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath, "..", "..", "work/v5/motion_test1")));
            int W = EditorPrefs.GetInt(PrefWidthKey, 1920);
            int H = EditorPrefs.GetInt(PrefHeightKey, 1080);
            bool useSing = EditorPrefs.GetBool(PrefUseSingDriverKey, true);
            EditorPrefs.SetBool(PrefRecordKey, false);
            StartCoroutine(RecordRoutine(workDir, W, H, useSing));
        }

        IEnumerator RecordRoutine(string workDir, int W, int H, bool useSing)
        {
            string outDir = Path.Combine(workDir, "frames_1080p");
            string donePath = Path.Combine(workDir, "render_v5_done.txt");
            Directory.CreateDirectory(outDir);

            RenderPipelineAsset origQualityRp = QualitySettings.renderPipeline;
            RenderPipelineAsset origDefaultRp = GraphicsSettings.defaultRenderPipeline;
            GameObject camGo = null;
            GameObject st4RimGo = null;
            GameObject dofGo = null;
            RenderTexture rt = null;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var logSb = new StringBuilder();
            string status = "OK";
            int written = 0;

            Light heroKeyL = null, heroRimL = null, warmFillL = null;
            Light leftWarmL = null, rightWarmL = null, footBounceL = null;
            Light cafeSweepA = null, cafeSweepB = null;
            float origKeyI = 6.2f, origRimI = 5.6f, origWarmI = 1.5f;
            float origLeftI = 1.8f, origRightI = 1.8f, origFootI = 0.8f;
            float origCafeAI = 2.4f, origCafeBI = 2.2f;
            Color origKeyC = new Color(1.0f, 0.89f, 0.72f);
            Color origRimC = new Color(1.0f, 0.76f, 0.38f);
            Color origLeftC = new Color(1.0f, 0.894f, 0.737f);
            Color origRightC = new Color(1.0f, 0.898f, 0.769f);
            Color origFootC = new Color(1.0f, 0.925f, 0.824f);
            Color origCafeAC = new Color(1.0f, 0.89f, 0.70f);
            Color origCafeBC = new Color(1.0f, 0.87f, 0.68f);

            try
            {
                SingDriver d = null;
                CoffeePilotDriverV5 p = null;
                ShotsV5Root shots = null;
                Camera cam = null;
                UniversalAdditionalCameraData camData = null;
                DepthOfField dofComp = null;

                try
                {
                    var v5Rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(V5RpAssetPath);
                    if (v5Rp != null)
                    {
                        v5Rp.msaaSampleCount = 8;
                        QualitySettings.renderPipeline = v5Rp;
                        GraphicsSettings.defaultRenderPipeline = v5Rp;
                    }

                    d = FindFirstObjectByType<SingDriver>();
                    p = FindFirstObjectByType<CoffeePilotDriverV5>();
                    if (p == null) throw new InvalidOperationException("Missing CoffeePilotDriverV5");

                    var stage = GameObject.Find("MV_Stage")?.transform;
                    heroKeyL = stage?.Find("FrenchStage_North/StageSpot_HeroKey")?.GetComponent<Light>();
                    heroRimL = stage?.Find("FrenchStage_North/StageSpot_HeroRim")?.GetComponent<Light>();
                    warmFillL = stage?.Find("FrenchStage_North/StageSpot_WarmFill")?.GetComponent<Light>();
                    leftWarmL = stage?.Find("FrenchStage_North/StageSpot_LeftWarm")?.GetComponent<Light>();
                    rightWarmL = stage?.Find("FrenchStage_North/StageSpot_RightWarm")?.GetComponent<Light>();
                    footBounceL = stage?.Find("FrenchStage_North/StageFoot_Bounce")?.GetComponent<Light>();
                    cafeSweepA = stage?.Find("V5_CafeDynamicBeams/CafeSweepSpot_A")?.GetComponent<Light>();
                    cafeSweepB = stage?.Find("V5_CafeDynamicBeams/CafeSweepSpot_B")?.GetComponent<Light>();
                    if (heroKeyL != null) { origKeyI = heroKeyL.intensity; origKeyC = heroKeyL.color; }
                    if (heroRimL != null) { origRimI = heroRimL.intensity; origRimC = heroRimL.color; }
                    if (warmFillL != null) origWarmI = warmFillL.intensity;
                    if (leftWarmL != null) { origLeftI = leftWarmL.intensity; origLeftC = leftWarmL.color; }
                    if (rightWarmL != null) { origRightI = rightWarmL.intensity; origRightC = rightWarmL.color; }
                    if (footBounceL != null) { origFootI = footBounceL.intensity; origFootC = footBounceL.color; }
                    if (cafeSweepA != null) { origCafeAI = cafeSweepA.intensity; origCafeAC = cafeSweepA.color; }
                    if (cafeSweepB != null) { origCafeBI = cafeSweepB.intensity; origCafeBC = cafeSweepB.color; }

                    // Subtle soft-warm hair rim spotlight for intimate ST4 scenes (NEVER blacks out front face!)
                    st4RimGo = new GameObject("__V5_ST4RimBacklight");
                    st4RimGo.transform.position = new Vector3(1.15f, FloorY + 1.72f, 3.85f);
                    st4RimGo.transform.LookAt(new Vector3(1.68f, FloorY + 1.48f, 3.28f));
                    var tempRim = st4RimGo.AddComponent<Light>();
                    tempRim.type = LightType.Spot;
                    tempRim.color = new Color(1.0f, 0.87f, 0.66f);
                    tempRim.intensity = 1.05f;
                    tempRim.range = 3.8f;
                    tempRim.spotAngle = 44f;
                    st4RimGo.SetActive(false);

                    // Pre-create reusable URP Bokeh DoF volume (toggled active only when dof_focus_dist > 0!)
                    dofGo = new GameObject("__V5_RuntimeDofVolume");
                    var vol = dofGo.AddComponent<Volume>();
                    vol.isGlobal = true;
                    vol.priority = 120f;
                    var prof = ScriptableObject.CreateInstance<VolumeProfile>();
                    dofComp = prof.Add<DepthOfField>(true);
                    dofComp.mode.overrideState = true;
                    dofComp.mode.value = DepthOfFieldMode.Bokeh;
                    dofComp.focusDistance.overrideState = true;
                    dofComp.aperture.overrideState = true;
                    dofComp.focalLength.overrideState = true;
                    dofComp.active = false;
                    vol.profile = prof;
                    dofGo.SetActive(true);

                    if (useSing && d != null)
                    {
                        string facePath = Path.Combine(workDir, "face_v5.json");
                        string keyPath = Path.Combine(workDir, "key_v5.bin");
                        if (!File.Exists(facePath)) facePath = System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath, "..", "..", "work/v5/full/face_v5.json"));
                        if (!File.Exists(keyPath)) keyPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath, "..", "..", "work/v5/full/key_v5.bin"));
                        if (File.Exists(facePath)) { d.lipPath = facePath; d.lipJson = null; d.MissingShapesFresh(); }
                        if (File.Exists(keyPath)) { d.keyClipPath = keyPath; d.keyOn = true; d.ReloadKeyClip(); }
                        d.usePreviewTime = true;
                        d.mouth = 1f;
                        d.motion = 1f;
                    }

                    p.LoadJson(Path.Combine(workDir, "paper_v5.json"));
                    shots = JsonUtility.FromJson<ShotsV5Root>(File.ReadAllText(Path.Combine(workDir, "shots_v5.json"), Encoding.UTF8));

                    if (workDir.Contains("motion_test2"))
                    {
                        foreach (var dn in new[] { "Dish_PouletTikka", "Dish_AgneauKorma", "Dish_GambasRaisins", "StaffFork" })
                        {
                            var dgo = GameObject.Find("MV_Stage/V5_StoryProps/" + dn);
                            if (dgo != null) dgo.SetActive(false);
                        }
                    }

                    camGo = new GameObject("__V5PlayCam");
                    cam = camGo.AddComponent<Camera>();
                    camData = cam.GetUniversalAdditionalCameraData();
                    camData.renderPostProcessing = false;
                    rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
                    rt.Create();

                    var activeUrp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                    logSb.AppendLine($"MSAA_VERIFY: urp={(activeUrp != null ? activeUrp.name : "null")} urp_msaa={(activeUrp != null ? activeUrp.msaaSampleCount : -1)} rt_aa={rt.antiAliasing} cam_allowMSAA={cam.allowMSAA}");
                }
                catch (Exception ex)
                {
                    status = "ERROR_INIT: " + ex.Message + "\n" + ex.StackTrace;
                    yield break;
                }

                void ApplyLightVec(Light l, float[] v, Color fallbackC, float fallbackI, float refSpotDeg = 44f)
                {
                    if (l == null) return;
                    float curI = fallbackI;
                    float curAng = refSpotDeg;
                    if (v != null && v.Length >= 4)
                    {
                        l.color = new Color(v[0], v[1], v[2]);
                        l.intensity = v[3];
                        curI = v[3];
                        if (v.Length >= 5 && v[4] > 5f)
                        {
                            curAng = v[4];
                            l.spotAngle = curAng;
                            l.innerSpotAngle = curAng * 0.48f;
                        }
                        if (v.Length >= 8)
                        {
                            Vector3 aim = new Vector3(v[5], v[6], v[7]);
                            Vector3 dir = aim - l.transform.position;
                            if (dir.sqrMagnitude > 1e-4f)
                                l.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
                        }
                    }
                    else
                    {
                        l.color = fallbackC;
                        l.intensity = fallbackI;
                    }
                    // Sync attached volumetric beam width (push/pull zoom!) & visibility with spotlight intensity!
                    var vb = l.transform.Find("VolBeamRoot");
                    if (vb != null)
                    {
                        bool vis = curI > 0.55f;
                        vb.gameObject.SetActive(vis);
                        if (vis)
                        {
                            float wScale = Mathf.Clamp(curAng / Mathf.Max(10f, refSpotDeg), 0.55f, 1.45f);
                            float lenScale = Mathf.Clamp(0.75f + 0.14f * curI, 0.78f, 1.18f);
                            vb.localScale = new Vector3(wScale, wScale, lenScale);
                        }
                    }
                }

                void ApplyOpticalAndRim(
                    bool st4Mode, float dofDist, float dofAp, float focalMm,
                    float stageScaleFallback, float hallScaleFallback,
                    float[] lkKey, float[] lkLeft, float[] lkRight, float[] lkRim, float[] lkFoot,
                    float[] lkCafeA, float[] lkCafeB, float hallMultOverride, float candleEvalT)
                {
                    p.ApplyCandleFlicker(candleEvalT);
                    bool hasDynamic = (lkKey != null && lkKey.Length >= 4);
                    if (hasDynamic)
                    {
                        ApplyLightVec(heroKeyL, lkKey, origKeyC, origKeyI, 38f);
                        ApplyLightVec(leftWarmL, lkLeft, origLeftC, origLeftI, 44f);
                        ApplyLightVec(rightWarmL, lkRight, origRightC, origRightI, 44f);
                        ApplyLightVec(heroRimL, lkRim, origRimC, origRimI, 46f);
                        ApplyLightVec(footBounceL, lkFoot, origFootC, origFootI, 58f);
                        ApplyLightVec(cafeSweepA, lkCafeA, origCafeAC, origCafeAI, 46f);
                        ApplyLightVec(cafeSweepB, lkCafeB, origCafeBC, origCafeBI, 44f);
                        if (warmFillL != null) warmFillL.intensity = 0.35f;
                        if (st4RimGo != null) st4RimGo.SetActive(st4Mode);
                        float hSc = (hallMultOverride > 0.001f) ? hallMultOverride : (hallScaleFallback > 0.001f ? hallScaleFallback : 1.0f);
                        p.ApplyHallLightMultiplier(hSc);
                    }
                    else if (st4Mode)
                    {
                        if (heroKeyL != null) { heroKeyL.color = new Color(1.0f, 0.925f, 0.824f); heroKeyL.intensity = 2.4f; }
                        if (rightWarmL != null) { rightWarmL.color = new Color(1.0f, 0.898f, 0.769f); rightWarmL.intensity = 3.0f; }
                        if (leftWarmL != null) leftWarmL.intensity = 0.65f;
                        if (footBounceL != null) { footBounceL.color = new Color(1.0f, 0.925f, 0.824f); footBounceL.intensity = 0.90f; }
                        if (warmFillL != null) warmFillL.intensity = 0.35f;
                        if (heroRimL != null) heroRimL.intensity = 3.0f * Mathf.Max(0.60f, stageScaleFallback);
                        if (st4RimGo != null) st4RimGo.SetActive(true);
                        p.ApplyHallLightMultiplier(0.55f);
                    }
                    else
                    {
                        float sc = stageScaleFallback > 0.001f ? stageScaleFallback : 1.0f;
                        if (heroKeyL != null) { heroKeyL.color = origKeyC; heroKeyL.intensity = origKeyI * sc; }
                        if (leftWarmL != null) { leftWarmL.color = origLeftC; leftWarmL.intensity = origLeftI * sc; }
                        if (rightWarmL != null) { rightWarmL.color = origRightC; rightWarmL.intensity = origRightI * sc; }
                        if (footBounceL != null) { footBounceL.color = origFootC; footBounceL.intensity = origFootI * sc; }
                        if (warmFillL != null) warmFillL.intensity = origWarmI * sc;
                        if (heroRimL != null) { heroRimL.color = origRimC; heroRimL.intensity = origRimI * sc; }
                        if (st4RimGo != null) st4RimGo.SetActive(false);
                        float hSc = hallScaleFallback > 0.001f ? hallScaleFallback : 1.0f;
                        p.ApplyHallLightMultiplier(hSc);
                    }

                    bool useDof = dofDist > 0.05f && dofAp > 0.05f;
                    if (dofComp != null) dofComp.active = useDof;
                    if (camData != null) camData.renderPostProcessing = useDof;
                    if (useDof && dofComp != null)
                    {
                        dofComp.focusDistance.value = dofDist;
                        dofComp.aperture.value = dofAp;
                        dofComp.focalLength.value = focalMm;
                    }
                }

                Time.captureFramerate = 24;

                Vector3 smoothViewerW = (shots.frames.Length > 0 && shots.frames[0].cam_pos != null)
                    ? V3(shots.frames[0].cam_pos) : new Vector3(1.68f, FloorY + 1.48f, 0.32f);

                // Smooth 15-tick SpringBone warmup (NEVER call RestoreInitialTransform!)
                if (useSing && d != null && shots.frames.Length > 0)
                {
                    float tStart = shots.frames[0].t;
                    Vector3 firstCamPos = V3(shots.frames[0].cam_pos);
                    smoothViewerW = firstCamPos;
                    for (int w = 0; w < 15; w++)
                    {
                        d.previewTime = Mathf.Max(0f, tStart - (14 - w) * (1f / 24f));
                        d.hasViewer = true;
                        d.viewerW = firstCamPos;
                        yield return new WaitForEndOfFrame();
                    }
                }

                float maxIkErr = 0f, maxElbow = 0f, maxP3Err = 0f, maxP6Err = 0f, maxBoyErr = 0f, maxP4Err = 0f;
                float maxBoardPenMm = 0f, minTikkaBellGapMm = 9999f, maxSkirtSofaPenMm = 0f, maxSkirtTablePenMm = 0f;
                var cbFrameGo = GameObject.Find("MV_Stage/V5_StoryProps/Chalkboard_PlatsDuJour/cb_board/cb_frame");
                var cbFrameRend = cbFrameGo != null ? cbFrameGo.GetComponent<Renderer>() : null;
                var bellGo = GameObject.Find("MV_Stage/V5_StoryProps/ServiceBell");
                Color32[] heldEvenPx = null;
                int heldEvenMasterF = -999;
                string heldEvenShot = null;

                for (int i = 0; i < shots.frames.Length; i++)
                {
                    var sf = shots.frames[i];
                    int evalIdxA = (sf.cadence == 12) ? (sf.f - (sf.f % 2)) : sf.f;
                    int localIdxA = (sf.dissolve_w > 0.001f && sf.paper_idx_a >= 0)
                        ? Mathf.Clamp(sf.paper_idx_a, 0, shots.frames.Length - 1)
                        : Mathf.Clamp(evalIdxA - shots.frames[0].f, 0, shots.frames.Length - 1);

                    if (useSing && d != null)
                    {
                        d.previewTime = sf.t;
                        d.hasViewer = true;
                        Vector3 wantViewerW = (sf.lin_look_tgt != null && sf.lin_look_tgt.Length >= 3)
                            ? V3(sf.lin_look_tgt)
                            : ((sf.dissolve_w > 0.001f && sf.cam2_pos != null && sf.cam2_pos.Length >= 3)
                                ? Vector3.Lerp(V3(sf.cam_pos), V3(sf.cam2_pos), sf.dissolve_w)
                                : V3(sf.cam_pos));
                        // Smooth gaze tracking eliminates instant 60-120deg eyeball snaps across stage cuts!
                        smoothViewerW = Vector3.Lerp(smoothViewerW, wantViewerW, 0.24f);
                        d.viewerW = smoothViewerW;
                    }
                    p.ApplyFrameIndex(localIdxA, false);
                    maxIkErr = Mathf.Max(maxIkErr, Mathf.Max(p.lastIkErrL, p.lastIkErrR));
                    maxP3Err = Mathf.Max(maxP3Err, p.lastP3IkErrL);
                    maxP6Err = Mathf.Max(maxP6Err, p.lastP6IkErrL);
                    maxBoyErr = Mathf.Max(maxBoyErr, p.lastBoyIkErr);
                    maxP4Err = Mathf.Max(maxP4Err, p.lastP4IkErr);
                    maxElbow = Mathf.Max(maxElbow, Mathf.Max(p.lastElbowAngleL, p.lastElbowAngleR));

                    // Real-time Paper_Lin skirt vs SE Booth_Single17 cushion (+0.539m), backrest (X>=5.37m), AND SE_Table_Compact tabletop slab probe (ALL frames near SE Booth!)
                    if (p.skirtP != null && p.paperLin != null)
                    {
                        Vector3 lpNow = p.paperLin.position;
                        if (lpNow.x > 4.40f && lpNow.x < 5.55f && lpNow.z > -4.50f && lpNow.z < -3.30f)
                        {
                            float cushionTopY = FloorY + 0.539f;
                            float backrestFrontX = 5.370f;
                            float tblMinX = 4.16f, tblMaxX = 4.78f, tblMinZ = -4.52f, tblMaxZ = -3.86f;
                            float tblBotY = FloorY + 0.748f, tblTopY = FloorY + 0.796f;
                            foreach (var sr in p.skirtP.GetComponentsInChildren<Renderer>(false))
                            {
                                var sbnd = sr.bounds;
                                // 1) Sofa cushion & backrest
                                if (sbnd.max.x > 4.97f && sbnd.min.x < 5.61f && sbnd.max.z > -4.55f && sbnd.min.z < -3.35f)
                                {
                                    float penCush = (cushionTopY - sbnd.min.y) * 1000f;
                                    if (penCush > maxSkirtSofaPenMm) maxSkirtSofaPenMm = penCush;
                                    float penBack = (sbnd.max.x - backrestFrontX) * 1000f;
                                    if (penBack > maxSkirtSofaPenMm) maxSkirtSofaPenMm = penBack;
                                }
                                // 2) SE_Table_Compact tabletop slab (prevents mid-sit lap/tabletop clip!)
                                float ox = Mathf.Min(sbnd.max.x, tblMaxX) - Mathf.Max(sbnd.min.x, tblMinX);
                                float oy = Mathf.Min(sbnd.max.y, tblTopY) - Mathf.Max(sbnd.min.y, tblBotY);
                                float oz = Mathf.Min(sbnd.max.z, tblMaxZ) - Mathf.Max(sbnd.min.z, tblMinZ);
                                if (ox > 0f && oy > 0f && oz > 0f)
                                {
                                    float penTbl = Mathf.Min(ox, Mathf.Min(oy, oz)) * 1000f;
                                    if (penTbl > maxSkirtTablePenMm) maxSkirtTablePenMm = penTbl;
                                }
                            }
                        }
                    }

                    if (p.tikkaTr != null && p.tikkaTr.gameObject.activeInHierarchy && bellGo != null)
                    {
                        Vector2 dXZ = new Vector2(p.tikkaTr.position.x - bellGo.transform.position.x, p.tikkaTr.position.z - bellGo.transform.position.z);
                        float gapMm = (dXZ.magnitude - 0.141f) * 1000f;
                        minTikkaBellGapMm = Mathf.Min(minTikkaBellGapMm, gapMm);
                    }
                    if (cbFrameRend != null && p.foreL != null && p.foreR != null && sf.shot == "S14")
                    {
                        Transform cbT = cbFrameRend.transform;
                        Vector3 halfExt = new Vector3(0.170f, 0.180f, 0.009f);
                        foreach (Transform limb in new[] { p.foreL, p.handL, p.foreR, p.handR })
                        {
                            if (limb == null) continue;
                            foreach (var mr in limb.GetComponentsInChildren<Renderer>(false))
                            {
                                Vector3 lp = cbT.InverseTransformPoint(mr.bounds.center);
                                float ox = halfExt.x - Mathf.Abs(lp.x);
                                float oy = halfExt.y - Mathf.Abs(lp.y);
                                float oz = halfExt.z - Mathf.Abs(lp.z);
                                if (ox > 0f && oy > 0f && oz > 0f)
                                    maxBoardPenMm = Mathf.Max(maxBoardPenMm, Mathf.Min(ox, Mathf.Min(oy, oz)) * 1000f);
                            }
                        }
                    }

                    yield return new WaitForEndOfFrame();

                    try
                    {
                        float stageScA = (p.track != null && p.track.frames != null && localIdxA < p.track.frames.Length)
                            ? p.track.frames[localIdxA].stage_spot_scale : 0f;
                        float hallScA = (p.track != null && p.track.frames != null && localIdxA < p.track.frames.Length)
                            ? p.track.frames[localIdxA].hall_dim_scale : 1f;

                        bool canHoldOdd = (sf.cadence == 12) && (sf.f % 2 == 1) && (sf.dissolve_w <= 0.001f)
                            && (sf.fade_black <= 0.001f)
                            && (heldEvenPx != null) && (heldEvenMasterF == sf.f - 1) && (heldEvenShot == sf.shot);
                        Color32[] finalPx;
                        if (canHoldOdd)
                        {
                            finalPx = heldEvenPx;
                        }
                        else
                        {
                            float candleTA = (sf.cadence == 12) ? (evalIdxA / 24f) : sf.t;
                            ApplyOpticalAndRim(sf.st4_rim_mode, sf.dof_focus_dist, sf.dof_aperture, sf.cam_focal, stageScA, hallScA,
                                sf.lk_key, sf.lk_left, sf.lk_right, sf.lk_rim, sf.lk_foot, sf.lk_cafe_a, sf.lk_cafe_b, sf.hall_mult, candleTA);
                            ConfigureCam(cam, V3(sf.cam_pos), V3(sf.cam_tgt), sf.cam_focal);
                            Color32[] pxA = RenderToPixels(cam, rt, W, H);
                            finalPx = pxA;

                            if (sf.cadence == 12 && (sf.f % 2 == 0) && sf.dissolve_w <= 0.001f && sf.fade_black <= 0.001f)
                            {
                                heldEvenPx = pxA;
                                heldEvenMasterF = sf.f;
                                heldEvenShot = sf.shot;
                            }
                            else
                            {
                                heldEvenPx = null;
                            }

                            if (sf.dissolve_w > 0.001f && sf.cam2_pos != null && sf.cam2_pos.Length >= 3)
                            {
                                int evalIdxB = (sf.cadence_b == 12) ? (sf.f - (sf.f % 2)) : sf.f;
                                int localIdxB = (sf.paper_idx_b >= 0)
                                    ? Mathf.Clamp(sf.paper_idx_b, 0, shots.frames.Length - 1)
                                    : Mathf.Clamp(evalIdxB - shots.frames[0].f, 0, shots.frames.Length - 1);
                                float stageScB = stageScA;
                                float hallScB = hallScA;
                                if (sf.use_alt_b || localIdxB != localIdxA)
                                {
                                    p.ApplyFrameIndex(localIdxB, sf.use_alt_b);
                                    maxIkErr = Mathf.Max(maxIkErr, Mathf.Max(p.lastIkErrL, p.lastIkErrR));
                                }
                                if (sf.use_alt_b && p.track != null && p.track.frames_b != null && localIdxB < p.track.frames_b.Length && p.track.frames_b[localIdxB] != null)
                                {
                                    stageScB = p.track.frames_b[localIdxB].stage_spot_scale;
                                    hallScB = p.track.frames_b[localIdxB].hall_dim_scale;
                                }
                                else if (p.track != null && p.track.frames != null && localIdxB < p.track.frames.Length)
                                {
                                    stageScB = p.track.frames[localIdxB].stage_spot_scale;
                                    hallScB = p.track.frames[localIdxB].hall_dim_scale;
                                }
                                float candleTB = (sf.cadence_b == 12) ? (evalIdxB / 24f) : sf.t;
                                ApplyOpticalAndRim(sf.st4_rim_mode_b, sf.dof_focus_dist_b, sf.dof_aperture_b, sf.cam2_focal, stageScB, hallScB,
                                    sf.lk_key_b, sf.lk_left_b, sf.lk_right_b, sf.lk_rim_b, sf.lk_foot_b, sf.lk_cafe_a_b, sf.lk_cafe_b_b, sf.hall_mult_b, candleTB);
                                ConfigureCam(cam, V3(sf.cam2_pos), V3(sf.cam2_tgt), sf.cam2_focal);
                                Color32[] pxB = RenderToPixels(cam, rt, W, H);
                                float wb = Mathf.Clamp01(sf.dissolve_w);
                                float wa = 1f - wb;
                                finalPx = new Color32[pxA.Length];
                                for (int k = 0; k < pxA.Length; k++)
                                {
                                    finalPx[k] = new Color32(
                                        (byte)Mathf.RoundToInt(pxA[k].r * wa + pxB[k].r * wb),
                                        (byte)Mathf.RoundToInt(pxA[k].g * wa + pxB[k].g * wb),
                                        (byte)Mathf.RoundToInt(pxA[k].b * wa + pxB[k].b * wb),
                                        255);
                                }
                            }

                            if (sf.fade_black > 0.001f)
                            {
                                float keep = 1f - Mathf.Clamp01(sf.fade_black);
                                Color32[] faded = new Color32[finalPx.Length];
                                for (int k = 0; k < finalPx.Length; k++)
                                {
                                    faded[k] = new Color32(
                                        (byte)Mathf.RoundToInt(finalPx[k].r * keep),
                                        (byte)Mathf.RoundToInt(finalPx[k].g * keep),
                                        (byte)Mathf.RoundToInt(finalPx[k].b * keep),
                                        255);
                                }
                                finalPx = faded;
                            }
                        }

                        string pngPath = Path.Combine(outDir, $"f_{i:D5}.png");
                        WritePixelsPng(finalPx, W, H, pngPath);
                        written++;
                    }
                    catch (Exception ex)
                    {
                        status = "ERROR_FRAME_" + i + ": " + ex.Message;
                        yield break;
                    }
                }

                logSb.AppendLine($"METRICS: max_ik_err_cm={maxIkErr * 100f:F3} max_p3_ik_err_cm={maxP3Err * 100f:F3} max_p6_ik_err_cm={maxP6Err * 100f:F3} max_boy_ik_err_cm={maxBoyErr * 100f:F3} max_p4_ik_err_cm={maxP4Err * 100f:F3} max_elbow_flex_deg={maxElbow:F1} max_board_pen_mm={maxBoardPenMm:F2} min_tikka_bell_gap_mm={minTikkaBellGapMm:F1} max_skirt_sofa_pen_mm={maxSkirtSofaPenMm:F2} max_skirt_table_pen_mm={maxSkirtTablePenMm:F2}");
            }
            finally
            {
                Time.captureFramerate = 0;
                QualitySettings.renderPipeline = origQualityRp;
                GraphicsSettings.defaultRenderPipeline = origDefaultRp;
                if (heroKeyL != null) { heroKeyL.color = origKeyC; heroKeyL.intensity = origKeyI; }
                if (warmFillL != null) warmFillL.intensity = origWarmI;
                if (heroRimL != null) { heroRimL.color = origRimC; heroRimL.intensity = origRimI; }
                if (leftWarmL != null) { leftWarmL.color = origLeftC; leftWarmL.intensity = origLeftI; }
                if (rightWarmL != null) { rightWarmL.color = origRightC; rightWarmL.intensity = origRightI; }
                if (footBounceL != null) { footBounceL.color = origFootC; footBounceL.intensity = origFootI; }
                if (cafeSweepA != null) { cafeSweepA.color = origCafeAC; cafeSweepA.intensity = origCafeAI; }
                if (cafeSweepB != null) { cafeSweepB.color = origCafeBC; cafeSweepB.intensity = origCafeBI; }
                if (st4RimGo != null) Destroy(st4RimGo);
                if (dofGo != null) Destroy(dofGo);
                if (camGo != null)
                {
                    var c = camGo.GetComponent<Camera>();
                    if (c != null) c.targetTexture = null;
                    Destroy(camGo);
                }
                if (rt != null) { rt.Release(); Destroy(rt); }
                sw.Stop();
                logSb.AppendLine($"STATUS={status}");
                logSb.AppendLine($"FRAMES={written}");
                logSb.AppendLine($"ELAPSED_SEC={sw.Elapsed.TotalSeconds:F2}");
                File.WriteAllText(donePath, logSb.ToString(), Encoding.UTF8);
                EditorApplication.isPlaying = false;
            }
        }
#endif
    }
}
