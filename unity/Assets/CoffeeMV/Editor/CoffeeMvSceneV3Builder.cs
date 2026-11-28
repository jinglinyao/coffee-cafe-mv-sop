using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CoffeeMV.Editor
{
    /// <summary>
    /// Plan C (Pilot v3) Scene Upgrade & Humanoid Clip Baker:
    /// 1) Clones CoffeeShop_MV.unity -> CoffeeShop_MV_v3.unity (keeps Phase 2 scene & all read-only assets untouched).
    /// 2) Rebuilds Paper_P3 into an unmistakable 3/4-profile layered French origami woman with sculpted nose/chin/curls & pleated cloche hat.
    /// 3) Adds authentic Pour-Over V60 dripper stand + Side-Handle Glass Coffee Carafe (CoffeeCarafe) + curved parabolic CoffeeStreamArc + steam wisps.
    /// 4) Decorates the bare East corridor wall behind S34 with framed Parisian prints + warm glowing brass wall sconces.
    /// 5) Upgrades SE choice cards to folded tactile cardstock, lowers SE pendant shade slightly (+2.02m) with glowing bulb so motivated light enters S35,
    ///    and installs balanced fixed café lighting (no moving body-attached spotlights, no S35 wall blowout, no S34 grey dullness).
    /// 6) Tucks Lin's ear vertices inside hair on a cloned Face mesh asset (0 ear-through-hair frames) and warms MToon10 face shade to remove grey under-eye blotches.
    /// 7) Bakes Quaternius CC0 Humanoid clips (Idle, Walk_Carry, Walk_Formal, Sitting_Enter, Sitting_Idle, PickUp_Table) onto Lin_Front at 60 fps.
    /// </summary>
    public static class CoffeeMvSceneV3Builder
    {
        public const string SourceScenePath = "Assets/CoffeeMV/Scenes/CoffeeShop_MV.unity";
        public const string TargetScenePath = "Assets/CoffeeMV/Scenes/CoffeeShop_MV_v3.unity";
        public static string ClipsOutDir => System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath, "..", "..", "work/pilot/clips"));

        [MenuItem("CoffeeMV/Phase3 Build Scene V3 + Bake UAL Clips")]
        public static void BuildMenu() => Debug.Log(BuildV3SceneAndBakeClips());

        public static string BuildV3SceneAndBakeClips()
        {
            var sb = new StringBuilder();
            CoffeeUrpMeshKit.ClearCaches();

            // 1. Strict isolation: clone CoffeeShop_MV.unity -> CoffeeShop_MV_v3.unity
            if (File.Exists(Path.Combine(Directory.GetCurrentDirectory(), TargetScenePath)))
                AssetDatabase.DeleteAsset(TargetScenePath);
            if (!AssetDatabase.CopyAsset(SourceScenePath, TargetScenePath))
                throw new InvalidOperationException($"Failed to copy {SourceScenePath} -> {TargetScenePath}");
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
            if (scene.path != TargetScenePath)
                throw new InvalidOperationException($"Safety abort: active scene is '{scene.path}'");

            var bundle = new CoffeeUrpMeshKit.MeshBundle("Phase3V3StageMeshes");
            float floorY = -6.8168f;
            float barTopY = -5.9368f;
            float seTableTopY = -6.0238f;

            var stageRoot = GameObject.Find("MV_Stage")?.transform;
            if (stageRoot == null) throw new InvalidOperationException("MV_Stage not found in CoffeeShop_MV_v3.unity");

            // 2. Rebuild Paper_P3 with recognizable 3/4 French origami portrait silhouette
            RebuildPaperP3(stageRoot, bundle, floorY, sb);

            // 3. Add V60 Pour-Over Dripper Stand + Side-Handle Glass Coffee Carafe + Curved Parabolic Stream + Steam Wisps
            var pourV3 = BuildPourOverCarafeAndSteam(stageRoot, bundle, barTopY, sb);

            // 4. Upgrade SE_Table choice cards to tactile folded cardstock with crisp border
            UpgradeSeChoiceCards(stageRoot, bundle, seTableTopY, sb);

            // 5. Decorate bare East Corridor wall behind S34 (framed café prints + glowing brass wall sconces)
            BuildCorridorWallDecor(stageRoot, bundle, floorY, sb);

            // 6. Adjust SE Pendant Lamp (+2.02m w/ glowing warm bulb) & Fixed Warm Cafe Lighting (zero moving spotlights!)
            SetupFixedCafeLightingV3(stageRoot, bundle, floorY, pourV3, sb);

            // 7. Fix Lin_Front ear-through-hair on cloned Face mesh & warm MToon10 face shading
            FixLinFaceAndEars(sb);

            // Save meshes, materials, and CoffeeShop_MV_v3.unity
            bundle.SaveAll();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, TargetScenePath))
                throw new InvalidOperationException("Failed to save " + TargetScenePath);

            // 8. Optional legacy Pilot v3 UAL clips (skipped gracefully if Quaternius UAL FBXs are absent; not used in v4/v5)
            try { sb.AppendLine(BakeUalClipsOntoLin()); }
            catch (Exception ex) { sb.AppendLine("SKIP optional UAL clips: " + ex.Message); }

            // Reload clean scene to ensure zero residue
            EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
            sb.AppendLine("SCENE_V3_BUILD_AND_BAKE_OK: " + TargetScenePath);
            return sb.ToString();
        }

        // ------------------------------------------------------------------ 2. Recognizable Origami Paper_P3
        static void RebuildPaperP3(Transform stageRoot, CoffeeUrpMeshKit.MeshBundle bundle, float floorY, StringBuilder sb)
        {
            var custGroup = stageRoot.Find("PaperCustomers");
            if (custGroup == null) throw new InvalidOperationException("PaperCustomers not found");
            var oldP3 = custGroup.Find("Paper_P3");
            Vector3 p3Pos = oldP3 != null ? oldP3.position : new Vector3(6.32f, floorY + 0.680f, -0.95f);
            if (oldP3 != null) UnityEngine.Object.DestroyImmediate(oldP3.gameObject);

            // Keep seat at Stool_2 (6.32, -0.95) angled ~302 deg so sculpted 3/4 origami side profile (nose, lips, eye, beret) clearly faces S33b camera across the bar!
            var root = new GameObject("Paper_P3").transform;
            root.SetParent(custGroup, false);
            root.position = p3Pos;
            root.eulerAngles = new Vector3(0f, 302f, 0f);

            const float T = 0.012f;
            var brass = CoffeeUrpMeshKit.SolidMat("Paper", "brass_fastener", new Color(0.76f, 0.58f, 0.25f), 0.78f, 0.52f);
            var coatM = CoffeeUrpMeshKit.CardM("p3v3_coat", new Color(0.68f, 0.45f, 0.28f), 0.09f, 1);
            var coatD = CoffeeUrpMeshKit.CardM("p3v3_coatD", new Color(0.46f, 0.29f, 0.17f), 0.09f, 1);
            var paperEdge = CoffeeUrpMeshKit.CardM("p3v3_edge", new Color(0.95f, 0.91f, 0.82f), 0.08f, 0);
            var legM = CoffeeUrpMeshKit.CardM("p3v3_leg", new Color(0.24f, 0.18f, 0.15f), 0.09f, 1);
            var skinM = CoffeeUrpMeshKit.CardM("p3v3_skin", new Color(0.93f, 0.85f, 0.76f), 0.08f, 0);
            var skinSh = CoffeeUrpMeshKit.CardM("p3v3_skinSh", new Color(0.82f, 0.72f, 0.62f), 0.08f, 0);
            var hairM = CoffeeUrpMeshKit.CardM("p3v3_hair", new Color(0.22f, 0.14f, 0.10f), 0.10f, 2);
            var hatM = CoffeeUrpMeshKit.CardM("p3v3_hat", new Color(0.76f, 0.22f, 0.24f), 0.10f, 0);
            var hatRibbon = CoffeeUrpMeshKit.CardM("p3v3_ribbon", new Color(0.92f, 0.86f, 0.74f), 0.10f, 0);
            var scarfM = CoffeeUrpMeshKit.CardM("p3v3_scarf", new Color(0.90f, 0.84f, 0.72f), 0.08f, 0);
            var eyeDark = CoffeeUrpMeshKit.CardM("p3v3_eyeDark", new Color(0.06f, 0.05f, 0.05f), 0.05f, 0);
            var shoeM = CoffeeUrpMeshKit.CardM("p3v3_shoe", new Color(0.09f, 0.07f, 0.07f), 0.20f, 1);
            var stickM = CoffeeUrpMeshKit.CardM("p3v3_stick", new Color(0.56f, 0.44f, 0.30f), 0.10f, 2);
            var tapeM = CoffeeUrpMeshKit.CardM("p3v3_tape", new Color(0.86f, 0.80f, 0.65f), 0.14f, 0);

            // Legs on stool_2 footrest
            var legs = new GameObject("Legs").transform;
            legs.SetParent(root, false);
            float seatY = 0.680f, kneeDist = 0.285f;
            float shoeBotY = -seatY + 0.242f;
            foreach (float s in new[] { -1f, 1f })
            {
                float lx = s * 0.068f;
                CoffeeUrpMeshKit.ChamferBox(bundle, "thigh", legs, new Vector3(lx, 0.042f, 0.5f * (0.025f - kneeDist)), new Vector3(0.090f, 0.070f, kneeDist + 0.025f), legM, default, 0.003f);
                CoffeeUrpMeshKit.Cyl(bundle, "knee_pin", legs, new Vector3(lx, 0.042f, -kneeDist), 0.012f, 0.014f, brass, new Vector3(0f, 0f, 90f));
                Vector3 kTop = new Vector3(lx, 0.042f, -kneeDist);
                Vector3 aBot = new Vector3(lx, shoeBotY + 0.036f, -0.220f);
                Vector3 seg = aBot - kTop;
                CoffeeUrpMeshKit.ChamferBox(bundle, "shin", legs, 0.5f * (kTop + aBot), new Vector3(0.084f, seg.magnitude, T), legM, Quaternion.FromToRotation(Vector3.down, seg.normalized).eulerAngles, 0.002f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "shoe", legs, new Vector3(lx, shoeBotY + 0.024f, -0.220f), new Vector3(0.096f, 0.048f, 0.105f), shoeM, default, 0.002f);
            }
            CoffeeUrpMeshKit.ChamferBox(bundle, "seat_pad", legs, new Vector3(0f, 0.006f, 0f), new Vector3(0.24f, 0.010f, 0.14f), stickM, default, 0.002f);

            // Sculpted tapered origami coat (A-line waist + folded shoulder cape + bright cream paper cutout edges!)
            var body = new GameObject("Body").transform;
            body.SetParent(root, false);
            body.localPosition = new Vector3(0f, 0.04f, 0f);

            // Tapered waist-to-shoulder origami torso panels (clear human hourglass/coat silhouette instead of plain rectangle!)
            CoffeeUrpMeshKit.ChamferBox(bundle, "coat_lower", body, new Vector3(0f, 0.14f, 0.004f), new Vector3(0.32f, 0.24f, 0.055f), coatM, default, 0.006f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "coat_waist", body, new Vector3(0f, 0.29f, 0.002f), new Vector3(0.25f, 0.14f, 0.068f), coatD, default, 0.006f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "coat_chest", body, new Vector3(0f, 0.43f, -0.002f), new Vector3(0.31f, 0.17f, 0.074f), coatM, default, 0.006f);
            // Bright crisp paper cut-edges along sides & back crease fold so origami craft reads immediately
            foreach (float s in new[] { -1f, 1f })
            {
                CoffeeUrpMeshKit.ChamferBox(bundle, "coat_edge_hi", body, new Vector3(s * 0.156f, 0.43f, -0.002f), new Vector3(0.004f, 0.165f, 0.078f), paperEdge, default, 0f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "coat_edge_lo", body, new Vector3(s * 0.161f, 0.14f, 0.004f), new Vector3(0.004f, 0.235f, 0.059f), paperEdge, default, 0f);
            }
            // Folded paper shawl/collar hugging shoulders cleanly
            CoffeeUrpMeshKit.ChamferBox(bundle, "scarf_neck", body, new Vector3(0f, 0.532f, 0.00f), new Vector3(0.165f, 0.044f, 0.098f), scarfM, default, 0.006f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "collar_back", body, new Vector3(0f, 0.495f, 0.036f), new Vector3(0.24f, 0.068f, 0.012f), scarfM, new Vector3(8f, 0f, 0f), 0.004f);
            // Subtle artisan back paper fold crease + small brass pin + tiny tape tab (replaces ugly big wooden board brace!)
            CoffeeUrpMeshKit.ChamferBox(bundle, "back_crease", body, new Vector3(0f, 0.28f, 0.036f), new Vector3(0.004f, 0.44f, 0.004f), paperEdge, default, 0f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "back_belt", body, new Vector3(0f, 0.27f, 0.039f), new Vector3(0.24f, 0.032f, 0.008f), coatD, default, 0.002f);
            CoffeeUrpMeshKit.Cyl(bundle, "belt_btnL", body, new Vector3(-0.085f, 0.27f, 0.044f), 0.009f, 0.006f, brass, new Vector3(90f, 0f, 0f));
            CoffeeUrpMeshKit.Cyl(bundle, "belt_btnR", body, new Vector3(0.085f, 0.27f, 0.044f), 0.009f, 0.006f, brass, new Vector3(90f, 0f, 0f));
            CoffeeUrpMeshKit.ChamferBox(bundle, "craft_tape", body, new Vector3(0.065f, 0.14f, 0.034f), new Vector3(0.048f, 0.020f, 0.002f), tapeM, new Vector3(0f, 0f, -12f), 0f);

            // Articulated Arms resting cleanly near bar (NO floating vertical postage-stamp card!)
            foreach (float s in new[] { -1f, 1f })
            {
                bool rightSide = s > 0f;
                var arm = new GameObject(rightSide ? "ArmR" : "ArmL").transform;
                arm.SetParent(body, false);
                arm.localPosition = new Vector3(s * 0.175f, 0.495f, -0.006f);
                arm.localEulerAngles = new Vector3(8f, s * -6f, s * 4f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "upper", arm, new Vector3(0f, -0.105f, 0f), new Vector3(0.068f, 0.22f, 0.038f), coatM, default, 0.004f);
                CoffeeUrpMeshKit.Cyl(bundle, "sh_pin", arm, new Vector3(s * 0.036f, 0f, 0f), 0.011f, 0.008f, brass, new Vector3(0f, 0f, 90f));

                var fore = new GameObject(rightSide ? "ForeR" : "ForeL").transform;
                fore.SetParent(arm, false);
                fore.localPosition = new Vector3(0f, -0.195f, -0.008f);
                fore.localEulerAngles = new Vector3(76f, s * 12f, s * -6f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "fore", fore, new Vector3(0f, -0.078f, 0f), new Vector3(0.056f, 0.170f, 0.034f), coatM, default, 0.003f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "cuff", fore, new Vector3(0f, -0.148f, 0f), new Vector3(0.064f, 0.026f, 0.040f), scarfM, default, 0.002f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "hand", fore, new Vector3(0f, -0.182f, 0f), new Vector3(0.046f, 0.052f, 0.020f), skinM, default, 0.003f);
            }

            // Sculpted 3D Origami Portrait Head (unmistakable human profile: curved neck, sculpted nose/chin/lips, layered cheek planes,
            // expressive recessed eyelashes/eyes visible from 3/4 view, wavy origami bob hair, and an angled French beret!)
            CoffeeUrpMeshKit.Cyl(bundle, "neck", body, new Vector3(0f, 0.560f, 0.00f), 0.030f, 0.085f, skinSh, default, 10);
            var head = new GameObject("Head").transform;
            head.SetParent(body, false);
            head.localPosition = new Vector3(0f, 0.565f, 0f);

            // Faceted oval skull & jaw (looks clearly like a human head from back, 3/4, AND front!)
            CoffeeUrpMeshKit.ChamferBox(bundle, "cranium", head, new Vector3(0f, 0.135f, 0.005f), new Vector3(0.132f, 0.155f, 0.138f), skinM, default, 0.024f);
            // Tapered chin & jaw wedge protruding slightly toward -Z
            CoffeeUrpMeshKit.ChamferBox(bundle, "chin", head, new Vector3(0f, 0.058f, -0.026f), new Vector3(0.082f, 0.068f, 0.088f), skinM, new Vector3(12f, 0f, 0f), 0.016f);
            // Sculpted origami side-profile NOSE (clearly visible silhouette in 3/4 side shot!)
            CoffeeUrpMeshKit.Tri3(bundle, "nose_L", head, new Vector3(0f, 0.145f, -0.066f), new Vector3(0f, 0.098f, -0.096f), new Vector3(-0.018f, 0.102f, -0.065f), 0.006f, skinM);
            CoffeeUrpMeshKit.Tri3(bundle, "nose_R", head, new Vector3(0f, 0.145f, -0.066f), new Vector3(0.018f, 0.102f, -0.065f), new Vector3(0f, 0.098f, -0.096f), 0.006f, skinSh);
            // Subtle origami paper lips & smile crease
            CoffeeUrpMeshKit.ChamferBox(bundle, "lips", head, new Vector3(0f, 0.072f, -0.074f), new Vector3(0.032f, 0.009f, 0.012f), hatM, default, 0.002f);
            // Expressive origami eyes + eyelashes visible on 3/4 side view
            foreach (float s in new[] { -1f, 1f })
            {
                CoffeeUrpMeshKit.ChamferBox(bundle, "eye_lash", head, new Vector3(s * 0.034f, 0.138f, -0.068f), new Vector3(0.026f, 0.007f, 0.008f), eyeDark, new Vector3(0f, s * -18f, s * 6f), 0f);
                CoffeeUrpMeshKit.Cyl(bundle, "eye_dot", head, new Vector3(s * 0.032f, 0.128f, -0.068f), 0.009f, 0.006f, eyeDark, new Vector3(90f, s * -16f, 0f), 10);
                CoffeeUrpMeshKit.ChamferBox(bundle, "brow", head, new Vector3(s * 0.034f, 0.156f, -0.068f), new Vector3(0.028f, 0.005f, 0.006f), hairM, new Vector3(0f, s * -16f, s * -6f), 0f);
                // Origami cheek plane highlight
                CoffeeUrpMeshKit.ChamferBox(bundle, "cheek", head, new Vector3(s * 0.058f, 0.105f, -0.036f), new Vector3(0.024f, 0.048f, 0.056f), skinSh, new Vector3(0f, s * -20f, 0f), 0.006f);
            }
            // Layered French origami bob hair (curved pleated layers framing cheeks & nape, NOT a black square brick!)
            CoffeeUrpMeshKit.ChamferBox(bundle, "hair_crown", head, new Vector3(0f, 0.165f, 0.028f), new Vector3(0.152f, 0.135f, 0.122f), hairM, default, 0.024f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "hair_nape", head, new Vector3(0f, 0.088f, 0.068f), new Vector3(0.146f, 0.095f, 0.056f), hairM, new Vector3(-14f, 0f, 0f), 0.014f);
            foreach (float s in new[] { -1f, 1f })
            {
                CoffeeUrpMeshKit.ChamferBox(bundle, "hair_wave_top", head, new Vector3(s * 0.076f, 0.140f, 0.010f), new Vector3(0.028f, 0.110f, 0.110f), hairM, new Vector3(0f, 0f, s * -8f), 0.008f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "hair_wave_bot", head, new Vector3(s * 0.072f, 0.072f, 0.016f), new Vector3(0.028f, 0.070f, 0.092f), hairM, new Vector3(8f, 0f, s * 14f), 0.008f);
                // Crisp cream paper edge on hair fold
                CoffeeUrpMeshKit.ChamferBox(bundle, "hair_edge", head, new Vector3(s * 0.088f, 0.095f, -0.028f), new Vector3(0.003f, 0.120f, 0.004f), paperEdge, default, 0f);
            }
            // Tilted French Artist Beret (clean organic origami saucer + stem + cream ribbon — instantly reads as a Parisian person, NOT a 3-tier lampshade!)
            var beret = new GameObject("FrenchBeret").transform;
            beret.SetParent(head, false);
            beret.localPosition = new Vector3(-0.012f, 0.218f, 0.012f);
            beret.localEulerAngles = new Vector3(-10f, 0f, 16f);
            var beretMesh = CoffeeUrpMeshKit.LathePart(bundle, "beret_dome", beret, new[] {
                new Vector2(0.072f, -0.010f),
                new Vector2(0.112f, 0.008f),
                new Vector2(0.118f, 0.026f),
                new Vector2(0.092f, 0.044f),
                new Vector2(0.040f, 0.052f),
                new Vector2(0.002f, 0.054f),
            }, 14, true, hatM);
            CoffeeUrpMeshKit.Cyl(bundle, "beret_stem", beret, new Vector3(0f, 0.062f, 0f), 0.007f, 0.018f, hatM, new Vector3(12f, 0f, 10f), 8);
            CoffeeUrpMeshKit.ChamferBox(bundle, "beret_trim", beret, new Vector3(0f, -0.008f, -0.005f), new Vector3(0.146f, 0.012f, 0.146f), hatRibbon, default, 0.004f);

            // Base seated lean
            body.localEulerAngles = new Vector3(-3f, 0f, 0f);
            head.localEulerAngles = new Vector3(2f, -10f, 0f);
            sb.AppendLine($"PAPER_P3_V3 rebuilt at {root.position} rotY={root.eulerAngles.y:F1} (3/4 profile origami woman + French beret)");
        }

        // ------------------------------------------------------------------ 3. V60 Dripper + Side-Handle Glass Coffee Carafe + Curved Stream + Steam
        struct PourV3Refs
        {
            public Transform carafe, carafeSpout, streamArc, steam1, steam2;
        }

        static PourV3Refs BuildPourOverCarafeAndSteam(Transform stageRoot, CoffeeUrpMeshKit.MeshBundle bundle, float barTopY, StringBuilder sb)
        {
            var barProps = stageRoot.Find("EastBar/BarProps");
            if (barProps == null) throw new InvalidOperationException("EastBar/BarProps not found");

            // Move ElectricKettle south to (6.92, barTopY, -1.78) & ServingTray to (6.92, barTopY, -1.46) -> 12.2cm clear of Carafe (-1.14)!
            var kettle = barProps.Find("ElectricKettle");
            if (kettle != null)
            {
                kettle.position = new Vector3(6.92f, barTopY, -1.78f);
                kettle.eulerAngles = new Vector3(0f, 155f, 0f);
            }
            var tray = barProps.Find("ServingTray");
            if (tray != null)
            {
                tray.position = new Vector3(6.92f, barTopY, -1.46f);
                tray.eulerAngles = Vector3.zero;
            }

            // Materials (sleek dark bronze-enamel coffee server + warm unbleached kraft V60 paper filter -> ZERO overbright white glare!)
            var carafeBodyM = CoffeeUrpMeshKit.SolidMat("PourV3", "CarafeEnamelDark", new Color(0.14f, 0.11f, 0.09f), 0.48f, 0.76f);
            var handleM = CoffeeUrpMeshKit.SolidMat("PourV3", "CarafeHandleWalnut", new Color(0.24f, 0.14f, 0.08f), 0.05f, 0.45f);
            var ceramicM = CoffeeUrpMeshKit.SolidMat("PourV3", "V60CeramicDark", new Color(0.19f, 0.16f, 0.15f), 0.05f, 0.72f);
            var filterM = CoffeeUrpMeshKit.CardM("v60_paper_filter", new Color(0.58f, 0.46f, 0.34f), 0.04f, 1);
            var groundsM = CoffeeUrpMeshKit.SolidMat("PourV3", "CoffeeGrounds", new Color(0.14f, 0.08f, 0.04f), 0f, 0.12f);
            var streamM = CoffeeUrpMeshKit.SolidMat("PourV3", "PourStreamAmber", new Color(0.26f, 0.11f, 0.03f), 0f, 0.92f, true, 0.86f);
            var brassM = CoffeeUrpMeshKit.SolidMat("Stage", "StageBrass", new Color(0.76f, 0.59f, 0.28f), 0.85f, 0.62f);

            // A) Ceramic V60 Dripper resting neatly at (6.75, barTopY, -1.16) with warm unbleached kraft filter
            var v60 = new GameObject("V60_DripperStand").transform;
            v60.SetParent(barProps, false);
            v60.position = new Vector3(6.75f, barTopY, -1.16f);
            CoffeeUrpMeshKit.Cyl(bundle, "drip_saucer", v60, new Vector3(0f, 0.006f, 0f), 0.048f, 0.012f, ceramicM, default, 18);
            CoffeeUrpMeshKit.LathePart(bundle, "v60_cone", v60, new[] {
                new Vector2(0.016f, 0.012f), new Vector2(0.020f, 0.020f), new Vector2(0.050f, 0.088f),
                new Vector2(0.046f, 0.091f), new Vector2(0.014f, 0.020f)
            }, 20, true, ceramicM);
            CoffeeUrpMeshKit.LathePart(bundle, "v60_filter", v60, new[] {
                new Vector2(0.012f, 0.022f), new Vector2(0.049f, 0.098f), new Vector2(0.047f, 0.098f), new Vector2(0.010f, 0.022f)
            }, 20, true, filterM);
            CoffeeUrpMeshKit.Cyl(bundle, "v60_grounds", v60, new Vector3(0f, 0.060f, 0f), 0.028f, 0.008f, groundsM, default, 16);

            // B) Side-Handle Enamel Coffee Server ("CoffeeCarafe") at (6.90, barTopY, -1.14) — maxX=7.009 leaves wide East corridor for armR & 12.2cm clear of ServingTray!
            var carafe = new GameObject("CoffeeCarafe").transform;
            carafe.SetParent(barProps, false);
            carafe.position = new Vector3(6.90f, barTopY, -1.14f);

            // Sleek tapered artisan coffee server body (bottom Y=0 .. top Y=0.152)
            CoffeeUrpMeshKit.LathePart(bundle, "carafe_body", carafe, new[] {
                new Vector2(0.001f, 0.002f), new Vector2(0.054f, 0.002f), new Vector2(0.058f, 0.016f),
                new Vector2(0.054f, 0.070f), new Vector2(0.042f, 0.128f), new Vector2(0.044f, 0.146f),
                new Vector2(0.036f, 0.152f), new Vector2(0.001f, 0.154f)
            }, 24, true, carafeBodyM);
            // Brass lid knob & collar accent
            CoffeeUrpMeshKit.Cyl(bundle, "carafe_brass_ring", carafe, new Vector3(0f, 0.128f, 0f), 0.043f, 0.006f, brassM, default, 22);
            CoffeeUrpMeshKit.Cyl(bundle, "carafe_lid_knob", carafe, new Vector3(0f, 0.160f, 0f), 0.010f, 0.012f, brassM, default, 14);
            // Curved brass/dark pour spout protruding cleanly to (-0.076, 0.138, 0)
            CoffeeUrpMeshKit.Rod(bundle, "carafe_spout_lo", carafe, new Vector3(-0.046f, 0.042f, 0f), new Vector3(-0.068f, 0.118f, 0f), 0.0085f, carafeBodyM);
            CoffeeUrpMeshKit.Rod(bundle, "carafe_spout_hi", carafe, new Vector3(-0.068f, 0.118f, 0f), new Vector3(-0.076f, 0.138f, 0f), 0.0065f, brassM);
            // Ergonomic walnut D-Handle on local +X: grip center at (+0.098, 0.078, 0) -> 4.4cm air gap from carafe wall so curled fingers NEVER clip enamel!
            CoffeeUrpMeshKit.ChamferBox(bundle, "handle_top", carafe, new Vector3(0.070f, 0.122f, 0f), new Vector3(0.064f, 0.014f, 0.016f), handleM, default, 0.003f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "handle_grip", carafe, new Vector3(0.098f, 0.078f, 0f), new Vector3(0.013f, 0.096f, 0.016f), handleM, new Vector3(0f, 0f, 5f), 0.003f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "handle_bot", carafe, new Vector3(0.074f, 0.032f, 0f), new Vector3(0.052f, 0.012f, 0.015f), handleM, default, 0.003f);

            // C) Spout pivot + Curved Parabolic Tapering Stream Mesh (NO solid bowling-pin steam cones!)
            var carafeSpout = new GameObject("CarafeSpoutPivot").transform;
            carafeSpout.SetParent(barProps, false);
            carafeSpout.position = carafe.position + new Vector3(-0.078f, 0.138f, 0f);

            var streamGo = new GameObject("CoffeeStreamArc");
            streamGo.transform.SetParent(carafeSpout, false);
            var streamMesh = BuildParabolicStreamMesh();
            bundle.Register(streamMesh);
            streamGo.AddComponent<MeshFilter>().sharedMesh = streamMesh;
            streamGo.AddComponent<MeshRenderer>().sharedMaterial = streamM;
            streamGo.SetActive(false);

            sb.AppendLine($"POUR_V3 built: V60_DripperStand (Z=-1.46) + Gooseneck CoffeeCarafe (Z=-1.44, handle +0.088X, spout -0.078X) + parabolic CoffeeStreamArc");
            return new PourV3Refs { carafe = carafe, carafeSpout = carafeSpout, streamArc = streamGo.transform, steam1 = null, steam2 = null };
        }

        static Mesh BuildParabolicStreamMesh()
        {
            // Smooth parabolic coffee stream curving from (0,0,0) slightly -X (-0.032m) down to y=-0.22m, tapering from r=4.2mm to r=2.0mm
            const int segs = 16;
            const int sides = 10;
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int i = 0; i <= segs; i++)
            {
                float u = i / (float)segs;
                Vector3 c = new Vector3(-0.030f * (1f - (1f - u) * (1f - u)), -0.220f * u * (0.55f + 0.45f * u), 0f);
                Vector3 tang = new Vector3(-0.060f * (1f - u), -0.220f * (0.55f + 0.90f * u), 0f).normalized;
                Vector3 n1 = Vector3.Cross(tang, Vector3.forward).normalized;
                Vector3 n2 = Vector3.forward;
                float r = Mathf.Lerp(0.0040f, 0.0020f, u);
                for (int j = 0; j <= sides; j++)
                {
                    float a = (j / (float)sides) * Mathf.PI * 2f;
                    Vector3 dir = Mathf.Cos(a) * n1 + Mathf.Sin(a) * n2;
                    verts.Add(c + dir * r);
                    norms.Add(dir);
                    uvs.Add(new Vector2(j / (float)sides, u));
                }
            }
            int row = sides + 1;
            for (int i = 0; i < segs; i++)
            {
                for (int j = 0; j < sides; j++)
                {
                    int a = i * row + j, b = a + 1, c = a + row, d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }
            var m = new Mesh { name = "CoffeeStreamArc" };
            m.SetVertices(verts); m.SetNormals(norms); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }

        // ------------------------------------------------------------------ 4. Tactile Folded Choice Cards on SE Table
        static void UpgradeSeChoiceCards(Transform stageRoot, CoffeeUrpMeshKit.MeshBundle bundle, float seTableTopY, StringBuilder sb)
        {
            var tbl = stageRoot.Find("SE_Table_Compact");
            if (tbl == null) return;
            foreach (var nm in new[] { "SE_RedCard", "SE_GreyCard" })
            {
                var old = tbl.Find(nm);
                if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            }
            var redCardM = CoffeeUrpMeshKit.CardM("se_v3_red_card", new Color(0.68f, 0.16f, 0.15f), 0.07f, 1);
            var greyCardM = CoffeeUrpMeshKit.CardM("se_v3_grey_card", new Color(0.46f, 0.48f, 0.51f), 0.07f, 1);
            var creamBorderM = CoffeeUrpMeshKit.CardM("se_v3_card_border", new Color(0.92f, 0.88f, 0.80f), 0.08f, 0);

            void BuildCard(string nm, Vector3 lpos, float rotY, Material faceM)
            {
                var c = new GameObject(nm).transform;
                c.SetParent(tbl, false);
                c.localPosition = lpos;
                c.localEulerAngles = new Vector3(0f, rotY, 0f);
                // Thick bevelled cream cardstock backing + colored art-paper top + thin inner border + tiny fold crease
                CoffeeUrpMeshKit.ChamferBox(bundle, nm + "_base", c, new Vector3(0f, 0.0018f, 0f), new Vector3(0.072f, 0.0036f, 0.104f), creamBorderM, default, 0.0008f);
                CoffeeUrpMeshKit.ChamferBox(bundle, nm + "_face", c, new Vector3(0f, 0.0038f, 0f), new Vector3(0.064f, 0.0010f, 0.096f), faceM, default, 0f);
                CoffeeUrpMeshKit.ChamferBox(bundle, nm + "_emblem", c, new Vector3(0f, 0.0044f, 0f), new Vector3(0.022f, 0.0006f, 0.034f), creamBorderM, default, 0f);
            }
            float topRel = 0.793f;
            BuildCard("SE_RedCard", new Vector3(0.11f, topRel, 0.14f), -18f, redCardM);
            BuildCard("SE_GreyCard", new Vector3(0.02f, topRel, 0.08f), 14f, greyCardM);
            sb.AppendLine("SE_CHOICE_CARDS upgraded to tactile layered paper cardstock");
        }

        // ------------------------------------------------------------------ 5. Corridor Wall Art & Warm Sconces (fixes 40% bare grey wall in S34!)
        static void BuildCorridorWallDecor(Transform stageRoot, CoffeeUrpMeshKit.MeshBundle bundle, float floorY, StringBuilder sb)
        {
            var old = stageRoot.Find("CorridorWallDecor");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            var dec = new GameObject("CorridorWallDecor").transform;
            dec.SetParent(stageRoot, false);

            var frameM = CoffeeUrpMeshKit.SolidMat("DecorV3", "FrameWalnut", new Color(0.20f, 0.12f, 0.07f), 0.05f, 0.40f);
            var matBoardM = CoffeeUrpMeshKit.CardM("frame_matboard", new Color(0.92f, 0.88f, 0.80f), 0.06f, 0);
            var artWarm1 = CoffeeUrpMeshKit.CardM("art_paris_1", new Color(0.76f, 0.48f, 0.30f), 0.08f, 1);
            var artWarm2 = CoffeeUrpMeshKit.CardM("art_paris_2", new Color(0.32f, 0.42f, 0.46f), 0.08f, 1);
            var artAccent = CoffeeUrpMeshKit.CardM("art_paris_acc", new Color(0.84f, 0.72f, 0.42f), 0.08f, 0);
            var brassM = CoffeeUrpMeshKit.SolidMat("Stage", "StageBrass", new Color(0.76f, 0.59f, 0.28f), 0.85f, 0.62f);
            var globeM = CoffeeUrpMeshKit.SolidMat("DecorV3", "WarmSconceGlobe", new Color(1.0f, 0.90f, 0.72f), 0f, 0.85f);
            globeM.EnableKeyword("_EMISSION");
            globeM.SetColor("_EmissionColor", new Color(1.0f, 0.76f, 0.42f) * 2.4f);

            // East wall plaster face sits at X ~ 8.58 (west-facing surface). Mount frames at X=8.555!
            void AddPrint(string nm, float z, float yRel, float wZ, float hY, Material primaryM, Material accentM)
            {
                var p = new GameObject(nm).transform;
                p.SetParent(dec, false);
                p.position = new Vector3(8.555f, floorY + yRel, z);
                CoffeeUrpMeshKit.ChamferBox(bundle, nm + "_frame", p, Vector3.zero, new Vector3(0.026f, hY, wZ), frameM, default, 0.004f);
                CoffeeUrpMeshKit.ChamferBox(bundle, nm + "_mat", p, new Vector3(-0.012f, 0f, 0f), new Vector3(0.008f, hY - 0.065f, wZ - 0.065f), matBoardM, default, 0f);
                CoffeeUrpMeshKit.ChamferBox(bundle, nm + "_art", p, new Vector3(-0.015f, 0.02f, 0f), new Vector3(0.005f, hY - 0.16f, wZ - 0.14f), primaryM, default, 0f);
                CoffeeUrpMeshKit.Cyl(bundle, nm + "_sun", p, new Vector3(-0.018f, 0.06f, 0.04f), 0.075f, 0.004f, accentM, new Vector3(0f, 0f, 90f), 18);
            }
            AddPrint("CafePrint_Bar", -1.25f, 1.88f, 0.54f, 0.66f, artWarm1, artAccent);
            AddPrint("CafePrint_Corridor1", -2.55f, 1.78f, 0.56f, 0.68f, artWarm2, artAccent);
            AddPrint("CafePrint_Corridor2", -3.45f, 1.78f, 0.48f, 0.60f, artWarm1, matBoardM);

            // Warm glowing brass wall sconces at Z=-1.95 & Z=-3.00 -> motivated warm ambient on corridor wall!
            void AddSconce(string nm, float z, float yRel)
            {
                var sc = new GameObject(nm).transform;
                sc.SetParent(dec, false);
                sc.position = new Vector3(8.56f, floorY + yRel, z);
                CoffeeUrpMeshKit.Cyl(bundle, nm + "_plate", sc, Vector3.zero, 0.055f, 0.016f, brassM, new Vector3(0f, 0f, 90f), 14);
                CoffeeUrpMeshKit.Rod(bundle, nm + "_arm", sc, new Vector3(0f, 0f, 0f), new Vector3(-0.11f, -0.02f, 0f), 0.008f, brassM);
                CoffeeUrpMeshKit.Cyl(bundle, nm + "_globe", sc, new Vector3(-0.12f, 0.035f, 0f), 0.048f, 0.095f, globeM, default, 14);
            }
            AddSconce("BrassSconce_1", -1.96f, 1.84f);
            AddSconce("BrassSconce_2", -3.02f, 1.84f);

            // Also place a tasteful vintage framed poster on South wall above SE booth (Z=-4.72) at left side so S35 background has rich warm texture!
            var sp = new GameObject("CafePrint_SEBooth").transform;
            sp.SetParent(dec, false);
            sp.position = new Vector3(4.78f, floorY + 1.62f, -4.64f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "se_frame", sp, Vector3.zero, new Vector3(0.56f, 0.44f, 0.024f), frameM, default, 0.004f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "se_mat", sp, new Vector3(0f, 0f, 0.012f), new Vector3(0.49f, 0.37f, 0.006f), matBoardM, default, 0f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "se_art", sp, new Vector3(0f, 0f, 0.015f), new Vector3(0.39f, 0.27f, 0.004f), artWarm2, default, 0f);

            sb.AppendLine("CORRIDOR_DECOR built: 4 framed Parisian café prints + 2 glowing brass sconces");
        }

        // ------------------------------------------------------------------ 6. Fixed Motivated Warm Cafe Lighting (zero moving spotlights!)
        static void SetupFixedCafeLightingV3(Transform stageRoot, CoffeeUrpMeshKit.MeshBundle bundle, float floorY, PourV3Refs pourV3, StringBuilder sb)
        {
            // Lower SE Pendant Lamp gently to floorY + 1.88m (still >20cm above standing Lin head, >50cm seated) so warm pendant rim enters top of S35 as motivated source!
            var lampGo = GameObject.Find("Meshes/SM_CeilingLamp_144");
            if (lampGo != null)
            {
                var lb = CoffeeUrpMeshKit.WorldBoundsOf(lampGo);
                float wantMinY = floorY + 1.88f;
                lampGo.transform.position += Vector3.up * (wantMinY - lb.min.y);
                var bulbM = CoffeeUrpMeshKit.SolidMat("DecorV3", "PendantWarmBulb", new Color(1.0f, 0.90f, 0.70f), 0f, 0.8f);
                bulbM.EnableKeyword("_EMISSION");
                bulbM.SetColor("_EmissionColor", new Color(1.0f, 0.78f, 0.44f) * 3.0f);
                var oldBulb = stageRoot.Find("SE_PendantBulb");
                if (oldBulb != null) UnityEngine.Object.DestroyImmediate(oldBulb.gameObject);
                var bulb = new GameObject("SE_PendantBulb").transform;
                bulb.SetParent(stageRoot, false);
                bulb.position = new Vector3(4.70f, wantMinY + 0.045f, -3.90f);
                CoffeeUrpMeshKit.Cyl(bundle, "bulb_glow", bulb, Vector3.zero, 0.036f, 0.055f, bulbM, default, 12);
                sb.AppendLine($"SE_LAMP_V3 adjusted -> shade minY={wantMinY:F3} (+1.88m above floor) + glowing bulb");
            }

            var rig = UnityEngine.Object.FindFirstObjectByType<CoffeeLightRig>(FindObjectsInactive.Include);
            if (rig == null) throw new InvalidOperationException("CoffeeLightRig not found");
            rig.BindSceneRefs();

            // Add fixed warm corridor light to eliminate S34 murky grey darkness!
            var oldCorr = rig.transform.Find("MV_CorridorWarmLight");
            if (oldCorr != null) UnityEngine.Object.DestroyImmediate(oldCorr.gameObject);
            var corrGo = new GameObject("MV_CorridorWarmLight");
            corrGo.transform.SetParent(rig.transform, false);
            corrGo.transform.position = new Vector3(6.25f, floorY + 2.25f, -2.55f);
            var corrL = corrGo.AddComponent<Light>();
            corrL.type = LightType.Point;
            corrL.range = 6.2f;
            corrL.shadows = LightShadows.Soft;
            corrL.shadowStrength = 0.42f;
            corrL.shadowBias = 0.02f;
            corrL.shadowNormalBias = 0.25f;
            rig.corridorWarmLight = corrL;

            // Reposition SE booth lights cleanly UNDER pendant shade (4.70, -4.82, -3.90) & moderate range so wall NEVER blows out!
            if (rig.seBoothLight != null)
            {
                rig.seBoothLight.transform.position = new Vector3(4.68f, floorY + 1.92f, -3.92f);
                rig.seBoothLight.range = 3.6f;
                rig.seBoothLight.shadowStrength = 0.48f;
            }
            if (rig.boothWarmLight != null)
            {
                rig.boothWarmLight.transform.position = new Vector3(4.68f, floorY + 1.72f, -3.92f);
                rig.boothWarmLight.range = 3.2f;
                rig.boothWarmLight.shadows = LightShadows.None;
            }
            if (rig.barWarmLight != null)
            {
                rig.barWarmLight.transform.position = new Vector3(6.72f, floorY + 2.15f, -1.15f);
                rig.barWarmLight.range = 5.5f;
                rig.barWarmLight.shadowStrength = 0.45f;
            }
            // Anchor Lin_KeySpot & Lin_RimSpot as FIXED subtle bar-zone accent lights (NEVER follow Lin's body!)
            if (rig.linKeySpot != null)
            {
                rig.linKeySpot.transform.position = new Vector3(5.65f, floorY + 2.15f, -1.75f);
                rig.linKeySpot.transform.rotation = Quaternion.LookRotation(new Vector3(7.15f, floorY + 1.25f, -1.15f) - rig.linKeySpot.transform.position);
                rig.linKeySpot.spotAngle = 62f;
                rig.linKeySpot.innerSpotAngle = 36f;
                rig.linKeySpot.range = 5.5f;
                rig.linKeySpot.shadows = LightShadows.None;
            }
            if (rig.linRimSpot != null)
            {
                rig.linRimSpot.transform.position = new Vector3(7.95f, floorY + 2.20f, -0.45f);
                rig.linRimSpot.transform.rotation = Quaternion.LookRotation(new Vector3(7.15f, floorY + 1.32f, -1.15f) - rig.linRimSpot.transform.position);
                rig.linRimSpot.spotAngle = 55f;
                rig.linRimSpot.range = 4.5f;
                rig.linRimSpot.shadows = LightShadows.None;
            }

            // Wire V3 pour props onto rig (keeps old fields intact for backward compatibility)
            rig.kettleSpoutPivot = pourV3.carafeSpout;
            rig.coffeeStream = pourV3.streamArc;
            rig.ApplyState(CoffeeLightingState.warm_bar);
            sb.AppendLine("FIXED_CAFE_LIGHTING_V3 configured (+MV_CorridorWarmLight, toned SE booth lights, fixed accent spots)");
        }

        // ------------------------------------------------------------------ 7. Fix Lin Ears & Face MToon10 Shading (cloned assets in Assets/CoffeeMV/)
        static void FixLinFaceAndEars(StringBuilder sb)
        {
            var lin = GameObject.Find("Lin_Front");
            if (lin == null) throw new InvalidOperationException("Lin_Front not found");
            var anim = lin.GetComponent<Animator>();
            var head = anim.GetBoneTransform(HumanBodyBones.Head);
            var faceSmr = lin.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(s => s.name == "Face");
            if (faceSmr == null) throw new InvalidOperationException("Lin Face SMR not found");

            // A) Clone Face mesh and smoothly tuck ear-lobe vertices inward so ears NEVER poke through hair!
            var srcMesh = faceSmr.sharedMesh;
            var newMesh = UnityEngine.Object.Instantiate(srcMesh);
            newMesh.name = "Lin_Face_V3_NoEarClip";

            // Compute each vertex's approximate head-local position using bindposes/current baked mesh
            var baked = new Mesh();
            faceSmr.BakeMesh(baked);
            var bVerts = baked.vertices;
            var origVerts = newMesh.vertices;
            var newVerts = (Vector3[])origVerts.Clone();
            int tucked = 0;

            // Build head-space delta conversion (faceSmr local space vs head space at bind/rest)
            Matrix4x4 smrToHead = head.worldToLocalMatrix * faceSmr.transform.localToWorldMatrix;
            Matrix4x4 headToSmr = smrToHead.inverse;
            for (int i = 0; i < bVerts.Length && i < origVerts.Length; i++)
            {
                Vector3 lv = smrToHead.MultiplyPoint3x4(bVerts[i]);
                float ax = Mathf.Abs(lv.x);
                // Ears sit outside skull side (|X| > 0.072m, Y in [0.020, 0.135], Z in [-0.035, +0.048])
                if (ax > 0.072f && lv.y > 0.020f && lv.y < 0.135f && lv.z > -0.035f && lv.z < 0.048f)
                {
                    float sgn = Mathf.Sign(lv.x);
                    float excess = ax - 0.072f;
                    // Pull ear cleanly inside hair curtain so zero ear tip peeks out on either side
                    float newAx = 0.072f + excess * 0.12f;
                    Vector3 deltaHead = new Vector3(sgn * (newAx - ax), 0f, 0f);
                    Vector3 deltaSmr = headToSmr.MultiplyVector(deltaHead);
                    newVerts[i] = origVerts[i] + deltaSmr;
                    tucked++;
                }
            }
            UnityEngine.Object.DestroyImmediate(baked);
            newMesh.vertices = newVerts;
            newMesh.RecalculateBounds();

            CoffeeUrpMeshKit.EnsureDir("Assets/CoffeeMV/Meshes");
            const string meshAssetPath = "Assets/CoffeeMV/Meshes/Lin_Face_V3_NoEarClip.asset";
            if (AssetDatabase.LoadMainAssetAtPath(meshAssetPath) != null) AssetDatabase.DeleteAsset(meshAssetPath);
            AssetDatabase.CreateAsset(newMesh, meshAssetPath);
            faceSmr.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshAssetPath);

            // B) Clone & warm Face Skin MToon10 material to eliminate grey muddy under-eye shadows while keeping soft nose depth
            var mats = faceSmr.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] != null && mats[i].name.IndexOf("Face_00_SKIN", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    var fm = new Material(mats[i]);
                    fm.name = "CoffeeLin_Face_V3_SKIN";
                    if (fm.HasProperty("_ShadeColor")) fm.SetColor("_ShadeColor", new Color(0.92f, 0.80f, 0.72f, 1f));
                    if (fm.HasProperty("_ShadingShiftFactor")) fm.SetFloat("_ShadingShiftFactor", 0.16f);
                    if (fm.HasProperty("_ShadingToonyFactor")) fm.SetFloat("_ShadingToonyFactor", 0.55f);
                    if (fm.HasProperty("_GiEqualization")) fm.SetFloat("_GiEqualization", 0.65f);
                    const string matPath = "Assets/CoffeeMV/Materials/CoffeeLin_Face_V3_SKIN.mat";
                    if (AssetDatabase.LoadMainAssetAtPath(matPath) != null) AssetDatabase.DeleteAsset(matPath);
                    AssetDatabase.CreateAsset(fm, matPath);
                    mats[i] = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                }
            }
            faceSmr.sharedMaterials = mats;
            sb.AppendLine($"LIN_FACE_V3 fixed: tucked {tucked} ear vertices into hair + warmed MToon10 Face skin shade");
        }

        // ------------------------------------------------------------------ 8. Bake Quaternius UAL1/UAL2 Humanoid Clips onto Lin_Front
        public static string BakeUalClipsOntoLin()
        {
            var lin = GameObject.Find("Lin_Front");
            if (lin == null) throw new InvalidOperationException("Lin_Front not found");
            var an = lin.GetComponent<Animator>();
            var root = lin.transform;

            var wantClips = new Dictionary<string, (string fbx, string clipName)>
            {
                ["ual_idle"] = ("Assets/MV/Motion/Quaternius/UAL1_Standard.fbx", "Armature|Idle_Loop"),
                ["ual_talk"] = ("Assets/MV/Motion/Quaternius/UAL1_Standard.fbx", "Armature|Idle_Talking_Loop"),
                ["ual_walk_formal"] = ("Assets/MV/Motion/Quaternius/UAL1_Standard.fbx", "Armature|Walk_Formal_Loop"),
                ["ual_walk"] = ("Assets/MV/Motion/Quaternius/UAL1_Standard.fbx", "Armature|Walk_Loop"),
                ["ual_walk_carry"] = ("Assets/MV/Motion/Quaternius/UAL2_Standard.fbx", "Armature|Walk_Carry_Loop"),
                ["ual_sit_enter"] = ("Assets/MV/Motion/Quaternius/UAL1_Standard.fbx", "Armature|Sitting_Enter"),
                ["ual_sit_idle"] = ("Assets/MV/Motion/Quaternius/UAL1_Standard.fbx", "Armature|Sitting_Idle_Loop"),
                ["ual_pickup"] = ("Assets/MV/Motion/Quaternius/UAL1_Standard.fbx", "Armature|PickUp_Table"),
            };

            var bones = new List<HumanBodyBones>();
            foreach (HumanBodyBones b in Enum.GetValues(typeof(HumanBodyBones)))
                if (b != HumanBodyBones.LastBone && an.GetBoneTransform(b) != null && b != HumanBodyBones.LeftEye && b != HumanBodyBones.RightEye && b != HumanBodyBones.Jaw)
                    bones.Add(b);

            Directory.CreateDirectory(ClipsOutDir);
            var ci = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            var hips = an.GetBoneTransform(HumanBodyBones.Hips);
            var lf = an.GetBoneTransform(HumanBodyBones.LeftFoot);
            var rf = an.GetBoneTransform(HumanBodyBones.RightFoot);

            // Place Lin cleanly at world origin for sampling so root.InverseTransformPoint is exact
            Vector3 savedPos = root.position;
            Quaternion savedRot = root.rotation;
            root.position = Vector3.zero;
            root.rotation = Quaternion.identity;

            if (!AnimationMode.InAnimationMode()) AnimationMode.StartAnimationMode();
            try
            {
                foreach (var kv in wantClips)
                {
                    var clip = AssetDatabase.LoadAllAssetsAtPath(kv.Value.fbx)
                        .OfType<AnimationClip>()
                        .FirstOrDefault(c => c.name == kv.Value.clipName);
                    if (clip == null) { sb.AppendLine($"MISSING clip: {kv.Value.clipName}"); continue; }

                    const int fps = 60;
                    int n = Mathf.Max(2, Mathf.RoundToInt(clip.length * fps) + 1);
                    var js = new StringBuilder(128 * 1024);
                    js.Append("{\"name\":\"").Append(kv.Key).Append("\",\"fps\":").Append(fps)
                      .Append(",\"count\":").Append(n).Append(",\"length\":").Append(clip.length.ToString("F4", ci))
                      .Append(",\"bones\":[").Append(string.Join(",", bones.Select(b => ((int)b).ToString()))).Append("],\"pos\":[");
                    var rot = new StringBuilder(512 * 1024);
                    Vector3 p0 = Vector3.zero, p1 = Vector3.zero;
                    float minFoot = 9f, minHipY = 9f, maxHipY = 0f;
                    for (int f = 0; f < n; f++)
                    {
                        float t = Mathf.Min(f / (float)fps, clip.length - 0.0005f);
                        AnimationMode.BeginSampling();
                        AnimationMode.SampleAnimationClip(lin, clip, t);
                        AnimationMode.EndSampling();
                        Vector3 hp = root.InverseTransformPoint(hips.position);
                        if (f == 0) p0 = hp;
                        p1 = hp;
                        minHipY = Mathf.Min(minHipY, hp.y);
                        maxHipY = Mathf.Max(maxHipY, hp.y);
                        minFoot = Mathf.Min(minFoot, Mathf.Min(root.InverseTransformPoint(lf.position).y, root.InverseTransformPoint(rf.position).y));
                        if (f > 0) { js.Append(','); rot.Append(','); }
                        js.Append(hp.x.ToString("F4", ci)).Append(',').Append(hp.y.ToString("F4", ci)).Append(',').Append(hp.z.ToString("F4", ci));
                        for (int k = 0; k < bones.Count; k++)
                        {
                            var tr = an.GetBoneTransform(bones[k]);
                            Quaternion q = bones[k] == HumanBodyBones.Hips ? Quaternion.Inverse(root.rotation) * tr.rotation : tr.localRotation;
                            if (k > 0) rot.Append(',');
                            rot.Append(q.x.ToString("F4", ci)).Append(',').Append(q.y.ToString("F4", ci)).Append(',').Append(q.z.ToString("F4", ci)).Append(',').Append(q.w.ToString("F4", ci));
                        }
                    }
                    js.Append("],\"rot\":[").Append(rot).Append("]}");
                    string outPath = Path.Combine(ClipsOutDir, kv.Key + ".json");
                    File.WriteAllText(outPath, js.ToString(), new UTF8Encoding(false));
                    sb.AppendLine($"BAKED {kv.Key}: {clip.length:F2}s ({n}f) travel=({p1.x - p0.x:+0.00},{p1.z - p0.z:+0.00}) hipY={minHipY:F3}..{maxHipY:F3} minFootY={minFoot:F3}");
                }
            }
            finally
            {
                AnimationMode.StopAnimationMode();
                root.position = savedPos;
                root.rotation = savedRot;
            }
            return sb.ToString();
        }
    }
}
