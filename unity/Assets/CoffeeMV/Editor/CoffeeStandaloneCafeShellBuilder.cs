using System;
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
    /// 100% Free Procedural Parisian Cafe Base Shell (No Paid Unity Asset Store Pack Required).
    /// Generates Assets/CoffeeMV/Scenes/CoffeeShop_Lin.unity at the exact measured world coordinates
    /// of docs/data/layout_spec_v2.json so the entire V2 -> V3 -> V4 -> V5 pipeline builds and renders
    /// end-to-end without requiring any commercial third-party cafe environment package.
    /// </summary>
    public static class CoffeeStandaloneCafeShellBuilder
    {
        public const string BaseScenePath = "Assets/CoffeeMV/Scenes/CoffeeShop_Lin.unity";
        public const float FloorY = -6.8168f;
        public const float WallH  = 3.95f;

        [MenuItem("CoffeeMV/0. Build Standalone Free Cafe Shell (No Paid Pack)")]
        public static void BuildShellMenu() => Debug.Log(BuildStandaloneShell());

        [MenuItem("CoffeeMV/1. One-Click Build Full V5 Scene (Free Shell -> V2 -> V3 -> V4 -> V5)")]
        public static void OneClickBuildAllV5()
        {
            var sb = new StringBuilder();
            if (!File.Exists(Path.Combine(Directory.GetCurrentDirectory(), BaseScenePath)))
            {
                sb.AppendLine(BuildStandaloneShell());
            }
            sb.AppendLine(CoffeeMvSceneBuilder.BuildAll());
            sb.AppendLine(CoffeeMvSceneV3Builder.BuildV3SceneAndBakeClips());
            sb.AppendLine(CoffeeMvSceneV4Builder.BuildV4Scene());
            sb.AppendLine(CoffeeMvSceneV5Builder.BuildV5Scene());
            Debug.Log("ONE_CLICK_V5_DONE:\n" + sb.ToString());
        }

        static Material QuickMat(string name, Color c, float smooth = 0.25f, float metal = 0f, bool emissive = false, float emGain = 0f)
        {
            string dir = "Assets/CoffeeMV/Materials/StandaloneShell";
            CoffeeUrpMeshKit.EnsureDir(dir);
            string path = $"{dir}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(sh);
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            if (emissive)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * emGain);
            }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static GameObject Box(Transform parent, string name, Vector3 center, Vector3 size, Material mat, float rotY = 0f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            go.transform.localScale = size;
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return go;
        }

        static GameObject MakeTable(Transform parent, string name, Vector3 basePos, float rotY, Material woodMat, Material ironMat, float sx = 1.22f, float sz = 0.76f)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = basePos;
            root.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            Box(root.transform, "Top", new Vector3(0f, 0.768f, 0f), new Vector3(sx, 0.05f, sz), woodMat);
            float lx = sx * 0.42f, lz = sz * 0.38f;
            Box(root.transform, "LegFL", new Vector3(-lx, 0.37f, -lz), new Vector3(0.05f, 0.74f, 0.05f), ironMat);
            Box(root.transform, "LegFR", new Vector3( lx, 0.37f, -lz), new Vector3(0.05f, 0.74f, 0.05f), ironMat);
            Box(root.transform, "LegBL", new Vector3(-lx, 0.37f,  lz), new Vector3(0.05f, 0.74f, 0.05f), ironMat);
            Box(root.transform, "LegBR", new Vector3( lx, 0.37f,  lz), new Vector3(0.05f, 0.74f, 0.05f), ironMat);
            return root;
        }

        static GameObject MakeChair(Transform parent, string name, Vector3 basePos, float rotY, Material woodMat, Material leatherMat)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = basePos;
            root.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            // SM_Chair_LOD0 sub-holder faces local -Z to match CoffeeMvSceneBuilder upright convention
            var lod = new GameObject("SM_Chair_LOD0");
            lod.transform.SetParent(root.transform, false);
            Box(lod.transform, "Seat", new Vector3(0f, 0.465f, 0f), new Vector3(0.44f, 0.05f, 0.44f), leatherMat);
            Box(lod.transform, "Back", new Vector3(0f, 0.69f, 0.19f), new Vector3(0.44f, 0.42f, 0.05f), woodMat);
            Box(lod.transform, "Leg1", new Vector3(-0.18f, 0.22f, -0.18f), new Vector3(0.04f, 0.44f, 0.04f), woodMat);
            Box(lod.transform, "Leg2", new Vector3( 0.18f, 0.22f, -0.18f), new Vector3(0.04f, 0.44f, 0.04f), woodMat);
            Box(lod.transform, "Leg3", new Vector3(-0.18f, 0.22f,  0.18f), new Vector3(0.04f, 0.44f, 0.04f), woodMat);
            Box(lod.transform, "Leg4", new Vector3( 0.18f, 0.22f,  0.18f), new Vector3(0.04f, 0.44f, 0.04f), woodMat);
            return root;
        }

        static GameObject MakeBooth(Transform parent, string name, Vector3 basePos, float rotY, Material leatherMat, Material woodMat)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = basePos;
            root.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            Box(root.transform, "Base", new Vector3(0f, 0.268f, 0f), new Vector3(1.20f, 0.536f, 0.62f), leatherMat);
            Box(root.transform, "Back", new Vector3(0f, 0.90f, 0.24f), new Vector3(1.20f, 0.80f, 0.14f), leatherMat);
            Box(root.transform, "Trim", new Vector3(0f, 1.31f, 0.24f), new Vector3(1.22f, 0.04f, 0.16f), woodMat);
            return root;
        }

        public static string BuildStandaloneShell()
        {
            CoffeeUrpMeshKit.EnsureDir("Assets/CoffeeMV/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Materials
            var mFloor   = QuickMat("Shell_Floor",   new Color(0.24f, 0.16f, 0.10f), 0.30f);
            var mWall    = QuickMat("Shell_Wall",    new Color(0.36f, 0.31f, 0.26f), 0.12f);
            var mWains   = QuickMat("Shell_Wains",   new Color(0.22f, 0.14f, 0.09f), 0.26f);
            var mCeil    = QuickMat("Shell_Ceil",    new Color(0.30f, 0.26f, 0.22f), 0.10f);
            var mWood    = QuickMat("Shell_Wood",    new Color(0.26f, 0.15f, 0.09f), 0.35f);
            var mIron    = QuickMat("Shell_Iron",    new Color(0.11f, 0.10f, 0.10f), 0.45f, 0.65f);
            var mLeather = QuickMat("Shell_Leather", new Color(0.54f, 0.43f, 0.31f), 0.28f);
            var mBrass   = QuickMat("Shell_Brass",   new Color(0.76f, 0.58f, 0.28f), 0.55f, 0.70f);
            var mBulb    = QuickMat("Shell_Bulb",    new Color(1.00f, 0.86f, 0.58f), 0.20f, 0f, true, 2.2f);
            var mGlass   = QuickMat("Shell_Glass",   new Color(0.20f, 0.24f, 0.30f, 0.35f), 0.85f);

            var meshesRoot = new GameObject("Meshes").transform;

            // 1. Floor (X=[-3.20..8.80], Z=[-4.62..4.52]) & Ceiling
            Box(meshesRoot, "SM_Floor", new Vector3(2.80f, FloorY - 0.05f, -0.05f), new Vector3(12.20f, 0.10f, 9.30f), mFloor);
            Box(meshesRoot, "SM_Ceiling", new Vector3(2.80f, FloorY + WallH + 0.05f, -0.05f), new Vector3(12.20f, 0.10f, 9.30f), mCeil);

            // 2. North, South, East Walls + Wainscoting
            Box(meshesRoot, "SM_Wall_North", new Vector3(2.80f, FloorY + WallH * 0.5f,  4.46f), new Vector3(12.20f, WallH, 0.16f), mWall);
            Box(meshesRoot, "SM_Wall_South", new Vector3(2.80f, FloorY + WallH * 0.5f, -4.60f), new Vector3(12.20f, WallH, 0.16f), mWall);
            Box(meshesRoot, "SM_Wall_East",  new Vector3(8.75f, FloorY + WallH * 0.5f, -0.05f), new Vector3(0.16f, WallH, 9.30f), mWall);
            Box(meshesRoot, "SM_Wains_N",    new Vector3(2.80f, FloorY + 0.58f,  4.36f), new Vector3(12.00f, 1.16f, 0.05f), mWains);
            Box(meshesRoot, "SM_Wains_S",    new Vector3(2.80f, FloorY + 0.58f, -4.50f), new Vector3(12.00f, 1.16f, 0.05f), mWains);
            Box(meshesRoot, "SM_Wains_E",    new Vector3(8.65f, FloorY + 0.58f, -0.05f), new Vector3(0.05f, 1.16f, 9.10f), mWains);

            // 3. West Wall with open window bays at X=-3.10 so paper-cut Paris street / Seine boat exterior is 100% visible
            Box(meshesRoot, "SM_Wall_West_Low",   new Vector3(-3.14f, FloorY + 0.46f, -0.05f), new Vector3(0.16f, 0.92f, 9.30f), mWains);
            Box(meshesRoot, "SM_Wall_West_Top",   new Vector3(-3.14f, FloorY + 3.45f, -0.05f), new Vector3(0.16f, 1.00f, 9.30f), mWall);
            Box(meshesRoot, "SM_Wall_West_Pier1", new Vector3(-3.14f, FloorY + 2.00f,  3.80f), new Vector3(0.18f, 2.20f, 1.30f), mWall);
            Box(meshesRoot, "SM_Wall_West_Pier2", new Vector3(-3.14f, FloorY + 2.00f,  0.35f), new Vector3(0.18f, 2.20f, 0.36f), mWall);
            Box(meshesRoot, "SM_Wall_West_Pier3", new Vector3(-3.14f, FloorY + 2.00f, -3.70f), new Vector3(0.18f, 2.20f, 1.80f), mWall);
            Box(meshesRoot, "SM_Wall_West_Mullion", new Vector3(-3.12f, FloorY + 2.00f, -1.60f), new Vector3(0.06f, 2.10f, 0.06f), mWood);

            // 4. Exact Booths & Tables matching layout_spec_v2.json
            MakeBooth(meshesRoot, "BoothsChairsTables_SM_Booth_Single17", new Vector3( 5.60f, FloorY, -3.95f), 270f, mLeather, mWood); // SE Booth (faces -X)
            MakeBooth(meshesRoot, "BoothsChairsTables_SM_Booth_Single11", new Vector3( 3.90f, FloorY, -3.95f),  90f, mLeather, mWood);
            MakeBooth(meshesRoot, "BoothsChairsTables_SM_Booth_Single8",  new Vector3( 5.64f, FloorY,  3.73f), 270f, mLeather, mWood);
            MakeBooth(meshesRoot, "BoothsChairsTables_SM_Booth_Single1",  new Vector3(-1.10f, FloorY,  3.73f), 270f, mLeather, mWood); // P1 North Booth
            MakeBooth(meshesRoot, "BoothsChairsTables_SM_Booth_Single2",  new Vector3(-3.00f, FloorY,  3.73f),  90f, mLeather, mWood); // P2 North Booth
            MakeBooth(meshesRoot, "BoothsChairsTables_SM_Booth_Single15", new Vector3(-1.22f, FloorY, -3.95f), 270f, mLeather, mWood);
            MakeBooth(meshesRoot, "BoothsChairsTables_SM_Booth_Single16", new Vector3(-3.04f, FloorY, -3.95f),  90f, mLeather, mWood);

            // Required table anchors
            MakeTable(meshesRoot, "SeatsAndTables_SM_Table24", new Vector3( 4.65f, FloorY, -3.93f), 90f, mWood, mIron); // Replaced by SE_Table_Compact in V2
            MakeTable(meshesRoot, "SeatsAndTables_SM_Table19", new Vector3( 4.83f, FloorY,  0.24f),  0f, mWood, mIron); // Boy table
            MakeTable(meshesRoot, "SeatsAndTables_SM_Table18", new Vector3( 4.78f, FloorY, -1.06f),  0f, mWood, mIron); // P6 East table
            MakeTable(meshesRoot, "SeatsAndTables_SM_Table10", new Vector3( 0.79f, FloorY, -1.57f),  0f, mWood, mIron); // P4 table
            MakeTable(meshesRoot, "SeatsAndTables_SM_Table2",  new Vector3(-2.06f, FloorY,  3.67f), 90f, mWood, mIron); // P1/P2 North table
            MakeTable(meshesRoot, "SeatsAndTables_SM_Table5",  new Vector3(-2.69f, FloorY,  0.79f), 90f, mWood, mIron); // P5 West table
            MakeTable(meshesRoot, "SeatsAndTables_SM_Table15", new Vector3( 3.18f, FloorY,  1.49f),  0f, mWood, mIron);
            MakeTable(meshesRoot, "SeatsAndTables_SM_Table16", new Vector3( 2.38f, FloorY, -0.29f),  0f, mWood, mIron);

            // Required chair anchors (4 unstacked + P4/P5/P6 grounded chairs)
            MakeChair(meshesRoot, "SeatsAndTables_SM_Chair19 (1)", new Vector3( 4.83f, FloorY,  0.94f),   0f, mWood, mLeather);
            MakeChair(meshesRoot, "SeatsAndTables_SM_Chair19 (2)", new Vector3( 3.30f, FloorY, -0.28f),  90f, mWood, mLeather);
            MakeChair(meshesRoot, "SeatsAndTables_SM_Chair19 (3)", new Vector3( 1.46f, FloorY, -0.28f), 270f, mWood, mLeather);
            MakeChair(meshesRoot, "SeatsAndTables_SM_Chair19 (4)", new Vector3( 4.10f, FloorY,  1.49f),  90f, mWood, mLeather);
            MakeChair(meshesRoot, "SeatsAndTables_SM_Chair4",      new Vector3(-0.92f, FloorY, -1.57f), 270f, mWood, mLeather); // P4
            MakeChair(meshesRoot, "BoothsChairsTables_SM_Chair2",  new Vector3(-2.66f, FloorY,  0.30f), 180f, mWood, mLeather); // P5
            MakeChair(meshesRoot, "SeatsAndTables_SM_Chair21",     new Vector3( 4.29f, FloorY, -1.07f), 270f, mWood, mLeather); // P6
            MakeChair(meshesRoot, "SeatsAndTables_SM_Chair9",      new Vector3( 1.35f, FloorY, -1.50f), 103f, mWood, mLeather);

            // Required SE Ceiling Lamp SM_CeilingLamp_144 + matching Point Light (9)
            var lamp = new GameObject("SM_CeilingLamp_144");
            lamp.transform.SetParent(meshesRoot, false);
            lamp.transform.position = new Vector3(4.70f, FloorY + 3.69f, -3.90f);
            Box(lamp.transform, "Cord",  new Vector3(0f, -0.88f, 0f), new Vector3(0.03f, 1.76f, 0.03f), mIron);
            Box(lamp.transform, "Shade", new Vector3(0f, -1.80f, 0f), new Vector3(0.24f, 0.16f, 0.24f), mBrass);
            Box(lamp.transform, "Bulb",  new Vector3(0f, -1.91f, 0f), new Vector3(0.10f, 0.10f, 0.10f), mBulb);

            var pt9Go = new GameObject("Point Light (9)");
            pt9Go.transform.position = new Vector3(4.70f, FloorY + 1.65f, -3.90f);
            var pt9 = pt9Go.AddComponent<Light>();
            pt9.type = LightType.Point;
            pt9.color = new Color(1.0f, 0.80f, 0.52f);
            pt9.intensity = 1.6f;
            pt9.range = 4.5f;

            // Warm café ambient lights & Main Camera
            var lightsRoot = new GameObject("CafeBaseLights").transform;
            Vector3[] hallPts = {
                new Vector3( 0.0f, FloorY + 2.70f,  1.2f),
                new Vector3( 4.5f, FloorY + 2.70f,  1.2f),
                new Vector3( 6.8f, FloorY + 2.60f, -1.2f),
                new Vector3( 1.0f, FloorY + 2.70f, -2.5f),
            };
            for (int i = 0; i < hallPts.Length; i++)
            {
                var lg = new GameObject($"HallWarmLight_{i}");
                lg.transform.SetParent(lightsRoot, false);
                lg.transform.position = hallPts[i];
                var l = lg.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(1.0f, 0.82f, 0.56f);
                l.intensity = 1.8f;
                l.range = 6.5f;
            }

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 38f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 120f;
            cam.allowMSAA = true;
            camGo.AddComponent<UniversalAdditionalCameraData>();
            camGo.transform.position = new Vector3(2.8f, FloorY + 1.6f, -1.0f);
            camGo.transform.LookAt(new Vector3(1.68f, FloorY + 1.3f, 3.28f));

            // 5. Optional VRM Character Lin_Front (auto-loads Assets/MV/Characters/lin.vrm if user placed it, else builds clean placeholder mannequin)
            var vrmAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MV/Characters/lin.vrm");
            GameObject linGo;
            if (vrmAsset != null)
            {
                linGo = (GameObject)PrefabUtility.InstantiatePrefab(vrmAsset);
                linGo.name = "Lin_Front";
            }
            else
            {
                linGo = new GameObject("Lin_Front");
                Box(linGo.transform, "Placeholder_Torso", new Vector3(0f, 1.12f, 0f), new Vector3(0.32f, 0.54f, 0.20f), mLeather);
                Box(linGo.transform, "Placeholder_Head",  new Vector3(0f, 1.54f, 0f), new Vector3(0.22f, 0.24f, 0.22f), mBulb);
                Box(linGo.transform, "Placeholder_Skirt", new Vector3(0f, 0.52f, 0f), new Vector3(0.36f, 0.64f, 0.24f), mIron);
            }
            linGo.transform.position = new Vector3(1.68f, FloorY + 0.16f, 3.28f);
            linGo.transform.rotation = Quaternion.Euler(0f, 158f, 0f);

            // Configure clean warm twilight ambient
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.18f, 0.14f, 0.11f);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, BaseScenePath))
                throw new InvalidOperationException("Failed to save " + BaseScenePath);
            AssetDatabase.SaveAssets();
            return $"STANDALONE_CAFE_SHELL_OK: {BaseScenePath} (vrm_loaded={vrmAsset != null})";
        }
    }
}
