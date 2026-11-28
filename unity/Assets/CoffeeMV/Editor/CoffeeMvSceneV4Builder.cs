using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CoffeeMV.Editor
{
    /// <summary>
    /// Pilot v4.2 Scene Builder (Plan 2 + Dedicated Parisian Chanson Mini-Stage):
    /// 1) Clones CoffeeShop_MV_v3.unity -> Assets/CoffeeMV/Scenes/CoffeeShop_MV_v4.unity (leaves v1/v2/v3 & read-only assets untouched).
    /// 2) Reclaims the empty North-Center alcove (Booth_Single4/7 + Table4 + SM_CeilingLamp_145; zero customers affected) and builds
    ///    a dedicated elevated (+16cm) French chanson petit-scène: curved-apron walnut deck + brass lip + step, pleated burgundy velvet
    ///    curtains with gold tie-backs & valance, French boiserie wainscoting + oval plaque, wrought-iron arch with 11 glowing warm
    ///    Edison bulbs, circular Persian rug, brass gooseneck floor lamp, wooden music stand, bistro candle table, and warm footlights.
    /// 3) Places 3D Lin_Front + reusable MicStand.prefab ON TOP of the raised stage at (1.68, floorY+0.16, 3.28), yaw=158 deg,
    ///    configured with SingDriver + real-mesh collision profile + arm radii + CoffeePlayRecorderV4 for native Play Mode rendering.
    /// 4) Builds 1:1 (~1.71m) articulated origami Paper_Lin with realistic arm proportions (0.250+0.245m) ready for 2-bone IK + 0-gap contact.
    /// </summary>
    public static class CoffeeMvSceneV4Builder
    {
        public const string SourceScenePath = "Assets/CoffeeMV/Scenes/CoffeeShop_MV_v3.unity";
        public const string TargetScenePath = "Assets/CoffeeMV/Scenes/CoffeeShop_MV_v4.unity";
        public const string MicPrefabPath = "Assets/MV/Props/MicStand.prefab";

        public const float FloorY = -6.8168f;
        public const float StageElev = 0.16f;
        public static readonly Vector3 StagePos = new Vector3(1.68f, FloorY + StageElev, 3.28f);
        public const float StageYaw = 158f;

        [MenuItem("CoffeeMV/Phase4 Build Scene V4.2 (French Stage + 1:1 Paper_Lin IK)")]
        public static void BuildMenu() => Debug.Log(BuildV4Scene());

        public static string BuildV4Scene()
        {
            var sb = new StringBuilder();
            CoffeeUrpMeshKit.ClearCaches();

            if (File.Exists(Path.Combine(Directory.GetCurrentDirectory(), TargetScenePath)))
                AssetDatabase.DeleteAsset(TargetScenePath);
            if (!AssetDatabase.CopyAsset(SourceScenePath, TargetScenePath))
                throw new InvalidOperationException($"Failed to copy {SourceScenePath} -> {TargetScenePath}");
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
            if (scene.path != TargetScenePath)
                throw new InvalidOperationException($"Safety abort: active scene is '{scene.path}'");

            var bundle = new CoffeeUrpMeshKit.MeshBundle("Phase4V4StageMeshes");
            var stageRoot = GameObject.Find("MV_Stage")?.transform;
            if (stageRoot == null) throw new InvalidOperationException("MV_Stage not found in CoffeeShop_MV_v4.unity");

            // 1. Clear the empty North-Center booth bay & dim surrounding cafe hall lights (~30%) so hero mini-stage pops!
            ClearNorthStageAlcove(sb);
            DimCafeHallLightsForHeroStage(sb);

            // 2. Build dedicated Parisian chanson mini-stage (walnut deck, velvet curtains, Edison arch, 3-layer hero spotlighting)
            BuildFrenchChansonStage(stageRoot, bundle, FloorY, sb);

            // 3. Place 3D Lin_Front + MicStand.prefab ON TOP of raised stage (+16cm) with SingDriver + collision profile
            SetupLinAtFrenchStage(stageRoot, FloorY + StageElev, sb);

            // 4. Build 1:1 articulated origami Paper_Lin (~1.71m, hinged sitting skirt flaps + full-length arms for 0-gap 2-bone IK!)
            BuildPaperLin(stageRoot, bundle, FloorY, sb);

            // 4b. Bind East Bar double cakes + build Origami Red/Grey Menu Card + verify SE Choice Cards for full film
            BuildFullFilmPropsV4(stageRoot, bundle, FloorY, sb);

            // 5. Attach CoffeePilotDriverV4 + CoffeePlayRecorderV4 on MV_Stage
            var oldV4 = stageRoot.GetComponent<CoffeeMV.CoffeePilotDriverV4>();
            if (oldV4 != null) UnityEngine.Object.DestroyImmediate(oldV4);
            stageRoot.gameObject.AddComponent<CoffeeMV.CoffeePilotDriverV4>();

            var oldRec = stageRoot.GetComponent<CoffeeMV.CoffeePlayRecorderV4>();
            if (oldRec != null) UnityEngine.Object.DestroyImmediate(oldRec);
            stageRoot.gameObject.AddComponent<CoffeeMV.CoffeePlayRecorderV4>();

            bundle.SaveAll();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, TargetScenePath))
                throw new InvalidOperationException("Failed to save " + TargetScenePath);

            // 6. Export rig_sheet_v4.json for Python keyanim dope sheet
            Directory.CreateDirectory("Capture");
            sb.AppendLine(MvSetup.RigSheet());
            string outDir = System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath, "..", "..", "work/pilot_v4"));
            Directory.CreateDirectory(outDir);
            File.Copy("Capture/rig_sheet.json", Path.Combine(outDir, "rig_sheet_v4.json"), true);
            string fullDir = System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath, "..", "..", "work/full_v4"));
            Directory.CreateDirectory(fullDir);
            File.Copy("Capture/rig_sheet.json", Path.Combine(fullDir, "rig_sheet_v4.json"), true);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, TargetScenePath);
            sb.AppendLine("SCENE_V4_BUILD_OK: " + TargetScenePath);
            return sb.ToString();
        }

        static void ClearNorthStageAlcove(StringBuilder sb)
        {
            // Explicit empty bay furniture + overlapping shelf & low pendant
            string[] exactNames = {
                "BoothsChairsTables_SM_Booth_Single4",
                "BoothsChairsTables_SM_Booth_Single7",
                "SeatsAndTables_SM_Table4",
                "SM_CeilingLamp_145",
                "WallProps_SM_WallShelves3_2",
                "Props_SM_NapkinDispenser3",
                "Props_SM_Shaker_Pepper3",
                "Props_SM_Shaker_Salt3",
                "Props_SM_TableNumber_4",
                "Point Light (3)",
            };
            int disabled = 0;
            foreach (var nm in exactNames)
            {
                var go = GameObject.Find(nm);
                if (go != null) { go.SetActive(false); disabled++; }
            }
            // Also disable any wine bottles / small tabletop clutter sitting inside or right beside the reclaimed alcove
            foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.gameObject.activeInHierarchy) continue;
                var b = r.bounds;
                bool inAlcove = (b.center.x >= 0.78f && b.center.x <= 2.62f && b.center.z >= 3.08f && b.center.z <= 4.38f);
                bool floatingWallBottle = (b.center.x >= 2.45f && b.center.x <= 3.30f && b.center.z >= 3.55f && b.center.z <= 4.45f && b.center.y > FloorY + 1.25f);
                if (!inAlcove && !floatingWallBottle) continue;
                // Climb to direct child of scene root
                Transform tr = r.transform;
                while (tr.parent != null && tr.parent.parent != null) tr = tr.parent;
                string nm = tr.name;
                if (nm.Contains("Wall_3x4") || nm.Contains("Ceiling") || nm.Contains("Floor") || nm.Contains("Cube") || nm == "MV_Stage" || nm == "Lin_Front")
                    continue;
                if (nm.Contains("Winebottle") || nm.Contains("Shaker") || nm.Contains("Napkin") || nm.Contains("TableNumber") || nm.Contains("SM_Table4") || nm.Contains("Booth_Single4") || nm.Contains("Booth_Single7"))
                {
                    tr.gameObject.SetActive(false);
                    disabled++;
                }
            }
            sb.AppendLine($"Cleared North alcove for French stage ({disabled} empty bay objects deactivated; P1/P2 untouched)");
        }

        static void DimCafeHallLightsForHeroStage(StringBuilder sb)
        {
            int dimmed = 0;
            foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (!l.gameObject.activeInHierarchy) continue;
                // Keep EastBar practical lighting readable (~88%) for Paper_Lin, dim hall/wash lights ~32% so the French hero stage pops!
                bool isEastBar = l.transform.position.x > 5.0f && l.transform.position.z < 1.2f;
                if (l.type == LightType.Directional)
                {
                    l.intensity *= 0.62f;
                    dimmed++;
                }
                else if (isEastBar)
                {
                    l.intensity *= 0.88f;
                    dimmed++;
                }
                else
                {
                    l.intensity *= 0.66f;
                    dimmed++;
                }
            }
            RenderSettings.ambientIntensity = 0.68f;
            sb.AppendLine($"Dimmed {dimmed} legacy cafe hall lights (~32% darker hall, EastBar kept warm) so hero mini-stage spotlighting stands out");
        }

        static Material BuildAdditiveSoftMat(string matAssetName, Texture2D tex, Color tint)
        {
            string matPath = $"Assets/CoffeeMV/Materials/FrenchStage/{matAssetName}.mat";
            CoffeeUrpMeshKit.EnsureDir("Assets/CoffeeMV/Materials/FrenchStage");
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            var m = new Material(sh);
            m.SetFloat("_Surface", 1f);     // Transparent
            m.SetFloat("_Blend", 2f);       // Additive
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);        // Double-sided (RenderFace.Both)
            m.SetColor("_BaseColor", tint);
            m.SetTexture("_BaseMap", tex);
            m.renderQueue = 3100;
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            var old = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (old != null)
            {
                old.shader = m.shader;
                old.CopyPropertiesFromMaterial(m);
                old.shaderKeywords = m.shaderKeywords;
                old.renderQueue = m.renderQueue;
                EditorUtility.SetDirty(old);
                UnityEngine.Object.DestroyImmediate(m);
                return old;
            }
            AssetDatabase.CreateAsset(m, matPath);
            return m;
        }

        static Texture2D SaveProceduralBeamTex(string assetPath, bool radialPool)
        {
            CoffeeUrpMeshKit.EnsureDir(Path.GetDirectoryName(assetPath).Replace('\\', '/'));
            int W = 128, H = 128;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            var cols = new Color[W * H];
            for (int y = 0; y < H; y++)
            {
                float v = y / (float)(H - 1); // 0=bottom, 1=top
                for (int x = 0; x < W; x++)
                {
                    float u = x / (float)(W - 1);
                    float a;
                    if (radialPool)
                    {
                        float dx = (u - 0.5f) * 2f;
                        float dy = (v - 0.5f) * 2f;
                        float r = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                        a = Mathf.Pow(1f - r, 2.2f);
                    }
                    else
                    {
                        // Smooth Tyndall beam: gentle peak just below lamp hood, silky exponential fade down to stage floor
                        float topFade = Mathf.SmoothStep(1.0f, 0.88f, v);
                        float botFade = Mathf.Pow(Mathf.Clamp01(v), 1.35f);
                        // Soft subtle horizontal shimmer
                        float ripple = 0.90f + 0.10f * Mathf.Sin(u * Mathf.PI * 6f);
                        a = topFade * botFade * ripple;
                    }
                    cols[y * W + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
                }
            }
            tex.SetPixels(cols);
            tex.Apply();
            string full = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            File.WriteAllBytes(full, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti != null)
            {
                ti.alphaIsTransparency = true;
                ti.wrapMode = radialPool ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        static Mesh BuildOpenFrustumMesh(string name, float rTop, float rBot, float height, int segs = 32)
        {
            var m = new Mesh { name = name };
            var verts = new Vector3[(segs + 1) * 2];
            var uvs = new Vector2[(segs + 1) * 2];
            var tris = new int[segs * 6];
            for (int i = 0; i <= segs; i++)
            {
                float u = i / (float)segs;
                float ang = u * Mathf.PI * 2f;
                float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
                verts[i * 2] = new Vector3(ca * rBot, 0f, sa * rBot);
                uvs[i * 2] = new Vector2(u, 0f);
                verts[i * 2 + 1] = new Vector3(ca * rTop, height, sa * rTop);
                uvs[i * 2 + 1] = new Vector2(u, 1f);
                if (i < segs)
                {
                    int b = i * 2;
                    int ti = i * 6;
                    tris[ti] = b; tris[ti + 1] = b + 1; tris[ti + 2] = b + 3;
                    tris[ti + 3] = b; tris[ti + 4] = b + 3; tris[ti + 5] = b + 2;
                }
            }
            m.vertices = verts;
            m.uv = uvs;
            m.triangles = tris;
            m.RecalculateNormals();
            return m;
        }

        static void BuildFrenchChansonStage(Transform stageRoot, CoffeeUrpMeshKit.MeshBundle bundle, float floorY, StringBuilder sb)
        {
            var old = stageRoot.Find("AcousticStage_NW");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            var oldFr = stageRoot.Find("FrenchStage_North");
            if (oldFr != null) UnityEngine.Object.DestroyImmediate(oldFr.gameObject);

            // Architectural root aligned with North wall at (1.68, floorY, 3.35)
            var root = new GameObject("FrenchStage_North").transform;
            root.SetParent(stageRoot, false);
            root.position = new Vector3(1.68f, floorY, 3.35f);
            root.eulerAngles = Vector3.zero;

            // Materials: Parisian walnut, antiqued brass, deep claret velvet, cream boiserie, wrought iron, glowing Edison bulbs
            var walnut = CoffeeUrpMeshKit.SolidMat("FrenchStage", "fs_walnut", new Color(0.22f, 0.12f, 0.08f), 0.08f, 0.42f);
            var walnutDark = CoffeeUrpMeshKit.SolidMat("FrenchStage", "fs_walnutDark", new Color(0.14f, 0.08f, 0.05f), 0.08f, 0.35f);
            var brass = CoffeeUrpMeshKit.SolidMat("FrenchStage", "fs_brass", new Color(0.78f, 0.60f, 0.26f), 0.82f, 0.62f);
            var iron = CoffeeUrpMeshKit.SolidMat("FrenchStage", "fs_iron", new Color(0.11f, 0.10f, 0.11f), 0.65f, 0.40f);
            var velvet = CoffeeUrpMeshKit.CardM("fs_velvet", new Color(0.36f, 0.08f, 0.11f), 0.06f, 1);
            var velvetDark = CoffeeUrpMeshKit.CardM("fs_velvetDark", new Color(0.24f, 0.05f, 0.07f), 0.05f, 1);
            var boiserie = CoffeeUrpMeshKit.CardM("fs_boiserie", new Color(0.46f, 0.37f, 0.28f), 0.06f, 0);
            var boiserieTrim = CoffeeUrpMeshKit.CardM("fs_boiserieTrim", new Color(0.56f, 0.46f, 0.35f), 0.08f, 0);
            var rugOuter = CoffeeUrpMeshKit.CardM("fs_rug_burgundy", new Color(0.44f, 0.13f, 0.15f), 0.07f, 1);
            var rugCream = CoffeeUrpMeshKit.CardM("fs_rug_cream", new Color(0.76f, 0.68f, 0.55f), 0.07f, 0);
            var rugCenter = CoffeeUrpMeshKit.CardM("fs_rug_warm", new Color(0.54f, 0.20f, 0.18f), 0.07f, 1);
            var bulbMat = CoffeeUrpMeshKit.SolidMat("FrenchStage", "fs_edison_bulb", new Color(1.0f, 0.90f, 0.65f), 0.0f, 0.20f);
            bulbMat.EnableKeyword("_EMISSION");
            bulbMat.SetColor("_EmissionColor", new Color(1.0f, 0.78f, 0.38f) * 1.9f);
            var shadeMat = CoffeeUrpMeshKit.SolidMat("FrenchStage", "fs_lamp_shade", new Color(0.92f, 0.82f, 0.64f), 0.0f, 0.16f);
            shadeMat.EnableKeyword("_EMISSION");
            shadeMat.SetColor("_EmissionColor", new Color(1.0f, 0.78f, 0.44f) * 1.05f);
            var plaqueMat = CoffeeUrpMeshKit.CardM("fs_plaque", new Color(0.64f, 0.55f, 0.42f), 0.08f, 0);

            // ---- 1. Elevated Curved-Apron Dark Walnut Stage Deck (h=0.16m, local Z=+0.99 back wall to -0.92 front apron!)
            CoffeeUrpMeshKit.ChamferBox(bundle, "deck_rear", root, new Vector3(0f, 0.08f, 0.34f), new Vector3(1.94f, 0.16f, 1.32f), walnut, default, 0.006f);
            // Curved semi-elliptical front stage apron (extends cleanly to local Z=-0.88 -> world Z=+2.47)
            var apron = CoffeeUrpMeshKit.Cyl(bundle, "deck_apron", root, new Vector3(0f, 0.08f, -0.32f), 0.97f, 0.16f, walnut, default, 36);
            apron.transform.localScale = new Vector3(1.0f, 1.0f, 0.56f);
            // Antiqued brass curved stage nose molding
            var brassLip = CoffeeUrpMeshKit.Cyl(bundle, "deck_brass_lip", root, new Vector3(0f, 0.150f, -0.32f), 0.985f, 0.022f, brass, default, 36);
            brassLip.transform.localScale = new Vector3(1.0f, 1.0f, 0.565f);
            // Lower curved walnut entrance step (h=0.08m)
            var step = CoffeeUrpMeshKit.Cyl(bundle, "deck_step", root, new Vector3(0f, 0.04f, -0.32f), 1.06f, 0.08f, walnutDark, default, 36);
            step.transform.localScale = new Vector3(1.0f, 1.0f, 0.66f);

            // 3 tiny brass cabaret footlight hoods along front apron curve
            foreach (float angDeg in new[] { -38f, 0f, 38f })
            {
                float rad = angDeg * Mathf.Deg2Rad;
                Vector3 fp = new Vector3(Mathf.Sin(rad) * 0.88f, StageElev + 0.026f, -0.32f - Mathf.Cos(rad) * 0.50f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "footlight_hood", root, fp, new Vector3(0.095f, 0.048f, 0.062f), brass, new Vector3(12f, -angDeg, 0f), 0.004f);
                CoffeeUrpMeshKit.Cyl(bundle, "footlight_glow", root, fp + new Vector3(0f, 0.004f, 0.026f), 0.018f, 0.014f, bulbMat, new Vector3(90f, -angDeg, 0f), 10);
            }

            // ---- 2. Parisian Boiserie Back Panel + Ornate Oval Plaque (flush to North wall local Z=+0.95)
            float wallZ = 0.95f;
            CoffeeUrpMeshKit.ChamferBox(bundle, "boiserie_back", root, new Vector3(0f, 1.48f, wallZ), new Vector3(1.94f, 2.66f, 0.04f), walnutDark, default, 0.004f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "boiserie_inner", root, new Vector3(0f, 1.50f, wallZ - 0.025f), new Vector3(1.42f, 2.38f, 0.02f), boiserie, default, 0.003f);
            // French rectangular boiserie trim moldings (upper & lower panels)
            CoffeeUrpMeshKit.ChamferBox(bundle, "mold_dado", root, new Vector3(0f, 0.98f, wallZ - 0.040f), new Vector3(1.88f, 0.055f, 0.032f), walnut, default, 0.004f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "mold_frame_hi", root, new Vector3(0f, 1.78f, wallZ - 0.038f), new Vector3(1.06f, 1.24f, 0.014f), boiserieTrim, default, 0.003f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "mold_frame_in", root, new Vector3(0f, 1.78f, wallZ - 0.046f), new Vector3(0.96f, 1.14f, 0.010f), boiserie, default, 0.002f);
            // Ornate brass-rimmed Parisian oval medallion above singer's head (local y=2.22m)
            var medRim = CoffeeUrpMeshKit.Cyl(bundle, "plaque_rim", root, new Vector3(0f, 2.22f, wallZ - 0.052f), 0.24f, 0.018f, brass, new Vector3(90f, 0f, 0f), 28);
            medRim.transform.localScale = new Vector3(1.45f, 1.0f, 0.78f);
            var medFace = CoffeeUrpMeshKit.Cyl(bundle, "plaque_face", root, new Vector3(0f, 2.22f, wallZ - 0.058f), 0.21f, 0.012f, plaqueMat, new Vector3(90f, 0f, 0f), 28);
            medFace.transform.localScale = new Vector3(1.45f, 1.0f, 0.78f);
            // Small golden musical lyre / emblem bars inside medallion
            CoffeeUrpMeshKit.ChamferBox(bundle, "plaque_bar1", root, new Vector3(0f, 2.23f, wallZ - 0.066f), new Vector3(0.32f, 0.014f, 0.006f), brass, default, 0f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "plaque_bar2", root, new Vector3(0f, 2.19f, wallZ - 0.066f), new Vector3(0.20f, 0.010f, 0.006f), walnutDark, default, 0f);

            // ---- 3. Deep Burgundy Velvet Pleated Stage Curtains (Left & Right swagged drapes + Top scalloped valance!)
            foreach (float side in new[] { -1f, 1f })
            {
                for (int k = 0; k < 6; k++)
                {
                    float xOff = side * (0.56f + k * 0.072f);
                    float zOff = wallZ - 0.11f - (k % 2) * 0.032f;
                    Material vm = (k % 2 == 0) ? velvet : velvetDark;
                    // Upper gathered fold
                    CoffeeUrpMeshKit.Cyl(bundle, $"curtain_hi_{k}", root, new Vector3(xOff, 1.92f, zOff), 0.048f, 1.48f, vm, new Vector3(0f, 0f, side * (2.5f - k * 0.4f)), 10);
                    // Lower draped fold fanning softly outward below tie-back
                    CoffeeUrpMeshKit.Cyl(bundle, $"curtain_lo_{k}", root, new Vector3(xOff + side * 0.03f, 0.68f, zOff - 0.01f), 0.052f, 1.08f, vm, new Vector3(0f, 0f, side * -3.0f), 10);
                }
                // Golden braided brass curtain tie-back band at y=1.18m
                CoffeeUrpMeshKit.ChamferBox(bundle, "tieback_band", root, new Vector3(side * 0.76f, 1.18f, wallZ - 0.14f), new Vector3(0.46f, 0.038f, 0.11f), brass, new Vector3(0f, 0f, side * -12f), 0.006f);
                CoffeeUrpMeshKit.Cyl(bundle, "tieback_tassel", root, new Vector3(side * 0.56f, 1.08f, wallZ - 0.17f), 0.022f, 0.13f, brass, default, 10);
            }
            // Top burgundy velvet pelmet valance + gold fringe molding across top of stage
            CoffeeUrpMeshKit.ChamferBox(bundle, "valance_top", root, new Vector3(0f, 2.66f, wallZ - 0.16f), new Vector3(2.04f, 0.24f, 0.18f), velvet, default, 0.008f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "valance_trim", root, new Vector3(0f, 2.535f, wallZ - 0.24f), new Vector3(2.02f, 0.026f, 0.028f), brass, default, 0.003f);

            // ---- 4. Parisian Wrought-Iron Archway + 11 Glowing Warm Edison Fairy Bulbs!
            float archZ = -0.22f;
            float colX = 0.90f;
            foreach (float s in new[] { -1f, 1f })
            {
                CoffeeUrpMeshKit.Cyl(bundle, "arch_col", root, new Vector3(s * colX, 1.12f, archZ), 0.020f, 1.96f, iron, default, 12);
                CoffeeUrpMeshKit.Cyl(bundle, "arch_col_base", root, new Vector3(s * colX, 0.20f, archZ), 0.046f, 0.08f, brass, default, 14);
                CoffeeUrpMeshKit.Cyl(bundle, "arch_col_cap", root, new Vector3(s * colX, 2.08f, archZ), 0.034f, 0.045f, brass, default, 14);
            }
            int archSegs = 16;
            float archCy = 2.08f, archRx = colX, archRy = 0.58f;
            for (int i = 0; i < archSegs; i++)
            {
                float a0 = Mathf.PI * i / archSegs;
                float a1 = Mathf.PI * (i + 1) / archSegs;
                Vector3 p0 = new Vector3(-Mathf.Cos(a0) * archRx, archCy + Mathf.Sin(a0) * archRy, archZ);
                Vector3 p1 = new Vector3(-Mathf.Cos(a1) * archRx, archCy + Mathf.Sin(a1) * archRy, archZ);
                CoffeeUrpMeshKit.Rod(bundle, $"arch_bar_{i}", root, p0, p1, 0.018f, iron, 10);
                // Inner parallel filigree arch rod
                Vector3 q0 = new Vector3(-Mathf.Cos(a0) * (archRx - 0.065f), archCy + Mathf.Sin(a0) * (archRy - 0.055f), archZ);
                Vector3 q1 = new Vector3(-Mathf.Cos(a1) * (archRx - 0.065f), archCy + Mathf.Sin(a1) * (archRy - 0.055f), archZ);
                CoffeeUrpMeshKit.Rod(bundle, $"arch_inner_{i}", root, q0, q1, 0.008f, brass, 8);
            }
            // 11 warm glowing Edison bulbs hanging gracefully along the Parisian arch!
            for (int b = 0; b < 11; b++)
            {
                float ang = Mathf.Lerp(0.14f * Mathf.PI, 0.86f * Mathf.PI, b / 10f);
                Vector3 bp = new Vector3(-Mathf.Cos(ang) * (archRx - 0.03f), archCy + Mathf.Sin(ang) * (archRy - 0.03f), archZ - 0.015f);
                CoffeeUrpMeshKit.Cyl(bundle, $"bulb_sock_{b}", root, bp - new Vector3(0f, 0.018f, 0f), 0.011f, 0.022f, brass, default, 8);
                CoffeeUrpMeshKit.Cyl(bundle, $"bulb_globe_{b}", root, bp - new Vector3(0f, 0.048f, 0f), 0.024f, 0.042f, bulbMat, default, 12);
            }

            // ---- 5. Circular Woven Parisian Rug ON TOP of Raised Stage Deck (Y = StageElev)
            CoffeeUrpMeshKit.Cyl(bundle, "rug_base", root, new Vector3(0f, StageElev + 0.003f, -0.05f), 0.64f, 0.006f, rugOuter, default, 36);
            CoffeeUrpMeshKit.Cyl(bundle, "rug_ring", root, new Vector3(0f, StageElev + 0.0045f, -0.05f), 0.55f, 0.004f, rugCream, default, 36);
            CoffeeUrpMeshKit.Cyl(bundle, "rug_inner", root, new Vector3(0f, StageElev + 0.0055f, -0.05f), 0.47f, 0.003f, rugCenter, default, 36);

            // ---- 6. Vintage Brass Standing Floor Lamp (Stage-Right, local (-0.68, StageElev, +0.34))
            var lamp = new GameObject("StageFloorLamp").transform;
            lamp.SetParent(root, false);
            lamp.localPosition = new Vector3(-0.68f, StageElev, 0.34f);
            CoffeeUrpMeshKit.Cyl(bundle, "lamp_base", lamp, new Vector3(0f, 0.018f, 0f), 0.14f, 0.036f, brass, default, 24);
            CoffeeUrpMeshKit.Cyl(bundle, "lamp_pole", lamp, new Vector3(0f, 0.80f, 0f), 0.012f, 1.56f, brass, default, 14);
            CoffeeUrpMeshKit.Cyl(bundle, "lamp_shade", lamp, new Vector3(0f, 1.62f, 0f), 0.175f, 0.24f, shadeMat, default, 24);
            CoffeeUrpMeshKit.Cyl(bundle, "lamp_rim_top", lamp, new Vector3(0f, 1.74f, 0f), 0.178f, 0.012f, brass, default, 24);
            CoffeeUrpMeshKit.Cyl(bundle, "lamp_rim_bot", lamp, new Vector3(0f, 1.50f, 0f), 0.178f, 0.012f, brass, default, 24);

            // ---- 7. Vintage Wooden Sheet-Music Stand + Bistro Candle Table (Stage-Left, well clear of Lin!)
            var mStand = new GameObject("MusicStand").transform;
            mStand.SetParent(root, false);
            mStand.localPosition = new Vector3(0.68f, StageElev, 0.28f);
            mStand.localEulerAngles = new Vector3(0f, -26f, 0f);
            CoffeeUrpMeshKit.Cyl(bundle, "ms_base", mStand, new Vector3(0f, 0.016f, 0f), 0.13f, 0.032f, iron, default, 18);
            CoffeeUrpMeshKit.Cyl(bundle, "ms_pole", mStand, new Vector3(0f, 0.56f, 0f), 0.011f, 1.08f, iron, default, 10);
            CoffeeUrpMeshKit.ChamferBox(bundle, "ms_desk", mStand, new Vector3(0f, 1.12f, 0f), new Vector3(0.40f, 0.28f, 0.016f), walnut, new Vector3(-32f, 0f, 0f), 0.003f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "ms_sheet", mStand, new Vector3(0f, 1.13f, -0.014f), new Vector3(0.32f, 0.23f, 0.004f), plaqueMat, new Vector3(-32f, 0f, 0f), 0f);

            var candleTbl = new GameObject("BistroCandleTable").transform;
            candleTbl.SetParent(root, false);
            candleTbl.localPosition = new Vector3(0.68f, StageElev, -0.26f);
            CoffeeUrpMeshKit.Cyl(bundle, "bt_base", candleTbl, new Vector3(0f, 0.015f, 0f), 0.13f, 0.030f, iron, default, 18);
            CoffeeUrpMeshKit.Cyl(bundle, "bt_leg", candleTbl, new Vector3(0f, 0.36f, 0f), 0.018f, 0.70f, iron, default, 12);
            CoffeeUrpMeshKit.Cyl(bundle, "bt_top", candleTbl, new Vector3(0f, 0.72f, 0f), 0.18f, 0.022f, walnut, default, 24);
            CoffeeUrpMeshKit.Cyl(bundle, "bt_rim", candleTbl, new Vector3(0f, 0.72f, 0f), 0.184f, 0.014f, brass, default, 24);
            CoffeeUrpMeshKit.Cyl(bundle, "bt_candle", candleTbl, new Vector3(0f, 0.775f, 0f), 0.028f, 0.085f, bulbMat, default, 14);

            // ---- 8. Dedicated 3-Layer Hero Parisian Stage Lighting (Overhead Hero Spot + Golden Rim Spot + Volumetric Beam Cone + Floor Pool!)
            // 8a. Physical vintage brass theatre spotlight housing mounted at top-front of arch
            var spotHousing = new GameObject("StageSpot_Housing").transform;
            spotHousing.SetParent(root, false);
            spotHousing.localPosition = new Vector3(0.02f, 2.74f, -0.38f);
            spotHousing.localRotation = Quaternion.LookRotation((new Vector3(0f, 1.15f, -0.05f) - spotHousing.localPosition).normalized, Vector3.up);
            CoffeeUrpMeshKit.Cyl(bundle, "spot_can", spotHousing, new Vector3(0f, 0f, 0f), 0.062f, 0.15f, iron, new Vector3(90f, 0f, 0f), 16);
            CoffeeUrpMeshKit.Cyl(bundle, "spot_rim", spotHousing, new Vector3(0f, 0f, 0.078f), 0.066f, 0.016f, brass, new Vector3(90f, 0f, 0f), 16);
            CoffeeUrpMeshKit.Cyl(bundle, "spot_lens", spotHousing, new Vector3(0f, 0f, 0.072f), 0.054f, 0.008f, bulbMat, new Vector3(90f, 0f, 0f), 16);

            // 8b. Layer 1: Overhead Narrow Warm Golden Hero Spotlight (casts soft shadow, carves bright stage pool on Lin & rug!)
            var heroSpotGo = new GameObject("StageSpot_HeroKey");
            heroSpotGo.transform.SetParent(root, false);
            heroSpotGo.transform.localPosition = new Vector3(0.06f, 2.98f, -0.76f);
            heroSpotGo.transform.localRotation = Quaternion.LookRotation((new Vector3(0f, 1.08f, -0.05f) - heroSpotGo.transform.localPosition).normalized, Vector3.up);
            var hSpot = heroSpotGo.AddComponent<Light>();
            hSpot.type = LightType.Spot;
            hSpot.color = new Color(1.0f, 0.89f, 0.72f);
            hSpot.intensity = 6.2f;
            hSpot.range = 6.2f;
            hSpot.spotAngle = 38f;
            hSpot.innerSpotAngle = 18f;
            hSpot.shadows = LightShadows.Soft;
            hSpot.shadowStrength = 0.72f;

            // 8c. Layer 2: Dedicated Golden Back-Rim Spotlight (separates Lin's hair, shoulders & skirt from dark burgundy velvet!)
            var rimSpotGo = new GameObject("StageSpot_HeroRim");
            rimSpotGo.transform.SetParent(root, false);
            rimSpotGo.transform.localPosition = new Vector3(-0.14f, 2.52f, 0.52f);
            rimSpotGo.transform.localRotation = Quaternion.LookRotation((new Vector3(0f, 1.44f, -0.05f) - rimSpotGo.transform.localPosition).normalized, Vector3.up);
            var rSpot = rimSpotGo.AddComponent<Light>();
            rSpot.type = LightType.Spot;
            rSpot.color = new Color(1.0f, 0.76f, 0.38f);
            rSpot.intensity = 5.6f;
            rSpot.range = 4.4f;
            rSpot.spotAngle = 46f;
            rSpot.innerSpotAngle = 22f;
            rSpot.shadows = LightShadows.None;

            // 8d. Layer 3: Ultra-Soft 6-Shell Feathered Tyndall Volumetric Beam (zero hard silhouette lines!) + Warm Floor Pool
            var beamTex = SaveProceduralBeamTex("Assets/CoffeeMV/Textures/FrenchStage_BeamGrad.png", false);
            var poolTex = SaveProceduralBeamTex("Assets/CoffeeMV/Textures/FrenchStage_PoolGrad.png", true);
            var poolMat = BuildAdditiveSoftMat("fs_floor_pool", poolTex, new Color(1.0f, 0.84f, 0.52f, 0.24f));

            Vector3 coneTop = new Vector3(0.02f, 2.70f, -0.36f);
            Vector3 coneBot = new Vector3(0.00f, StageElev + 0.01f, -0.06f);
            float coneLen = Vector3.Distance(coneTop, coneBot);
            Quaternion coneRot = Quaternion.FromToRotation(Vector3.up, (coneTop - coneBot).normalized);

            float[] shellTopR = { 0.035f, 0.045f, 0.055f, 0.066f, 0.078f, 0.092f };
            float[] shellBotR = { 0.30f,  0.42f,  0.54f,  0.66f,  0.79f,  0.94f  };
            float[] shellAlpha = { 0.020f, 0.020f, 0.018f, 0.015f, 0.011f, 0.007f };
            for (int si = 0; si < shellTopR.Length; si++)
            {
                var sm = BuildAdditiveSoftMat($"fs_beam_shell_{si}", beamTex, new Color(1.0f, 0.86f, 0.56f, shellAlpha[si]));
                var cGo = new GameObject($"StageVolumetric_Shell{si}");
                cGo.transform.SetParent(root, false);
                cGo.transform.localPosition = coneBot;
                cGo.transform.localRotation = coneRot;
                cGo.AddComponent<MeshFilter>().sharedMesh = bundle.Register(BuildOpenFrustumMesh($"spot_cone_s{si}", shellTopR[si], shellBotR[si], coneLen, 36));
                var cr = cGo.AddComponent<MeshRenderer>();
                cr.sharedMaterial = sm;
                cr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                cr.receiveShadows = false;
            }

            // Soft circular warm floor spotlight glow pool on top of the circular Parisian rug
            var poolGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            poolGo.name = "StageFloor_SpotPool";
            UnityEngine.Object.DestroyImmediate(poolGo.GetComponent<Collider>());
            poolGo.transform.SetParent(root, false);
            poolGo.transform.localPosition = new Vector3(0f, StageElev + 0.011f, -0.06f);
            poolGo.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
            poolGo.transform.localScale = new Vector3(1.55f, 1.55f, 1f);
            var pr = poolGo.GetComponent<MeshRenderer>();
            pr.sharedMaterial = poolMat;
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pr.receiveShadows = false;

            // Gentle practical warm fill from stage floor lamp + dim warm curtain glow
            var lampLightGo = new GameObject("StageLamp_Light");
            lampLightGo.transform.SetParent(lamp, false);
            lampLightGo.transform.localPosition = new Vector3(0.10f, 1.56f, -0.10f);
            var pl = lampLightGo.AddComponent<Light>();
            pl.type = LightType.Point;
            pl.color = new Color(1.0f, 0.80f, 0.50f);
            pl.intensity = 0.55f;
            pl.range = 3.4f;
            pl.shadows = LightShadows.None;

            var curtainGlowGo = new GameObject("StageBackdrop_Glow");
            curtainGlowGo.transform.SetParent(root, false);
            curtainGlowGo.transform.localPosition = new Vector3(0f, 2.05f, 0.35f);
            var bl = curtainGlowGo.AddComponent<Light>();
            bl.type = LightType.Point;
            bl.color = new Color(1.0f, 0.74f, 0.44f);
            bl.intensity = 0.24f;
            bl.range = 2.6f;
            bl.shadows = LightShadows.None;

            sb.AppendLine($"Built Parisian Chanson Mini-Stage 'FrenchStage_North' at {root.position} (elev=+{StageElev:F2}m)");
        }

        static void SetupLinAtFrenchStage(Transform stageRoot, float stageTopY, StringBuilder sb)
        {
            var linGo = GameObject.Find("Lin_Front");
            if (linGo == null) throw new InvalidOperationException("Lin_Front not found");

            linGo.transform.position = StagePos;
            linGo.transform.rotation = Quaternion.Euler(0f, StageYaw, 0f);

            var anim = linGo.GetComponent<Animator>();
            var smrs = linGo.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var face = smrs.OrderByDescending(s => s.sharedMesh != null ? s.sharedMesh.blendShapeCount : 0).First();

            var d = linGo.GetComponent<SingDriver>();
            if (d == null) d = linGo.AddComponent<SingDriver>();
            d.animator = anim;
            d.face = face;
            d.stageOrigin = StagePos;
            d.usePreviewTime = true;
            d.mouth = 1f;
            d.motion = 1f;
            d.emoGain = 1.35f;
            d.lidRest = 0.14f;
            d.lidMic = 0.40f;
            d.eyeIn = 8f;
            d.eyeOut = 12f;
            d.eyeDown = 12f;
            d.eyeUp = 13.25f;
            d.eyeReach = 2f;
            d.eyeGain = 1f;
            d.avoidBody = true;

            d.micOn = true;
            d.micPos = new Vector3(0.0017f, 1.4232f, 0.1426f);
            d.micDir = new Vector3(0.0000f, -0.5501f, 0.8351f).normalized;
            d.micClip = 0.185f;
            d.micLen = 0.230f;
            d.micGrip = 0.120f;
            d.micGripRoll = 60f;
            d.micGripOver = false;
            d.micElbow = new Vector3(1f, -0.7f, 0.05f);
            d.micMouth = new Vector3(0.0000f, 0.0450f, -0.0718f);
            d.micBand = 0.018f;

            // Reset to clean T-pose from lin.vrm prefab before CaptureRest()
            var linPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MV/Characters/lin.vrm");
            if (linPrefab != null)
            {
                var tmp = (GameObject)PrefabUtility.InstantiatePrefab(linPrefab);
                var tmpAnim = tmp.GetComponent<Animator>();
                foreach (HumanBodyBones hb in Enum.GetValues(typeof(HumanBodyBones)))
                {
                    if (hb == HumanBodyBones.LastBone) continue;
                    var srcT = tmpAnim.GetBoneTransform(hb);
                    var dstT = anim.GetBoneTransform(hb);
                    if (srcT != null && dstT != null)
                    {
                        dstT.localRotation = srcT.localRotation;
                        if (hb == HumanBodyBones.Hips) dstT.localPosition = srcT.localPosition;
                    }
                }
                UnityEngine.Object.DestroyImmediate(tmp);
            }
            d.CaptureRest();

            // Instantiate reusable MicStand.prefab cleanly ON TOP of raised stage deck!
            var existingMic = GameObject.Find("MicStand");
            if (existingMic != null) UnityEngine.Object.DestroyImmediate(existingMic);
            var micPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MicPrefabPath);
            if (micPrefab == null) throw new InvalidOperationException("MicStand.prefab missing at " + MicPrefabPath);
            var micGo = (GameObject)PrefabUtility.InstantiatePrefab(micPrefab);
            micGo.name = "MicStand";
            micGo.transform.SetParent(stageRoot.Find("FrenchStage_North"), true);
            micGo.transform.position = new Vector3(StagePos.x, stageTopY, StagePos.z);
            var rig = micGo.GetComponent<MicStandRig>();
            Vector3 grilleW = linGo.transform.TransformPoint(d.micPos);
            Vector3 axisW = linGo.transform.TransformDirection(d.micDir);
            rig.Configure(grilleW, axisW);

            sb.AppendLine(MvSetup.SetBodyProfile(0.35f, 0));
            sb.AppendLine(MvSetup.SetArmRadii());
            EditorUtility.SetDirty(d);
            sb.AppendLine($"Configured 3D Lin_Front + MicStand on raised French stage at {StagePos} (grilleW={grilleW:F3})");
        }

        /// <summary>
        /// Builds 1:1 (~1.71m) articulated French origami Paper_Lin with realistic 0.250 + 0.245m arms
        /// so 2-bone IK reaches Carafe, Cup1, and ServingTray with 0.000m gap!
        /// </summary>
        static void BuildPaperLin(Transform stageRoot, CoffeeUrpMeshKit.MeshBundle bundle, float floorY, StringBuilder sb)
        {
            var old = stageRoot.Find("Paper_Lin");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

            const float T = 0.012f;
            var root = new GameObject("Paper_Lin").transform;
            root.SetParent(stageRoot, false);
            root.position = new Vector3(7.30f, floorY, -1.04f);
            root.eulerAngles = new Vector3(0f, 90f, 0f);

            var brass = CoffeeUrpMeshKit.SolidMat("Paper", "brass_fastener", new Color(0.76f, 0.58f, 0.25f), 0.78f, 0.52f);
            var skinM = CoffeeUrpMeshKit.CardM("plin_skin", new Color(0.90f, 0.82f, 0.74f), 0.08f, 0);
            var skinSh = CoffeeUrpMeshKit.CardM("plin_skinSh", new Color(0.79f, 0.70f, 0.61f), 0.08f, 0);
            var hairM = CoffeeUrpMeshKit.CardM("plin_hair", new Color(0.58f, 0.47f, 0.39f), 0.09f, 2);
            var hairD = CoffeeUrpMeshKit.CardM("plin_hairD", new Color(0.44f, 0.35f, 0.28f), 0.09f, 2);
            var hairEdge = CoffeeUrpMeshKit.CardM("plin_hairEdge", new Color(0.78f, 0.70f, 0.61f), 0.08f, 0);
            var blouseM = CoffeeUrpMeshKit.CardM("plin_blouse", new Color(0.84f, 0.80f, 0.74f), 0.09f, 0);
            var blouseSh = CoffeeUrpMeshKit.CardM("plin_blouseSh", new Color(0.71f, 0.67f, 0.61f), 0.09f, 0);
            var skirtM = CoffeeUrpMeshKit.CardM("plin_skirt", new Color(0.14f, 0.14f, 0.16f), 0.10f, 1);
            var skirtD = CoffeeUrpMeshKit.CardM("plin_skirtD", new Color(0.09f, 0.09f, 0.11f), 0.10f, 1);
            var paperEdge = CoffeeUrpMeshKit.CardM("plin_edge", new Color(0.88f, 0.84f, 0.76f), 0.08f, 0);
            var eyeIris = CoffeeUrpMeshKit.CardM("plin_eyeIris", new Color(0.34f, 0.20f, 0.12f), 0.06f, 0);
            var eyeWhite = CoffeeUrpMeshKit.CardM("plin_eyeWhite", new Color(0.95f, 0.92f, 0.87f), 0.08f, 0);
            var lipM = CoffeeUrpMeshKit.CardM("plin_lip", new Color(0.74f, 0.45f, 0.41f), 0.08f, 0);
            var shoeM = CoffeeUrpMeshKit.CardM("plin_shoe", new Color(0.10f, 0.09f, 0.10f), 0.18f, 1);
            var stickM = CoffeeUrpMeshKit.CardM("kraft_brace", new Color(0.56f, 0.44f, 0.30f), 0.10f, 2);
            var tapeM = CoffeeUrpMeshKit.CardM("masking_tape", new Color(0.84f, 0.78f, 0.62f), 0.14f, 0);

            var hip = new GameObject("HipPivot").transform;
            hip.SetParent(root, false);
            hip.localPosition = new Vector3(0f, 0.90f, 0f);

            foreach (float s in new[] { -1f, 1f })
            {
                bool right = s > 0f;
                var leg = new GameObject(right ? "LegR" : "LegL").transform;
                leg.SetParent(hip, false);
                leg.localPosition = new Vector3(s * 0.082f, -0.02f, 0f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "thigh", leg, new Vector3(0f, -0.22f, 0f), new Vector3(0.082f, 0.44f, 0.020f), skinSh, default, 0.002f);
                CoffeeUrpMeshKit.Cyl(bundle, "knee_pin", leg, new Vector3(0f, -0.43f, -0.012f), 0.011f, 0.008f, brass, new Vector3(90f, 0f, 0f));

                var shin = new GameObject(right ? "ShinR" : "ShinL").transform;
                shin.SetParent(leg, false);
                shin.localPosition = new Vector3(0f, -0.43f, 0f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "calf", shin, new Vector3(0f, -0.19f, 0f), new Vector3(0.068f, 0.40f, 0.016f), skinM, default, 0.002f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "sock", shin, new Vector3(0f, -0.37f, -0.002f), new Vector3(0.074f, 0.075f, 0.022f), blouseM, default, 0.002f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "shoe", shin, new Vector3(0f, -0.422f, -0.036f), new Vector3(0.082f, 0.056f, 0.145f), shoeM, default, 0.003f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "shoe_strap", shin, new Vector3(0f, -0.398f, -0.020f), new Vector3(0.086f, 0.012f, 0.020f), paperEdge, default, 0f);
            }

            var skirt = new GameObject("SkirtPivot").transform;
            skirt.SetParent(hip, false);
            skirt.localPosition = new Vector3(0f, 0.06f, 0f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "waistband", skirt, new Vector3(0f, 0.00f, 0f), new Vector3(0.24f, 0.052f, 0.135f), skirtD, default, 0.003f);

            // Hinged front/back/side skirt flaps so S34-S49 seated pose at MarkD_Booth folds cleanly over thighs with ZERO booth/table clipping!
            var skirtFront = new GameObject("SkirtFrontFlap").transform;
            skirtFront.SetParent(skirt, false);
            skirtFront.localPosition = new Vector3(0f, -0.02f, -0.065f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "skirt_front_C", skirtFront, new Vector3(0f, -0.21f, -0.030f), new Vector3(0.28f, 0.46f, T), skirtM, new Vector3(13f, 0f, 0f), 0.002f);
            foreach (float s in new[] { -1f, 1f })
            {
                CoffeeUrpMeshKit.ChamferBox(bundle, "skirt_edge", skirtFront, new Vector3(s * 0.135f, -0.21f, -0.037f), new Vector3(0.004f, 0.45f, 0.004f), paperEdge, new Vector3(13f, 0f, s * 4f), 0f);
                CoffeeUrpMeshKit.Cyl(bundle, "skirt_btn_top", skirtFront, new Vector3(s * 0.056f, -0.065f, -0.007f), 0.015f, 0.009f, brass, new Vector3(77f, 0f, 0f), 12);
                CoffeeUrpMeshKit.Cyl(bundle, "skirt_btn_bot", skirtFront, new Vector3(s * 0.062f, -0.155f, -0.028f), 0.015f, 0.009f, brass, new Vector3(77f, 0f, 0f), 12);
            }
            CoffeeUrpMeshKit.ChamferBox(bundle, "petticoat_F", skirtFront, new Vector3(0f, -0.445f, -0.075f), new Vector3(0.36f, 0.036f, 0.008f), blouseM, new Vector3(13f, 0f, 0f), 0f);

            var skirtBack = new GameObject("SkirtBackFlap").transform;
            skirtBack.SetParent(skirt, false);
            skirtBack.localPosition = new Vector3(0f, -0.02f, 0.065f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "skirt_back_C", skirtBack, new Vector3(0f, -0.21f, 0.030f), new Vector3(0.28f, 0.46f, T), skirtD, new Vector3(-13f, 0f, 0f), 0.002f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "petticoat_B", skirtBack, new Vector3(0f, -0.445f, 0.075f), new Vector3(0.36f, 0.036f, 0.008f), blouseSh, new Vector3(-13f, 0f, 0f), 0f);

            foreach (float s in new[] { -1f, 1f })
            {
                var skirtSide = new GameObject(s > 0f ? "SkirtSideR" : "SkirtSideL").transform;
                skirtSide.SetParent(skirt, false);
                skirtSide.localPosition = new Vector3(s * 0.11f, -0.02f, 0f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "skirt_front_S", skirtSide, new Vector3(s * 0.035f, -0.21f, -0.060f), new Vector3(0.16f, 0.46f, T), skirtD, new Vector3(11f, s * -34f, s * 14f), 0.002f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "skirt_back_S", skirtSide, new Vector3(s * 0.035f, -0.21f, 0.060f), new Vector3(0.16f, 0.46f, T), skirtM, new Vector3(-11f, s * 34f, s * 14f), 0.002f);
            }

            var torso = new GameObject("TorsoPivot").transform;
            torso.SetParent(hip, false);
            torso.localPosition = new Vector3(0f, 0.05f, 0f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "blouse_back", torso, new Vector3(0f, 0.21f, 0.024f), new Vector3(0.25f, 0.42f, 0.026f), blouseSh, default, 0.003f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "blouse_front", torso, new Vector3(0f, 0.21f, -0.024f), new Vector3(0.24f, 0.41f, 0.032f), blouseM, new Vector3(-3f, 0f, 0f), 0.003f);
            CoffeeUrpMeshKit.Tri3(bundle, "ruffle_C", torso, new Vector3(-0.085f, 0.37f, -0.044f), new Vector3(0.085f, 0.37f, -0.044f), new Vector3(0f, 0.27f, -0.052f), 0.007f, blouseM);
            foreach (float s in new[] { -1f, 1f })
            {
                CoffeeUrpMeshKit.Tri3(bundle, "ruffle_S", torso, new Vector3(s * 0.045f, 0.38f, -0.046f), new Vector3(s * 0.115f, 0.36f, -0.042f), new Vector3(s * 0.070f, 0.29f, -0.050f), 0.006f, blouseSh);
                CoffeeUrpMeshKit.ChamferBox(bundle, "strap", torso, new Vector3(s * 0.095f, 0.40f, -0.002f), new Vector3(0.030f, 0.095f, 0.072f), blouseM, default, 0.002f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "blouse_edge", torso, new Vector3(s * 0.122f, 0.21f, -0.024f), new Vector3(0.003f, 0.40f, 0.034f), paperEdge, default, 0f);
            }
            CoffeeUrpMeshKit.Tri3(bundle, "bow_L", torso, new Vector3(0f, 0.345f, -0.055f), new Vector3(-0.040f, 0.362f, -0.058f), new Vector3(-0.036f, 0.325f, -0.058f), 0.005f, blouseSh);
            CoffeeUrpMeshKit.Tri3(bundle, "bow_R", torso, new Vector3(0f, 0.345f, -0.055f), new Vector3(0.036f, 0.325f, -0.058f), new Vector3(0.040f, 0.362f, -0.058f), 0.005f, blouseSh);
            CoffeeUrpMeshKit.ChamferBox(bundle, "back_brace", torso, new Vector3(0f, 0.20f, 0.044f), new Vector3(0.018f, 0.38f, 0.007f), stickM, new Vector3(0f, 0f, 18f), 0f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "back_tape1", torso, new Vector3(-0.075f, 0.32f, 0.040f), new Vector3(0.055f, 0.026f, 0.002f), tapeM, new Vector3(0f, 0f, 10f), 0f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "back_tape2", torso, new Vector3(0.070f, 0.10f, 0.040f), new Vector3(0.055f, 0.026f, 0.002f), tapeM, new Vector3(0f, 0f, -8f), 0f);

            CoffeeUrpMeshKit.ChamferBox(bundle, "neck", torso, new Vector3(0f, 0.455f, -0.002f), new Vector3(0.054f, 0.095f, 0.026f), skinSh, default, 0.002f);
            var head = new GameObject("HeadPivot").transform;
            head.SetParent(torso, false);
            head.localPosition = new Vector3(0f, 0.485f, -0.004f);

            CoffeeUrpMeshKit.ChamferBox(bundle, "head_core", head, new Vector3(0f, 0.120f, 0.012f), new Vector3(0.155f, 0.200f, 0.095f), skinSh, default, 0.004f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "face_plane", head, new Vector3(0f, 0.112f, -0.042f), new Vector3(0.136f, 0.172f, 0.024f), skinM, default, 0.004f);
            CoffeeUrpMeshKit.Tri3(bundle, "chin_L", head, new Vector3(-0.068f, 0.068f, -0.054f), new Vector3(-0.020f, 0.020f, -0.056f), new Vector3(-0.010f, 0.075f, -0.058f), 0.007f, skinM);
            CoffeeUrpMeshKit.Tri3(bundle, "chin_R", head, new Vector3(0.068f, 0.068f, -0.054f), new Vector3(0.010f, 0.075f, -0.058f), new Vector3(0.020f, 0.020f, -0.056f), 0.007f, skinM);
            CoffeeUrpMeshKit.Tri3(bundle, "nose", head, new Vector3(0f, 0.135f, -0.055f), new Vector3(-0.009f, 0.096f, -0.068f), new Vector3(0.009f, 0.096f, -0.068f), 0.006f, skinM);
            CoffeeUrpMeshKit.ChamferBox(bundle, "mouth", head, new Vector3(0f, 0.062f, -0.056f), new Vector3(0.030f, 0.007f, 0.004f), lipM, default, 0f);
            foreach (float sx in new[] { -1f, 1f })
            {
                CoffeeUrpMeshKit.ChamferBox(bundle, "eye_lash", head, new Vector3(sx * 0.034f, 0.134f, -0.056f), new Vector3(0.034f, 0.006f, 0.004f), hairD, new Vector3(0f, 0f, sx * -6f), 0f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "eye_iris", head, new Vector3(sx * 0.034f, 0.118f, -0.055f), new Vector3(0.028f, 0.028f, 0.004f), eyeIris, default, 0.001f);
                CoffeeUrpMeshKit.Cyl(bundle, "eye_dot", head, new Vector3(sx * 0.038f, 0.124f, -0.058f), 0.006f, 0.003f, eyeWhite, new Vector3(90f, 0f, 0f), 10);
            }
            CoffeeUrpMeshKit.Cyl(bundle, "hair_dome_lo", head, new Vector3(0f, 0.195f, 0.012f), 0.108f, 0.044f, hairM, default, 12);
            CoffeeUrpMeshKit.Cyl(bundle, "hair_dome_hi", head, new Vector3(0f, 0.228f, 0.010f), 0.084f, 0.036f, hairM, default, 12);
            CoffeeUrpMeshKit.ChamferBox(bundle, "hair_back_outer", head, new Vector3(0f, 0.100f, 0.078f), new Vector3(0.195f, 0.215f, 0.040f), hairM, new Vector3(10f, 0f, 0f), 0.005f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "hair_nape_flick", head, new Vector3(0f, -0.015f, 0.088f), new Vector3(0.215f, 0.072f, 0.022f), hairD, new Vector3(28f, 0f, 0f), 0.003f);
            CoffeeUrpMeshKit.Tri3(bundle, "bang_C", head, new Vector3(-0.040f, 0.205f, -0.058f), new Vector3(0.040f, 0.205f, -0.058f), new Vector3(-0.005f, 0.130f, -0.066f), 0.009f, hairM);
            CoffeeUrpMeshKit.Tri3(bundle, "bang_L", head, new Vector3(-0.084f, 0.200f, -0.052f), new Vector3(-0.018f, 0.205f, -0.058f), new Vector3(-0.052f, 0.120f, -0.064f), 0.009f, hairD);
            CoffeeUrpMeshKit.Tri3(bundle, "bang_R", head, new Vector3(0.018f, 0.205f, -0.058f), new Vector3(0.084f, 0.200f, -0.052f), new Vector3(0.052f, 0.120f, -0.064f), 0.009f, hairD);
            foreach (float sx in new[] { -1f, 1f })
            {
                CoffeeUrpMeshKit.ChamferBox(bundle, "bob_side", head, new Vector3(sx * 0.092f, 0.105f, 0.008f), new Vector3(0.030f, 0.195f, 0.118f), hairM, new Vector3(0f, 0f, sx * -10f), 0.005f);
                CoffeeUrpMeshKit.Tri3(bundle, "bob_tip", head, new Vector3(sx * 0.084f, 0.045f, -0.036f), new Vector3(sx * 0.110f, 0.045f, 0.012f), new Vector3(sx * 0.084f, -0.038f, -0.020f), 0.009f, hairD);
                CoffeeUrpMeshKit.ChamferBox(bundle, "hair_edge", head, new Vector3(sx * 0.108f, 0.105f, -0.042f), new Vector3(0.004f, 0.175f, 0.006f), hairEdge, new Vector3(0f, 0f, sx * -10f), 0f);
            }

            // Full-scale articulated arms (L1=0.255m, L2=0.255m -> 0.510m wrist reach, matching lin.vrm!)
            // Note: local -Z is front, so s=-1 (-X) is Paper_Lin's anatomical RIGHT (North at bar), s=+1 (+X) is anatomical LEFT (South at bar)
            foreach (float s in new[] { -1f, 1f })
            {
                bool posX = s > 0f;
                var arm = new GameObject(posX ? "ArmR" : "ArmL").transform;
                arm.SetParent(torso, false);
                arm.localPosition = new Vector3(s * 0.155f, 0.395f, -0.004f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "upper_arm", arm, new Vector3(0f, -0.128f, 0f), new Vector3(0.052f, 0.270f, 0.016f), skinM, default, 0.002f);
                CoffeeUrpMeshKit.Cyl(bundle, "shoulder_pin", arm, new Vector3(0f, 0f, -0.012f), 0.011f, 0.008f, brass, new Vector3(90f, 0f, 0f));

                var fore = new GameObject(posX ? "ForeR" : "ForeL").transform;
                fore.SetParent(arm, false);
                fore.localPosition = new Vector3(0f, -0.255f, 0f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "fore_arm", fore, new Vector3(0f, -0.125f, 0f), new Vector3(0.044f, 0.255f, 0.014f), skinM, default, 0.002f);
                CoffeeUrpMeshKit.Cyl(bundle, "elbow_pin", fore, new Vector3(0f, 0f, -0.011f), 0.009f, 0.008f, brass, new Vector3(90f, 0f, 0f));
                CoffeeUrpMeshKit.ChamferBox(bundle, "lace_cuff", fore, new Vector3(0f, -0.215f, 0f), new Vector3(0.072f, 0.056f, 0.036f), blouseM, new Vector3(0f, 0f, s * 6f), 0.003f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "lace_trim", fore, new Vector3(0f, -0.192f, -0.018f), new Vector3(0.076f, 0.012f, 0.005f), paperEdge, default, 0f);

                var hand = new GameObject(posX ? "HandR" : "HandL").transform;
                hand.SetParent(fore, false);
                hand.localPosition = new Vector3(0f, -0.265f, 0f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "hand_palm", hand, new Vector3(0f, -0.010f, 0f), new Vector3(0.048f, 0.068f, 0.012f), skinM, default, 0.002f);
            }

            sb.AppendLine($"Built 1:1 articulated origami Paper_Lin at {root.position} (arm reach=0.520m, hinged sitting skirt flaps)");
        }

        static void BuildFullFilmPropsV4(Transform stageRoot, CoffeeUrpMeshKit.MeshBundle bundle, float floorY, StringBuilder sb)
        {
            float barTopY = floorY + 0.88f; // -5.9368
            var barProps = stageRoot.Find("EastBar/BarProps");
            if (barProps != null)
            {
                // 1) Group existing Strawberry Cake + Plate and Carrot Cake + Plate into movable CakeGroup pivots
                void GroupCake(string groupName, string plateName, string cakeName, Vector3 fallbackPos)
                {
                    var oldG = barProps.Find(groupName);
                    if (oldG != null) return;
                    var pl = barProps.Find(plateName);
                    var ck = barProps.Find(cakeName);
                    var grp = new GameObject(groupName).transform;
                    grp.SetParent(barProps, false);
                    grp.position = pl != null ? new Vector3(pl.position.x, barTopY, pl.position.z) : fallbackPos;
                    if (pl != null) pl.SetParent(grp, true);
                    if (ck != null) ck.SetParent(grp, true);
                    sb.AppendLine($"Grouped {groupName} at {grp.position:F3} (plate={pl != null}, cake={ck != null})");
                }
                GroupCake("CakeGroup_Straw", "Plate_StrawberryCake", "StrawberryChocolateCake", new Vector3(6.89f, barTopY, -1.72f));
                GroupCake("CakeGroup_Carrot", "Plate_CarrotCake", "CarrotCake", new Vector3(6.89f, barTopY, -1.94f));

                // 2) Build tactile French Origami Red/Grey Double-Sided Bistro Menu Card (carried by Paper_Lin in S14-S23)
                var oldMenu = barProps.Find("OrigamiMenuCard");
                if (oldMenu != null) UnityEngine.Object.DestroyImmediate(oldMenu.gameObject);
                var menu = new GameObject("OrigamiMenuCard").transform;
                menu.SetParent(barProps, false);
                menu.position = new Vector3(6.86f, barTopY + 0.005f, -0.58f);
                menu.eulerAngles = new Vector3(90f, 90f, 0f); // resting flat on north bar counter when not carried

                var creamM = CoffeeUrpMeshKit.CardM("menu_cream_border", new Color(0.93f, 0.89f, 0.81f), 0.08f, 0);
                var redM = CoffeeUrpMeshKit.CardM("menu_paris_red", new Color(0.72f, 0.17f, 0.16f), 0.08f, 1);
                var greyM = CoffeeUrpMeshKit.CardM("menu_slate_grey", new Color(0.42f, 0.45f, 0.50f), 0.08f, 1);
                var brassM = CoffeeUrpMeshKit.SolidMat("Paper", "brass_fastener", new Color(0.76f, 0.58f, 0.25f), 0.78f, 0.52f);

                // Slight V-fold cardstock menu (width 0.22m along local X, height 0.15m along local Y, hands hold +/-0.105m edges)
                CoffeeUrpMeshKit.ChamferBox(bundle, "menu_left_base", menu, new Vector3(-0.056f, 0f, 0.006f), new Vector3(0.114f, 0.152f, 0.004f), creamM, new Vector3(0f, 10f, 0f), 0.001f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "menu_left_red_F", menu, new Vector3(-0.056f, 0f, 0.003f), new Vector3(0.098f, 0.136f, 0.0015f), redM, new Vector3(0f, 10f, 0f), 0f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "menu_left_red_B", menu, new Vector3(-0.056f, 0f, 0.009f), new Vector3(0.098f, 0.136f, 0.0015f), redM, new Vector3(0f, 10f, 0f), 0f);

                CoffeeUrpMeshKit.ChamferBox(bundle, "menu_right_base", menu, new Vector3(0.056f, 0f, 0.006f), new Vector3(0.114f, 0.152f, 0.004f), creamM, new Vector3(0f, -10f, 0f), 0.001f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "menu_right_grey_F", menu, new Vector3(0.056f, 0f, 0.003f), new Vector3(0.098f, 0.136f, 0.0015f), greyM, new Vector3(0f, -10f, 0f), 0f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "menu_right_grey_B", menu, new Vector3(0.056f, 0f, 0.009f), new Vector3(0.098f, 0.136f, 0.0015f), greyM, new Vector3(0f, -10f, 0f), 0f);

                CoffeeUrpMeshKit.Cyl(bundle, "menu_spine_pin", menu, new Vector3(0f, 0f, 0.015f), 0.004f, 0.150f, brassM, default, 10);
                sb.AppendLine("Built tactile OrigamiMenuCard (Red/Grey double-sided French bistro menu)");
            }

            var seTbl = stageRoot.Find("SE_Table_Compact");
            if (seTbl != null)
            {
                var rCard = seTbl.Find("SE_RedCard");
                var gCard = seTbl.Find("SE_GreyCard");
                sb.AppendLine($"SE_Table_Compact verified at {seTbl.position:F3} | SE_RedCard={(rCard != null ? rCard.position.ToString("F3") : "MISSING")} | SE_GreyCard={(gCard != null ? gCard.position.ToString("F3") : "MISSING")}");
            }

            // 3) L4 Fix: Hide protruding square white beret_trim sliver on Paper_P3
            var p3Trim = stageRoot.Find("PaperCustomers/Paper_P3/Body/Head/FrenchBeret/beret_trim");
            if (p3Trim != null)
            {
                p3Trim.gameObject.SetActive(false);
                sb.AppendLine("Hidden Paper_P3 beret_trim sliver");
            }

            // 4) L4 Fix: Add gentle warm table fill light for P4/P5 West window tables so P4 red scarf is never silhouetted dark!
            var oldFill = stageRoot.Find("WestTable_WarmFill");
            if (oldFill != null) UnityEngine.Object.DestroyImmediate(oldFill.gameObject);
            var fillGo = new GameObject("WestTable_WarmFill");
            fillGo.transform.SetParent(stageRoot, false);
            fillGo.transform.position = new Vector3(-0.95f, floorY + 1.55f, -0.85f);
            var fl = fillGo.AddComponent<Light>();
            fl.type = LightType.Point;
            fl.color = new Color(1.0f, 0.84f, 0.62f);
            fl.intensity = 1.65f;
            fl.range = 4.6f;
            fl.shadows = LightShadows.None;
            sb.AppendLine("Added WestTable_WarmFill for P4/P5 backlit readability");
        }
    }
}
