using System;
using System.Collections.Generic;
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
    /// Phase 2 Idempotent Scene Builder (CoffeeShop_MV.unity):
    /// Clones CoffeeShop_Lin.unity strictly without modifying source scenes,
    /// parses layout_spec_v2.json as single source of truth, builds East double-row bar,
    /// replaces SE booth table + raises SE lamp to +2.15m, lands 4 stacked chairs & pulls P4/P5/P6 chairs -0.22m,
    /// places 12 Poly Haven CC0 assets + 2 independent tea_set cups + 6 seated French origami paper customers,
    /// repositions Lin_Front to MarkC_EastStage and sets up CoffeeLightRig.
    /// </summary>
    public static class CoffeeMvSceneBuilder
    {
        public const string SourceScenePath = "Assets/CoffeeMV/Scenes/CoffeeShop_Lin.unity";
        public const string TargetScenePath = "Assets/CoffeeMV/Scenes/CoffeeShop_MV.unity";
        public static string LayoutSpecFile => File.Exists(System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath, "..", "..", "work/geo/layout_spec_v2.json"))) ? System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath, "..", "..", "work/geo/layout_spec_v2.json")) : System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath, "..", "..", "docs/data/layout_spec_v2.json"));

        [Serializable] class Box2 { public float minX, maxX, minZ, maxZ, topH, kneeRecessMinX; }
        [Serializable] class LampInfo { public float x, z, oldMinYRel, newMinYRel; }
        [Serializable] class UnstackedSpec { public string name; public float[] box; public float yaw; public float unity_rotY; }
        [Serializable] class IndoorDecorSpec { public string name; public string model; public float x, z, rotY, height; }
        [Serializable] class StoolSpec { public string name; public float x, z, r, seatY; }
        [Serializable] class MarkSpec { public string id; public float x, z, yaw; }
        [Serializable] class GapDict { public float P1, P2, P3, P4, P5, P6; }
        [Serializable]
        class LayoutSpecRoot
        {
            public float floorY;
            public Box2 bar_front;
            public Box2 bar_back;
            public Box2 se_table_compact;
            public LampInfo se_lamp_raised_m;
            public List<UnstackedSpec> unstacked_chairs;
            public List<IndoorDecorSpec> indoor_decor;
            public List<StoolSpec> stools;
            public List<MarkSpec> lin_marks;
            public GapDict customer_table_edge_gaps;
            public List<PaperCustomerSpec> paper_customers;
        }

        [MenuItem("CoffeeMV/Phase2 Build Scene")]
        public static void BuildMenu() => Debug.Log(BuildAll());

        public static string BuildAll()
        {
            var sb = new StringBuilder();
            CoffeeUrpMeshKit.ClearCaches();

            if (!File.Exists(LayoutSpecFile))
                throw new FileNotFoundException("Missing layout_spec_v2.json", LayoutSpecFile);
            var spec = JsonUtility.FromJson<LayoutSpecRoot>(File.ReadAllText(LayoutSpecFile, Encoding.UTF8));
            float floorY = spec.floorY;

            // 1. Strict isolation: clone CoffeeShop_Lin -> CoffeeShop_MV and open CoffeeShop_MV
            if (File.Exists(Path.Combine(Directory.GetCurrentDirectory(), TargetScenePath)))
                AssetDatabase.DeleteAsset(TargetScenePath);
            if (!AssetDatabase.CopyAsset(SourceScenePath, TargetScenePath))
                throw new InvalidOperationException($"Failed to copy {SourceScenePath} -> {TargetScenePath}");
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
            if (scene.path != TargetScenePath)
                throw new InvalidOperationException($"Safety abort: active scene is '{scene.path}', expected '{TargetScenePath}'");

            var bundle = new CoffeeUrpMeshKit.MeshBundle("Phase2StageMeshes");

            // 2. Clean out any pre-existing MV_Stage if re-run
            var oldStage = GameObject.Find("MV_Stage");
            if (oldStage != null) UnityEngine.Object.DestroyImmediate(oldStage);
            var stageRoot = new GameObject("MV_Stage").transform;

            // 3. Raise SE single lamp SM_CeilingLamp_144 + matching Point Light (9) by delta to FloorY + 2.150m
            RaiseSeLamp(floorY, spec.se_lamp_raised_m, sb);

            // 4. Disable original SE large table & build SE_Table_Compact + Red/Grey choice cards
            BuildSeCompactTable(stageRoot, bundle, floorY, spec.se_table_compact, sb);

            // 5. Land 4 stacked chairs onto exact floor footprints & pull P4/P5/P6 grounded chairs -0.22m
            PlaceUnstackedChairs(floorY, spec.unstacked_chairs, sb);
            PullCustomerChairs(sb);

            // 6. Build East double-row bar + bar stools + Poly Haven props + independent Cup1 & Cup2/Tray
            var barGroup = new GameObject("EastBar").transform;
            barGroup.SetParent(stageRoot, false);
            var pourProps = BuildEastBarAndProps(barGroup, bundle, floorY, spec, sb);

            // 7. Build indoor decorative assets directly from layout_spec_v2.json indoor_decor
            BuildEastWallDecor(stageRoot, floorY, spec.indoor_decor, sb);

            // 8. Build 6 seated French origami paper customers (P1..P6) + North booth newspaper
            var custGroup = new GameObject("PaperCustomers").transform;
            custGroup.SetParent(stageRoot, false);
            var gapDict = new Dictionary<string, float>
            {
                ["P1"] = spec.customer_table_edge_gaps.P1,
                ["P2"] = spec.customer_table_edge_gaps.P2,
                ["P3"] = spec.customer_table_edge_gaps.P3,
                ["P4"] = spec.customer_table_edge_gaps.P4,
                ["P5"] = spec.customer_table_edge_gaps.P5,
                ["P6"] = spec.customer_table_edge_gaps.P6,
            };
            CoffeePaperPuppetBuilder.BuildAll(custGroup, bundle, floorY, spec.paper_customers, gapDict);
            BuildNorthBoothProps(stageRoot, bundle, floorY);

            // 9. Reposition Lin_Front to MarkC_EastStage & wire CoffeeLightRig
            var markC = spec.lin_marks.First(m => m.id == "MarkC_EastStage");
            PlaceLinAtMark(markC, floorY, sb);
            SetupLightRig(stageRoot, floorY, spec.lin_marks, pourProps, sb);

            // Persist all procedural meshes, materials, and save CoffeeShop_MV.unity cleanly
            bundle.SaveAll();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, TargetScenePath))
                throw new InvalidOperationException("Failed to save " + TargetScenePath);

            sb.AppendLine("PHASE2_SCENE_BUILD_OK: " + TargetScenePath);
            return sb.ToString();
        }

        // ------------------------------------------------------------------ 3. Raise SE Lamp
        static void RaiseSeLamp(float floorY, LampInfo lampSpec, StringBuilder sb)
        {
            var lampGo = GameObject.Find("Meshes/SM_CeilingLamp_144");
            if (lampGo == null) throw new InvalidOperationException("Cannot find Meshes/SM_CeilingLamp_144");
            var b = CoffeeUrpMeshKit.WorldBoundsOf(lampGo);
            float wantMinY = floorY + lampSpec.newMinYRel;
            float dy = wantMinY - b.min.y;
            lampGo.transform.position += Vector3.up * dy;

            // Find closest SE Point Light (9) near (4.7, -5.48, -4.07)
            Light sePt = null;
            float bestD = 999f;
            foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type != LightType.Point) continue;
                float d = Vector2.Distance(new Vector2(l.transform.position.x, l.transform.position.z), new Vector2(lampSpec.x, lampSpec.z));
                if (d < bestD && l.transform.position.y < floorY + 2.2f)
                {
                    bestD = d;
                    sePt = l;
                }
            }
            if (sePt != null && bestD < 0.8f)
            {
                sePt.transform.position += Vector3.up * dy;
                sb.AppendLine($"SE_LAMP raised +{dy:F3}m -> minY={CoffeeUrpMeshKit.WorldBoundsOf(lampGo).min.y:F4} (rel={CoffeeUrpMeshKit.WorldBoundsOf(lampGo).min.y - floorY:F3}m), light={sePt.name}");
            }
            else
            {
                sb.AppendLine($"SE_LAMP raised +{dy:F3}m (warning: nearby point light bestD={bestD:F2})");
            }
        }

        // ------------------------------------------------------------------ 4. Compact SE Table
        static void BuildSeCompactTable(Transform stageRoot, CoffeeUrpMeshKit.MeshBundle bundle, float floorY, Box2 tspec, StringBuilder sb)
        {
            var origTable = GameObject.Find("Meshes/SeatsAndTables_SM_Table24");
            if (origTable == null) throw new InvalidOperationException("Cannot find Meshes/SeatsAndTables_SM_Table24");
            origTable.SetActive(false);

            var tbl = new GameObject("SE_Table_Compact").transform;
            tbl.SetParent(stageRoot, false);
            float cx = 0.5f * (tspec.minX + tspec.maxX);
            float cz = 0.5f * (tspec.minZ + tspec.maxZ);
            float wX = tspec.maxX - tspec.minX;
            float dZ = tspec.maxZ - tspec.minZ;
            float topY = floorY + tspec.topH;
            tbl.position = new Vector3(cx, floorY, cz);

            var topWoodM = CoffeeUrpMeshKit.BuildPhMaterial("SE_Table_WoodTop", $"{CoffeeUrpMeshKit.PhTexRoot}/wood_table_001", "wood_table_001");
            var roseWoodM = CoffeeUrpMeshKit.BuildPhMaterial("Stage_Rosewood", $"{CoffeeUrpMeshKit.PhTexRoot}/rosewood_veneer1", "rosewood_veneer1");
            var brassM = CoffeeUrpMeshKit.SolidMat("Stage", "StageBrass", new Color(0.76f, 0.59f, 0.28f), 0.85f, 0.62f);

            // Chamfered wooden tabletop (top at +0.793m, 3.6cm thick) + chamfered skirt apron + central cast/wood pedestal so north leg room is zero-obstruction
            CoffeeUrpMeshKit.ChamferBox(bundle, "table_top", tbl, new Vector3(0f, tspec.topH - 0.018f, 0f), new Vector3(wX, 0.036f, dZ), topWoodM, default, 0.008f, 0.7f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "table_apron", tbl, new Vector3(0f, tspec.topH - 0.056f, 0f), new Vector3(wX - 0.05f, 0.044f, dZ - 0.05f), roseWoodM, default, 0.004f, 0.6f);
            CoffeeUrpMeshKit.Cyl(bundle, "pedestal_col", tbl, new Vector3(0f, (tspec.topH - 0.075f) * 0.5f, 0f), 0.045f, tspec.topH - 0.075f, roseWoodM, default, 16);
            CoffeeUrpMeshKit.ChamferBox(bundle, "pedestal_base", tbl, new Vector3(0f, 0.018f, 0f), new Vector3(0.38f, 0.036f, 0.42f), roseWoodM, default, 0.006f, 0.6f);
            CoffeeUrpMeshKit.Cyl(bundle, "brass_collar", tbl, new Vector3(0f, 0.042f, 0f), 0.055f, 0.016f, brassM, default, 16);

            // Red & Grey choice cards resting neatly at SE table corner near lin's left reach
            var redCardM = CoffeeUrpMeshKit.CardM("choice_red_card", new Color(0.76f, 0.15f, 0.14f), 0.08f, 0);
            var greyCardM = CoffeeUrpMeshKit.CardM("choice_grey_card", new Color(0.42f, 0.45f, 0.50f), 0.08f, 0);
            CoffeeUrpMeshKit.ChamferBox(bundle, "SE_RedCard", tbl, new Vector3(0.11f, tspec.topH + 0.002f, 0.14f), new Vector3(0.068f, 0.004f, 0.100f), redCardM, new Vector3(0f, -18f, 0f), 0f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "SE_GreyCard", tbl, new Vector3(0.03f, tspec.topH + 0.002f, 0.08f), new Vector3(0.068f, 0.004f, 0.100f), greyCardM, new Vector3(0f, 14f, 0f), 0f);

            sb.AppendLine($"SE_TABLE built at X=[{tspec.minX:F2},{tspec.maxX:F2}], Z=[{tspec.minZ:F2},{tspec.maxZ:F2}], topY={topY:F4}");
        }

        // ------------------------------------------------------------------ 5. Chairs
        static void PlaceUnstackedChairs(float floorY, List<UnstackedSpec> specs, StringBuilder sb)
        {
            string[] srcNames =
            {
                "Meshes/SeatsAndTables_SM_Chair19 (1)",
                "Meshes/SeatsAndTables_SM_Chair19 (2)",
                "Meshes/SeatsAndTables_SM_Chair19 (3)",
                "Meshes/SeatsAndTables_SM_Chair19 (4)",
            };

            for (int i = 0; i < Math.Min(specs.Count, srcNames.Length); i++)
            {
                var sp = specs[i];
                var parent = GameObject.Find(srcNames[i]);
                if (parent == null) throw new InvalidOperationException("Cannot find stacked chair: " + srcNames[i]);

                // Upright: SM_Chair_LOD0 faces local -Z (unity_rotY = (yaw + 180) % 360)
                float wantSpanX = sp.box[1] - sp.box[0];
                float wantSpanZ = sp.box[3] - sp.box[2];
                float rotY = ((sp.yaw + 180f) % 360f + 360f) % 360f;
                parent.transform.eulerAngles = new Vector3(0f, rotY, 0f);

                var lod0 = parent.transform.Find("SM_Chair_LOD0") ?? parent.transform;
                var b = lod0.GetComponent<Renderer>().bounds;
                if (Mathf.Abs(b.size.x - wantSpanX) > 0.08f || Mathf.Abs(b.size.z - wantSpanZ) > 0.08f)
                    sb.AppendLine($"WARNING UNSTACKED {sp.name} span ({b.size.x:F2},{b.size.z:F2}) vs box ({wantSpanX:F2},{wantSpanZ:F2}) at rotY={rotY:F0}");

                // Move entire chair group so LOD0 lands flush on floorY inside exact target footprint center
                Vector3 targetCenter = new Vector3(0.5f * (sp.box[0] + sp.box[1]), b.center.y, 0.5f * (sp.box[2] + sp.box[3]));
                parent.transform.position += (targetCenter - b.center);
                b = lod0.GetComponent<Renderer>().bounds;
                parent.transform.position += Vector3.up * (floorY - b.min.y);

                b = lod0.GetComponent<Renderer>().bounds;
                sb.AppendLine($"UNSTACKED {sp.name} ({parent.name}) -> min=({b.min.x:F3},{b.min.y:F3},{b.min.z:F3}) max=({b.max.x:F3},{b.max.y:F3},{b.max.z:F3})");
            }
        }

        static void PullCustomerChairs(StringBuilder sb)
        {
            var ops = new[]
            {
                ("P4", "Meshes/SeatsAndTables_SM_Chair4", new Vector3(-0.22f, 0f, 0f)),
                ("P5", "Meshes/BoothsChairsTables_SM_Chair2", new Vector3(0f, 0f, -0.22f)),
                ("P6", "Meshes/SeatsAndTables_SM_Chair21", new Vector3(-0.22f, 0f, 0f)),
            };
            foreach (var (lbl, path, delta) in ops)
            {
                var go = GameObject.Find(path);
                if (go == null) throw new InvalidOperationException("Cannot find chair: " + path);
                go.transform.position += delta;
                var lod0 = go.transform.Find("SM_Chair_LOD0")?.GetComponent<Renderer>() ?? go.GetComponentInChildren<Renderer>();
                var b = lod0.bounds;
                sb.AppendLine($"PULLED {lbl} ({go.name}) -> min=({b.min.x:F3},{b.min.y:F3},{b.min.z:F3}) max=({b.max.x:F3},{b.max.y:F3},{b.max.z:F3})");
            }
        }

        static void EnsureFbxReadable(string assetPath)
        {
            var imp = AssetImporter.GetAtPath(assetPath) as ModelImporter;
            if (imp != null && !imp.isReadable)
            {
                imp.isReadable = true;
                imp.SaveAndReimport();
            }
        }

        // ------------------------------------------------------------------ 6. East Bar & Props
        struct PourPropRefs
        {
            public Transform tray, cup1, cup2, fill1, fill2, spout, stream;
        }

        static PourPropRefs BuildEastBarAndProps(Transform barGroup, CoffeeUrpMeshKit.MeshBundle bundle, float floorY, LayoutSpecRoot spec, StringBuilder sb)
        {
            var marbleM = CoffeeUrpMeshKit.BuildPhMaterial("Stage_Marble", $"{CoffeeUrpMeshKit.PhTexRoot}/marble_01", "marble_01");
            var rosewoodM = CoffeeUrpMeshKit.BuildPhMaterial("Stage_Rosewood", $"{CoffeeUrpMeshKit.PhTexRoot}/rosewood_veneer1", "rosewood_veneer1");
            var woodTrimM = CoffeeUrpMeshKit.BuildPhMaterial("Stage_WoodTrim", $"{CoffeeUrpMeshKit.PhTexRoot}/wood_table_001", "wood_table_001");
            var brassM = CoffeeUrpMeshKit.SolidMat("Stage", "StageBrass", new Color(0.76f, 0.59f, 0.28f), 0.85f, 0.62f);
            var darkTrimM = CoffeeUrpMeshKit.SolidMat("Stage", "BarPlinthDark", new Color(0.11f, 0.08f, 0.06f), 0.1f, 0.3f);
            var coffeeDarkM = CoffeeUrpMeshKit.SolidMat("Stage", "CoffeeLiquidDark", new Color(0.08f, 0.035f, 0.015f), 0f, 0.88f);
            var coffeeStreamM = CoffeeUrpMeshKit.SolidMat("Stage", "CoffeePourStream", new Color(0.28f, 0.13f, 0.04f), 0f, 0.90f, true, 0.82f);

            // ---- BarFront: X=[6.68, 7.10], Z=[-2.05, -0.35], topH=+0.88m, knee recess to 6.80
            var bf = spec.bar_front;
            float bfW = bf.maxX - bf.minX;
            float bfL = bf.maxZ - bf.minZ;
            float bfCx = 0.5f * (bf.minX + bf.maxX);
            float bfCz = 0.5f * (bf.minZ + bf.maxZ);
            float topY = floorY + bf.topH;
            var bfGo = new GameObject("BarFront").transform;
            bfGo.SetParent(barGroup, false);

            // Countertop marble slab (top at +0.88m, 0.040m thick)
            CoffeeUrpMeshKit.ChamferBox(bundle, "BarFront_Top", bfGo, new Vector3(bfCx, topY - 0.020f, bfCz), new Vector3(bfW, 0.040f, bfL), marbleM, default, 0.006f, 0.6f);
            // Under-cabinet recessed to X=6.80..7.10 (0.30m deep)
            float cabCx = 0.5f * (bf.kneeRecessMinX + bf.maxX);
            float cabW = bf.maxX - bf.kneeRecessMinX;
            float cabH = bf.topH - 0.040f;
            CoffeeUrpMeshKit.ChamferBox(bundle, "BarFront_Body", bfGo, new Vector3(cabCx, floorY + cabH * 0.5f, bfCz), new Vector3(cabW, cabH, bfL - 0.04f), rosewoodM, default, 0.004f, 0.6f);
            // Plinth kickplate
            CoffeeUrpMeshKit.ChamferBox(bundle, "BarFront_Plinth", bfGo, new Vector3(cabCx, floorY + 0.040f, bfCz), new Vector3(cabW + 0.006f, 0.080f, bfL - 0.02f), darkTrimM, default, 0.002f, 0.6f);
            // 3 French wainscoting panels on West customer-facing facade (X=6.80)
            for (int p = 0; p < 3; p++)
            {
                float pz = Mathf.Lerp(bf.minZ + 0.30f, bf.maxZ - 0.30f, p / 2f);
                CoffeeUrpMeshKit.ChamferBox(bundle, $"BarPanel_{p}", bfGo, new Vector3(bf.kneeRecessMinX - 0.006f, floorY + 0.46f, pz), new Vector3(0.012f, 0.54f, 0.42f), woodTrimM, default, 0.003f, 0.5f);
            }
            // Brass customer footrail on West overhang (X=6.73, y=FloorY+0.18m, completely clear of Stools at X=6.32 and walk_path at X>=7.38)
            CoffeeUrpMeshKit.Rod(bundle, "BarFront_FootRail", bfGo, new Vector3(6.735f, floorY + 0.18f, bf.minZ + 0.12f), new Vector3(6.735f, floorY + 0.18f, bf.maxZ - 0.12f), 0.013f, brassM);
            foreach (float bz in new[] { bf.minZ + 0.22f, bfCz, bf.maxZ - 0.22f })
                CoffeeUrpMeshKit.Rod(bundle, "BarFront_RailBracket", bfGo, new Vector3(6.735f, floorY + 0.18f, bz), new Vector3(bf.kneeRecessMinX, floorY + 0.18f, bz), 0.009f, brassM);

            // ---- BarBack: X=[8.02, 8.58], Z=[-2.05, -0.35], topH=+0.90m
            var bb = spec.bar_back;
            float bbW = bb.maxX - bb.minX;
            float bbL = bb.maxZ - bb.minZ;
            float bbCx = 0.5f * (bb.minX + bb.maxX);
            float bbCz = 0.5f * (bb.minZ + bb.maxZ);
            float bbTopY = floorY + bb.topH;
            var bbGo = new GameObject("BarBack").transform;
            bbGo.SetParent(barGroup, false);

            CoffeeUrpMeshKit.ChamferBox(bundle, "BarBack_Top", bbGo, new Vector3(bbCx, bbTopY - 0.020f, bbCz), new Vector3(bbW, 0.040f, bbL), marbleM, default, 0.006f, 0.6f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "BarBack_Body", bbGo, new Vector3(bbCx, floorY + (bb.topH - 0.040f) * 0.5f, bbCz), new Vector3(bbW - 0.04f, bb.topH - 0.040f, bbL - 0.04f), rosewoodM, default, 0.004f, 0.6f);
            // Back display riser along East edge
            CoffeeUrpMeshKit.ChamferBox(bundle, "BarBack_ShelfPostL", bbGo, new Vector3(8.50f, bbTopY + 0.21f, bb.minZ + 0.12f), new Vector3(0.025f, 0.42f, 0.025f), brassM, default, 0.002f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "BarBack_ShelfPostR", bbGo, new Vector3(8.50f, bbTopY + 0.21f, bb.maxZ - 0.12f), new Vector3(0.025f, 0.42f, 0.025f), brassM, default, 0.002f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "BarBack_DisplayShelf", bbGo, new Vector3(8.46f, bbTopY + 0.41f, bbCz), new Vector3(0.20f, 0.024f, bbL - 0.16f), woodTrimM, default, 0.003f);

            // ---- Stool_1 & Stool_2 (bar_chair_round_01: flat cushion top is at 85.5% of total height -> scale so cushion lands at +0.68m)
            foreach (var st in spec.stools)
            {
                PlacePolyHavenZUp("bar_chair_round_01", barGroup, new Vector3(st.x, floorY, st.z), 90f, st.seatY / 0.855f, st.name);
            }

            // ---- BarFront Props (all Z cleanly spaced along [-2.05, -0.35], no overlap)
            var propsGo = new GameObject("BarProps").transform;
            propsGo.SetParent(barGroup, false);

            // CashRegister_01 (already Y-up! Front faces +Z; rotY=+90 -> drawer faces +X behind bar toward lin)
            PlacePolyHavenYUp("CashRegister_01", propsGo, new Vector3(6.89f, topY, -0.56f), 90f, 0.34f, "CashRegister");

            // Ensure tea_set_01 & kettle FBX meshes are CPU-readable for rim-center & spout-tip inspection
            string teaFbxPath = $"{CoffeeUrpMeshKit.PhModelRoot}/tea_set_01/tea_set_01_2k.fbx";
            string kettleFbxPath = $"{CoffeeUrpMeshKit.PhModelRoot}/vintage_electric_kettle/vintage_electric_kettle_2k.fbx";
            EnsureFbxReadable(teaFbxPath);
            EnsureFbxReadable(kettleFbxPath);

            // Load tea_set_01 pieces as independent props (Cup1+Saucer1, Cup2+Saucer2 on tray, rest on BarBack)
            var teaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(teaFbxPath);
            if (teaPrefab == null) throw new FileNotFoundException("Missing tea_set_01_2k.fbx");
            var teaMat = CoffeeUrpMeshKit.BuildPhMaterial("tea_set_01_tea_set_01", $"{CoffeeUrpMeshKit.PhModelRoot}/tea_set_01/textures", "tea_set_01");

            Transform BuildStandaloneCupAndSaucer(string cname, Transform p, Vector3 saucerBottomPos, string cupChild, string saucerChild, out Transform fillDiscOut)
            {
                var grp = new GameObject(cname).transform;
                grp.SetParent(p, false);
                grp.position = saucerBottomPos;

                var scSrc = teaPrefab.transform.Find(saucerChild);
                var cpSrc = teaPrefab.transform.Find(cupChild);
                var saucerMesh = scSrc.GetComponent<MeshFilter>().sharedMesh;
                var cupMesh = cpSrc.GetComponent<MeshFilter>().sharedMesh;

                var sg = new GameObject("Saucer");
                sg.transform.SetParent(grp, false);
                sg.transform.localRotation = scSrc.localRotation;
                sg.transform.localScale = scSrc.localScale;
                sg.AddComponent<MeshFilter>().sharedMesh = saucerMesh;
                sg.AddComponent<MeshRenderer>().sharedMaterial = teaMat;
                var sb1 = sg.GetComponent<Renderer>().bounds;
                sg.transform.position += (saucerBottomPos - new Vector3(sb1.center.x, sb1.min.y, sb1.center.z));

                var sbFinal = sg.GetComponent<Renderer>().bounds;
                var cg = new GameObject("Cup");
                cg.transform.SetParent(grp, false);
                cg.transform.localRotation = cpSrc.localRotation;
                cg.transform.localScale = cpSrc.localScale;
                cg.AddComponent<MeshFilter>().sharedMesh = cupMesh;
                cg.AddComponent<MeshRenderer>().sharedMaterial = teaMat;
                var cb1 = cg.GetComponent<Renderer>().bounds;

                // Compute true cup bowl rim center from top-5mm vertices (completely excludes the protruding handle!)
                var verts = cupMesh.vertices;
                float maxWy = float.MinValue;
                var wVerts = new Vector3[verts.Length];
                for (int vi = 0; vi < verts.Length; vi++)
                {
                    wVerts[vi] = cg.transform.TransformPoint(verts[vi]);
                    if (wVerts[vi].y > maxWy) maxWy = wVerts[vi].y;
                }
                float rMinX = float.MaxValue, rMaxX = float.MinValue, rMinZ = float.MaxValue, rMaxZ = float.MinValue;
                foreach (var wv in wVerts)
                {
                    if (wv.y >= maxWy - 0.005f)
                    {
                        if (wv.x < rMinX) rMinX = wv.x;
                        if (wv.x > rMaxX) rMaxX = wv.x;
                        if (wv.z < rMinZ) rMinZ = wv.z;
                        if (wv.z > rMaxZ) rMaxZ = wv.z;
                    }
                }
                float rimCx = 0.5f * (rMinX + rMaxX);
                float rimCz = 0.5f * (rMinZ + rMaxZ);
                float rimRadius = 0.5f * Mathf.Min(rMaxX - rMinX, rMaxZ - rMinZ);
                Vector3 cupTargetBottom = new Vector3(saucerBottomPos.x, sbFinal.min.y + 0.008f, saucerBottomPos.z);
                cg.transform.position += new Vector3(cupTargetBottom.x - rimCx, cupTargetBottom.y - cb1.min.y, cupTargetBottom.z - rimCz);

                float fillR = Mathf.Clamp(rimRadius - 0.0055f, 0.024f, 0.031f);
                var fillDisc = CoffeeUrpMeshKit.Cyl(bundle, cname + "_FillDisc", grp, Vector3.zero, fillR, 0.004f, coffeeDarkM, default, 16);
                fillDisc.transform.localPosition = new Vector3(0f, 0.046f, 0f);
                fillDiscOut = fillDisc.transform;
                sb.AppendLine($"CUP {cname}: rimR={rimRadius:F4}, fillR={fillR:F4}, rimOffset=({rimCx - cb1.center.x:F4},{rimCz - cb1.center.z:F4})");
                return grp;
            }

            // Cup#1 on BarFront X=6.84, Z=-0.95 (for P3) + wooden spoon alongside
            var cup1 = BuildStandaloneCupAndSaucer("Cup1_Saucer", propsGo, new Vector3(6.84f, topY, -0.95f), "tea_set_01_cup_small_01", "tea_set_01_saucer_circular_03", out var fill1);
            PlacePolyHavenZUp("wooden_spoon", propsGo, new Vector3(6.89f, topY, -0.82f), 25f, 0.015f, "WoodenSpoon");

            // ServingTray on BarFront (6.92, topY, -1.21) carrying Cup#2
            var trayGo = new GameObject("ServingTray").transform;
            trayGo.SetParent(propsGo, false);
            trayGo.position = new Vector3(6.92f, topY, -1.21f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "tray_deck", trayGo, new Vector3(0f, 0.007f, 0f), new Vector3(0.24f, 0.014f, 0.28f), rosewoodM, default, 0.002f, 0.5f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "tray_rimL", trayGo, new Vector3(-0.114f, 0.017f, 0f), new Vector3(0.012f, 0.016f, 0.28f), woodTrimM, default, 0.002f, 0.5f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "tray_rimR", trayGo, new Vector3(0.114f, 0.017f, 0f), new Vector3(0.012f, 0.016f, 0.28f), woodTrimM, default, 0.002f, 0.5f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "tray_rimF", trayGo, new Vector3(0f, 0.017f, -0.134f), new Vector3(0.24f, 0.016f, 0.012f), woodTrimM, default, 0.002f, 0.5f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "tray_rimB", trayGo, new Vector3(0f, 0.017f, 0.134f), new Vector3(0.24f, 0.016f, 0.012f), woodTrimM, default, 0.002f, 0.5f);

            var cup2 = BuildStandaloneCupAndSaucer("Cup2_Saucer", trayGo, new Vector3(6.92f, topY + 0.014f, -1.21f), "tea_set_01_cup_small_02", "tea_set_01_saucer_circular_04", out var fill2);

            // Vintage electric kettle at (6.92, topY, -1.48) + SpoutPivot auto-detected at SW spout vertex under propsGo (world scale 1.0)
            var kettle = PlacePolyHavenZUp("vintage_electric_kettle", propsGo, new Vector3(6.92f, topY, -1.48f), 160f, 0.21f, "ElectricKettle");
            var kb = CoffeeUrpMeshKit.WorldBoundsOf(kettle);
            Vector3 bestSpoutTip = new Vector3(kb.center.x - 0.06f, kb.min.y + 0.17f, kb.center.z - 0.09f);
            float bestSpoutDist2 = -1f;
            foreach (var mf in kettle.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                foreach (var lv in mf.sharedMesh.vertices)
                {
                    Vector3 wp = mf.transform.TransformPoint(lv);
                    if (wp.y >= kb.min.y + 0.55f * kb.size.y && wp.x < kb.center.x && wp.z < kb.center.z)
                    {
                        float d2 = (wp.x - kb.center.x) * (wp.x - kb.center.x) + (wp.z - kb.center.z) * (wp.z - kb.center.z);
                        if (d2 > bestSpoutDist2) { bestSpoutDist2 = d2; bestSpoutTip = wp; }
                    }
                }
            }
            var spoutPivot = new GameObject("KettleSpoutPivot").transform;
            spoutPivot.SetParent(propsGo, false);
            spoutPivot.localScale = Vector3.one;
            spoutPivot.position = bestSpoutTip;
            sb.AppendLine($"KETTLE_SPOUT vertex=({bestSpoutTip.x:F4},{bestSpoutTip.y:F4},{bestSpoutTip.z:F4})");
            var streamGo = CoffeeUrpMeshKit.LathePart(bundle, "CoffeeStream", spoutPivot, new[] { new Vector2(0.0045f, 0f), new Vector2(0.0030f, -0.11f), new Vector2(0.0022f, -0.22f) }, 10, true, coffeeStreamM);
            streamGo.SetActive(false);

            // Cakes on carved wooden plates at -1.72 & -1.93
            var p1Plate = PlacePolyHavenZUp("carved_wooden_plate", propsGo, new Vector3(6.89f, topY, -1.72f), 15f, 0.025f, "Plate_StrawberryCake");
            var p1b = CoffeeUrpMeshKit.WorldBoundsOf(p1Plate);
            PlacePolyHavenZUp("strawberry_chocolate_cake", propsGo, new Vector3(6.89f, p1b.max.y - 0.005f, -1.72f), -25f, 0.056f, "StrawberryChocolateCake");

            var p2Plate = PlacePolyHavenZUp("carved_wooden_plate", propsGo, new Vector3(6.89f, topY, -1.94f), -20f, 0.025f, "Plate_CarrotCake");
            var p2b = CoffeeUrpMeshKit.WorldBoundsOf(p2Plate);
            PlacePolyHavenZUp("carrot_cake", propsGo, new Vector3(6.89f, p2b.max.y - 0.005f, -1.94f), 18f, 0.068f, "CarrotCake");

            // BarBack props (metal_jug, tea_set_01 teapot + sugar pot + croissant on porcelain square plate)
            PlacePolyHavenZUp("metal_jug", propsGo, new Vector3(8.22f, bbTopY, -1.35f), -65f, 0.17f, "MetalJug");

            void PlaceTeaSubPart(string cname, string childMeshName, Vector3 bottomPos, float rotY)
            {
                var child = teaPrefab.transform.Find(childMeshName);
                if (child == null) return;
                var pivot = new GameObject(cname);
                pivot.transform.SetParent(propsGo, false);
                pivot.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
                var go = new GameObject("mesh");
                go.transform.SetParent(pivot.transform, false);
                go.transform.localRotation = child.localRotation;
                go.transform.localScale = child.localScale;
                go.AddComponent<MeshFilter>().sharedMesh = child.GetComponent<MeshFilter>().sharedMesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = teaMat;
                var rb = go.GetComponent<Renderer>().bounds;
                pivot.transform.position += (bottomPos - new Vector3(rb.center.x, rb.min.y, rb.center.z));
            }
            PlaceTeaSubPart("BarBack_Teapot", "tea_set_01_teapot_01", new Vector3(8.24f, bbTopY, -0.95f), -90f);
            PlaceTeaSubPart("BarBack_TeapotLid", "tea_set_01_teapot_01_lid", new Vector3(8.24f, bbTopY + 0.118f, -0.95f), -90f);
            PlaceTeaSubPart("BarBack_SugarBowl", "tea_set_01_sugar_cup_01", new Vector3(8.22f, bbTopY, -0.68f), 0f);
            PlaceTeaSubPart("BarBack_SugarLid", "tea_set_01_sugar_cup_01_lid", new Vector3(8.22f, bbTopY + 0.065f, -0.68f), 0f);
            PlaceTeaSubPart("BarBack_SquarePlate", "tea_set_01_plate_large_square_01", new Vector3(8.22f, bbTopY, -1.66f), 0f);
            PlacePolyHavenZUp("croissant", propsGo, new Vector3(8.22f, bbTopY + 0.014f, -1.66f), 20f, 0.042f, "Croissant");
            PlaceTeaSubPart("BarBack_RoundPlate", "tea_set_01_plate_large_circular_03", new Vector3(8.46f, bbTopY + 0.422f, -1.20f), 0f);
            PlaceTeaSubPart("BarBack_DisplayCup1", "tea_set_01_cup_small_01", new Vector3(8.44f, bbTopY + 0.422f, -0.78f), 45f);
            PlaceTeaSubPart("BarBack_DisplayCup2", "tea_set_01_cup_small_02", new Vector3(8.44f, bbTopY + 0.422f, -0.96f), -60f);
            PlaceTeaSubPart("BarBack_DisplaySaucer1", "tea_set_01_saucer_circular_03", new Vector3(8.44f, bbTopY + 0.422f, -1.56f), 0f);
            var menuCardM = CoffeeUrpMeshKit.CardM("shelf_menu_card", new Color(0.88f, 0.83f, 0.72f), 0.10f, 0);
            CoffeeUrpMeshKit.ChamferBox(bundle, "BarBack_ShelfMenuF", bbGo, new Vector3(8.43f, bbTopY + 0.422f + 0.045f, -1.78f), new Vector3(0.004f, 0.092f, 0.070f), menuCardM, new Vector3(0f, 0f, -14f), 0f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "BarBack_ShelfMenuB", bbGo, new Vector3(8.455f, bbTopY + 0.422f + 0.045f, -1.78f), new Vector3(0.004f, 0.092f, 0.070f), menuCardM, new Vector3(0f, 0f, 14f), 0f);

            sb.AppendLine($"EAST_BAR built: BarFront X=[{bf.minX:F2},{bf.maxX:F2}] topY={topY:F4}, BarBack X=[{bb.minX:F2},{bb.maxX:F2}], Props=12PH+2Cups");
            return new PourPropRefs
            {
                tray = trayGo,
                cup1 = cup1,
                cup2 = cup2,
                fill1 = fill1,
                fill2 = fill2,
                spout = spoutPivot,
                stream = streamGo.transform
            };
        }

        static GameObject PlacePolyHavenYUp(string id, Transform parent, Vector3 bottomCenter, float rotY, float targetHeightM, string instName)
        {
            var pivot = new GameObject(instName ?? id);
            pivot.transform.SetParent(parent, false);
            pivot.transform.position = Vector3.zero;
            pivot.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            var raw = CoffeeUrpMeshKit.PlacePolyHavenModel(id, pivot.transform, Vector3.zero, 0f, 0f, instName + "_mesh");
            raw.transform.localPosition = Vector3.zero;
            raw.transform.localEulerAngles = Vector3.zero;

            if (targetHeightM > 0f)
            {
                var b0 = CoffeeUrpMeshKit.WorldBoundsOf(pivot);
                if (b0.size.y > 1e-4f)
                    pivot.transform.localScale = Vector3.one * (targetHeightM / b0.size.y);
            }

            var b1 = CoffeeUrpMeshKit.WorldBoundsOf(pivot);
            Vector3 curBottom = new Vector3(b1.center.x, b1.min.y, b1.center.z);
            pivot.transform.position += (bottomCenter - curBottom);
            return pivot;
        }

        /// <summary>Wraps Blender Z-up single-mesh FBXs in an upright -90X holder inside a clean Y-rotated pivot, scaled & grounded.</summary>
        static GameObject PlacePolyHavenZUp(string id, Transform parent, Vector3 bottomCenter, float rotY, float targetHeightM, string instName)
        {
            var pivot = new GameObject(instName ?? id);
            pivot.transform.SetParent(parent, false);
            pivot.transform.position = Vector3.zero;
            pivot.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            var raw = CoffeeUrpMeshKit.PlacePolyHavenModel(id, pivot.transform, Vector3.zero, 0f, 0f, instName + "_mesh");
            raw.transform.localPosition = Vector3.zero;
            raw.transform.localEulerAngles = new Vector3(-90f, 0f, 0f);

            if (targetHeightM > 0f)
            {
                var b0 = CoffeeUrpMeshKit.WorldBoundsOf(pivot);
                if (b0.size.y > 1e-4f)
                    pivot.transform.localScale = Vector3.one * (targetHeightM / b0.size.y);
            }

            var b1 = CoffeeUrpMeshKit.WorldBoundsOf(pivot);
            Vector3 curBottom = new Vector3(b1.center.x, b1.min.y, b1.center.z);
            pivot.transform.position += (bottomCenter - curBottom);
            return pivot;
        }

        // ------------------------------------------------------------------ 7. Indoor Decor Bays (driven by layout_spec_v2.json indoor_decor)
        static void BuildEastWallDecor(Transform stageRoot, float floorY, List<IndoorDecorSpec> decorSpecs, StringBuilder sb)
        {
            foreach (var dec in decorSpecs)
            {
                bool isYUp = dec.model.IndexOf("cabinet", StringComparison.OrdinalIgnoreCase) >= 0;
                var go = isYUp
                    ? PlacePolyHavenYUp(dec.model, stageRoot, new Vector3(dec.x, floorY, dec.z), dec.rotY, dec.height, dec.name)
                    : PlacePolyHavenZUp(dec.model, stageRoot, new Vector3(dec.x, floorY, dec.z), dec.rotY, dec.height, dec.name);
                var b = CoffeeUrpMeshKit.WorldBoundsOf(go);
                sb.AppendLine($"DECOR {dec.name} placed indoors: min=({b.min.x:F3},{b.min.y:F3},{b.min.z:F3}) max=({b.max.x:F3},{b.max.y:F3},{b.max.z:F3})");
            }
        }

        // ------------------------------------------------------------------ 8. North Booth Table Props
        static void BuildNorthBoothProps(Transform stageRoot, CoffeeUrpMeshKit.MeshBundle bundle, float floorY)
        {
            // Folded cardstock newspaper in empty SW table quadrant in front of P2 (-2.69, 3.73), clear of SM_NapkinDispenser5 & shakers
            var paperW = CoffeeUrpMeshKit.CardM("newsprint_paper", new Color(0.86f, 0.82f, 0.72f), 0.08f, 0);
            var inkM = CoffeeUrpMeshKit.CardM("newsprint_ink", new Color(0.24f, 0.23f, 0.22f), 0.08f, 0);
            float ty = floorY + 0.793f;
            var np = new GameObject("P2_OrigamiNewspaper").transform;
            np.SetParent(stageRoot, false);
            np.position = new Vector3(-2.24f, ty, 3.28f);
            np.eulerAngles = new Vector3(0f, 8f, 0f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "sheet_base", np, new Vector3(0f, 0.003f, 0f), new Vector3(0.22f, 0.006f, 0.26f), paperW, default, 0f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "headline_strip", np, new Vector3(-0.02f, 0.0068f, 0.06f), new Vector3(0.14f, 0.001f, 0.04f), inkM, default, 0f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "column_strip", np, new Vector3(0.03f, 0.0068f, -0.04f), new Vector3(0.10f, 0.001f, 0.11f), inkM, default, 0f);

            // Choice cards on North table for P1/P2 context
            var redCardM = CoffeeUrpMeshKit.CardM("choice_red_card", new Color(0.76f, 0.15f, 0.14f), 0.08f, 0);
            var greyCardM = CoffeeUrpMeshKit.CardM("choice_grey_card", new Color(0.42f, 0.45f, 0.50f), 0.08f, 0);
            CoffeeUrpMeshKit.ChamferBox(bundle, "North_RedCard", stageRoot, new Vector3(-1.86f, ty + 0.002f, 3.60f), new Vector3(0.068f, 0.004f, 0.095f), redCardM, new Vector3(0f, -22f, 0f), 0f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "North_GreyCard", stageRoot, new Vector3(-1.89f, ty + 0.002f, 3.85f), new Vector3(0.068f, 0.004f, 0.095f), greyCardM, new Vector3(0f, 16f, 0f), 0f);
        }

        // ------------------------------------------------------------------ 9. Lin & Lighting Rig
        static void PlaceLinAtMark(MarkSpec markC, float floorY, StringBuilder sb)
        {
            var lin = GameObject.Find("Lin_Front");
            if (lin == null) throw new InvalidOperationException("Cannot find Lin_Front in scene");
            lin.transform.position = new Vector3(markC.x, floorY, markC.z);
            lin.transform.eulerAngles = new Vector3(0f, markC.yaw, 0f); // Lin VRM faces local +Z -> yaw -55 faces NW
            var b = CoffeeUrpMeshKit.WorldBoundsOf(lin);
            lin.transform.position += Vector3.up * (floorY - b.min.y);
            b = CoffeeUrpMeshKit.WorldBoundsOf(lin);
            sb.AppendLine($"LIN moved to MarkC ({markC.x:F2}, {markC.z:F2}) yaw={markC.yaw:F0} -> minY={b.min.y:F4} (floorY={floorY:F4})");
        }

        static void SetupLightRig(Transform stageRoot, float floorY, List<MarkSpec> marks, PourPropRefs pourProps, StringBuilder sb)
        {
            var rigGo = new GameObject("LightingRig");
            rigGo.transform.SetParent(stageRoot, false);
            var rig = rigGo.AddComponent<CoffeeLightRig>();

            // Add warm pendant fill above East Bar & SE Booth with subtle soft contact shadows
            Light AddWarmPoint(string name, Vector3 pos, float range)
            {
                var g = new GameObject(name);
                g.transform.SetParent(rigGo.transform, false);
                g.transform.position = pos;
                var l = g.AddComponent<Light>();
                l.type = LightType.Point;
                l.range = range;
                l.shadows = LightShadows.Soft;
                l.shadowStrength = 0.65f;
                l.shadowBias = 0.02f;
                l.shadowNormalBias = 0.25f;
                return l;
            }

            rig.barWarmLight = AddWarmPoint("MV_BarWarmLight", new Vector3(6.88f, floorY + 2.25f, -1.20f), 4.8f);
            rig.boothWarmLight = AddWarmPoint("MV_BoothWarmLight", new Vector3(4.48f, floorY + 1.95f, -3.85f), 4.2f);
            rig.servingTray = pourProps.tray;
            rig.cup1Saucer = pourProps.cup1;
            rig.cup2Saucer = pourProps.cup2;
            rig.cup1FillDisc = pourProps.fill1;
            rig.cup2FillDisc = pourProps.fill2;
            rig.kettleSpoutPivot = pourProps.spout;
            rig.coffeeStream = pourProps.stream;

            rig.BindSceneRefs();
            var markC = marks.First(m => m.id == "MarkC_EastStage");
            Vector3 linPos = new Vector3(markC.x, floorY, markC.z);
            Vector3 linFwd = Quaternion.Euler(0f, markC.yaw, 0f) * Vector3.forward;
            rig.FocusLinLights(linPos, linFwd);
            rig.ApplyState(CoffeeLightingState.morning_sun);
            sb.AppendLine("LIGHTING_RIG configured (default=morning_sun, +MV_BarWarmLight, +MV_BoothWarmLight)");
        }
    }
}
