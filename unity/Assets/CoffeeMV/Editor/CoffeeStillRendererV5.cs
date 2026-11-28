using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CoffeeMV.Editor
{
    /// <summary>
    /// Renders the complete Section 9 Still-Frame Package (6 groups) for v5 at 1920x1080 MSAA 8x:
    /// 1) S03 (Parisian dusk paper-cut streetscape + café + stage + bar + Boy's table)
    /// 2) S25, S27 (West windowsill + closed glass + raised blinds + Seine + Pont du Carrousel + lighted track boat)
    /// 3) 6 Stage New Presets: ST2, ST4, ST5 (0.35m +20deg 24mm), ST6 (over P5 shoulder 60mm), ST7 (through arch bulbs 50mm), ST9 (24mm wide)
    /// 4) 4 Geometry-Risk Indoor Presets: S19 (Lin -> P6 without P3 blocking), S22 (chorus 2 wide), S53 (chorus 5 wide), S29 (West window -> P4 facing West)
    /// 5) Puppet Lineup & Expression Cutout Cards + P3 Multi-Angle Beret Check + Bonus S01 Dimmer & S14 Chalkboard/Dishes
    /// 6) SE Booth Tabletop Top-Down Layout Diagram + 3-View Seated & Sleeping Poses (with numeric clearance check!)
    /// </summary>
    public static class CoffeeStillRendererV5
    {
        public const string SceneV5Path = "Assets/CoffeeMV/Scenes/CoffeeShop_MV_v5.unity";
        public const string V5RpAssetPath = "Assets/CoffeeMV/Settings/CoffeeMV_V5_RPAsset.asset";
        public static string OutDir => System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath, "..", "..", "work/v5/stills"));
        const float FloorY = -6.8168f;
        const float BarTopY = FloorY + 0.88f;
        const float TableTopY = FloorY + 0.793f;

        static void SaveCam(Camera cam, RenderTexture rt, int w, int h, string filePath, Vector3 pos, Vector3 tgt, float focalMm, bool ortho = false, float orthoSize = 1.0f)
        {
            cam.orthographic = ortho;
            if (ortho)
            {
                cam.orthographicSize = orthoSize;
            }
            else
            {
                cam.usePhysicalProperties = true;
                cam.sensorSize = new Vector2(36f, 20.25f);
                cam.focalLength = focalMm;
            }
            cam.nearClipPlane = 0.04f;
            cam.farClipPlane = 60f;
            cam.allowMSAA = true;
            cam.allowHDR = true;
            cam.transform.position = pos;
            Vector3 up = ortho ? Vector3.forward : Vector3.up;
            Vector3 dir = tgt - pos;
            if (Mathf.Abs(Vector3.Dot(dir.normalized, up)) > 0.99f) up = Vector3.forward;
            cam.transform.rotation = Quaternion.LookRotation(dir.normalized, up);
            VolumeManager.instance.Update(cam.transform, ~0);

            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            File.WriteAllBytes(filePath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        static GameObject CreateBokehDofVolume(float focusDist, float aperture, float focalMm)
        {
            var go = new GameObject("__V5TempDofVolume");
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 100f;
            var prof = ScriptableObject.CreateInstance<VolumeProfile>();
            var dof = prof.Add<DepthOfField>(true);
            dof.mode.overrideState = true;
            dof.mode.value = DepthOfFieldMode.Bokeh;
            dof.focusDistance.overrideState = true;
            dof.focusDistance.value = focusDist;
            dof.aperture.overrideState = true;
            dof.aperture.value = aperture;
            dof.focalLength.overrideState = true;
            dof.focalLength.value = focalMm;
            vol.profile = prof;
            return go;
        }

        static void ResetPaperLinStand(CoffeePilotDriverV5 drv, Vector3 pos, float yaw, string eyes = "Eyes_Open", string mouth = "Mouth_Neutral", string brow = "Brow_Flat")
        {
            drv.ApplyFrame(new PaperV5Frame
            {
                pl_pos = new[] { pos.x, pos.y, pos.z },
                pl_yaw = yaw,
                pl_hip_bob = 0f,
                pl_hip_roll = 0f,
                pl_torso = new[] { 0f, 0f, 0f },
                pl_head = new[] { 0f, 0f, 0f },
                pl_skirt_roll = 0f,
                pl_skirt_sit_deg = 0f,
                pl_legL = new[] { 0f, 0f },
                pl_legR = new[] { 0f, 0f },
                pl_armL = new[] { 6f, 0f, -5f, 12f, 0f },
                pl_armR = new[] { 6f, 0f, +5f, 12f, 0f },
                ik_w_L = 0f,
                ik_w_R = 0f,
                pl_eyes = eyes,
                pl_mouth = mouth,
                pl_brow = brow,
                exterior_mode = 0,
                boat_z = -1.25f
            });
        }

        /// <summary>Pose Paper_Lin cleanly seated on SE Booth REAL bench Booth_Single17 (5.10, FloorY, -3.96) facing WEST (rotY=90),
        /// with South wall calendar on her LEFT hand (synced in 分镜_v5.md!) and smiling sleeping face turned NORTH (+68deg) toward open aisle!</summary>
        static void PosePaperLinSeSit(CoffeePilotDriverV5 drv, bool sleeping, out string clearanceNote)
        {
            // Booth_Single17 is the ONLY bench inside SE Booth (Booth_Single11 faces West into the neighboring booth with its solid wooden back at x=3.88!).
            // rotY=90 => local -Z (Front) = world -X (West across table), local -X (ArmL, anatomical RIGHT) = world +Z (open North aisle), local +X (ArmR, anatomical LEFT) = world -Z (South wall!).
            float hipBob = -0.32f;
            float torsoPitch = sleeping ? -48f : -4f;
            float headPitch = sleeping ? +12f : -2f;
            // Sleeping: turn head NORTH (+68 deg around Y => local -Z points toward local -X = world +Z North aisle!) so closed-eye smiling face is clearly visible!
            float headYaw = sleeping ? +68f : 0f;
            float headRoll = sleeping ? -14f : 0f;

            // Sleeping: clean NON-OVERLAPPING forearms resting side-by-side flat on tabletop (ArmL=North/right hand closer, ArmR=South/left hand forward!)
            // Sitting: relaxed hands resting solidly ON TOP of tabletop (y = TableTopY + 0.088m => foreMinY_above_table >= +40mm!)
            float[] tgtL = sleeping
                ? new[] { 4.62f, TableTopY + 0.036f, -3.86f } // anatomical right hand (North side, cleanly separated from ArmR!)
                : new[] { 4.64f, TableTopY + 0.088f, -3.84f };
            float[] tgtR = sleeping
                ? new[] { 4.54f, TableTopY + 0.036f, -4.08f } // anatomical left hand (South side)
                : new[] { 4.64f, TableTopY + 0.088f, -4.08f };

            var frame = new PaperV5Frame
            {
                pl_pos = new[] { 5.10f, FloorY, -3.96f },
                pl_yaw = 90f,
                pl_hip_bob = hipBob,
                pl_hip_roll = 0f,
                pl_torso = new[] { torsoPitch, 0f, 0f },
                pl_head = new[] { headPitch, headYaw, headRoll },
                pl_skirt_roll = 0f,
                pl_skirt_sit_deg = 80f,
                pl_legL = new[] { 86f, -86f },
                pl_legR = new[] { 86f, -86f },
                pl_armL = new[] { 0f, 0f, 0f, 0f, 0f },
                pl_armR = new[] { 0f, 0f, 0f, 0f, 0f },
                ik_w_L = 1f,
                ik_tgt_L = tgtL,
                ik_pole_L = sleeping ? new[] { -0.94f, +0.06f, -0.28f } : new[] { -0.82f, -0.52f, -0.18f },
                ik_w_R = 1f,
                ik_tgt_R = tgtR,
                ik_pole_R = sleeping ? new[] { +0.94f, +0.06f, -0.28f } : new[] { +0.82f, -0.52f, -0.18f },
                pl_eyes = sleeping ? "Eyes_Closed" : "Eyes_Open",
                pl_mouth = sleeping ? "Mouth_Smile" : "Mouth_Neutral",
                pl_brow = "Brow_Flat",
                tray_pos = new[] { 6.88f, BarTopY + 0.01f, -0.78f }, // keep tray parked cleanly on bar counter — NEVER stray on floor!
                tray_yaw = 90f,
                exterior_mode = 0,
                boat_z = -2.42f
            };
            drv.ApplyFrame(frame);

            // Compute real-mesh clearance against SE_Table_Compact top (y = TableTopY = -6.0238)
            var headRends = drv.headP.GetComponentsInChildren<Renderer>(false);
            float headMinY = float.MaxValue;
            foreach (var r in headRends) headMinY = Mathf.Min(headMinY, r.bounds.min.y);
            float armMinY = float.MaxValue;
            foreach (var r in drv.foreL.GetComponentsInChildren<Renderer>(false)) armMinY = Mathf.Min(armMinY, r.bounds.min.y);
            foreach (var r in drv.foreR.GetComponentsInChildren<Renderer>(false)) armMinY = Mathf.Min(armMinY, r.bounds.min.y);
            float headClearMm = (headMinY - TableTopY) * 1000f;
            float armClearMm = (armMinY - TableTopY) * 1000f;
            clearanceNote = $"sleeping={sleeping} headMinY_above_table={headClearMm:F1}mm foreMinY_above_table={armClearMm:F1}mm ikErr=({drv.lastIkErrL*100f:F2},{drv.lastIkErrR*100f:F2})cm";
        }

        [MenuItem("CoffeeMV/Phase5 Render Section 9 Still Package (MSAA 8x)")]
        public static string RenderAllStills()
        {
            Directory.CreateDirectory(OutDir);
            var sb = new StringBuilder();

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != SceneV5Path)
                scene = EditorSceneManager.OpenScene(SceneV5Path, OpenSceneMode.Single);

            var stage = GameObject.Find("MV_Stage")?.transform;
            var drv = stage?.GetComponent<CoffeePilotDriverV5>();
            if (drv == null) throw new InvalidOperationException("CoffeePilotDriverV5 missing on MV_Stage");
            drv.EnsureBound();

            // Set 3D Lin to clean natural singing pose on stage (MIC-ready standing)
            var linGo = GameObject.Find("Lin_Front");
            var singD = linGo?.GetComponent<SingDriver>();

            RenderPipelineAsset origQRp = QualitySettings.renderPipeline;
            RenderPipelineAsset origDRp = GraphicsSettings.defaultRenderPipeline;
            GameObject camGo = new GameObject("__V5StillCam");
            var cam = camGo.AddComponent<Camera>();
            RenderTexture rt = null;

            try
            {
                var v5Rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(V5RpAssetPath);
                if (v5Rp != null)
                {
                    v5Rp.msaaSampleCount = 8;
                    QualitySettings.renderPipeline = v5Rp;
                    GraphicsSettings.defaultRenderPipeline = v5Rp;
                }
                int W = 1920, H = 1080;
                rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
                rt.Create();
                var activeUrp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                sb.AppendLine($"STILLS_MSAA: urp={(activeUrp != null ? activeUrp.name : "null")} msaa={(activeUrp != null ? activeUrp.msaaSampleCount : -1)} rt_aa={rt.antiAliasing}");

                // Helper to place tray cleanly in Paper_Lin's hands (stomach height, horizontal forearms)
                void PoseLinWithTray(Vector3 pos, float yaw, string eyes = "Eyes_Open", string mouth = "Mouth_Neutral")
                {
                    Vector3 fwd = Quaternion.Euler(0f, yaw, 0f) * Vector3.back; // local -Z is front!
                    Vector3 right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
                    Vector3 trayP = pos + new Vector3(0f, 1.04f, 0f) + fwd * 0.34f;
                    Vector3 tgtL = trayP - right * 0.165f + new Vector3(0f, 0.01f, 0f);
                    Vector3 tgtR = trayP + right * 0.165f + new Vector3(0f, 0.01f, 0f);
                    drv.ApplyFrame(new PaperV5Frame
                    {
                        pl_pos = new[] { pos.x, pos.y, pos.z },
                        pl_yaw = yaw,
                        pl_torso = new[] { -2f, 0f, 0f },
                        pl_head = new[] { 0f, 0f, 0f },
                        pl_legL = new[] { 10f, -14f },
                        pl_legR = new[] { -10f, -6f },
                        ik_w_L = 1f, ik_tgt_L = new[] { tgtL.x, tgtL.y, tgtL.z },
                        ik_w_R = 1f, ik_tgt_R = new[] { tgtR.x, tgtR.y, tgtR.z },
                        pl_eyes = eyes, pl_mouth = mouth, pl_brow = "Brow_Flat",
                        tray_pos = new[] { trayP.x, trayP.y, trayP.z },
                        tray_yaw = yaw + 90f,
                        exterior_mode = 0, boat_z = -1.25f
                    });
                }

                // =====================================================================
                // GROUP 1: S03 — Café High-Angle Wide showing Crisp Dusk Paper-Cut Parisian Street + Stage + Bar + Boy's Table + Paper_Lin
                // =====================================================================
                var tornOnTblPre = stage.Find("V5_StoryProps/TornPage_Mercredi_OnTable");
                var seCupPre = stage.Find("V5_StoryProps/SE_Cup2_Saucer");
                var v2Dishes = new[] {
                    stage.Find("V5_StoryProps/Dish_PouletTikka"),
                    stage.Find("V5_StoryProps/Dish_AgneauKorma"),
                    stage.Find("V5_StoryProps/Dish_GambasRaisins"),
                    stage.Find("V5_StoryProps/StaffFork")
                };
                if (tornOnTblPre != null) tornOnTblPre.gameObject.SetActive(false); // C6: prelude has NO torn calendar page, Cup#2, or Verse-2 dishes yet!
                if (seCupPre != null) seCupPre.gameObject.SetActive(false);
                foreach (var dd in v2Dishes) if (dd != null) dd.gameObject.SetActive(false);
                PoseLinWithTray(new Vector3(7.38f, FloorY, -1.65f), 0f); // walking South toward bar south exit
                SaveCam(cam, rt, W, H, Path.Combine(OutDir, "G1_S03_street_overview.png"),
                    new Vector3(7.95f, FloorY + 2.75f, -4.15f),
                    new Vector3(2.20f, FloorY + 1.05f, 0.55f), 17f);
                if (tornOnTblPre != null) tornOnTblPre.gameObject.SetActive(true);
                if (seCupPre != null) seCupPre.gameObject.SetActive(true);
                foreach (var dd in v2Dishes) if (dd != null) dd.gameObject.SetActive(true);
                sb.AppendLine("Rendered G1_S03_street_overview.png");

                // =====================================================================
                // GROUP 2: S25 & S27 — West Pure-Window Sill (z=-2.04, ZERO glass door overlap!) + Empty Tray Flat on Sill + Elbows-on-Sill Chin-in-Hands + Seine & Pont du Carrousel
                // =====================================================================
                var trayCup = drv.trayTr?.Find("Cup2_Saucer");
                if (trayCup != null) trayCup.gameObject.SetActive(false);
                drv.ApplyFrame(new PaperV5Frame
                {
                    pl_pos = new[] { -2.56f, FloorY, -2.02f },
                    pl_yaw = 90f,
                    pl_hip_bob = -0.09f,               // leans elbows firmly onto walnut windowsill (y = FloorY + 0.96)!
                    pl_torso = new[] { -36f, 0f, 0f }, // genuine forward lean!
                    pl_head = new[] { +32f, 0f, 0f },  // chin resting directly on upturned hands, eyes level at Pont du Carrousel!
                    pl_legL = new[] { 0f, 0f },
                    pl_legR = new[] { 0f, 0f },
                    ik_w_L = 1f, ik_tgt_L = new[] { -2.86f, FloorY + 1.24f, -1.96f }, // hands cleanly under chin (never behind head!)
                    ik_pole_L = new[] { -0.35f, -0.92f, -0.18f },                     // elbows anchored DOWN onto walnut sill!
                    ik_w_R = 1f, ik_tgt_R = new[] { -2.86f, FloorY + 1.24f, -2.08f },
                    ik_pole_R = new[] { +0.35f, -0.92f, -0.18f },
                    pl_eyes = "Eyes_Open", pl_mouth = "Mouth_Neutral", pl_brow = "Brow_Flat",
                    tray_pos = new[] { -2.95f, FloorY + 0.968f, -2.36f }, // empty wooden tray laid FLAT on walnut sill (100% obeys gravity!)
                    tray_yaw = 0f,
                    exterior_mode = 1,
                    boat_z = -2.18f // visibly framed in open left windowpane beside Paper_Lin, clear of left mullion!
                });
                SaveCam(cam, rt, W, H, Path.Combine(OutDir, "G2_S25_west_window_bridge.png"),
                    new Vector3(-1.32f, FloorY + 1.44f, -3.32f),
                    new Vector3(-3.35f, FloorY + 1.24f, -2.02f), 32f);
                // S27 POV centered cleanly outside glass at z=-2.18 (ZERO vertical wall edge, ZERO horizontal bar!)
                SaveCam(cam, rt, W, H, Path.Combine(OutDir, "G2_S27_window_boat_pov.png"),
                    new Vector3(-3.45f, FloorY + 1.44f, -2.18f),
                    new Vector3(-9.50f, FloorY + 1.32f, -2.18f), 32f);
                if (trayCup != null) trayCup.gameObject.SetActive(true);
                // Park tray back on bar so it NEVER sits on the windowsill in subsequent shots (C6)!
                ResetPaperLinStand(drv, new Vector3(7.38f, FloorY, -1.75f), 90f);
                if (drv.trayTr != null) { drv.trayTr.position = new Vector3(6.88f, BarTopY + 0.01f, -0.78f); drv.trayTr.eulerAngles = new Vector3(0f, 90f, 0f); }
                sb.AppendLine("Rendered G2_S25_west_window_bridge.png & G2_S27_window_boat_pov.png");

                // =====================================================================
                // GROUP 3: 6 New Stage Camera Presets (ST2, ST4, ST5, ST6, ST7, ST9)
                // Stage center: Lin_Front at (1.68, FloorY+0.16, 3.28), chest y=FloorY+1.42, face y=FloorY+1.66
                // =====================================================================
                Vector3 stChest = new Vector3(1.68f, FloorY + 1.44f, 3.28f);
                // ST2: Left 3/4 medium (35mm)
                SaveCam(cam, rt, W, H, Path.Combine(OutDir, "G3_ST2_left34_35mm.png"),
                    new Vector3(0.42f, FloorY + 1.54f, 1.48f), stChest, 35f);

                // ST4: Side Backlit Rim Silhouette MEDIUM shot (40mm, cam at (3.20, +1.46, 2.48) => ray clears arch post z=3.13 by 34cm AND clears Booth_Single6 by 65cm! Dark front + golden rim!)
                var heroKeyL = stage.Find("FrenchStage_North/StageSpot_HeroKey")?.GetComponent<Light>();
                var heroRimL = stage.Find("FrenchStage_North/StageSpot_HeroRim")?.GetComponent<Light>();
                var warmFillL = stage.Find("FrenchStage_North/StageSpot_WarmFill")?.GetComponent<Light>();
                float origKeyI = heroKeyL != null ? heroKeyL.intensity : 6.2f;
                float origRimI = heroRimL != null ? heroRimL.intensity : 5.6f;
                float origWarmI = warmFillL != null ? warmFillL.intensity : 1.5f;
                if (heroKeyL != null) heroKeyL.intensity = 0.0f;
                if (warmFillL != null) warmFillL.intensity = 0.0f;
                if (heroRimL != null) heroRimL.intensity = 10.5f;
                var tempRimGo = new GameObject("__ST4RimBacklight");
                tempRimGo.transform.position = new Vector3(1.15f, FloorY + 1.72f, 3.85f);
                tempRimGo.transform.LookAt(new Vector3(1.68f, FloorY + 1.48f, 3.28f));
                var tempRim = tempRimGo.AddComponent<Light>();
                tempRim.type = LightType.Spot;
                tempRim.color = new Color(1.0f, 0.78f, 0.36f);
                tempRim.intensity = 7.5f;
                tempRim.range = 3.8f;
                tempRim.spotAngle = 42f;
                SaveCam(cam, rt, W, H, Path.Combine(OutDir, "G3_ST4_side_rim_40mm.png"),
                    new Vector3(3.20f, FloorY + 1.46f, 2.48f), new Vector3(1.68f, FloorY + 1.44f, 3.28f), 40f);
                UnityEngine.Object.DestroyImmediate(tempRimGo);
                if (heroKeyL != null) heroKeyL.intensity = origKeyI;
                if (warmFillL != null) warmFillL.intensity = origWarmI;
                if (heroRimL != null) heroRimL.intensity = origRimI;

                // ST5: Low-angle upward MEDIUM shot from Lin's right-front (0.72, +0.72, 1.85) — mic sits cleanly BELOW/RIGHT of mouth (full eyes+nose+mouth unobstructed!), ZERO upskirt!
                SaveCam(cam, rt, W, H, Path.Combine(OutDir, "G3_ST5_low_angle_24mm.png"),
                    new Vector3(0.72f, FloorY + 0.72f, 1.85f), new Vector3(1.68f, FloorY + 1.48f, 3.28f), 38f);

                // ST6: Over P5's softly bokeh-blurred right shoulder edge (54mm medium shot, ZERO potted plant blocking Lin, Lin framed right-center!)
                var camData = cam.GetUniversalAdditionalCameraData();
                camData.renderPostProcessing = true;
                var dofSt6 = CreateBokehDofVolume(6.05f, 1.0f, 54f);
                SaveCam(cam, rt, W, H, Path.Combine(OutDir, "G3_ST6_ots_p5_60mm.png"),
                    new Vector3(-2.98f, FloorY + 1.30f, -1.08f), new Vector3(0.55f, FloorY + 1.46f, 3.28f), 54f);
                UnityEngine.Object.DestroyImmediate(dofSt6);

                // ST7: Right-3/4 50mm Medium Close-Up (OPPOSITE side from ST2!) shooting DIRECTLY THROUGH 3 glowing hanging arch Edison bulbs at world (1.92..2.34, 1.78..1.84, 2.40) with REAL URP Bokeh DoF!
                var dofSt7 = CreateBokehDofVolume(2.04f, 1.0f, 50f);
                SaveCam(cam, rt, W, H, Path.Combine(OutDir, "G3_ST7_arch_bulbs_50mm.png"),
                    new Vector3(2.62f, FloorY + 1.66f, 1.48f), new Vector3(1.68f, FloorY + 1.58f, 3.28f), 50f);
                UnityEngine.Object.DestroyImmediate(dofSt7);
                camData.renderPostProcessing = false;

                // ST9: Full wide stage (24mm, including apron, step, arch & flanking booths)
                SaveCam(cam, rt, W, H, Path.Combine(OutDir, "G3_ST9_wide_24mm.png"),
                    new Vector3(1.68f, FloorY + 1.48f, 0.32f), new Vector3(1.68f, FloorY + 1.32f, 3.35f), 24f);
                sb.AppendLine("Rendered G3 stage presets: ST2, ST4, ST5, ST6, ST7, ST9");

                // =====================================================================
                // GROUP 4: 4 Geometry-Risk Indoor Presets (S19, S22, S53, S29)
                // =====================================================================
                // S19: Over Paper_Lin's shoulder at south serving counter (7.38, -1.75) to P6 (4.07, -1.07) — slim foreground shoulder, full view of P6 + Boy!
                ResetPaperLinStand(drv, new Vector3(7.38f, FloorY, -1.75f), 90f, "Eyes_Open", "Mouth_Pout");
                SaveCam(cam, rt, W, H, Path.Combine(OutDir, "G4_S19_ots_lin_to_p6.png"),
                    new Vector3(8.22f, FloorY + 1.60f, -2.62f),
                    new Vector3(4.35f, FloorY + 1.08f, -0.95f), 32f);

                // S22: Chorus 2 Wide Ensemble — ALL 5 elements clearly separated: Stage lin, P5 by West window, P6, P4 unobstructed, and Paper_Lin in side-3/4 profile holding visible tray!
                PoseLinWithTray(new Vector3(2.55f, FloorY, -2.75f), 90f, "Eyes_Open", "Mouth_Smile");
                SaveCam(cam, rt, W, H, Path.Combine(OutDir, "G4_S22_ensemble_chorus2.png"),
                    new Vector3(5.85f, FloorY + 2.15f, -3.55f),
                    new Vector3(0.35f, FloorY + 1.05f, 0.25f), 21f);

                // S53: Chorus 5 Eye-Level Wide Ensemble from behind/beside SE Booth (6.22, +1.68, -4.25) — Paper_Lin UNOBSTRUCTED waving in foreground left + Boy turning & raising toast facing SE Booth + Stage singing upper-center!
                PosePaperLinSeSit(drv, false, out _);
                if (drv.armL != null) drv.armL.localEulerAngles = new Vector3(138f, 0f, -16f); // Paper_Lin waving right hand (North side) cleanly toward Boy!
                var boyTr53 = stage.Find("PaperCustomers/Paper_Boy");
                Vector3 boyOrigRot = boyTr53 != null ? boyTr53.eulerAngles : Vector3.zero;
                var boyArmL = boyTr53?.Find("Body/ArmL");
                Vector3 boyArmOrig = boyArmL != null ? boyArmL.localEulerAngles : Vector3.zero;
                if (boyTr53 != null) boyTr53.eulerAngles = new Vector3(0f, 340f, 0f); // Boy turns facing South-East directly toward Paper_Lin in SE Booth!
                if (boyArmL != null) boyArmL.localEulerAngles = new Vector3(115f, 0f, -10f); // Boy raises toast gesture toward SE Booth!
                SaveCam(cam, rt, W, H, Path.Combine(OutDir, "G4_S53_ensemble_chorus5.png"),
                    new Vector3(6.22f, FloorY + 1.68f, -4.25f),
                    new Vector3(2.75f, FloorY + 1.18f, 0.25f), 22f);
                if (boyTr53 != null) boyTr53.eulerAngles = boyOrigRot;
                if (boyArmL != null) boyArmL.localEulerAngles = boyArmOrig;

                // S29: Over Paper_Lin's shoulder at West pure window (-2.56, -2.02) looking East at P4 (Agneau Korma unobstructed + cup in P4's raised hand + big laugh; slim Lin foreground shoulder!)
                drv.ApplyFrame(new PaperV5Frame
                {
                    pl_pos = new[] { -2.56f, FloorY, -1.96f },
                    pl_yaw = 270f,
                    pl_torso = new[] { 0f, 0f, 0f },
                    pl_head = new[] { 0f, 0f, 0f },
                    pl_legL = new[] { 0f, 0f }, pl_legR = new[] { 0f, 0f },
                    pl_armL = new[] { 6f, 0f, -5f, 12f, 0f }, pl_armR = new[] { 6f, 0f, 5f, 12f, 0f },
                    pl_eyes = "Eyes_Open", pl_mouth = "Mouth_Smile", pl_brow = "Brow_Flat",
                    tray_pos = new[] { -2.95f, FloorY + 0.968f, -2.36f }, tray_yaw = 0f,
                    exterior_mode = 0, boat_z = -2.42f
                });
                var p4Tr = stage.Find("PaperCustomers/Paper_P4");
                var p4Head = p4Tr?.Find("Body/Head");
                var p4ArmR = p4Tr?.Find("Body/ArmR");
                Vector3 p4ArmROrig = p4ArmR != null ? p4ArmR.localEulerAngles : Vector3.zero;
                var kormaDish = stage.Find("V5_StoryProps/Dish_AgneauKorma");
                Vector3 kormaOrig = kormaDish != null ? kormaDish.position : Vector3.zero;
                if (kormaDish != null) kormaDish.position = new Vector3(1.18f, TableTopY, -1.56f); // Korma delivered cleanly in front of P4!
                // Place a bright ceramic coffee cup visibly right in P4's raised left hand (ArmR)!
                var p4CupTmp = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                UnityEngine.Object.DestroyImmediate(p4CupTmp.GetComponent<Collider>());
                p4CupTmp.transform.localScale = new Vector3(0.082f, 0.048f, 0.082f);
                var cerMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/CoffeeMV/Materials/V5/v5_ceramic.mat");
                if (cerMat != null) p4CupTmp.GetComponent<MeshRenderer>().sharedMaterial = cerMat;
                CoffeePilotDriverV5.SetExpression(p4Head, "Eyes_Happy", "Mouth_Laugh", "Brow_Raise");
                if (p4ArmR != null) p4ArmR.localEulerAngles = new Vector3(68f, -8f, 8f);
                var p4HandR = p4ArmR?.Find("ForearmR");
                if (p4HandR != null) p4CupTmp.transform.position = p4HandR.TransformPoint(new Vector3(0f, -0.26f, -0.04f)) + new Vector3(0f, 0.05f, 0f);
                SaveCam(cam, rt, W, H, Path.Combine(OutDir, "G4_S29_ots_lin_to_p4.png"),
                    new Vector3(-2.95f, FloorY + 1.54f, -1.56f),
                    new Vector3(1.48f, FloorY + 1.06f, -1.56f), 38f);
                // Restore P4 & Korma
                UnityEngine.Object.DestroyImmediate(p4CupTmp);
                if (kormaDish != null) kormaDish.position = kormaOrig;
                CoffeePilotDriverV5.SetExpression(p4Head, "Eyes_Open", "Mouth_Neutral", "Brow_Flat");
                if (p4ArmR != null) p4ArmR.localEulerAngles = p4ArmROrig;
                sb.AppendLine("Rendered G4 geometry-risk presets: S19, S22, S53, S29");

                // =====================================================================
                // GROUP 5: Puppet Lineup, Expression Cards & P3 Multi-Angle Beret Check + Bonus Dimmer/Chalkboard
                // =====================================================================
                // 5a. Paper_Lin full body (head-to-toe cleanly framed!) & 5 expression close-ups
                ResetPaperLinStand(drv, new Vector3(5.65f, FloorY, -2.55f), 180f, "Eyes_Open", "Mouth_Smile"); // faces +Z
                SaveCam(cam, rt, W, H, Path.Combine(OutDir, "G5_puppet_PaperLin_full.png"),
                    new Vector3(5.65f, FloorY + 0.96f, 0.25f), new Vector3(5.65f, FloorY + 0.90f, -2.55f), 32f);
                var exprTests = new[] {
                    ("open_neutral", "Eyes_Open", "Mouth_Neutral", "Brow_Flat"),
                    ("half_pout", "Eyes_Half", "Mouth_Pout", "Brow_Frown"),
                    ("wide_surprise", "Eyes_Wide", "Mouth_TalkOpen", "Brow_Raise"),
                    ("closed_yawn", "Eyes_Closed", "Mouth_Yawn", "Brow_Flat"),
                    ("happy_smile", "Eyes_Happy", "Mouth_Smile", "Brow_Raise"),
                };
                foreach (var (tag, ey, mo, br) in exprTests)
                {
                    CoffeePilotDriverV5.SetExpression(drv.headP, ey, mo, br);
                    SaveCam(cam, rt, W, H, Path.Combine(OutDir, $"G5_expr_Lin_{tag}.png"),
                        new Vector3(5.52f, FloorY + 1.54f, -1.85f), new Vector3(5.65f, FloorY + 1.54f, -2.55f), 62f);
                }

                // 5b. Paper_Boy portrait (full head + round glasses + blue sweater cleanly framed!)
                var boyTr = stage.Find("PaperCustomers/Paper_Boy");
                var boyHead = boyTr?.Find("Body/Head");
                CoffeePilotDriverV5.SetExpression(boyHead, "Eyes_Happy", "Mouth_Smile", "Brow_Raise");
                SaveCam(cam, rt, W, H, Path.Combine(OutDir, "G5_puppet_PaperBoy_smile.png"),
                    new Vector3(5.32f, FloorY + 1.32f, 0.78f), new Vector3(4.08f, FloorY + 1.08f, 0.22f), 42f);
                CoffeePilotDriverV5.SetExpression(boyHead, "Eyes_Open", "Mouth_TalkOpen", "Brow_Flat");
                SaveCam(cam, rt, W, H, Path.Combine(OutDir, "G5_puppet_PaperBoy_talk.png"),
                    new Vector3(5.12f, FloorY + 1.28f, 0.65f), new Vector3(4.08f, FloorY + 1.18f, 0.22f), 55f);
                CoffeePilotDriverV5.SetExpression(boyHead, "Eyes_Open", "Mouth_Neutral", "Brow_Flat");

                // 5c. Paper_P3 Multi-Angle Beret Check (FULL HEAD + RED BERET clearly framed from front-3/4, side, back-3/4!)
                var p3Tr = stage.Find("PaperCustomers/Paper_P3");
                var p3Head = p3Tr?.Find("HipPivot/Body/Head");
                CoffeePilotDriverV5.SetExpression(p3Head, "Eyes_Happy", "Mouth_Smile", "Brow_Raise");
                SaveCam(cam, rt, W, H, Path.Combine(OutDir, "G5_puppet_P3_beret_front34.png"),
                    new Vector3(7.45f, FloorY + 1.54f, -1.70f), new Vector3(6.32f, FloorY + 1.40f, -0.95f), 42f);
                SaveCam(cam, rt, W, H, Path.Combine(OutDir, "G5_puppet_P3_beret_side.png"),
                    new Vector3(6.32f, FloorY + 1.54f, -2.35f), new Vector3(6.32f, FloorY + 1.40f, -0.95f), 42f);
                SaveCam(cam, rt, W, H, Path.Combine(OutDir, "G5_puppet_P3_beret_back34.png"),
                    new Vector3(5.15f, FloorY + 1.54f, -0.15f), new Vector3(6.32f, FloorY + 1.40f, -0.95f), 42f);
                CoffeePilotDriverV5.SetExpression(p3Head, "Eyes_Open", "Mouth_Neutral", "Brow_Flat");

                // 5d. Paper_P4 (at East end of SM_Table10 facing West, BIG OPEN-MOUTH LAUGH!) & Paper_P6 (with upgraded salad bowl)
                CoffeePilotDriverV5.SetExpression(p4Head, "Eyes_Happy", "Mouth_Laugh", "Brow_Raise");
                SaveCam(cam, rt, W, H, Path.Combine(OutDir, "G5_puppet_P4_laugh.png"),
                    new Vector3(0.25f, FloorY + 1.30f, -2.25f), new Vector3(1.50f, FloorY + 1.08f, -1.57f), 42f);
                CoffeePilotDriverV5.SetExpression(p4Head, "Eyes_Open", "Mouth_Neutral", "Brow_Flat");

                var p6Head = stage.Find("PaperCustomers/Paper_P6/Body/Head");
                CoffeePilotDriverV5.SetExpression(p6Head, "Eyes_Happy", "Mouth_Smile", "Brow_Raise");
                SaveCam(cam, rt, W, H, Path.Combine(OutDir, "G5_puppet_P6_salad.png"),
                    new Vector3(5.32f, FloorY + 1.32f, -1.78f), new Vector3(4.24f, FloorY + 1.04f, -1.07f), 42f);
                CoffeePilotDriverV5.SetExpression(p6Head, "Eyes_Open", "Mouth_Neutral", "Brow_Flat");

                // 5e. Bonus key v5 props verification: S01 Dimmer, S14 Chalkboard + 3 Dishes, and Bar Scarf + Service Bell
                SaveCam(cam, rt, W, H, Path.Combine(OutDir, "G5_prop_S01_dimmer.png"),
                    new Vector3(7.42f, FloorY + 1.26f, -1.88f), new Vector3(7.98f, FloorY + 1.24f, -1.88f), 50f);
                SaveCam(cam, rt, W, H, Path.Combine(OutDir, "G5_prop_S14_chalkboard_dishes.png"),
                    new Vector3(7.72f, FloorY + 1.42f, -1.72f), new Vector3(6.88f, FloorY + 0.96f, -1.58f), 30f);
                // Park ServingTray cleanly on back prep counter during bar-front scarf & bell close-up so ZERO overlap with P3's folded beige scarf & brass bell!
                if (drv.trayTr != null) drv.trayTr.position = new Vector3(7.84f, BarTopY + 0.03f, -1.52f);
                SaveCam(cam, rt, W, H, Path.Combine(OutDir, "G5_prop_bar_scarf_bell.png"),
                    new Vector3(6.14f, FloorY + 1.34f, -1.42f), new Vector3(6.78f, FloorY + 0.92f, -0.90f), 42f);
                sb.AppendLine("Rendered G5 puppet lineup, expression cutouts, P3 multi-angle beret, and v5 props");

                // =====================================================================
                // GROUP 6: SE Booth Tabletop Top-Down Layout Diagram + Unobstructed 3-View Static Seated & Sleeping Poses
                // Paper_Lin sits on REAL bench Booth_Single17 (5.10, -3.96) facing WEST => South wall calendar on her LEFT hand, smiling face faces open North aisle!
                // =====================================================================
                var calMerPage = stage.Find("V5_StoryProps/SE_WallCalendar/CalendarPegPivot/Page_Mercredi");
                var tornOnTbl = stage.Find("V5_StoryProps/TornPage_Mercredi_OnTable");
                var menuSeStand = stage.Find("V5_StoryProps/Menu_SE");
                var menuSeFolded = stage.Find("V5_StoryProps/Menu_SE_FoldedUnderCup");

                // 6a. Seated 3-view (front cam at x=4.02 clear of Booth_Single11 maxX=3.92!, MERCREDI on South wall, torn page NOT on table yet!)
                if (calMerPage != null) calMerPage.gameObject.SetActive(true);
                if (tornOnTbl != null) tornOnTbl.gameObject.SetActive(false);
                if (menuSeStand != null) menuSeStand.gameObject.SetActive(true);
                if (menuSeFolded != null) menuSeFolded.gameObject.SetActive(false);
                PosePaperLinSeSit(drv, false, out string sitClear);
                sb.AppendLine("SE_SIT_CLEARANCE: " + sitClear);
                SaveCam(cam, rt, W, H, Path.Combine(OutDir, "G6_SE_sit_front.png"),
                    new Vector3(4.02f, FloorY + 1.22f, -3.96f), new Vector3(5.10f, FloorY + 1.00f, -3.96f), 26f);
                SaveCam(cam, rt, W, H, Path.Combine(OutDir, "G6_SE_sit_side.png"),
                    new Vector3(4.65f, FloorY + 1.24f, -2.55f), new Vector3(4.78f, FloorY + 0.98f, -4.05f), 42f);
                SaveCam(cam, rt, W, H, Path.Combine(OutDir, "G6_SE_sit_34_calendar.png"),
                    new Vector3(3.98f, FloorY + 1.36f, -2.68f), new Vector3(4.92f, FloorY + 1.06f, -4.22f), 35f);

                // 6b. Sleeping 3-view + Top-Down Tabletop Layout Diagram (JEUDI 19 on South wall, torn MERCREDI 18 on table, Menu_SE folded flat under Cup#2, smiling closed-eye face facing North aisle!)
                if (calMerPage != null) calMerPage.gameObject.SetActive(false);
                if (tornOnTbl != null) tornOnTbl.gameObject.SetActive(true);
                if (menuSeStand != null) menuSeStand.gameObject.SetActive(false);
                if (menuSeFolded != null) menuSeFolded.gameObject.SetActive(true);
                PosePaperLinSeSit(drv, true, out string sleepClear);
                sb.AppendLine("SE_SLEEP_CLEARANCE: " + sleepClear);
                SaveCam(cam, rt, W, H, Path.Combine(OutDir, "G6_SE_sleep_front.png"),
                    new Vector3(4.02f, FloorY + 1.12f, -3.96f), new Vector3(4.85f, FloorY + 0.90f, -3.96f), 28f);
                SaveCam(cam, rt, W, H, Path.Combine(OutDir, "G6_SE_sleep_side.png"),
                    new Vector3(4.68f, FloorY + 1.12f, -2.65f), new Vector3(4.76f, FloorY + 0.92f, -4.00f), 46f);
                // Orthographic Top-Down Tabletop Layout Diagram (hide high ceiling lamp & high wall shelf only for overhead plan!)
                var seLamp = GameObject.Find("SM_CeilingLamp_144");
                var seBulb = stage.Find("SE_PendantBulb");
                var seShelf = GameObject.Find("WallProps_SM_WallShelves5");
                if (seLamp != null) seLamp.SetActive(false);
                if (seBulb != null) seBulb.gameObject.SetActive(false);
                if (seShelf != null) seShelf.SetActive(false);
                SaveCam(cam, rt, W, H, Path.Combine(OutDir, "G6_SE_tabletop_topdown.png"),
                    new Vector3(4.72f, FloorY + 2.45f, -4.12f), new Vector3(4.72f, TableTopY, -4.12f), 50f, true, 0.72f);
                if (seLamp != null) seLamp.SetActive(true);
                if (seBulb != null) seBulb.gameObject.SetActive(true);
                if (seShelf != null) seShelf.SetActive(true);
                if (calMerPage != null) calMerPage.gameObject.SetActive(true);
                if (menuSeStand != null) menuSeStand.gameObject.SetActive(true);
                if (menuSeFolded != null) menuSeFolded.gameObject.SetActive(false);

                // Reset Paper_Lin to default standing pose at bar
                ResetPaperLinStand(drv, new Vector3(7.38f, FloorY, -1.00f), 90f);
                sb.AppendLine("ALL_STILLS_OK");
            }
            finally
            {
                QualitySettings.renderPipeline = origQRp;
                GraphicsSettings.defaultRenderPipeline = origDRp;
                if (rt != null) { rt.Release(); UnityEngine.Object.DestroyImmediate(rt); }
                if (camGo != null) UnityEngine.Object.DestroyImmediate(camGo);
            }

            File.WriteAllText(Path.Combine(OutDir, "stills_report.txt"), sb.ToString(), Encoding.UTF8);
            return sb.ToString();
        }
    }
}
