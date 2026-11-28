using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CoffeeMV.Editor
{
    /// <summary>
    /// Isolated v5 Scene Builder:
    /// 1) Clones CoffeeShop_MV_v4.unity -> Assets/CoffeeMV/Scenes/CoffeeShop_MV_v5.unity (leaves v4 untouched, preserves v4.3 French Stage & 3D Lin_Front + MicStand identically!).
    /// 2) Creates isolated Assets/CoffeeMV/Settings/CoffeeMV_V5_RPAsset.asset (cloned from PC_RPAsset) with MSAA = 8x!
    /// 3) Anti-flicker cleanup: hides venetian blinds, adds rolled top valances, sleeves sub-3px ceiling lamp cords to >= 3.0cm dark iron conduits, darkens skybox to Parisian dusk.
    /// 4) Builds TWO swappable multi-layered 3D paper-cut theatre exterior sets outside West windows:
    ///    - Exterior_ParisStreet (real cobblestone ground, streetlamps, Haussmann facades w/ warm glowing windows, dark dusk sky — darker than café interior!)
    ///    - Exterior_BridgeSeine (Seine waves, craft-rail lighted paper boat Exterior_TrackBoat, distant Pont du Carrousel, twilight sky)
    ///    Plus new >= 0.28m deep walnut West windowsill at (-3.08, floorY+0.92, -1.60) with closed glass pane & thick mullions.
    /// 5) Rebuilds Paper_Lin, Paper_Boy (NEW, seated at Boy's table SM_Table19), Paper_P3 (authentic flat red beret + walking rig), Paper_P4 (relocated to East end of SM_Table10 facing West), Paper_P6, P1/P2/P5.
    /// 6) Builds all v5 story props (Section 4 of 分镜_v5.md): Dimmer knob + SALLE/SCÈNE plaque, PLATS DU JOUR chalkboard, 3 serving dishes (spacing 0.22m <= 0.35m) + order tickets + fork, P6 salad bowl, Service bell + folded beige scarf, 3 dual-sided menus in stands, 2 V60 drippers + drip tray, rotatable tear-off wall calendar (MERCREDI/JEUDI/Back) at SE Booth.
    /// </summary>
    public static class CoffeeMvSceneV5Builder
    {
        public const string SourceScenePath = "Assets/CoffeeMV/Scenes/CoffeeShop_MV_v4.unity";
        public const string TargetScenePath = "Assets/CoffeeMV/Scenes/CoffeeShop_MV_v5.unity";
        public const string V5RpAssetPath = "Assets/CoffeeMV/Settings/CoffeeMV_V5_RPAsset.asset";
        public const string TexV5Dir = "Assets/CoffeeMV/Textures/V5";

        public const float FloorY = -6.8168f;
        public const float BarTopY = FloorY + 0.88f;     // -5.9368
        public const float TableTopY = FloorY + 0.793f;  // -6.0238

        [MenuItem("CoffeeMV/Phase5 Build Scene V5 (Isolated, MSAA8x, Paper Theatre)")]
        public static void BuildMenu() => Debug.Log(BuildV5Scene());

        static Material TexLitMat(string name, string texFile, Color tint, float smooth = 0.12f, bool unlit = false, bool emissive = false, float emGain = 0.0f)
        {
            string matPath = $"Assets/CoffeeMV/Materials/V5/{name}.mat";
            CoffeeUrpMeshKit.EnsureDir("Assets/CoffeeMV/Materials/V5");
            var sh = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            var m = new Material(sh);
            m.SetColor("_BaseColor", tint);
            if (!unlit)
            {
                m.SetFloat("_Metallic", 0f);
                m.SetFloat("_Smoothness", smooth);
            }
            var tex = CoffeeUrpMeshKit.LoadTex($"{TexV5Dir}/{texFile}", false, false, false, 2048);
            if (tex != null) m.SetTexture("_BaseMap", tex);
            if (emissive && !unlit)
            {
                m.EnableKeyword("_EMISSION");
                if (tex != null) m.SetTexture("_EmissionMap", tex);
                m.SetColor("_EmissionColor", tint * emGain);
            }
            var old = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (old != null)
            {
                old.shader = m.shader;
                old.CopyPropertiesFromMaterial(m);
                old.shaderKeywords = m.shaderKeywords;
                EditorUtility.SetDirty(old);
                UnityEngine.Object.DestroyImmediate(m);
                return old;
            }
            AssetDatabase.CreateAsset(m, matPath);
            return m;
        }

        public static string BuildV5Scene()
        {
            var sb = new StringBuilder();
            CoffeeUrpMeshKit.ClearCaches();
            AssetDatabase.Refresh();

            // 1. Ensure isolated v5 URP asset with MSAA = 8x
            EnsureV5UrpAsset(sb);

            // 2. Clone v4 scene -> v5 scene (NEVER touch v4!)
            if (File.Exists(Path.Combine(Directory.GetCurrentDirectory(), TargetScenePath)))
                AssetDatabase.DeleteAsset(TargetScenePath);
            if (!AssetDatabase.CopyAsset(SourceScenePath, TargetScenePath))
                throw new InvalidOperationException($"Failed to copy {SourceScenePath} -> {TargetScenePath}");
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);
            if (scene.path != TargetScenePath)
                throw new InvalidOperationException($"Safety abort: active scene is '{scene.path}'");

            var bundle = new CoffeeUrpMeshKit.MeshBundle("Phase5V5SceneMeshes");
            var stageRoot = GameObject.Find("MV_Stage")?.transform;
            if (stageRoot == null) throw new InvalidOperationException("MV_Stage not found in CoffeeShop_MV_v5.unity");

            // Remove old v4 driver/recorder from v5 scene so v5 uses strictly v5 scripts
            var oldDrv = stageRoot.GetComponent<CoffeeMV.CoffeePilotDriverV4>();
            if (oldDrv != null) UnityEngine.Object.DestroyImmediate(oldDrv);
            var oldRec = stageRoot.GetComponent<CoffeeMV.CoffeePlayRecorderV4>();
            if (oldRec != null) UnityEngine.Object.DestroyImmediate(oldRec);

            // 3. Anti-flicker cleanup: raise/hide venetian blinds, sleeve sub-3px lamp cords, darken skybox
            CleanThinLinesAndLightingV5(stageRoot, bundle, sb);

            // 4. Relocate furniture cleanly for Paper_Boy & Paper_P4 (zero collision!)
            RelocateChairsV5(sb);

            // 5. Build West Windowsill + Glass Pane + Swappable Paper-Cut Exterior Sets (Street + Bridge/Seine)
            BuildWestWindowAndExteriorsV5(stageRoot, bundle, sb);

            // 6. Rebuild redesigned Craft-Paper Puppets (Paper_Lin, Paper_Boy, Paper_P3, Paper_P4, Paper_P6, P1/P2/P5)
            RebuildPuppetsV5(stageRoot, bundle, sb);

            // 7. Build all v5 Props (Dimmer, Chalkboard, 3 Dishes + Salad, Service Bell + Folded Scarf, 3 Menus, 2 V60s, Wall Calendar)
            BuildPropsV5(stageRoot, bundle, sb);

            // 7b. Build French Chanson Dropped Coffered Ceiling, Chandeliers, Wall Boiserie/Posters/Mirror, Velvet Drapes & Rich Bistro Tabletop Decor
            BuildFrenchCeilingAndCafeDecorV5(stageRoot, bundle, sb);

            // 7b2. Build 1950s Parisian Walnut Credenza & Wood-Cased Retro CRT Café Television (v5.3)
            BuildRetroCafeTvV5(stageRoot, bundle, sb);

            // 7c. Build Clean Cone-Free Soft-Warm Stage Spotlights (ZERO low-poly cones, ZERO ceiling sweeps!)
            BuildDynamicWarmStageLightsV5(stageRoot, bundle, sb);

            // 8. Attach v5 Driver + Recorder (added once compiled; safe reflection/type lookup)
            var drv5Type = Type.GetType("CoffeeMV.CoffeePilotDriverV5, Assembly-CSharp");
            if (drv5Type != null && stageRoot.GetComponent(drv5Type) == null)
                stageRoot.gameObject.AddComponent(drv5Type);
            var rec5Type = Type.GetType("CoffeeMV.CoffeePlayRecorderV5, Assembly-CSharp");
            if (rec5Type != null && stageRoot.GetComponent(rec5Type) == null)
                stageRoot.gameObject.AddComponent(rec5Type);

            bundle.SaveAll();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, TargetScenePath))
                throw new InvalidOperationException("Failed to save " + TargetScenePath);

            sb.AppendLine("SCENE_V5_BUILD_OK: " + TargetScenePath);
            return sb.ToString();
        }

        static void EnsureV5UrpAsset(StringBuilder sb)
        {
            CoffeeUrpMeshKit.EnsureDir("Assets/CoffeeMV/Settings");
            if (AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(V5RpAssetPath) == null)
            {
                AssetDatabase.CopyAsset("Assets/Settings/PC_RPAsset.asset", V5RpAssetPath);
                AssetDatabase.Refresh();
            }
            var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(V5RpAssetPath);
            if (rp != null)
            {
                rp.msaaSampleCount = 8;
                rp.renderScale = 1.0f;
                rp.supportsHDR = true;
                rp.maxAdditionalLightsCount = 8;
                EditorUtility.SetDirty(rp);
                AssetDatabase.SaveAssets();
                sb.AppendLine($"Configured isolated {V5RpAssetPath} with msaaSampleCount={rp.msaaSampleCount}, maxAdditionalLightsCount={rp.maxAdditionalLightsCount}");
            }
        }

        static void CleanThinLinesAndLightingV5(Transform stageRoot, CoffeeUrpMeshKit.MeshBundle bundle, StringBuilder sb)
        {
            // 1) Hide all venetian blinds (blinds raised cleanly per Section 4!)
            int blindsHidden = 0;
            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t.name.IndexOf("VenetianBlind", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (t.gameObject.activeSelf) { t.gameObject.SetActive(false); blindsHidden++; }
                }
            }

            // 2) Sleeve thin vertical hanging cords on all active SM_CeilingLamp_* with 3.0cm matte wrought-iron conduit rods!
            var oldSleeves = stageRoot.Find("V5_AntiFlickerLampSleeves");
            if (oldSleeves != null) UnityEngine.Object.DestroyImmediate(oldSleeves.gameObject);
            var sleeveRoot = new GameObject("V5_AntiFlickerLampSleeves").transform;
            sleeveRoot.SetParent(stageRoot, false);
            var ironMat = CoffeeUrpMeshKit.SolidMat("V5", "v5_lamp_conduit_iron", new Color(0.14f, 0.13f, 0.13f), 0.45f, 0.25f);
            int sleeved = 0;
            var seenPos = new HashSet<string>();
            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (!t.gameObject.activeInHierarchy) continue;
                if (!t.name.StartsWith("SM_CeilingLamp_")) continue;
                var r = t.GetComponentInChildren<Renderer>(false);
                if (r == null) continue;
                var b = r.bounds;
                string key = $"{b.center.x:F2}_{b.center.z:F2}";
                if (!seenPos.Add(key)) continue;
                // Cord runs from ceiling (b.max.y) down to lamp canopy (~b.min.y + 0.24m)
                float topY = b.max.y;
                float botY = b.min.y + 0.24f;
                float h = Mathf.Max(0.2f, topY - botY);
                CoffeeUrpMeshKit.Cyl(bundle, $"conduit_{sleeved}", sleeveRoot,
                    new Vector3(b.center.x, botY + h * 0.5f, b.center.z),
                    0.015f, h, ironMat, default, 10); // diameter 3.0cm => >= 3.5px at 1080p!
                sleeved++;
            }

            // 3) Replace bright daytime skybox with a dark Parisian dusk sky material so zero daytime white/grass sky leaks!
            var duskSkyMat = CoffeeUrpMeshKit.SolidMat("V5", "v5_dusk_skybox_fallback", new Color(0.05f, 0.06f, 0.12f), 0f, 0f);
            var skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                string skyPath = "Assets/CoffeeMV/Materials/V5/v5_dusk_skybox.mat";
                var sm = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
                if (sm == null)
                {
                    sm = new Material(skyShader);
                    AssetDatabase.CreateAsset(sm, skyPath);
                }
                sm.SetFloat("_SunDisk", 0f);
                sm.SetFloat("_AtmosphereThickness", 0.35f);
                sm.SetColor("_SkyTint", new Color(0.06f, 0.08f, 0.16f));
                sm.SetColor("_GroundColor", new Color(0.04f, 0.04f, 0.06f));
                sm.SetFloat("_Exposure", 0.28f);
                EditorUtility.SetDirty(sm);
                RenderSettings.skybox = sm;
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            // Balanced warm Parisian dusk ambient (restores pre-v5.1 ceiling stability while preserving candle & spotlight pools!)
            RenderSettings.ambientSkyColor = new Color(0.18f, 0.16f, 0.20f);
            RenderSettings.ambientEquatorColor = new Color(0.24f, 0.19f, 0.14f);
            RenderSettings.ambientGroundColor = new Color(0.11f, 0.08f, 0.06f);
            RenderSettings.ambientIntensity = 0.48f;

            // Keep directional sun & steady legacy hall lights on standard layer (default=1) for rock-solid pre-v5.1 roof illumination!
            foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type == LightType.Directional)
                {
                    l.color = new Color(0.95f, 0.78f, 0.58f);
                    l.intensity = 0.14f;
                }
                else if (l.type == LightType.Point && l.transform.position.x < -2.2f && l.transform.position.x > -3.4f && !l.transform.IsChildOf(stageRoot.Find("FrenchStage_North")))
                {
                    l.intensity = 0f;
                }
                else if (l.type == LightType.Point && !l.transform.IsChildOf(stageRoot.Find("FrenchStage_North")))
                {
                    l.intensity = Mathf.Min(l.intensity, 0.45f);
                }
            }
            // Reposition WestTable_WarmFill safely away from wall to softly separate P5 & P4 without flattening twilight depth
            var westFill = stageRoot.Find("WestTable_WarmFill")?.GetComponent<Light>();
            if (westFill != null)
            {
                westFill.transform.position = new Vector3(-1.15f, FloorY + 1.85f, -0.35f);
                westFill.intensity = 0.72f;
                westFill.range = 4.2f;
            }
            // Replace FrenchStage Edison bulb material with bright warm-amber Unlit glow + add 2 lower hanging arch bokeh bulbs for ST7!
            var stageNorth = stageRoot.Find("FrenchStage_North");
            if (stageNorth != null)
            {
                var bulbGlowM = CoffeeUrpMeshKit.SolidMat("V5", "v5_arch_bulb_unlit", new Color(1.0f, 0.88f, 0.50f), 0f, 0f);
                bulbGlowM.shader = Shader.Find("Universal Render Pipeline/Unlit");
                bulbGlowM.SetColor("_BaseColor", new Color(1.0f, 0.88f, 0.48f));
                for (int bi = 0; bi <= 10; bi++)
                {
                    var bmr = stageNorth.Find($"bulb_globe_{bi}")?.GetComponent<MeshRenderer>();
                    if (bmr != null) bmr.sharedMaterial = bulbGlowM;
                }
                var oldDrop = stageRoot.Find("V5_ArchHangingBulbs");
                if (oldDrop != null) UnityEngine.Object.DestroyImmediate(oldDrop.gameObject);
                var oldDropInNorth = stageNorth.Find("V5_ArchHangingBulbs");
                if (oldDropInNorth != null) UnityEngine.Object.DestroyImmediate(oldDropInNorth.gameObject);
                var dropRoot = new GameObject("V5_ArchHangingBulbs").transform;
                dropRoot.SetParent(stageRoot, false); // stageRoot is at world origin (0,0,0) so world coords match 1:1!
                var brassWireM = CoffeeUrpMeshKit.SolidMat("FrenchStage", "fs_brass", new Color(0.76f, 0.60f, 0.24f), 0.72f, 0.48f);
                // 3 warm hanging Edison drops draped across the RIGHT-FRONT arch curve so ST7 (50mm right-3/4) shoots directly through 3 glowing bokeh orbs!
                var drops = new[] {
                    (new Vector3(2.42f, FloorY + 2.34f, 3.06f), new Vector3(2.34f, FloorY + 1.78f, 2.42f)),
                    (new Vector3(2.14f, FloorY + 2.46f, 3.06f), new Vector3(2.14f, FloorY + 1.84f, 2.40f)),
                    (new Vector3(1.88f, FloorY + 2.52f, 3.06f), new Vector3(1.92f, FloorY + 1.78f, 2.40f)),
                };
                for (int di = 0; di < drops.Length; di++)
                {
                    CoffeeUrpMeshKit.Rod(bundle, $"drop_cord_{di}", dropRoot, drops[di].Item1, drops[di].Item2, 0.008f, brassWireM, 8);
                    CoffeeUrpMeshKit.Cyl(bundle, $"drop_globe_{di}", dropRoot, drops[di].Item2 - new Vector3(0f, 0.036f, 0f), 0.042f, 0.075f, bulbGlowM, default, 16);
                }
                // Separate StageFloorLamp clearly forward of red curtain tieback bar (fixes S02/S04/S20 cross overlap!)
                var flamp = stageNorth.Find("StageFloorLamp");
                if (flamp != null) flamp.localPosition = new Vector3(-0.62f, 0.16f, 0.14f);
                // Nudge MusicStand +6cm East so 3D Lin's left wrist cuff in S48 stays cleanly separated!
                var mstand = stageNorth.Find("MusicStand");
                if (mstand != null) mstand.localPosition = new Vector3(0.74f, 0.16f, 0.28f);
            }
            // Shift StandingChalkboard_SE +19cm East cleanly away from SE Booth backrest (fixes S39 visual overlap!)
            var standCb = GameObject.Find("StandingChalkboard_SE");
            if (standCb != null) standCb.transform.position = new Vector3(6.58f, FloorY, -4.16f);
            // Shift decorative tabletop potted plant SM_PlantPot6 (1) slightly North-West on its own table so ST6 over P5's shoulder has a 100% unobstructed sightline to Stage!
            var plantSt6 = GameObject.Find("SM_PlantPot6 (1)");
            if (plantSt6 != null) plantSt6.transform.position = new Vector3(-0.98f, plantSt6.transform.position.y, 1.38f);
            // Hide legacy v4 single V60_DripperStand (wherever in hierarchy!) so Chalkboard_PlatsDuJour & P3's ServiceBell have 100% clean zero-clipping clearance!
            var oldV60Stand = GameObject.Find("V60_DripperStand");
            if (oldV60Stand != null) oldV60Stand.SetActive(false);

            // Hide broken-UV wine-glass wall painting on North wall (replaced cleanly by framed Poster_N_4 'LA SEINE'!)
            int hidBroken = 0, rotCable = 0;
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr.name == "WallProps_SM_WallPainting_15")
                {
                    tr.gameObject.SetActive(false);
                    hidBroken++;
                }
                // Hide bulging static MicStand XLR cable mesh (scene instance only — never mutates prefab!) -> sleek cordless stage mic, zero wrist slicing in S10/S13!
                if (tr.name == "Cable" && tr.parent != null && tr.parent.name.IndexOf("MicStand", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    tr.gameObject.SetActive(false);
                    rotCable++;
                }
            }
            sb.AppendLine($"v5.3.1 cleanup: hidBrokenWallPainting={hidBroken}, rotatedMicCable={rotCable}");

            // Soft warm fill over Boy's table & serving counter (kept gentle so real flickering Boy table candle shines!)
            var oldBoyFill = stageRoot.Find("V5_BoyTableFill");
            if (oldBoyFill != null) UnityEngine.Object.DestroyImmediate(oldBoyFill.gameObject);
            var bf = new GameObject("V5_BoyTableFill");
            bf.transform.SetParent(stageRoot, false);
            bf.transform.position = new Vector3(4.65f, FloorY + 2.05f, 0.35f);
            var bfl = bf.AddComponent<Light>();
            bfl.type = LightType.Point;
            bfl.color = new Color(1.0f, 0.87f, 0.68f);
            bfl.intensity = 0.55f;
            bfl.range = 3.6f;
            bfl.shadows = LightShadows.None;

            sb.AppendLine($"Anti-flicker cleanup: hid {blindsHidden} blinds, sleeved {sleeved} ceiling lamp cords (3.0cm), set dark dusk skybox");
        }

        static void RelocateChairsV5(StringBuilder sb)
        {
            // 1) Move SM_Chair9 cleanly to East end of SM_Table10 (1.56, floorY, -1.57) facing West (rotY=90) for Paper_P4
            var ch9 = GameObject.Find("SeatsAndTables_SM_Chair9");
            if (ch9 != null)
            {
                ch9.transform.position = new Vector3(1.56f, FloorY, -1.57f);
                ch9.transform.eulerAngles = new Vector3(0f, 90f, 0f);
                sb.AppendLine("Relocated SM_Chair9 to (1.56, -1.57) rotY=90 for Paper_P4 (facing West toward window)");
            }
            // Pull SM_Chair4 (old P4 West chair) slightly tucked neatly so West window path is wide open
            var ch4 = GameObject.Find("SeatsAndTables_SM_Chair4");
            if (ch4 != null)
            {
                ch4.transform.position = new Vector3(-1.02f, FloorY, -1.57f);
                ch4.transform.eulerAngles = new Vector3(0f, 270f, 0f);
            }

            // 2) Position Boy's chair (SM_Chair24) cleanly at West end of SM_Table19 (4.06, floorY, 0.22) facing East (rotY=270)
            var ch24 = GameObject.Find("SeatsAndTables_SM_Chair24");
            if (ch24 != null)
            {
                ch24.transform.position = new Vector3(4.06f, FloorY, 0.22f);
                ch24.transform.eulerAngles = new Vector3(0f, 270f, 0f);
                sb.AppendLine("Positioned SM_Chair24 at (4.06, 0.22) rotY=270 for Paper_Boy");
            }
            // 3) Position Paper_Lin's chair at North side of SM_Table19 (SM_Chair19 (1)) cleanly at (4.83, floorY, 0.96) facing South (rotY=0)
            var chBoyN = GameObject.Find("SeatsAndTables_SM_Chair19 (1)");
            if (chBoyN != null)
            {
                chBoyN.transform.position = new Vector3(4.83f, FloorY, 0.96f);
                chBoyN.transform.eulerAngles = new Vector3(0f, 0f, 0f);
                sb.AppendLine("Positioned SM_Chair19 (1) at (4.83, 0.96) rotY=0 for Paper_Lin at Boy's table");
            }
        }

        static void BuildWestWindowAndExteriorsV5(Transform stageRoot, CoffeeUrpMeshKit.MeshBundle bundle, StringBuilder sb)
        {
            var oldWin = stageRoot.Find("V5_WestWindowAndExteriors");
            if (oldWin != null) UnityEngine.Object.DestroyImmediate(oldWin.gameObject);
            var root = new GameObject("V5_WestWindowAndExteriors").transform;
            root.SetParent(stageRoot, false);

            var walnut = CoffeeUrpMeshKit.SolidMat("FrenchStage", "fs_walnut", new Color(0.22f, 0.12f, 0.08f), 0.08f, 0.42f);
            var walnutDark = CoffeeUrpMeshKit.SolidMat("FrenchStage", "fs_walnutDark", new Color(0.14f, 0.08f, 0.05f), 0.08f, 0.35f);
            var blindRollM = CoffeeUrpMeshKit.CardM("v5_blind_valance", new Color(0.72f, 0.65f, 0.54f), 0.08f, 0);
            // Crystal-clear low-glare window glass (alpha=0.015 so exterior paper-cut Parisian street reads crisply in S03!)
            var glassM = CoffeeUrpMeshKit.SolidMat("V5", "v5_window_glass", new Color(0.76f, 0.84f, 0.92f), 0.02f, 0.14f, true, 0.015f);

            // Reduce milky opacity & harsh specular reflection orbs on original café window glass M_Glass_2 (only via scene renderer material override!)
            foreach (var winWallName in new[] { "WallsAndFloors_SM_Wall_Windows_3m_9", "WallsAndFloors_SM_Wall_Windows_3m_Door_11 (1)0" })
            {
                var wgo = GameObject.Find(winWallName);
                if (wgo == null) continue;
                foreach (var r in wgo.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = r.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] != null && mats[i].name.Contains("Glass"))
                        {
                            mats[i] = glassM;
                            changed = true;
                        }
                    }
                    if (changed) r.sharedMaterials = mats;
                }
            }

            // ---- A. New West Windowsill (>= 0.34m deep!) ONLY on pure non-door window panes (z=-2.58..-1.52 & North bay z=+0.42..+3.28) — NEVER crosses the glass door! ----
            var winSet = new GameObject("WestWindow_SillAndFrame").transform;
            winSet.SetParent(root, false);
            float sillTopY = FloorY + 0.96f; // natural elbow height for 1.71m Paper_Lin standing at (-2.56, -2.02)!
            // South non-door pane sill (stops cleanly BEFORE door jamb at z=-1.50!)
            CoffeeUrpMeshKit.ChamferBox(bundle, "west_sill_board_S", winSet, new Vector3(-2.96f, sillTopY - 0.025f, -2.04f), new Vector3(0.36f, 0.050f, 1.06f), walnut, default, 0.006f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "west_sill_apron_S", winSet, new Vector3(-2.95f, sillTopY - 0.080f, -2.04f), new Vector3(0.26f, 0.065f, 1.02f), walnutDark, default, 0.004f);
            foreach (float bz in new[] { -2.42f, -1.66f })
                CoffeeUrpMeshKit.ChamferBox(bundle, "sill_bracket", winSet, new Vector3(-2.95f, sillTopY - 0.145f, bz), new Vector3(0.22f, 0.085f, 0.055f), walnutDark, default, 0.003f);
            // North pure-window bay sill (z=+0.42..+3.26)
            CoffeeUrpMeshKit.ChamferBox(bundle, "west_sill_board_N", winSet, new Vector3(-2.96f, sillTopY - 0.025f, +1.84f), new Vector3(0.36f, 0.050f, 2.84f), walnut, default, 0.006f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "west_sill_apron_N", winSet, new Vector3(-2.95f, sillTopY - 0.080f, +1.84f), new Vector3(0.26f, 0.065f, 2.78f), walnutDark, default, 0.004f);
            // Visible closed glass windowpane + thick anti-aliased wooden mullions (>= 4.5cm thick!)
            CoffeeUrpMeshKit.ChamferBox(bundle, "west_glass_pane", winSet, new Vector3(-3.16f, FloorY + 1.88f, -2.04f), new Vector3(0.010f, 1.84f, 1.06f), glassM, default, 0f);
            foreach (float mz in new[] { -2.54f, -1.52f })
                CoffeeUrpMeshKit.ChamferBox(bundle, "mullion_v", winSet, new Vector3(-3.14f, FloorY + 1.88f, mz), new Vector3(0.055f, 1.86f, 0.052f), walnutDark, default, 0.004f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "mullion_h", winSet, new Vector3(-3.14f, FloorY + 2.26f, -2.04f), new Vector3(0.055f, 0.052f, 1.08f), walnutDark, default, 0.004f);
            // Rolled-up venetian blind valances neatly tucked at top of BOTH West windows (z=-1.12 and z=+1.88)
            CoffeeUrpMeshKit.ChamferBox(bundle, "blind_box_S", winSet, new Vector3(-3.09f, FloorY + 2.72f, -1.12f), new Vector3(0.11f, 0.12f, 2.84f), blindRollM, default, 0.006f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "blind_box_N", winSet, new Vector3(-3.09f, FloorY + 2.72f, +1.88f), new Vector3(0.11f, 0.12f, 2.84f), blindRollM, default, 0.006f);

            // ---- B. Swappable Exterior Layer 1: Paper-Cut Parisian Dusk Streetscape (Exterior_ParisStreet) ----
            var street = new GameObject("Exterior_ParisStreet").transform;
            street.SetParent(root, false);

            var sidewalkM = CoffeeUrpMeshKit.CardM("v5_ext_sidewalk", new Color(0.28f, 0.25f, 0.30f), 0.08f, 2);
            var roadM = CoffeeUrpMeshKit.CardM("v5_ext_road", new Color(0.14f, 0.14f, 0.20f), 0.08f, 2);
            var bldgNearM = CoffeeUrpMeshKit.CardM("v5_ext_bldg1", new Color(0.32f, 0.28f, 0.34f), 0.06f, 1);
            var bldgMidM = CoffeeUrpMeshKit.CardM("v5_ext_bldg2", new Color(0.23f, 0.21f, 0.29f), 0.06f, 1);
            var roofM = CoffeeUrpMeshKit.CardM("v5_ext_roof", new Color(0.10f, 0.11f, 0.18f), 0.06f, 1);
            var ironExtM = CoffeeUrpMeshKit.CardM("v5_ext_iron", new Color(0.08f, 0.09f, 0.12f), 0.08f, 1);
            var treeM = CoffeeUrpMeshKit.CardM("v5_ext_tree", new Color(0.15f, 0.20f, 0.16f), 0.06f, 2);
            // Bright crisp unlit amber Haussmann windows & Parisian streetlamp lanterns so S03 unmistakably reads as a paper-cut Parisian dusk street!
            var winGlowM = CoffeeUrpMeshKit.SolidMat("V5", "v5_ext_win_glow", new Color(1.0f, 0.80f, 0.44f), 0f, 0f);
            winGlowM.shader = Shader.Find("Universal Render Pipeline/Unlit");
            winGlowM.SetColor("_BaseColor", new Color(0.96f, 0.74f, 0.38f));
            var lampGlowM = CoffeeUrpMeshKit.SolidMat("V5", "v5_ext_lamp_glow", new Color(1.0f, 0.90f, 0.54f), 0f, 0f);
            lampGlowM.shader = Shader.Find("Universal Render Pipeline/Unlit");
            lampGlowM.SetColor("_BaseColor", new Color(1.0f, 0.88f, 0.48f));
            var duskSkyMat = TexLitMat("v5_dusk_sky_plane", "dusk_sky_v5.png", new Color(1.0f, 1.0f, 1.0f), 0f, true);

            // Real solid sidewalk + pale curb + cobbled Parisian street meeting the café exterior wall seamlessly (ZERO horizon gap!)
            CoffeeUrpMeshKit.ChamferBox(bundle, "ext_sidewalk", street, new Vector3(-4.80f, FloorY - 0.04f, 0.40f), new Vector3(3.10f, 0.14f, 18.0f), sidewalkM, default, 0.01f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "ext_curb", street, new Vector3(-6.35f, FloorY - 0.04f, 0.40f), new Vector3(0.22f, 0.18f, 18.0f), bldgNearM, default, 0.01f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "ext_road", street, new Vector3(-9.60f, FloorY - 0.14f, 0.40f), new Vector3(6.60f, 0.10f, 18.0f), roadM, default, 0f);

            // Near layer (x=-5.4): 4 Parisian Haussmann folded-paper streetlamps (lower lantern y=+2.25m so clearly visible through café windows in S03!)
            foreach (float lz in new[] { -2.40f, -0.35f, +1.55f, +3.40f })
            {
                CoffeeUrpMeshKit.Cyl(bundle, "sl_base", street, new Vector3(-5.45f, FloorY + 0.28f, lz), 0.11f, 0.56f, ironExtM, default, 10);
                CoffeeUrpMeshKit.Cyl(bundle, "sl_pole", street, new Vector3(-5.45f, FloorY + 1.32f, lz), 0.044f, 1.72f, ironExtM, default, 10);
                CoffeeUrpMeshKit.ChamferBox(bundle, "sl_lantern", street, new Vector3(-5.45f, FloorY + 2.28f, lz), new Vector3(0.26f, 0.34f, 0.26f), lampGlowM, default, 0.01f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "sl_cap", street, new Vector3(-5.45f, FloorY + 2.50f, lz), new Vector3(0.36f, 0.10f, 0.36f), ironExtM, default, 0.01f);
                var sL = new GameObject($"StreetLampLight_{lz:F1}");
                sL.transform.SetParent(street, false);
                sL.transform.position = new Vector3(-5.05f, FloorY + 2.15f, lz);
                var slc = sL.AddComponent<Light>();
                slc.type = LightType.Point;
                slc.color = new Color(1.0f, 0.78f, 0.44f);
                slc.intensity = 2.60f;
                slc.range = 6.5f;
                slc.shadows = LightShadows.None;
            }
            // Cut-paper Parisian plane trees at x=-6.2 (layered flat-faceted silhouettes visible through windows!)
            foreach (float tz in new[] { -1.45f, +0.75f, +2.65f })
            {
                CoffeeUrpMeshKit.ChamferBox(bundle, "tree_trunk", street, new Vector3(-6.20f, FloorY + 0.90f, tz), new Vector3(0.14f, 1.80f, 0.18f), ironExtM, default, 0.01f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "tree_crown1", street, new Vector3(-6.15f, FloorY + 2.05f, tz), new Vector3(0.12f, 1.15f, 1.25f), treeM, new Vector3(0f, 0f, 4f), 0.02f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "tree_crown2", street, new Vector3(-6.32f, FloorY + 2.55f, tz + 0.25f), new Vector3(0.12f, 0.90f, 1.05f), treeM, new Vector3(0f, 0f, -3f), 0.02f);
            }

            // Mid layer (x=-8.6..-9.4): Stepped 3D Paper-Cut Haussmann Facades with Mansard Roofs, Balconies & Crisp Lit Windows!
            float[] bZ = { -4.6f, -1.9f, 0.8f, 3.5f, 6.2f };
            float[] bW = { 2.65f, 2.68f, 2.65f, 2.68f, 2.60f };
            float[] bH = { 4.20f, 4.70f, 4.35f, 4.85f, 4.30f };
            for (int i = 0; i < bZ.Length; i++)
            {
                float bx = (i % 2 == 0) ? -8.60f : -9.30f;
                Material bm = (i % 2 == 0) ? bldgNearM : bldgMidM;
                CoffeeUrpMeshKit.ChamferBox(bundle, $"hauss_body_{i}", street, new Vector3(bx, FloorY + bH[i] * 0.5f - 0.10f, bZ[i]), new Vector3(0.28f, bH[i], bW[i]), bm, default, 0.01f);
                CoffeeUrpMeshKit.ChamferBox(bundle, $"hauss_cornice_{i}", street, new Vector3(bx + 0.16f, FloorY + bH[i] - 0.85f, bZ[i]), new Vector3(0.14f, 0.12f, bW[i] + 0.06f), bldgNearM, default, 0.01f);
                CoffeeUrpMeshKit.ChamferBox(bundle, $"hauss_balcony_{i}", street, new Vector3(bx + 0.20f, FloorY + 1.85f, bZ[i]), new Vector3(0.16f, 0.08f, bW[i] - 0.15f), ironExtM, default, 0.006f);
                CoffeeUrpMeshKit.ChamferBox(bundle, $"hauss_roof_{i}", street, new Vector3(bx - 0.12f, FloorY + bH[i] - 0.25f, bZ[i]), new Vector3(0.32f, 0.85f, bW[i] - 0.10f), roofM, new Vector3(0f, 0f, -10f), 0.01f);
                CoffeeUrpMeshKit.ChamferBox(bundle, $"hauss_chim_{i}", street, new Vector3(bx - 0.10f, FloorY + bH[i] + 0.35f, bZ[i] + 0.5f), new Vector3(0.24f, 0.55f, 0.36f), roofM, default, 0.01f);
                // Lit & unlit tall French windows (lower row at y=+1.10m, upper row at y=+2.35m — clearly visible through café windows!)
                for (int row = 0; row < 2; row++)
                {
                    float wy = FloorY + 1.15f + row * 1.25f;
                    for (int col = -1; col <= 1; col++)
                    {
                        float wz = bZ[i] + col * 0.74f;
                        bool lit = ((i + row + col + 10) % 3 != 0);
                        CoffeeUrpMeshKit.ChamferBox(bundle, $"hwin_{i}_{row}_{col}", street,
                            new Vector3(bx + 0.16f, wy, wz), new Vector3(0.04f, 0.76f, 0.40f), lit ? winGlowM : roofM, default, 0.005f);
                    }
                }
            }

            // Soft dusk twilight fill on street facades so paper-cut silhouettes, sidewalk & balconies read cleanly while staying darker than warm café interior!
            var streetFill = new GameObject("StreetDuskFill");
            streetFill.transform.SetParent(street, false);
            streetFill.transform.position = new Vector3(-6.4f, FloorY + 3.2f, 0.5f);
            var stfl = streetFill.AddComponent<Light>();
            stfl.type = LightType.Point;
            stfl.color = new Color(0.62f, 0.68f, 0.92f);
            stfl.intensity = 7.5f;
            stfl.range = 18.0f;
            stfl.shadows = LightShadows.None;

            // Far layer (x=-12.8): Matte dark Parisian dusk paper sky plane (wide 28m so ZERO cutoff in any windowpane!)
            var skyBack = GameObject.CreatePrimitive(PrimitiveType.Quad);
            skyBack.name = "DuskSky_Backdrop";
            UnityEngine.Object.DestroyImmediate(skyBack.GetComponent<Collider>());
            skyBack.transform.SetParent(street, false);
            skyBack.transform.position = new Vector3(-12.8f, FloorY + 3.2f, 0.5f);
            skyBack.transform.eulerAngles = new Vector3(0f, -90f, 0f);
            skyBack.transform.localScale = new Vector3(28f, 12f, 1f);
            skyBack.GetComponent<MeshRenderer>().sharedMaterial = duskSkyMat;

            // ---- C. Swappable Exterior Layer 2: Paper-Cut Seine + Distant Pont du Carrousel + Track Boat (Exterior_BridgeSeine) ----
            var bridgeSet = new GameObject("Exterior_BridgeSeine").transform;
            bridgeSet.SetParent(root, false);

            var stoneParapetM = CoffeeUrpMeshKit.CardM("v5_seine_stone", new Color(0.24f, 0.23f, 0.27f), 0.07f, 2);
            var water1M = CoffeeUrpMeshKit.CardM("v5_seine_water1", new Color(0.14f, 0.22f, 0.38f), 0.10f, 1);
            var water2M = CoffeeUrpMeshKit.CardM("v5_seine_water2", new Color(0.09f, 0.15f, 0.29f), 0.10f, 1);
            var waveCrestM = CoffeeUrpMeshKit.CardM("v5_seine_crest", new Color(0.32f, 0.42f, 0.58f), 0.08f, 0);
            var railWoodM = CoffeeUrpMeshKit.CardM("v5_craft_rail", new Color(0.42f, 0.27f, 0.16f), 0.08f, 2);
            var bridgeStoneM = CoffeeUrpMeshKit.CardM("v5_bridge_stone", new Color(0.32f, 0.29f, 0.31f), 0.07f, 1);
            var boatHullM = CoffeeUrpMeshKit.CardM("v5_boat_hull", new Color(0.74f, 0.68f, 0.60f), 0.07f, 0);
            var boatTrimM = CoffeeUrpMeshKit.CardM("v5_boat_trim", new Color(0.58f, 0.18f, 0.18f), 0.08f, 1);
            var bridgeLampBrightM = CoffeeUrpMeshKit.SolidMat("V5", "v5_bridge_lamp_bright", new Color(1.0f, 0.86f, 0.50f), 0f, 0f);
            bridgeLampBrightM.shader = Shader.Find("Universal Render Pipeline/Unlit");
            bridgeLampBrightM.SetColor("_BaseColor", new Color(0.96f, 0.82f, 0.46f));
            var seineSkyMat = TexLitMat("v5_seine_sky_plane", "seine_sky_v5.png", new Color(1.0f, 1.0f, 1.0f), 0f, true);

            // Near quay sidewalk + low stone embankment (spans 48m z=-18..+30 so ZERO right-windowpane cutoff!)
            CoffeeUrpMeshKit.ChamferBox(bundle, "seine_quay", bridgeSet, new Vector3(-4.50f, FloorY + 0.12f, 6.0f), new Vector3(2.40f, 0.60f, 48.0f), stoneParapetM, default, 0.01f);
            // 3 stepped cut-paper river wave strips with crisp paper-cut wave crest bands (clearly readable in S27!)
            CoffeeUrpMeshKit.ChamferBox(bundle, "seine_river_base", bridgeSet, new Vector3(-8.50f, FloorY + 0.38f, 6.0f), new Vector3(6.80f, 0.12f, 48.0f), water2M, default, 0f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "seine_wave_near", bridgeSet, new Vector3(-6.10f, FloorY + 0.64f, 6.0f), new Vector3(0.08f, 0.52f, 48.0f), water1M, default, 0.01f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "seine_crest_near", bridgeSet, new Vector3(-6.08f, FloorY + 0.91f, 6.0f), new Vector3(0.04f, 0.045f, 48.0f), waveCrestM, default, 0.005f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "seine_wave_mid", bridgeSet, new Vector3(-7.75f, FloorY + 0.78f, 6.0f), new Vector3(0.08f, 0.62f, 48.0f), water2M, default, 0.01f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "seine_crest_mid", bridgeSet, new Vector3(-7.73f, FloorY + 1.10f, 6.0f), new Vector3(0.04f, 0.045f, 48.0f), waveCrestM, default, 0.005f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "seine_wave_far", bridgeSet, new Vector3(-9.40f, FloorY + 0.90f, 6.0f), new Vector3(0.08f, 0.64f, 48.0f), water1M, default, 0.01f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "seine_crest_far", bridgeSet, new Vector3(-9.38f, FloorY + 1.23f, 6.0f), new Vector3(0.04f, 0.045f, 48.0f), waveCrestM, default, 0.005f);

            // Visible Wooden Theatre Track Rail (44m wide!)
            CoffeeUrpMeshKit.ChamferBox(bundle, "boat_track_rail", bridgeSet, new Vector3(-6.95f, FloorY + 0.88f, 6.0f), new Vector3(0.09f, 0.08f, 44.0f), railWoodM, default, 0.008f);
            // Lighted Folded-Paper Bateau-Mouche Boat mounted on track slider!
            var boat = new GameObject("Exterior_TrackBoat").transform;
            boat.SetParent(bridgeSet, false);
            boat.position = new Vector3(-6.95f, FloorY + 0.98f, -1.15f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "boat_slider", boat, new Vector3(0f, -0.06f, 0f), new Vector3(0.12f, 0.08f, 0.24f), railWoodM, default, 0.005f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "boat_hull", boat, new Vector3(0f, 0.10f, 0f), new Vector3(0.14f, 0.20f, 1.38f), boatHullM, default, 0.01f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "boat_stripe", boat, new Vector3(0.075f, 0.14f, 0f), new Vector3(0.02f, 0.06f, 1.32f), boatTrimM, default, 0f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "boat_cabin", boat, new Vector3(0f, 0.30f, 0f), new Vector3(0.12f, 0.22f, 0.92f), boatHullM, default, 0.01f);
            for (int w = -2; w <= 2; w++)
                CoffeeUrpMeshKit.ChamferBox(bundle, $"boat_win_{w}", boat, new Vector3(0.068f, 0.30f, w * 0.17f), new Vector3(0.02f, 0.12f, 0.11f), bridgeLampBrightM, default, 0.003f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "boat_roof", boat, new Vector3(0f, 0.43f, 0f), new Vector3(0.16f, 0.05f, 0.98f), boatTrimM, default, 0.006f);
            for (int l = -2; l <= 2; l++)
                CoffeeUrpMeshKit.Cyl(bundle, $"boat_lamp_{l}", boat, new Vector3(0.07f, 0.49f, l * 0.22f), 0.028f, 0.05f, bridgeLampBrightM, default, 10);

            // Distant Pont du Carrousel (48m wide spanning z=-18..+30, smooth 8-segment curved stone arches, bright glowing pier lamps!)
            float brX = -10.80f;
            float brDeckY = FloorY + 2.02f;
            CoffeeUrpMeshKit.ChamferBox(bundle, "bridge_deck", bridgeSet, new Vector3(brX, brDeckY, 6.0f), new Vector3(0.32f, 0.22f, 48.0f), bridgeStoneM, default, 0.015f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "bridge_parapet", bridgeSet, new Vector3(brX + 0.12f, brDeckY + 0.19f, 6.0f), new Vector3(0.10f, 0.16f, 48.0f), stoneParapetM, default, 0.01f);
            float[] pierZs = { -7.7f, -5.1f, -2.5f, 0.1f, 2.7f, 5.3f, 7.9f, 10.5f, 13.1f, 15.7f, 18.3f, 20.9f };
            for (int pi = 0; pi < pierZs.Length; pi++)
            {
                float pz = pierZs[pi];
                CoffeeUrpMeshKit.ChamferBox(bundle, $"bridge_pier_{pi}", bridgeSet, new Vector3(brX + 0.05f, FloorY + 1.28f, pz), new Vector3(0.42f, 1.56f, 0.40f), bridgeStoneM, default, 0.015f);
                // Bright glowing Pont du Carrousel pier lanterns!
                CoffeeUrpMeshKit.Cyl(bundle, $"br_lamp_pole_{pi}", bridgeSet, new Vector3(brX + 0.16f, brDeckY + 0.58f, pz), 0.036f, 0.68f, ironExtM, default, 10);
                CoffeeUrpMeshKit.Cyl(bundle, $"br_lamp_glow_{pi}", bridgeSet, new Vector3(brX + 0.16f, brDeckY + 0.98f, pz), 0.11f, 0.19f, bridgeLampBrightM, default, 14);
                // Smooth 8-segment curved arch span to next pier
                if (pi < pierZs.Length - 1)
                {
                    float zMid = 0.5f * (pz + pierZs[pi + 1]);
                    float halfSpan = 1.10f;
                    int segs = 8;
                    for (int k = 0; k < segs; k++)
                    {
                        float a0 = Mathf.PI * k / segs;
                        float a1 = Mathf.PI * (k + 1) / segs;
                        float am = 0.5f * (a0 + a1);
                        float segZ = zMid - Mathf.Cos(am) * halfSpan;
                        float segY = (FloorY + 1.25f) + Mathf.Sin(am) * 0.68f;
                        float tilt = Mathf.Atan2(Mathf.Cos(am) * 0.68f, Mathf.Sin(am) * halfSpan) * Mathf.Rad2Deg;
                        CoffeeUrpMeshKit.ChamferBox(bundle, $"arch_{pi}_{k}", bridgeSet,
                            new Vector3(brX + 0.04f, segY, segZ), new Vector3(0.28f, 0.16f, 0.44f), bridgeStoneM,
                            new Vector3(-tilt, 0f, 0f), 0.008f);
                    }
                }
            }
            // Distant Louvre skyline silhouettes behind bridge (52m wide, lower height so upper dusk sky stays visible!)
            CoffeeUrpMeshKit.ChamferBox(bundle, "louvre_sil", bridgeSet, new Vector3(-12.0f, FloorY + 2.35f, 6.0f), new Vector3(0.20f, 1.40f, 52.0f), roofM, default, 0.01f);
            // Twilight Seine sky plane (56m wide z=-22..+34 — ZERO right-pane cutoff even at 24mm!)
            var sSky = GameObject.CreatePrimitive(PrimitiveType.Quad);
            sSky.name = "SeineSky_Backdrop";
            UnityEngine.Object.DestroyImmediate(sSky.GetComponent<Collider>());
            sSky.transform.SetParent(bridgeSet, false);
            sSky.transform.position = new Vector3(-13.0f, FloorY + 3.6f, 6.0f);
            sSky.transform.eulerAngles = new Vector3(0f, -90f, 0f);
            sSky.transform.localScale = new Vector3(56f, 14f, 1f);
            sSky.GetComponent<MeshRenderer>().sharedMaterial = seineSkyMat;

            // Soft cool twilight exterior fill so paper-cut Seine waves, wooden track rail, boat & bridge arches read crisply (still darker than warm café interior!)
            var seineLight = new GameObject("SeineTwilightFill");
            seineLight.transform.SetParent(bridgeSet, false);
            seineLight.transform.position = new Vector3(-7.6f, FloorY + 4.0f, -1.2f);
            var sl = seineLight.AddComponent<Light>();
            sl.type = LightType.Point;
            sl.color = new Color(0.55f, 0.68f, 0.95f);
            sl.intensity = 6.5f;
            sl.range = 14.0f;
            sl.shadows = LightShadows.None;

            var boatWarm = new GameObject("BoatWarmGlow");
            boatWarm.transform.SetParent(boat, false);
            boatWarm.transform.localPosition = new Vector3(0.45f, 0.35f, 0f);
            var bwl = boatWarm.AddComponent<Light>();
            bwl.type = LightType.Point;
            bwl.color = new Color(1.0f, 0.78f, 0.42f);
            bwl.intensity = 2.4f;
            bwl.range = 3.8f;
            bwl.shadows = LightShadows.None;

            // Default active: Parisian streetscape! (BridgeSeine toggled on cleanly for Verse 3 / S25-S30!)
            street.gameObject.SetActive(true);
            bridgeSet.gameObject.SetActive(false);

            sb.AppendLine("Built West Windowsill (0.36m deep + closed glass) + Exterior_ParisStreet & Exterior_BridgeSeine paper-cut sets");
        }

        static void RebuildPuppetsV5(Transform stageRoot, CoffeeUrpMeshKit.MeshBundle bundle, StringBuilder sb)
        {
            // 1) Redesigned Paper_Lin
            CoffeePaperPuppetV5Builder.BuildPaperLinV5(stageRoot, bundle, FloorY);

            // 2) PaperCustomers group: rebuild P1, P2, P3 (new beret + walk rig), P4 (relocated to East end of SM_Table10 facing West!), P5, P6 + NEW Paper_Boy!
            var patRoot = stageRoot.Find("PaperCustomers");
            if (patRoot == null)
            {
                patRoot = new GameObject("PaperCustomers").transform;
                patRoot.SetParent(stageRoot, false);
            }
            // Clear old customer meshes cleanly
            for (int i = patRoot.childCount - 1; i >= 0; i--)
                UnityEngine.Object.DestroyImmediate(patRoot.GetChild(i).gameObject);

            CoffeePaperPuppetV5Builder.BuildPaperBoyV5(patRoot, bundle, FloorY);
            CoffeePaperPuppetV5Builder.BuildPaperP3V5(patRoot, bundle, FloorY);

            var specs = new List<PaperCustomerSpec>
            {
                new PaperCustomerSpec { id="P1", x=-1.44f, z=3.73f, unity_36people_rotY=90f, seatY=0.533f, pose="seated_booth" },
                new PaperCustomerSpec { id="P2", x=-2.69f, z=3.73f, unity_36people_rotY=270f, seatY=0.533f, pose="seated_booth" },
                // P4 relocated to East end of SM_Table10 (1.50, -1.57) facing WEST (-X, rotY=90) toward West window!
                new PaperCustomerSpec { id="P4", x=1.50f, z=-1.57f, unity_36people_rotY=90f, seatY=0.49f, pose="seated_chair" },
                new PaperCustomerSpec { id="P5", x=-2.66f, z=0.08f, unity_36people_rotY=180f, seatY=0.49f, pose="seated_chair" },
                new PaperCustomerSpec { id="P6", x=4.07f, z=-1.07f, unity_36people_rotY=270f, seatY=0.49f, pose="seated_chair" },
            };
            for (int i = 0; i < specs.Count; i++)
                CoffeePaperPuppetV5Builder.BuildCustomerV5(patRoot, bundle, FloorY, specs[i], i);

            sb.AppendLine("Rebuilt all v5 craft-paper puppets: Paper_Lin, Paper_Boy (NEW), Paper_P3 (new beret + walk rig), Paper_P4 (relocated facing West), P6, P1/P2/P5");
        }

        static void BuildDualMenuInStand(CoffeeUrpMeshKit.MeshBundle bundle, string name, Transform parent, Vector3 pos, float yaw, Material redFaceM, Material greyFaceM, Material creamM, Material walnutM, bool showRedFront = true)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;
            root.eulerAngles = new Vector3(0f, yaw, 0f);

            // Slotted walnut tabletop menu stand
            CoffeeUrpMeshKit.ChamferBox(bundle, "stand_base", root, new Vector3(0f, 0.012f, 0f), new Vector3(0.18f, 0.024f, 0.062f), walnutM, default, 0.003f);

            // Removable/flippable dual-sided menu card (height 0.24m, width 0.16m -> large & clearly readable!)
            var card = new GameObject("MenuCard").transform;
            card.SetParent(root, false);
            card.localPosition = new Vector3(0f, 0.140f, 0f);
            card.localEulerAngles = new Vector3(0f, showRedFront ? 0f : 180f, 0f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "card_core", card, Vector3.zero, new Vector3(0.165f, 0.240f, 0.008f), creamM, default, 0.001f);

            // Red front face (MENU POUR DEUX, local -Z)
            var qRed = GameObject.CreatePrimitive(PrimitiveType.Quad);
            qRed.name = "Face_PourDeux";
            UnityEngine.Object.DestroyImmediate(qRed.GetComponent<Collider>());
            qRed.transform.SetParent(card, false);
            qRed.transform.localPosition = new Vector3(0f, 0f, -0.0048f);
            qRed.transform.localScale = new Vector3(0.158f, 0.232f, 1f);
            qRed.GetComponent<MeshRenderer>().sharedMaterial = redFaceM;

            // Grey back face (MENU POUR UN, local +Z)
            var qGrey = GameObject.CreatePrimitive(PrimitiveType.Quad);
            qGrey.name = "Face_PourUn";
            UnityEngine.Object.DestroyImmediate(qGrey.GetComponent<Collider>());
            qGrey.transform.SetParent(card, false);
            qGrey.transform.localPosition = new Vector3(0f, 0f, +0.0048f);
            qGrey.transform.localEulerAngles = new Vector3(0f, 180f, 0f);
            qGrey.transform.localScale = new Vector3(0.158f, 0.232f, 1f);
            qGrey.GetComponent<MeshRenderer>().sharedMaterial = greyFaceM;
        }

        static void BuildPropsV5(Transform stageRoot, CoffeeUrpMeshKit.MeshBundle bundle, StringBuilder sb)
        {
            var oldProps = stageRoot.Find("V5_StoryProps");
            if (oldProps != null) UnityEngine.Object.DestroyImmediate(oldProps.gameObject);
            var props = new GameObject("V5_StoryProps").transform;
            props.SetParent(stageRoot, false);

            var walnut = CoffeeUrpMeshKit.SolidMat("FrenchStage", "fs_walnut", new Color(0.22f, 0.12f, 0.08f), 0.08f, 0.42f);
            var brass = CoffeeUrpMeshKit.SolidMat("Paper", "brass_fastener", new Color(0.78f, 0.60f, 0.26f), 0.78f, 0.52f);
            var ceramic = CoffeeUrpMeshKit.SolidMat("V5", "v5_ceramic_white", new Color(0.92f, 0.90f, 0.85f), 0.05f, 0.65f);
            var darkBowl = CoffeeUrpMeshKit.SolidMat("V5", "v5_dark_bowl", new Color(0.22f, 0.18f, 0.16f), 0.08f, 0.55f);
            var steelM = CoffeeUrpMeshKit.SolidMat("V5", "v5_steel", new Color(0.76f, 0.78f, 0.80f), 0.85f, 0.72f);
            var creamCardM = CoffeeUrpMeshKit.CardM("v5_menu_cream", new Color(0.93f, 0.89f, 0.81f), 0.08f, 0);

            var chalkMat = TexLitMat("v5_chalkboard_mat", "chalkboard_plats_v5.png", Color.white, 0.08f);
            var menuRedMat = TexLitMat("v5_menu_red_mat", "menu_pour_deux_v5.png", Color.white, 0.08f);
            var menuGreyMat = TexLitMat("v5_menu_grey_mat", "menu_pour_un_v5.png", Color.white, 0.08f);
            var calMerMat = TexLitMat("v5_cal_mer_mat", "calendar_mercredi_v5.png", Color.white, 0.08f);
            var calJeuMat = TexLitMat("v5_cal_jeu_mat", "calendar_jeudi_v5.png", Color.white, 0.08f);
            var calBackMat = TexLitMat("v5_cal_back_mat", "calendar_back_v5.png", Color.white, 0.08f);
            var dimmerMat = TexLitMat("v5_dimmer_plaque_mat", "dimmer_plaque_v5.png", Color.white, 0.35f);
            var tTikkaM = TexLitMat("v5_tkt_tikka", "order_ticket_tikka.png", Color.white, 0.08f);
            var tKormaM = TexLitMat("v5_tkt_korma", "order_ticket_korma.png", Color.white, 0.08f);
            var tGambasM = TexLitMat("v5_tkt_gambas", "order_ticket_gambas.png", Color.white, 0.08f);

            // Hide v4 cakes & old v4 menu/cards that conflict with v5 serving counter & SE tabletop, and move ElectricKettle to back bar!
            var barProps = stageRoot.Find("EastBar/BarProps");
            if (barProps != null)
            {
                foreach (var hideName in new[] { "CakeGroup_Straw", "CakeGroup_Carrot", "OrigamiMenuCard" })
                {
                    var t = barProps.Find(hideName);
                    if (t != null) t.gameObject.SetActive(false);
                }
                foreach (Transform c in barProps)
                {
                    if (c.name.IndexOf("Kettle", StringComparison.OrdinalIgnoreCase) >= 0)
                        c.position = new Vector3(8.22f, FloorY + 0.90f, -1.72f); // neatly on back bar counter!
                    if (c.name.IndexOf("CoffeeCarafe", StringComparison.OrdinalIgnoreCase) >= 0)
                        c.position = new Vector3(8.22f, FloorY + 0.90f, -1.14f); // back bar so serving lane is 100% clear!
                }
            }
            var seTbl = stageRoot.Find("SE_Table_Compact");
            if (seTbl != null)
            {
                foreach (var hideName in new[] { "SE_RedCard", "SE_GreyCard" })
                {
                    var t = seTbl.Find(hideName);
                    if (t != null) t.gameObject.SetActive(false);
                }
            }

            // ---- 1. Dimmer Knob + Brass Plaque (SALLE / SCÈNE) on East Bar south-end wall (<= 1m from MarkB 7.38,-1.00!) ----
            var dimmer = new GameObject("DimmerUnit").transform;
            dimmer.SetParent(props, false);
            dimmer.position = new Vector3(7.98f, FloorY + 1.24f, -1.88f); // 0.99m from MarkB, flush on EastBar back counter column/wall facing -X!
            dimmer.eulerAngles = new Vector3(0f, 90f, 0f); // local -Z faces West (-X) toward Paper_Lin
            CoffeeUrpMeshKit.ChamferBox(bundle, "dimmer_mount_post", dimmer, new Vector3(0f, -0.35f, 0.045f), new Vector3(0.24f, 1.05f, 0.06f), walnut, default, 0.005f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "dimmer_plate", dimmer, new Vector3(0f, 0f, 0.008f), new Vector3(0.22f, 0.14f, 0.012f), brass, default, 0.002f);
            var qDim = GameObject.CreatePrimitive(PrimitiveType.Quad);
            qDim.name = "Dimmer_Face";
            UnityEngine.Object.DestroyImmediate(qDim.GetComponent<Collider>());
            qDim.transform.SetParent(dimmer, false);
            qDim.transform.localPosition = new Vector3(0f, 0f, 0.001f);
            qDim.transform.localScale = new Vector3(0.214f, 0.134f, 1f);
            qDim.GetComponent<MeshRenderer>().sharedMaterial = dimmerMat;

            var knob = new GameObject("DimmerKnob").transform;
            knob.SetParent(dimmer, false);
            // Plaque height=0.134m; tick circle center is y=200/320 from top => (0.5 - 0.625)*0.134 = -0.0168m, x=0.0!
            knob.localPosition = new Vector3(0f, -0.0168f, -0.018f);
            CoffeeUrpMeshKit.Cyl(bundle, "knob_body", knob, Vector3.zero, 0.025f, 0.032f, walnut, new Vector3(90f, 0f, 0f), 28);
            CoffeeUrpMeshKit.ChamferBox(bundle, "knob_pointer", knob, new Vector3(0f, 0.011f, -0.017f), new Vector3(0.007f, 0.020f, 0.006f), brass, default, 0.001f);

            // ---- 2. Tabletop Chalkboard (PLATS DU JOUR) at South end of Serving Counter facing North (+Z) so front face is reached cleanly from in front (ZERO frame clipping!) & serving lane to P3 stays 100% open! ----
            var cb = new GameObject("Chalkboard_PlatsDuJour").transform;
            cb.SetParent(props, false);
            cb.position = new Vector3(6.88f, BarTopY, -2.00f);
            cb.eulerAngles = new Vector3(0f, 165f, 0f); // local -Z faces North-North-West toward Paper_Lin & customers!
            CoffeeUrpMeshKit.ChamferBox(bundle, "cb_base", cb, new Vector3(0f, 0.012f, 0f), new Vector3(0.32f, 0.024f, 0.10f), walnut, default, 0.003f);
            var cbPanel = new GameObject("cb_board").transform;
            cbPanel.SetParent(cb, false);
            cbPanel.localPosition = new Vector3(0f, 0.215f, 0.005f);
            cbPanel.localEulerAngles = new Vector3(-12f, 0f, 0f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "cb_frame", cbPanel, Vector3.zero, new Vector3(0.34f, 0.36f, 0.018f), walnut, default, 0.004f);
            var qCb = GameObject.CreatePrimitive(PrimitiveType.Quad);
            qCb.name = "Chalkboard_Face";
            UnityEngine.Object.DestroyImmediate(qCb.GetComponent<Collider>());
            qCb.transform.SetParent(cbPanel, false);
            qCb.transform.localPosition = new Vector3(0f, 0f, -0.010f);
            qCb.transform.localScale = new Vector3(0.31f, 0.33f, 1f);
            qCb.GetComponent<MeshRenderer>().sharedMaterial = chalkMat;

            // ---- 3. Three Distinct Paper-Craft Dishes on Serving Counter (z=-1.56, -1.78, -2.00 => spacing 0.22m <= 0.35m!) ----
            var tikkaM = CoffeeUrpMeshKit.CardM("v5_food_tikka", new Color(0.84f, 0.38f, 0.16f), 0.12f, 1);
            var riceM = CoffeeUrpMeshKit.CardM("v5_food_rice", new Color(0.94f, 0.91f, 0.83f), 0.08f, 0);
            var kormaM = CoffeeUrpMeshKit.CardM("v5_food_korma", new Color(0.82f, 0.62f, 0.24f), 0.16f, 0);
            var lambM = CoffeeUrpMeshKit.CardM("v5_food_lamb", new Color(0.46f, 0.26f, 0.15f), 0.12f, 1);
            var shrimpM = CoffeeUrpMeshKit.CardM("v5_food_shrimp", new Color(0.92f, 0.48f, 0.38f), 0.15f, 0);
            var grapeM = CoffeeUrpMeshKit.CardM("v5_food_grape", new Color(0.48f, 0.66f, 0.28f), 0.18f, 0);
            var herbM = CoffeeUrpMeshKit.CardM("v5_food_herb", new Color(0.24f, 0.48f, 0.20f), 0.10f, 1);
            var tomatoM = CoffeeUrpMeshKit.CardM("v5_food_tomato", new Color(0.82f, 0.18f, 0.15f), 0.18f, 0);

            void AddTicket(Transform dishTr, Material tktMat)
            {
                // Pin positioned slightly BEHIND ticket (-X side) and stops at bottom edge so it NEVER crosses or obscures text!
                CoffeeUrpMeshKit.Cyl(bundle, "tkt_pin", dishTr, new Vector3(-0.074f, 0.036f, 0.05f), 0.003f, 0.056f, brass, default, 8);
                var qT = GameObject.CreatePrimitive(PrimitiveType.Quad);
                qT.name = "OrderTicket";
                UnityEngine.Object.DestroyImmediate(qT.GetComponent<Collider>());
                qT.transform.SetParent(dishTr, false);
                qT.transform.localPosition = new Vector3(-0.070f, 0.088f, 0.05f);
                qT.transform.localEulerAngles = new Vector3(0f, -90f, 0f);
                qT.transform.localScale = new Vector3(0.058f, 0.058f, 1f);
                qT.GetComponent<MeshRenderer>().sharedMaterial = tktMat;
            }

            // 3a. Poulet Tikka (P3's order) at (6.92, BarTopY, -1.46) — shifted +10cm North so ALL 3 plates sit 100% INSIDE marble bar top!
            var dTikka = new GameObject("Dish_PouletTikka").transform;
            dTikka.SetParent(props, false);
            dTikka.position = new Vector3(6.92f, BarTopY, -1.46f);
            CoffeeUrpMeshKit.Cyl(bundle, "plate_tikka", dTikka, new Vector3(0f, 0.010f, 0f), 0.105f, 0.020f, ceramic, default, 20);
            CoffeeUrpMeshKit.Cyl(bundle, "rice_mound", dTikka, new Vector3(0.024f, 0.028f, -0.020f), 0.052f, 0.030f, riceM, default, 12);
            foreach (var p in new[] { new Vector3(-0.026f, 0.032f, 0.018f), new Vector3(0.002f, 0.036f, 0.030f), new Vector3(-0.034f, 0.030f, -0.022f), new Vector3(-0.004f, 0.042f, 0.004f) })
                CoffeeUrpMeshKit.ChamferBox(bundle, "tikka_chunk", dTikka, p, new Vector3(0.032f, 0.024f, 0.030f), tikkaM, new Vector3(12f, 25f, 8f), 0.005f);
            CoffeeUrpMeshKit.Rod(bundle, "tikka_skewer", dTikka, new Vector3(-0.068f, 0.034f, -0.034f), new Vector3(0.048f, 0.038f, 0.044f), 0.003f, walnut, 8);
            AddTicket(dTikka, tTikkaM);

            // 3b. Agneau Korma (P4's order) at (6.92, BarTopY, -1.68) — sauce raised +7mm above bowl top (ZERO Z-fighting!)
            var dKorma = new GameObject("Dish_AgneauKorma").transform;
            dKorma.SetParent(props, false);
            dKorma.position = new Vector3(6.92f, BarTopY, -1.68f);
            CoffeeUrpMeshKit.Cyl(bundle, "plate_korma", dKorma, new Vector3(0f, 0.010f, 0f), 0.105f, 0.020f, ceramic, default, 20);
            CoffeeUrpMeshKit.Cyl(bundle, "bowl_korma", dKorma, new Vector3(0f, 0.030f, 0f), 0.074f, 0.038f, darkBowl, default, 20);
            CoffeeUrpMeshKit.Cyl(bundle, "sauce_korma", dKorma, new Vector3(0f, 0.052f, 0f), 0.064f, 0.008f, kormaM, default, 18); // top at 0.056 vs bowl top 0.049 => +7mm separation!
            foreach (var p in new[] { new Vector3(-0.020f, 0.062f, 0.014f), new Vector3(0.022f, 0.061f, -0.012f), new Vector3(0.002f, 0.064f, -0.022f) })
                CoffeeUrpMeshKit.ChamferBox(bundle, "lamb_cube", dKorma, p, new Vector3(0.026f, 0.018f, 0.024f), lambM, new Vector3(8f, 18f, 0f), 0.004f);
            AddTicket(dKorma, tKormaM);

            // 3c. Gambas aux Raisins (Paper_Lin's staff meal) at (6.92, BarTopY, -1.90) — ZERO marble edge overhang!
            var dGambas = new GameObject("Dish_GambasRaisins").transform;
            dGambas.SetParent(props, false);
            dGambas.position = new Vector3(6.92f, BarTopY, -1.90f);
            CoffeeUrpMeshKit.Cyl(bundle, "plate_gambas", dGambas, new Vector3(0f, 0.010f, 0f), 0.105f, 0.020f, ceramic, default, 20);
            foreach (var p in new[] { new Vector3(-0.024f, 0.028f, -0.018f), new Vector3(0.022f, 0.028f, -0.022f), new Vector3(-0.004f, 0.034f, 0.024f) })
                CoffeeUrpMeshKit.ChamferBox(bundle, "shrimp", dGambas, p, new Vector3(0.044f, 0.018f, 0.024f), shrimpM, new Vector3(0f, 36f, 12f), 0.005f);
            foreach (var p in new[] { new Vector3(0.028f, 0.028f, 0.022f), new Vector3(0.042f, 0.028f, 0.010f), new Vector3(0.018f, 0.034f, 0.034f), new Vector3(0.036f, 0.036f, 0.026f) })
                CoffeeUrpMeshKit.Cyl(bundle, "grape", dGambas, p, 0.012f, 0.018f, grapeM, default, 10);
            AddTicket(dGambas, tGambasM);

            // Fork with distinct prongs beside Gambas (well inside marble edge!)
            var fork = new GameObject("StaffFork").transform;
            fork.SetParent(props, false);
            fork.position = new Vector3(7.08f, BarTopY + 0.008f, -1.86f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "fork_handle", fork, new Vector3(0f, 0f, 0.04f), new Vector3(0.010f, 0.005f, 0.12f), steelM, default, 0.001f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "fork_neck", fork, new Vector3(0f, 0f, -0.024f), new Vector3(0.022f, 0.005f, 0.014f), steelM, default, 0.001f);
            foreach (float fx in new[] { -0.008f, 0f, +0.008f })
                CoffeeUrpMeshKit.ChamferBox(bundle, "fork_tine", fork, new Vector3(fx, 0f, -0.044f), new Vector3(0.003f, 0.004f, 0.028f), steelM, default, 0f);

            // 3d. Salade Végétarienne on P6's table (proper dark wooden wide shallow salad bowl + overflowing crisp paper lettuce leaves & tomatoes — NEVER a cheese wheel!)
            var dSalad = new GameObject("Dish_SaladeVeg").transform;
            dSalad.SetParent(props, false);
            dSalad.position = new Vector3(4.46f, TableTopY, -1.07f);
            CoffeeUrpMeshKit.Cyl(bundle, "bowl_base", dSalad, new Vector3(0f, 0.014f, 0f), 0.088f, 0.026f, walnut, default, 20);
            CoffeeUrpMeshKit.Cyl(bundle, "bowl_lip", dSalad, new Vector3(0f, 0.038f, 0f), 0.118f, 0.026f, walnut, default, 22);
            CoffeeUrpMeshKit.Cyl(bundle, "salad_bed", dSalad, new Vector3(0f, 0.052f, 0f), 0.104f, 0.016f, herbM, default, 18);
            var lettuceLightM = CoffeeUrpMeshKit.CardM("v5_food_lettuce_lt", new Color(0.42f, 0.68f, 0.28f), 0.08f, 1);
            for (int k = 0; k < 12; k++)
            {
                float a = k * Mathf.PI * 2f / 12f;
                float r = (k % 2 == 0) ? 0.062f : 0.036f;
                CoffeeUrpMeshKit.ChamferBox(bundle, $"leaf_{k}", dSalad,
                    new Vector3(Mathf.Cos(a) * r, 0.068f + (k % 3) * 0.008f, Mathf.Sin(a) * r),
                    new Vector3(0.058f, 0.042f, 0.008f), (k % 2 == 0) ? herbM : lettuceLightM,
                    new Vector3(32f, a * Mathf.Rad2Deg, 18f), 0.002f);
            }
            foreach (var p in new[] { new Vector3(0.028f, 0.088f, 0.020f), new Vector3(-0.034f, 0.086f, -0.016f), new Vector3(0.006f, 0.092f, -0.032f), new Vector3(-0.012f, 0.094f, 0.026f) })
                CoffeeUrpMeshKit.Cyl(bundle, "cherry_tom", dSalad, p, 0.015f, 0.022f, tomatoM, default, 12);

            // ---- 4. Compact Matte-Brass Service Bell + Folded Beige Scarf right beside P3's hands on open West bar strip (ZERO clipping into Kettle/Cup/Register!) ----
            var matteBrass = CoffeeUrpMeshKit.SolidMat("V5", "v5_matte_brass", new Color(0.68f, 0.54f, 0.24f), 0.55f, 0.38f);
            var bell = new GameObject("ServiceBell").transform;
            bell.SetParent(props, false);
            bell.position = new Vector3(6.75f, BarTopY, -1.06f); // clear of Cup1 (-1.02..-0.88) AND V60_DripperStand (-1.21..-1.11)!
            CoffeeUrpMeshKit.Cyl(bundle, "bell_base", bell, new Vector3(0f, 0.006f, 0f), 0.036f, 0.012f, darkBowl, default, 20);
            CoffeeUrpMeshKit.Cyl(bundle, "bell_dome", bell, new Vector3(0f, 0.022f, 0f), 0.030f, 0.024f, matteBrass, default, 20);
            CoffeeUrpMeshKit.Cyl(bundle, "bell_btn", bell, new Vector3(0f, 0.038f, 0f), 0.008f, 0.010f, steelM, default, 14);

            var scarfM = CoffeeUrpMeshKit.CardM("v5_p3_beige_scarf", new Color(0.86f, 0.79f, 0.67f), 0.06f, 1);
            var scarfD = CoffeeUrpMeshKit.CardM("v5_p3_beige_scarfD", new Color(0.73f, 0.65f, 0.53f), 0.06f, 1);
            var scarfFolded = new GameObject("P3_BeigeScarf_Folded").transform;
            scarfFolded.SetParent(props, false);
            scarfFolded.position = new Vector3(6.76f, BarTopY, -0.80f); // right beside P3's right hand, 100% clear of CashRegister (z>=-0.72) & Cup1 (z<=-0.88)!
            scarfFolded.eulerAngles = new Vector3(0f, 10f, 0f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "sc_l1", scarfFolded, new Vector3(0f, 0.010f, 0f), new Vector3(0.14f, 0.018f, 0.115f), scarfD, default, 0.004f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "sc_l2", scarfFolded, new Vector3(0.003f, 0.028f, -0.002f), new Vector3(0.135f, 0.018f, 0.110f), scarfM, new Vector3(0f, 3f, 0f), 0.004f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "sc_l3", scarfFolded, new Vector3(-0.002f, 0.045f, 0.002f), new Vector3(0.128f, 0.016f, 0.105f), scarfM, new Vector3(0f, -4f, 0f), 0.004f);
            // Subtle folded beige fringe tabs at one end so it unmistakably reads as a folded wool scarf!
            for (int fi = -2; fi <= 2; fi++)
                CoffeeUrpMeshKit.ChamferBox(bundle, $"sc_fringe_{fi}", scarfFolded, new Vector3(0.078f, 0.008f, fi * 0.020f), new Vector3(0.024f, 0.005f, 0.009f), scarfD, default, 0.001f);

            // ---- 5. Three Dual-Sided Large Menus (MENU POUR DEUX / MENU POUR UN) in Stands ----
            BuildDualMenuInStand(bundle, "Menu_Bar", props, new Vector3(6.84f, BarTopY, -0.50f), 90f, menuRedMat, menuGreyMat, creamCardM, walnut, true);
            BuildDualMenuInStand(bundle, "Menu_Boy", props, new Vector3(4.60f, TableTopY, 0.22f), -90f, menuRedMat, menuGreyMat, creamCardM, walnut, true);
            // SE Booth Menu at South-West corner of SE_Table_Compact (Paper_Lin sits on Booth_Single17 East bench facing West — the ONLY bench inside SE booth!)
            BuildDualMenuInStand(bundle, "Menu_SE", props, new Vector3(4.28f, TableTopY, -4.38f), -58f, menuRedMat, menuGreyMat, creamCardM, walnut, true);

            // ---- 6. Two V60 Drippers + Drip Tray on BarFront north-east side (x=6.92, z=-0.92 — clear of Carafe & CashRegister, solidly on marble top!) ----
            var v60Root = new GameObject("V60_DripSet").transform;
            v60Root.SetParent(props, false);
            v60Root.position = new Vector3(8.16f, BarTopY + 0.02f, -0.58f); // cleanly on solid East back prep counter beside ceramic jars!
            CoffeeUrpMeshKit.ChamferBox(bundle, "drip_tray", v60Root, new Vector3(0f, 0.008f, 0f), new Vector3(0.15f, 0.016f, 0.28f), darkBowl, default, 0.003f);
            for (int k = 0; k < 2; k++)
            {
                var dr = new GameObject($"V60_Dripper_{k + 1}").transform;
                dr.SetParent(v60Root, false);
                dr.localPosition = new Vector3(0f, 0.016f, -0.07f + k * 0.14f);
                CoffeeUrpMeshKit.Cyl(bundle, "v60_base", dr, new Vector3(0f, 0.006f, 0f), 0.044f, 0.012f, ceramic, default, 16);
                CoffeeUrpMeshKit.Cyl(bundle, "v60_cone_lo", dr, new Vector3(0f, 0.032f, 0f), 0.034f, 0.038f, ceramic, default, 16);
                CoffeeUrpMeshKit.Cyl(bundle, "v60_cone_hi", dr, new Vector3(0f, 0.068f, 0f), 0.052f, 0.038f, ceramic, default, 16);
            }

            // ---- 7. Wall Tear-Off Calendar (MERCREDI / JEUDI / Back) on South Wall at SE Booth (LEFT HAND of Paper_Lin on Booth_Single17 facing West; synced in 分镜_v5.md!) ----
            var calRoot = new GameObject("SE_WallCalendar").transform;
            calRoot.SetParent(props, false);
            calRoot.position = new Vector3(4.78f, FloorY + 1.24f, -4.51f);
            calRoot.eulerAngles = new Vector3(0f, 180f, 0f); // local -Z faces North (+Z) into SE Booth!
            // Wall mounting brass peg
            CoffeeUrpMeshKit.Cyl(bundle, "cal_peg", calRoot, new Vector3(0f, 0.145f, 0.015f), 0.009f, 0.045f, brass, new Vector3(90f, 0f, 0f), 12);

            var calPeg = new GameObject("CalendarPegPivot").transform;
            calPeg.SetParent(calRoot, false);
            calPeg.localPosition = new Vector3(0f, 0.145f, -0.006f);
            // Backing board (rotates 180deg around Y on peg in S43!)
            CoffeeUrpMeshKit.ChamferBox(bundle, "cal_board", calPeg, new Vector3(0f, -0.145f, 0f), new Vector3(0.24f, 0.30f, 0.010f), creamCardM, default, 0.002f);

            // Back side (visible when rotated 180deg in S43!)
            var qCalB = GameObject.CreatePrimitive(PrimitiveType.Quad);
            qCalB.name = "Cal_BackFace";
            UnityEngine.Object.DestroyImmediate(qCalB.GetComponent<Collider>());
            qCalB.transform.SetParent(calPeg, false);
            qCalB.transform.localPosition = new Vector3(0f, -0.145f, +0.006f);
            qCalB.transform.localEulerAngles = new Vector3(0f, 180f, 0f);
            qCalB.transform.localScale = new Vector3(0.232f, 0.292f, 1f);
            qCalB.GetComponent<MeshRenderer>().sharedMaterial = calBackMat;

            // Underneath sheet: JEUDI
            var qJeu = GameObject.CreatePrimitive(PrimitiveType.Quad);
            qJeu.name = "Page_Jeudi";
            UnityEngine.Object.DestroyImmediate(qJeu.GetComponent<Collider>());
            qJeu.transform.SetParent(calPeg, false);
            qJeu.transform.localPosition = new Vector3(0f, -0.145f, -0.006f);
            qJeu.transform.localScale = new Vector3(0.232f, 0.292f, 1f);
            qJeu.GetComponent<MeshRenderer>().sharedMaterial = calJeuMat;

            // Top tear-off sheet: MERCREDI
            var qMer = GameObject.CreatePrimitive(PrimitiveType.Quad);
            qMer.name = "Page_Mercredi";
            UnityEngine.Object.DestroyImmediate(qMer.GetComponent<Collider>());
            qMer.transform.SetParent(calPeg, false);
            qMer.transform.localPosition = new Vector3(0f, -0.145f, -0.009f);
            qMer.transform.localScale = new Vector3(0.232f, 0.292f, 1f);
            qMer.GetComponent<MeshRenderer>().sharedMaterial = calMerMat;

            // Torn MERCREDI page resting flat on SE_Table_Compact West-South area (zero overlap with Cup#2 or sleeping arms!)
            var tornPage = GameObject.CreatePrimitive(PrimitiveType.Quad);
            tornPage.name = "TornPage_Mercredi_OnTable";
            UnityEngine.Object.DestroyImmediate(tornPage.GetComponent<Collider>());
            tornPage.transform.SetParent(props, false);
            tornPage.transform.position = new Vector3(4.29f, TableTopY + 0.004f, -4.19f);
            tornPage.transform.eulerAngles = new Vector3(90f, 8f, 0f);
            tornPage.transform.localScale = new Vector3(0.14f, 0.17f, 1f);
            tornPage.GetComponent<MeshRenderer>().sharedMaterial = calMerMat;

            // Folded MENU POUR UN lying flat under Cup #2 (visible in S51..S58 sleeping continuity!)
            var foldedMenu = GameObject.CreatePrimitive(PrimitiveType.Quad);
            foldedMenu.name = "Menu_SE_FoldedUnderCup";
            UnityEngine.Object.DestroyImmediate(foldedMenu.GetComponent<Collider>());
            foldedMenu.transform.SetParent(props, false);
            foldedMenu.transform.position = new Vector3(4.30f, TableTopY + 0.003f, -3.92f);
            foldedMenu.transform.eulerAngles = new Vector3(90f, -10f, 0f);
            foldedMenu.transform.localScale = new Vector3(0.15f, 0.18f, 1f);
            foldedMenu.GetComponent<MeshRenderer>().sharedMaterial = menuGreyMat;
            foldedMenu.SetActive(false);

            // SE Booth Cup #2 on saucer (proper ceramic teacup with curved handle & dark coffee, West-North corner (4.30, -3.92) — ZERO overlap with tornPage!)
            var seCup = new GameObject("SE_Cup2_Saucer").transform;
            seCup.SetParent(props, false);
            seCup.position = new Vector3(4.30f, TableTopY + 0.004f, -3.92f);
            CoffeeUrpMeshKit.Cyl(bundle, "se_saucer", seCup, new Vector3(0f, 0.006f, 0f), 0.068f, 0.012f, ceramic, default, 20);
            CoffeeUrpMeshKit.Cyl(bundle, "se_cup_foot", seCup, new Vector3(0f, 0.016f, 0f), 0.028f, 0.014f, ceramic, default, 18);
            CoffeeUrpMeshKit.Cyl(bundle, "se_cup", seCup, new Vector3(0f, 0.044f, 0f), 0.042f, 0.048f, ceramic, default, 20);
            CoffeeUrpMeshKit.Cyl(bundle, "se_coffee", seCup, new Vector3(0f, 0.068f, 0f), 0.036f, 0.005f, darkBowl, default, 16);
            CoffeeUrpMeshKit.ChamferBox(bundle, "se_handle_top", seCup, new Vector3(0.050f, 0.054f, 0f), new Vector3(0.022f, 0.008f, 0.008f), ceramic, default, 0.002f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "se_handle_side", seCup, new Vector3(0.058f, 0.040f, 0f), new Vector3(0.008f, 0.026f, 0.008f), ceramic, default, 0.002f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "se_handle_bot", seCup, new Vector3(0.050f, 0.028f, 0f), new Vector3(0.022f, 0.008f, 0.008f), ceramic, default, 0.002f);

            // Boy's Table Coffee Cup (placed in S05, shown nicely on SM_Table19!)
            var boyCup = new GameObject("Boy_Cup_Saucer").transform;
            boyCup.SetParent(props, false);
            boyCup.position = new Vector3(4.42f, TableTopY, 0.22f);
            CoffeeUrpMeshKit.Cyl(bundle, "boy_saucer", boyCup, new Vector3(0f, 0.006f, 0f), 0.068f, 0.012f, ceramic, default, 18);
            CoffeeUrpMeshKit.Cyl(bundle, "boy_cup", boyCup, new Vector3(0f, 0.038f, 0f), 0.040f, 0.060f, ceramic, default, 16);
            CoffeeUrpMeshKit.Cyl(bundle, "boy_coffee", boyCup, new Vector3(0f, 0.060f, 0f), 0.035f, 0.006f, darkBowl, default, 14);

            sb.AppendLine("Built all v5 story props: DimmerUnit, Chalkboard, 3 Dishes + Salad, ServiceBell + FoldedScarf, 3 Dual Menus, 2 V60s, SE Wall Calendar");
        }

        // ------------------------------------------------------------------ 7b. French Chanson Coffered Ceiling, Chandeliers & Café Decor (v5.1)
        static void BuildFrenchCeilingAndCafeDecorV5(Transform stageRoot, CoffeeUrpMeshKit.MeshBundle bundle, StringBuilder sb)
        {
            // 1) Hide ALL exposed industrial HVAC ducts (SM_AC_*) and overhead metal cable trays (SM_Cables_*)
            int ductsHidden = 0;
            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t == null || t.IsChildOf(stageRoot)) continue;
                string nm = t.name;
                bool isIndustrialOverhead =
                    nm.IndexOf("SM_AC", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    nm.IndexOf("AC_Pipe", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    nm.IndexOf("AC_Exaust", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    nm.IndexOf("AC_Box", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    nm.IndexOf("SM_Cable", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    nm.IndexOf("Cables_", StringComparison.OrdinalIgnoreCase) >= 0;
                if (isIndustrialOverhead && t.gameObject.activeSelf)
                {
                    t.gameObject.SetActive(false);
                    ductsHidden++;
                }
            }

            // 1b) Keep legacy ceiling Point lights steady at uniform +2.34m height for rock-solid pre-v5.1 roof illumination!
            foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l == null || !l.gameObject.activeInHierarchy || l.type != LightType.Point) continue;
                if (l.transform.IsChildOf(stageRoot.Find("FrenchStage_North"))) continue;
                if (l.transform.IsChildOf(stageRoot.Find("V5_WestWindowAndExteriors"))) continue;
                if (l.transform.position.y > FloorY + 2.30f)
                {
                    l.transform.position = new Vector3(l.transform.position.x, FloorY + 2.34f, l.transform.position.z);
                    l.color = new Color(1.0f, 0.90f, 0.74f);
                    l.intensity = Mathf.Min(l.intensity, 0.42f);
                }
            }

            var oldDecor = stageRoot.Find("V5_FrenchCeilingAndDecor");
            if (oldDecor != null) UnityEngine.Object.DestroyImmediate(oldDecor.gameObject);
            var root = new GameObject("V5_FrenchCeilingAndDecor").transform;
            root.SetParent(stageRoot, false);

            var walnut = CoffeeUrpMeshKit.SolidMat("FrenchStage", "fs_walnut", new Color(0.22f, 0.12f, 0.08f), 0.08f, 0.40f);
            var walnutDark = CoffeeUrpMeshKit.SolidMat("FrenchStage", "fs_walnutDark", new Color(0.14f, 0.08f, 0.05f), 0.08f, 0.34f);
            var brass = CoffeeUrpMeshKit.SolidMat("FrenchStage", "fs_brass", new Color(0.76f, 0.60f, 0.24f), 0.72f, 0.48f);
            var velvetM = CoffeeUrpMeshKit.SolidMat("V5", "v5_french_velvet", new Color(0.36f, 0.08f, 0.10f), 0.02f, 0.18f);
            // Soft matte warm plaster ceiling with gentle uniform baked-like warm bounce (prevents pitch-black dead zones AND prevents harsh hotspots/flicker!)
            var plasterM = TexLitMat("v5_ceiling_plaster_mat", "ceiling_coffer_plaster.png", new Color(0.76f, 0.70f, 0.62f), 0.02f, false, true, 0.34f);
            var crownCreamM = CoffeeUrpMeshKit.SolidMat("V5", "v5_crown_cream", new Color(0.80f, 0.74f, 0.64f), 0.0f, 0.06f);
            crownCreamM.EnableKeyword("_EMISSION");
            crownCreamM.SetColor("_EmissionColor", new Color(0.20f, 0.17f, 0.13f));
            var mirrorM = CoffeeUrpMeshKit.SolidMat("V5", "v5_bistro_mirror", new Color(0.32f, 0.28f, 0.22f), 0.78f, 0.86f);
            var runnerRedM = TexLitMat("v5_runner_red_mat", "bistro_runner_fabric.png", Color.white, 0.08f);
            var runnerCreamM = CoffeeUrpMeshKit.CardM("v5_runner_cream", new Color(0.86f, 0.80f, 0.69f), 0.08f, 0);
            var ceramicVaseM = CoffeeUrpMeshKit.SolidMat("V5", "v5_vase_terracotta", new Color(0.64f, 0.34f, 0.22f), 0.04f, 0.32f);
            var stemGreenM = CoffeeUrpMeshKit.SolidMat("V5", "v5_floral_green", new Color(0.22f, 0.34f, 0.18f), 0.0f, 0.14f);
            var blossomM = CoffeeUrpMeshKit.SolidMat("V5", "v5_floral_cream", new Color(0.92f, 0.84f, 0.70f), 0.0f, 0.16f);
            var glassTintM = CoffeeUrpMeshKit.SolidMat("V5", "v5_candle_glass", new Color(0.96f, 0.82f, 0.56f), 0.05f, 0.75f, true, 0.42f);
            var wineGlassM = CoffeeUrpMeshKit.SolidMat("V5", "v5_wine_glass", new Color(0.92f, 0.94f, 0.96f), 0.05f, 0.88f, true, 0.28f);

            // Soft warm Unlit materials for glowing frosted opal globes, sconces & votive candle flames (zero glare!)
            var opalGlowM = CoffeeUrpMeshKit.SolidMat("V5", "v5_opal_globe_glow", new Color(1.0f, 0.93f, 0.78f), 0f, 0f);
            opalGlowM.shader = Shader.Find("Universal Render Pipeline/Unlit");
            opalGlowM.SetColor("_BaseColor", new Color(0.98f, 0.90f, 0.72f));

            var sconceShadeM = CoffeeUrpMeshKit.SolidMat("V5", "v5_sconce_shade_glow", new Color(0.96f, 0.86f, 0.66f), 0f, 0f);
            sconceShadeM.shader = Shader.Find("Universal Render Pipeline/Unlit");
            sconceShadeM.SetColor("_BaseColor", new Color(0.94f, 0.83f, 0.62f));

            var flameGlowM = CoffeeUrpMeshKit.SolidMat("V5", "v5_candle_flame_glow", new Color(1.0f, 0.88f, 0.56f), 0f, 0f);
            flameGlowM.shader = Shader.Find("Universal Render Pipeline/Unlit");
            flameGlowM.SetColor("_BaseColor", new Color(1.0f, 0.86f, 0.50f));

            var festoonCordM = CoffeeUrpMeshKit.SolidMat("V5", "v5_festoon_cord", new Color(0.16f, 0.13f, 0.10f), 0.25f, 0.22f);

            Material[] posterMats = {
                TexLitMat("v5_poster_1_mat", "poster_chanson_1.png", Color.white, 0.10f),
                TexLitMat("v5_poster_2_mat", "poster_chanson_2.png", Color.white, 0.10f),
                TexLitMat("v5_poster_3_mat", "poster_chanson_3.png", Color.white, 0.10f),
                TexLitMat("v5_poster_4_mat", "poster_chanson_4.png", Color.white, 0.10f),
            };

            void DisableShadows(GameObject go)
            {
                if (go == null) return;
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode = ShadowCastingMode.Off;
            }

            // ---- A. Dropped French Walnut Coffered Ceiling (+2.88m, beams bottom +2.74m, Stage recessed bay +2.995m) ----
            var ceilRoot = new GameObject("CofferedCeiling").transform;
            ceilRoot.SetParent(root, false);
            float ceilY = FloorY + 2.88f;
            float beamY = FloorY + 2.81f; // height 0.14m -> bottom at +2.74m (60cm above highest cam & above +2.66m stage arch!)

            // Subdivided plaster ceiling bay plates (4 smaller bays prevent URP additional-light limit popping + Layer 1 isolates from flickering candles/sweeps!)
            DisableShadows(CoffeeUrpMeshKit.ChamferBox(bundle, "ceil_main_SW", ceilRoot, new Vector3(-0.18f, ceilY, -2.35f), new Vector3(6.05f, 0.04f, 4.60f), plasterM, default, 0f, 1.5f));
            DisableShadows(CoffeeUrpMeshKit.ChamferBox(bundle, "ceil_main_SE", ceilRoot, new Vector3(5.82f,  ceilY, -2.35f), new Vector3(6.05f, 0.04f, 4.60f), plasterM, default, 0f, 1.5f));
            DisableShadows(CoffeeUrpMeshKit.ChamferBox(bundle, "ceil_main_MW", ceilRoot, new Vector3(-0.18f, ceilY,  1.05f), new Vector3(6.05f, 0.04f, 2.30f), plasterM, default, 0f, 1.5f));
            DisableShadows(CoffeeUrpMeshKit.ChamferBox(bundle, "ceil_main_ME", ceilRoot, new Vector3(5.82f,  ceilY,  1.05f), new Vector3(6.05f, 0.04f, 2.30f), plasterM, default, 0f, 1.5f));
            DisableShadows(CoffeeUrpMeshKit.ChamferBox(bundle, "ceil_NW", ceilRoot, new Vector3(-1.32f, ceilY, 3.30f), new Vector3(3.75f, 0.04f, 2.30f), plasterM, default, 0f, 1.5f));
            DisableShadows(CoffeeUrpMeshKit.ChamferBox(bundle, "ceil_NE", ceilRoot, new Vector3(4.36f, ceilY, 3.30f), new Vector3(3.10f, 0.04f, 2.30f), plasterM, default, 0f, 1.5f));
            DisableShadows(CoffeeUrpMeshKit.ChamferBox(bundle, "ceil_stage_recess", ceilRoot, new Vector3(1.68f, FloorY + 2.995f, 3.30f), new Vector3(2.36f, 0.03f, 2.30f), plasterM, default, 0f, 1.5f));

            // Transverse Walnut Beams (running North-South) — X=0.55 & X=2.81 frame FrenchStage_North symmetrically!
            float[] beamXsMain = { -3.02f, -0.95f, 0.55f, 2.81f, 4.45f, 5.74f };
            foreach (float bx in beamXsMain)
            {
                DisableShadows(CoffeeUrpMeshKit.ChamferBox(bundle, $"beam_NS_{bx:F1}", ceilRoot, new Vector3(bx, beamY, -0.10f), new Vector3(0.14f, 0.14f, 8.96f), walnut, default, 0.008f));
                DisableShadows(CoffeeUrpMeshKit.ChamferBox(bundle, $"crown_NS_{bx:F1}", ceilRoot, new Vector3(bx, ceilY - 0.025f, -0.10f), new Vector3(0.20f, 0.042f, 8.96f), crownCreamM, default, 0.004f));
            }
            foreach (float bx in new[] { 7.22f, 8.62f })
            {
                DisableShadows(CoffeeUrpMeshKit.ChamferBox(bundle, $"beam_NS_bar_{bx:F1}", ceilRoot, new Vector3(bx, beamY, -1.60f), new Vector3(0.14f, 0.14f, 5.96f), walnut, default, 0.008f));
                DisableShadows(CoffeeUrpMeshKit.ChamferBox(bundle, $"crown_NS_bar_{bx:F1}", ceilRoot, new Vector3(bx, ceilY - 0.025f, -1.60f), new Vector3(0.20f, 0.042f, 5.96f), crownCreamM, default, 0.004f));
            }
            // Longitudinal Walnut Beams (running East-West)
            foreach (float bz in new[] { -4.52f, -2.25f, -0.05f })
            {
                DisableShadows(CoffeeUrpMeshKit.ChamferBox(bundle, $"beam_EW_{bz:F1}", ceilRoot, new Vector3(2.80f, beamY, bz), new Vector3(11.84f, 0.14f, 0.14f), walnut, default, 0.008f));
                DisableShadows(CoffeeUrpMeshKit.ChamferBox(bundle, $"crown_EW_{bz:F1}", ceilRoot, new Vector3(2.80f, ceilY - 0.025f, bz), new Vector3(11.84f, 0.042f, 0.20f), crownCreamM, default, 0.004f));
            }
            DisableShadows(CoffeeUrpMeshKit.ChamferBox(bundle, "beam_EW_barN", ceilRoot, new Vector3(7.21f, beamY, 1.34f), new Vector3(3.02f, 0.14f, 0.14f), walnut, default, 0.008f));
            DisableShadows(CoffeeUrpMeshKit.ChamferBox(bundle, "crown_EW_barN", ceilRoot, new Vector3(7.21f, ceilY - 0.025f, 1.34f), new Vector3(3.02f, 0.042f, 0.20f), crownCreamM, default, 0.004f));
            foreach (float bz in new[] { 2.15f, 4.32f })
            {
                DisableShadows(CoffeeUrpMeshKit.ChamferBox(bundle, $"beam_EW_N_{bz:F1}", ceilRoot, new Vector3(1.35f, beamY, bz), new Vector3(8.94f, 0.14f, 0.14f), walnut, default, 0.008f));
                DisableShadows(CoffeeUrpMeshKit.ChamferBox(bundle, $"crown_EW_N_{bz:F1}", ceilRoot, new Vector3(1.35f, ceilY - 0.025f, bz), new Vector3(8.94f, 0.042f, 0.20f), crownCreamM, default, 0.004f));
            }
            // Antique brass rosettes at key beam intersections
            foreach (float bx in new[] { -0.95f, 0.55f, 2.81f, 4.45f, 5.74f, 7.22f })
                foreach (float bz in new[] { -2.25f, -0.05f, 2.15f })
                {
                    if (bx > 5.8f && bz > 1.4f) continue;
                    DisableShadows(CoffeeUrpMeshKit.ChamferBox(bundle, $"boss_{bx:F1}_{bz:F1}", ceilRoot, new Vector3(bx, beamY - 0.068f, bz), new Vector3(0.16f, 0.016f, 0.16f), brass, default, 0.003f));
                }

            // ---- B. 4 French Brass & Frosted Opal-Globe Chandeliers (bottom at +2.26m, anti-flicker >= 2.2cm rods!) ----
            var chandRoot = new GameObject("FrenchChandeliers").transform;
            chandRoot.SetParent(root, false);
            Vector3[] chandSpots = {
                new Vector3(-0.20f, ceilY, -1.15f),
                new Vector3(1.68f,  ceilY, -1.15f),
                new Vector3(3.63f,  ceilY,  1.05f),
                new Vector3(7.15f,  ceilY, -1.20f),
            };
            for (int ci = 0; ci < chandSpots.Length; ci++)
            {
                var ch = new GameObject($"Chandelier_{ci}").transform;
                ch.SetParent(chandRoot, false);
                ch.position = chandSpots[ci];
                DisableShadows(CoffeeUrpMeshKit.Cyl(bundle, "canopy", ch, new Vector3(0f, -0.02f, 0f), 0.12f, 0.04f, brass, default, 16));
                DisableShadows(CoffeeUrpMeshKit.Cyl(bundle, "stem", ch, new Vector3(0f, -0.26f, 0f), 0.016f, 0.46f, brass, default, 12));
                DisableShadows(CoffeeUrpMeshKit.Cyl(bundle, "hub", ch, new Vector3(0f, -0.50f, 0f), 0.055f, 0.09f, brass, default, 16));
                for (int arm = 0; arm < 4; arm++)
                {
                    float a = (arm * 90f + 45f) * Mathf.Deg2Rad;
                    Vector3 p0 = new Vector3(Mathf.Cos(a) * 0.045f, -0.50f, Mathf.Sin(a) * 0.045f);
                    Vector3 p1 = new Vector3(Mathf.Cos(a) * 0.28f, -0.56f, Mathf.Sin(a) * 0.28f);
                    Vector3 p2 = new Vector3(Mathf.Cos(a) * 0.30f, -0.49f, Mathf.Sin(a) * 0.30f);
                    DisableShadows(CoffeeUrpMeshKit.Rod(bundle, $"armA_{arm}", ch, p0, p1, 0.011f, brass, 8));
                    DisableShadows(CoffeeUrpMeshKit.Rod(bundle, $"armB_{arm}", ch, p1, p2, 0.011f, brass, 8));
                    DisableShadows(CoffeeUrpMeshKit.Cyl(bundle, $"cup_{arm}", ch, p2 + new Vector3(0f, 0.018f, 0f), 0.036f, 0.028f, brass, default, 12));
                    // Frosted opal glass globe (14-sided smooth sphere-like cylinder/lathe)
                    var globe = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    globe.name = $"opal_globe_{arm}";
                    UnityEngine.Object.DestroyImmediate(globe.GetComponent<Collider>());
                    globe.transform.SetParent(ch, false);
                    globe.transform.localPosition = p2 + new Vector3(0f, 0.092f, 0f);
                    globe.transform.localScale = Vector3.one * 0.145f;
                    var gmr = globe.GetComponent<MeshRenderer>();
                    gmr.sharedMaterial = opalGlowM;
                    gmr.shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            // ---- C. 2 Parisian Bistro Warm Festoon String-Light Drapes (high >= +2.52m, thick 2.2cm cord anti-flicker!) ----
            var festRoot = new GameObject("BistroFestoons").transform;
            festRoot.SetParent(root, false);
            void BuildFestoon(string fname, Vector3 a, Vector3 b, float sag, int bulbs)
            {
                int segs = bulbs + 1;
                Vector3 prev = a;
                for (int s = 1; s <= segs; s++)
                {
                    float u = (float)s / segs;
                    Vector3 cur = Vector3.Lerp(a, b, u);
                    cur.y -= Mathf.Sin(u * Mathf.PI) * sag;
                    DisableShadows(CoffeeUrpMeshKit.Rod(bundle, $"{fname}_c{s}", festRoot, prev, cur, 0.011f, festoonCordM, 8));
                    if (s <= bulbs)
                    {
                        DisableShadows(CoffeeUrpMeshKit.Cyl(bundle, $"{fname}_sk{s}", festRoot, cur - new Vector3(0f, 0.018f, 0f), 0.010f, 0.020f, brass, default, 8));
                        var bg = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                        bg.name = $"{fname}_b{s}";
                        UnityEngine.Object.DestroyImmediate(bg.GetComponent<Collider>());
                        bg.transform.SetParent(festRoot, false);
                        bg.transform.position = cur - new Vector3(0f, 0.046f, 0f);
                        bg.transform.localScale = Vector3.one * 0.056f;
                        var bmr = bg.GetComponent<MeshRenderer>();
                        bmr.sharedMaterial = flameGlowM;
                        bmr.shadowCastingMode = ShadowCastingMode.Off;
                    }
                    prev = cur;
                }
            }
            BuildFestoon("fest_N", new Vector3(-0.85f, FloorY + 2.74f, 2.02f), new Vector3(4.38f, FloorY + 2.74f, 2.02f), 0.22f, 9);
            BuildFestoon("fest_S", new Vector3(-0.85f, FloorY + 2.74f, -2.18f), new Vector3(5.68f, FloorY + 2.74f, -2.18f), 0.20f, 10);

            // ---- D. French Wall Boiserie, Framed Chanson Posters, Arched Antique Brass Mirror & Warm Sconces ----
            var wallRoot = new GameObject("WallArtAndBoiserie").transform;
            wallRoot.SetParent(root, false);

            void AddFramedPoster(string nm, Vector3 pos, float yaw, Material posterMat, float w = 0.56f, float h = 0.80f)
            {
                var p = new GameObject(nm).transform;
                p.SetParent(wallRoot, false);
                p.position = pos;
                p.eulerAngles = new Vector3(0f, yaw, 0f); // local -Z faces into room!
                CoffeeUrpMeshKit.ChamferBox(bundle, "frame_outer", p, new Vector3(0f, 0f, 0.016f), new Vector3(w + 0.07f, h + 0.07f, 0.030f), walnutDark, default, 0.005f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "frame_gold", p, new Vector3(0f, 0f, 0.008f), new Vector3(w + 0.025f, h + 0.025f, 0.018f), brass, default, 0.002f);
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = "art_face";
                UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
                q.transform.SetParent(p, false);
                q.transform.localPosition = new Vector3(0f, 0f, -0.002f);
                q.transform.localScale = new Vector3(w, h, 1f);
                q.GetComponent<MeshRenderer>().sharedMaterial = posterMat;
            }

            void AddWallSconce(string nm, Vector3 pos, float yaw)
            {
                var s = new GameObject(nm).transform;
                s.SetParent(wallRoot, false);
                s.position = pos;
                s.eulerAngles = new Vector3(0f, yaw, 0f); // local -Z faces into room!
                CoffeeUrpMeshKit.ChamferBox(bundle, "backplate", s, new Vector3(0f, 0f, 0.012f), new Vector3(0.08f, 0.17f, 0.020f), brass, default, 0.004f);
                CoffeeUrpMeshKit.Rod(bundle, "arm", s, new Vector3(0f, -0.01f, 0f), new Vector3(0f, -0.02f, -0.12f), 0.011f, brass, 8);
                CoffeeUrpMeshKit.Cyl(bundle, "socket", s, new Vector3(0f, 0.02f, -0.12f), 0.018f, 0.06f, brass, default, 10);
                // Warm cream linen pleated shade (soft Unlit warm amber!)
                var sh = CoffeeUrpMeshKit.Cyl(bundle, "shade", s, new Vector3(0f, 0.10f, -0.12f), 0.066f, 0.13f, sconceShadeM, default, 14);
                DisableShadows(sh);
                CoffeeUrpMeshKit.Cyl(bundle, "rim_t", s, new Vector3(0f, 0.165f, -0.12f), 0.068f, 0.008f, brass, default, 14);
                CoffeeUrpMeshKit.Cyl(bundle, "rim_b", s, new Vector3(0f, 0.036f, -0.12f), 0.068f, 0.008f, brass, default, 14);
            }

            void AddBoiseriePanel(string nm, Vector3 center, float yaw, float w, float h)
            {
                var bp = new GameObject(nm).transform;
                bp.SetParent(wallRoot, false);
                bp.position = center;
                bp.eulerAngles = new Vector3(0f, yaw, 0f);
                float t = 0.022f, d = 0.020f;
                DisableShadows(CoffeeUrpMeshKit.ChamferBox(bundle, "b_top", bp, new Vector3(0f, h * 0.5f, 0f), new Vector3(w, t, d), walnut, default, 0.003f));
                DisableShadows(CoffeeUrpMeshKit.ChamferBox(bundle, "b_bot", bp, new Vector3(0f, -h * 0.5f, 0f), new Vector3(w, t, d), walnut, default, 0.003f));
                DisableShadows(CoffeeUrpMeshKit.ChamferBox(bundle, "b_L", bp, new Vector3(-w * 0.5f, 0f, 0f), new Vector3(t, h, d), walnut, default, 0.003f));
                DisableShadows(CoffeeUrpMeshKit.ChamferBox(bundle, "b_R", bp, new Vector3(+w * 0.5f, 0f, 0f), new Vector3(t, h, d), walnut, default, 0.003f));
            }

            // D1. East Bar Wing North Wall (Z=+1.34, X=[5.85..8.65], facing South -Z -> yaw=0)
            // Narrowed boiserie widths (0.76/0.82/0.76) so Sconce_BarN_L (6.76) & Sconce_BarN_R (7.74) mount on CLEAN wall plaster (ZERO frame-piercing sconces!)
            AddBoiseriePanel("boiserie_barN_L", new Vector3(6.28f, FloorY + 2.02f, 1.335f), 0f, 0.76f, 1.12f);
            AddBoiseriePanel("boiserie_barN_C", new Vector3(7.25f, FloorY + 2.02f, 1.335f), 0f, 0.82f, 1.12f);
            AddBoiseriePanel("boiserie_barN_R", new Vector3(8.22f, FloorY + 2.02f, 1.335f), 0f, 0.76f, 1.12f);
            AddFramedPoster("Poster_BarN_1", new Vector3(6.28f, FloorY + 2.02f, 1.325f), 0f, posterMats[0], 0.52f, 0.72f);
            AddFramedPoster("Poster_BarN_2", new Vector3(8.22f, FloorY + 2.02f, 1.325f), 0f, posterMats[1], 0.52f, 0.72f);
            AddWallSconce("Sconce_BarN_L", new Vector3(6.75f, FloorY + 2.12f, 1.31f), 0f);
            AddWallSconce("Sconce_BarN_R", new Vector3(7.75f, FloorY + 2.12f, 1.31f), 0f);
            // Ornate Arched Parisian Bistro Mirror in center of East Bar North Wall
            var mir = new GameObject("ParisBistroMirror").transform;
            mir.SetParent(wallRoot, false);
            mir.position = new Vector3(7.25f, FloorY + 2.02f, 1.325f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "mir_frame", mir, new Vector3(0f, 0f, 0.015f), new Vector3(0.76f, 1.06f, 0.032f), walnutDark, default, 0.006f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "mir_brass", mir, new Vector3(0f, 0f, 0.006f), new Vector3(0.68f, 0.98f, 0.018f), brass, default, 0.003f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "mir_glass", mir, new Vector3(0f, 0f, -0.002f), new Vector3(0.62f, 0.92f, 0.008f), mirrorM, default, 0.001f);
            // Cross muntins for classic Parisian café mirror panes
            CoffeeUrpMeshKit.ChamferBox(bundle, "mir_munt_v", mir, new Vector3(0f, 0f, -0.007f), new Vector3(0.016f, 0.92f, 0.010f), brass, default, 0.001f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "mir_munt_h1", mir, new Vector3(0f, 0.16f, -0.007f), new Vector3(0.62f, 0.016f, 0.010f), brass, default, 0.001f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "mir_munt_h2", mir, new Vector3(0f, -0.16f, -0.007f), new Vector3(0.62f, 0.016f, 0.010f), brass, default, 0.001f);

            // D2. East-North Inner Wall (X=+5.74, facing West -X -> yaw=90)
            AddBoiseriePanel("boiserie_EN_1", new Vector3(5.745f, FloorY + 1.86f, 2.08f), 90f, 0.92f, 1.20f);
            AddFramedPoster("Poster_EN_3", new Vector3(5.735f, FloorY + 1.86f, 2.08f), 90f, posterMats[2], 0.54f, 0.78f);
            AddWallSconce("Sconce_EN", new Vector3(5.72f, FloorY + 1.96f, 2.74f), 90f);

            // D3. North Main Wall flanking FrenchStage_North (Z=+4.33, facing South -Z -> yaw=0)
            // v5.3.1: Leave WallProps_SM_WallShelves4 (x=2.81..5.18) & WallProps_SM_Chalkboard_6 (x=-1.61..-0.55) 100% UNOBSTRUCTED!
            // Place framed Poster_N_4 ('LA SEINE') cleanly in the exact slot of hidden broken-UV WallProps_SM_WallPainting_15 (x=0.12)!
            AddFramedPoster("Poster_N_4", new Vector3(0.12f, FloorY + 1.85f, 4.325f), 0f, posterMats[3], 0.54f, 0.78f);
            AddWallSconce("Sconce_N_L", new Vector3(-0.36f, FloorY + 1.98f, 4.31f), 0f);

            // D4. South Main Wall strictly West of base-scene Chalkboards/Paintings (Chalkboard2 starts at x=+0.36, Chalkboard3 at x=1.25..2.31!)
            // v5.3.1: Omitted overlapping Poster_S_1 / Sconce_S_1 / Sconce_S_2 so South 'LA CARTE' chalkboard is 100% clean!
            AddBoiseriePanel("boiserie_S_2", new Vector3(-0.36f, FloorY + 1.86f, -4.525f), 180f, 0.96f, 1.20f);
            AddFramedPoster("Poster_S_3", new Vector3(-0.36f, FloorY + 1.86f, -4.515f), 180f, posterMats[2], 0.54f, 0.78f);

            // ---- E. Gathered Deep-Burgundy Velvet Window Side Drapes (ONLY on solid West window mullions — zero pane obstruction!) ----
            var drapeRoot = new GameObject("WestWindowVelvetDrapes").transform;
            drapeRoot.SetParent(root, false);
            foreach (float dz in new[] { -2.64f, 0.34f, 3.32f })
            {
                // 3 pleated vertical fabric columns + brass tieback band
                for (int pl = -1; pl <= 1; pl++)
                    DisableShadows(CoffeeUrpMeshKit.Cyl(bundle, $"drape_{dz:F1}_{pl}", drapeRoot,
                        new Vector3(-3.00f, FloorY + 1.44f, dz + pl * 0.062f), 0.042f, 2.58f, velvetM, default, 10));
                DisableShadows(CoffeeUrpMeshKit.ChamferBox(bundle, $"tie_{dz:F1}", drapeRoot,
                    new Vector3(-2.96f, FloorY + 1.15f, dz), new Vector3(0.095f, 0.036f, 0.21f), brass, default, 0.004f));
            }
            // Top wooden curtain pelmet bar running above West windows
            DisableShadows(CoffeeUrpMeshKit.ChamferBox(bundle, "west_pelmet", drapeRoot, new Vector3(-2.98f, FloorY + 2.76f, 0.34f), new Vector3(0.10f, 0.10f, 6.26f), walnutDark, default, 0.006f));

            // ---- F. Clean Booth-Piercing & Bar-North-Zone Plants (zero leaves poking through white booth backrests & open corner for Retro CRT TV!) ----
            var boothBounds = new List<Bounds>();
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (tr == null || !tr.gameObject.activeInHierarchy) continue;
                if (tr.name.IndexOf("Booth_Single", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    var bb = CoffeeUrpMeshKit.WorldBoundsOf(tr.gameObject);
                    if (bb.size.sqrMagnitude > 0.01f)
                    {
                        bb.Expand(0.24f); // generous 12cm margin around white booth backrests!
                        boothBounds.Add(bb);
                    }
                }
            }
            int plantsHidden = 0;
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (tr == null || !tr.gameObject.activeInHierarchy) continue;
                if (tr.name.IndexOf("PlantPot", StringComparison.OrdinalIgnoreCase) < 0) continue;
                // Only inspect top-level plant root (skip child mesh parts)
                if (tr.parent != null && tr.parent.name.IndexOf("PlantPot", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                var pb = CoffeeUrpMeshKit.WorldBoundsOf(tr.gameObject);
                bool inTvCorner = pb.center.x > 5.0f && pb.center.x < 7.8f && pb.center.z > -0.25f && pb.center.z < 2.2f;
                bool clipsBooth = false;
                foreach (var bb in boothBounds)
                {
                    if (pb.Intersects(bb)) { clipsBooth = true; break; }
                }
                if (inTvCorner || clipsBooth)
                {
                    tr.gameObject.SetActive(false);
                    plantsHidden++;
                    sb.AppendLine($"Hid clipping/TV-zone plant '{tr.name}' at {pb.center:F2} (tvCorner={inTvCorner}, clipsBooth={clipsBooth})");
                }
            }
            // Place ONLY 1 cleanly isolated far-corner potted plant (8.38, 1.06) well away from all booths & walkways
            var plantPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/LeartesStudios/CoffeeShopInterior/URP/Prefabs/SM_PlantPot_74.prefab");
            if (plantPrefab != null)
            {
                var pgo = (GameObject)PrefabUtility.InstantiatePrefab(plantPrefab);
                pgo.name = "V5_CornerPlant_EastFar";
                pgo.transform.SetParent(root, false);
                pgo.transform.position = new Vector3(8.38f, FloorY, 1.04f);
                pgo.transform.eulerAngles = new Vector3(0f, 75f, 0f);
                pgo.transform.localScale = Vector3.one * 0.78f;
                var pb = CoffeeUrpMeshKit.WorldBoundsOf(pgo);
                if (pb.size.y > 0.05f) pgo.transform.position += new Vector3(0f, FloorY - pb.min.y, 0f);
            }

            // ---- G. French Bistro Tabletop Dressing (Runners, Frosted Votive Candles, Wine, Flowers, PolyHaven Pastries/Tea) ----
            var tblRoot = new GameObject("FrenchBistroTableDecor").transform;
            tblRoot.SetParent(root, false);

            var winePrefA = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/LeartesStudios/CoffeeShopInterior/URP/Prefabs/Props_SM_Winebottle_2.prefab");
            var winePrefB = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/LeartesStudios/CoffeeShopInterior/URP/Prefabs/Props_SM_Winebottle_10.prefab");
            var mugPref = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/LeartesStudios/CoffeeShopInterior/URP/Prefabs/Props_SM_CoffeMug_7.prefab");
            var newsPref = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/LeartesStudios/CoffeeShopInterior/URP/Prefabs/Props_SM_NewsPaper_15.prefab");
            var platePref = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/LeartesStudios/CoffeeShopInterior/URP/Prefabs/SM_Plate5_41.prefab");

            void PlacePrefabOnTable(GameObject prefab, string nm, Vector3 worldPos, float yaw, float scale = 1.0f)
            {
                if (prefab == null) return;
                var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                g.name = nm;
                g.transform.SetParent(tblRoot, false);
                g.transform.position = worldPos;
                g.transform.eulerAngles = new Vector3(0f, yaw, 0f);
                g.transform.localScale = Vector3.one * scale;
                var b = CoffeeUrpMeshKit.WorldBoundsOf(g);
                if (b.size.y > 1e-4f) g.transform.position += new Vector3(0f, worldPos.y - b.min.y, 0f);
            }

            void AddTableCandle(string nm, Vector3 p)
            {
                var c = new GameObject(nm).transform;
                c.SetParent(tblRoot, false);
                c.position = p;
                CoffeeUrpMeshKit.Cyl(bundle, "base", c, new Vector3(0f, 0.005f, 0f), 0.036f, 0.010f, brass, default, 12);
                DisableShadows(CoffeeUrpMeshKit.Cyl(bundle, "glass", c, new Vector3(0f, 0.044f, 0f), 0.032f, 0.072f, glassTintM, default, 14));
                var fl = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                fl.name = "flame";
                UnityEngine.Object.DestroyImmediate(fl.GetComponent<Collider>());
                fl.transform.SetParent(c, false);
                fl.transform.localPosition = new Vector3(0f, 0.048f, 0f);
                fl.transform.localScale = new Vector3(0.022f, 0.034f, 0.022f);
                var fmr = fl.GetComponent<MeshRenderer>();
                fmr.sharedMaterial = flameGlowM;
                fmr.shadowCastingMode = ShadowCastingMode.Off;
            }

            void AddBudVase(string nm, Vector3 p)
            {
                var v = new GameObject(nm).transform;
                v.SetParent(tblRoot, false);
                v.position = p;
                CoffeeUrpMeshKit.Cyl(bundle, "vase_bot", v, new Vector3(0f, 0.042f, 0f), 0.036f, 0.084f, ceramicVaseM, default, 12);
                CoffeeUrpMeshKit.Cyl(bundle, "vase_neck", v, new Vector3(0f, 0.102f, 0f), 0.018f, 0.042f, ceramicVaseM, default, 12);
                for (int fi = 0; fi < 3; fi++)
                {
                    float a = fi * 2.094f + 0.4f;
                    Vector3 tip = new Vector3(Mathf.Cos(a) * 0.042f, 0.215f + (fi % 2) * 0.022f, Mathf.Sin(a) * 0.042f);
                    CoffeeUrpMeshKit.Rod(bundle, $"stem_{fi}", v, new Vector3(0f, 0.11f, 0f), tip, 0.005f, stemGreenM, 6);
                    var bl = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    bl.name = $"blossom_{fi}";
                    UnityEngine.Object.DestroyImmediate(bl.GetComponent<Collider>());
                    bl.transform.SetParent(v, false);
                    bl.transform.localPosition = tip;
                    bl.transform.localScale = Vector3.one * 0.036f;
                    bl.GetComponent<MeshRenderer>().sharedMaterial = (fi == 1) ? velvetM : blossomM;
                }
            }

            void AddWineGlass(string nm, Vector3 p)
            {
                var wg = new GameObject(nm).transform;
                wg.SetParent(tblRoot, false);
                wg.position = p;
                DisableShadows(CoffeeUrpMeshKit.Cyl(bundle, "foot", wg, new Vector3(0f, 0.004f, 0f), 0.030f, 0.006f, wineGlassM, default, 12));
                DisableShadows(CoffeeUrpMeshKit.Cyl(bundle, "stem", wg, new Vector3(0f, 0.048f, 0f), 0.005f, 0.084f, wineGlassM, default, 8));
                DisableShadows(CoffeeUrpMeshKit.Cyl(bundle, "bowl", wg, new Vector3(0f, 0.125f, 0f), 0.034f, 0.078f, wineGlassM, default, 14));
            }

            void AddRunner(string nm, Vector3 center, float lenX, float lenZ, bool red)
            {
                DisableShadows(CoffeeUrpMeshKit.ChamferBox(bundle, nm, tblRoot,
                    new Vector3(center.x, TableTopY + 0.003f, center.z),
                    new Vector3(lenX, 0.004f, lenZ), red ? runnerRedM : runnerCreamM, default, 0.001f, 0.5f));
            }

            // G1. Hero Center Tables (MOST visible in new S03, S22, S53, S60!)
            // Table (2.38, -0.28), size 1.22 x 0.76
            AddRunner("run_center", new Vector3(2.38f, TableTopY, -0.28f), 1.18f, 0.30f, true);
            AddTableCandle("cnd_center", new Vector3(2.38f, TableTopY + 0.005f, -0.28f));
            AddBudVase("vase_center", new Vector3(2.58f, TableTopY + 0.005f, -0.22f));
            PlacePrefabOnTable(winePrefA, "wine_center", new Vector3(2.14f, TableTopY + 0.005f, -0.34f), 25f);
            AddWineGlass("wg_center_1", new Vector3(2.00f, TableTopY + 0.005f, -0.22f));
            AddWineGlass("wg_center_2", new Vector3(2.12f, TableTopY + 0.005f, -0.14f));
            PlacePrefabOnTable(newsPref, "news_center", new Vector3(2.74f, TableTopY + 0.005f, -0.34f), -18f);

            // Table (3.60, -2.02), size 1.22 x 0.76 (foreground-midground of S03!)
            AddRunner("run_360", new Vector3(3.60f, TableTopY, -2.02f), 1.18f, 0.30f, false);
            AddTableCandle("cnd_360", new Vector3(3.62f, TableTopY + 0.005f, -2.02f));
            PlacePrefabOnTable(winePrefB, "wine_360", new Vector3(3.38f, TableTopY + 0.005f, -2.08f), -40f);
            AddWineGlass("wg_360_1", new Vector3(3.26f, TableTopY + 0.005f, -1.94f));
            try { CoffeeUrpMeshKit.PlacePolyHavenModel("croissant", tblRoot, new Vector3(3.86f, TableTopY + 0.018f, -1.96f), 22f, 0.068f, "V5_Croissant_360"); } catch { }
            PlacePrefabOnTable(platePref, "plate_360", new Vector3(3.86f, TableTopY + 0.005f, -1.96f), 0f, 0.85f);

            // Table (3.18, +1.49), size 1.22 x 0.76 (in front of stage right!)
            AddRunner("run_318", new Vector3(3.18f, TableTopY, 1.49f), 1.18f, 0.30f, true);
            AddTableCandle("cnd_318", new Vector3(3.18f, TableTopY + 0.005f, 1.49f));
            AddBudVase("vase_318", new Vector3(3.46f, TableTopY + 0.005f, 1.54f));
            try { CoffeeUrpMeshKit.PlacePolyHavenModel("tea_set_01", tblRoot, new Vector3(2.86f, TableTopY + 0.005f, 1.46f), 35f, 0.16f, "V5_TeaSet_318"); } catch { }

            // Table (0.73, +1.09) & (-0.52, +1.08) — West-North mid tables
            AddRunner("run_073", new Vector3(0.73f, TableTopY, 1.09f), 1.16f, 0.28f, false);
            AddTableCandle("cnd_073", new Vector3(0.73f, TableTopY + 0.005f, 1.09f));
            PlacePrefabOnTable(mugPref, "mug_073_a", new Vector3(0.46f, TableTopY + 0.005f, 1.14f), 20f);
            PlacePrefabOnTable(mugPref, "mug_073_b", new Vector3(1.02f, TableTopY + 0.005f, 1.02f), 150f);
            try { CoffeeUrpMeshKit.PlacePolyHavenModel("carrot_cake", tblRoot, new Vector3(0.92f, TableTopY + 0.005f, 1.18f), 15f, 0.078f, "V5_Cake_073"); } catch { }

            AddRunner("run_m052", new Vector3(-0.52f, TableTopY, 1.08f), 1.16f, 0.28f, true);
            AddTableCandle("cnd_m052", new Vector3(-0.52f, TableTopY + 0.005f, 1.08f));
            PlacePrefabOnTable(winePrefA, "wine_m052", new Vector3(-0.24f, TableTopY + 0.005f, 1.02f), 12f);
            AddWineGlass("wg_m052", new Vector3(-0.36f, TableTopY + 0.005f, 1.14f));

            // Table (-0.44, -1.57) — West-South table beside P4
            AddRunner("run_m044", new Vector3(-0.44f, TableTopY, -1.57f), 1.16f, 0.28f, false);
            AddTableCandle("cnd_m044", new Vector3(-0.44f, TableTopY + 0.005f, -1.57f));
            PlacePrefabOnTable(newsPref, "news_m044", new Vector3(-0.72f, TableTopY + 0.005f, -1.52f), 14f);
            PlacePrefabOnTable(mugPref, "mug_m044", new Vector3(-0.22f, TableTopY + 0.005f, -1.62f), -45f);

            // Booth Tables along North wall (3.73/4.50/+3.68, -0.20/-2.06/+3.70) & South wall (3.09, 1.39, -0.36, -2.11 at Z=-3.93)
            var boothTables = new (float x, float z, bool red, bool wine)[] {
                ( 3.73f,  3.68f, true,  true),
                ( 4.50f,  3.68f, false, false),
                (-0.20f,  3.73f, true,  true),
                (-2.06f,  3.67f, false, false),
                ( 3.09f, -3.93f, true,  true),
                ( 1.39f, -3.93f, false, false),
                (-0.36f, -3.93f, true,  true),
                (-2.11f, -3.93f, false, false),
            };
            for (int bi = 0; bi < boothTables.Length; bi++)
            {
                var bt = boothTables[bi];
                AddRunner($"run_bt_{bi}", new Vector3(bt.x, TableTopY, bt.z), 0.28f, 1.14f, bt.red);
                AddTableCandle($"cnd_bt_{bi}", new Vector3(bt.x, TableTopY + 0.005f, bt.z));
                if (bt.wine)
                {
                    PlacePrefabOnTable(bi % 2 == 0 ? winePrefA : winePrefB, $"wine_bt_{bi}", new Vector3(bt.x + 0.08f, TableTopY + 0.005f, bt.z + 0.24f), bi * 33f);
                    AddWineGlass($"wg_bt_{bi}", new Vector3(bt.x - 0.10f, TableTopY + 0.005f, bt.z + 0.16f));
                }
                else
                {
                    AddBudVase($"vase_bt_{bi}", new Vector3(bt.x + 0.06f, TableTopY + 0.005f, bt.z + 0.26f));
                    PlacePrefabOnTable(mugPref, $"mug_bt_{bi}", new Vector3(bt.x - 0.10f, TableTopY + 0.005f, bt.z - 0.24f), bi * 40f);
                }
            }

            // Gentle far-corner decorative accents on Boy/P6/P4 tables
            AddBudVase("vase_boy_far", new Vector3(5.26f, TableTopY + 0.002f, 0.36f));
            PlacePrefabOnTable(newsPref, "news_p6_far", new Vector3(5.12f, TableTopY + 0.002f, -0.92f), -12f);
            AddBudVase("vase_p4_far", new Vector3(0.46f, TableTopY + 0.002f, -1.72f));

            // ---- H. 6 Real Flickering French Bistro Hurricane Candle Lamps on ALL Puppet Tables (SE Booth, Boy, P6, P4, P3 Bar, P1/P2!) ----
            var puppetCandleRoot = new GameObject("PuppetTableCandles").transform;
            puppetCandleRoot.SetParent(root, false);
            var waxM = CoffeeUrpMeshKit.SolidMat("V5", "v5_candle_wax", new Color(0.96f, 0.92f, 0.82f), 0f, 0.25f);
            var haloM = CoffeeUrpMeshKit.SolidMat("V5", "v5_candle_halo_unlit", new Color(1.0f, 0.86f, 0.54f, 0.22f), 0f, 0f, true, 0.22f);
            haloM.shader = Shader.Find("Universal Render Pipeline/Unlit");
            haloM.SetFloat("_Surface", 1f);
            haloM.SetFloat("_Blend", 2f); // Additive soft romantic aura!
            haloM.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            haloM.SetInt("_DstBlend", (int)BlendMode.One);
            haloM.SetInt("_ZWrite", 0);
            haloM.SetColor("_BaseColor", new Color(1.0f, 0.84f, 0.48f, 0.24f));
            haloM.renderQueue = 3100;

            var puppetCandleSpecs = new (string name, Vector3 pos, float baseInt, float range)[] {
                ("PuppetCandle_SE",   new Vector3(4.26f, TableTopY + 0.002f, -4.16f), 0.68f, 1.65f), // SE Booth (soft romantic candlelight, zero wall/menu blowout!)
                ("PuppetCandle_Boy",  new Vector3(4.86f, TableTopY + 0.002f,  0.06f), 0.96f, 1.80f), // Boy's Table (S03, S05-S08, S53!)
                ("PuppetCandle_P6",   new Vector3(4.86f, TableTopY + 0.002f, -0.84f), 0.84f, 1.70f), // P6's Table
                ("PuppetCandle_P4",   new Vector3(0.86f, TableTopY + 0.002f, -1.34f), 0.96f, 1.80f), // P4's Table (S21-S23, S29!)
                ("PuppetCandle_P3",   new Vector3(6.68f, BarTopY   + 0.002f, -0.56f), 0.56f, 1.55f), // North end of EastBar: 100% clear of BOTH S14 chalkboard (z=-2.0) AND S35 cup (z=-0.95)!
                ("PuppetCandle_P1P2", new Vector3(-2.06f, TableTopY + 0.002f, 3.67f), 0.95f, 1.85f), // NW Booth P1/P2!
            };
            foreach (var cs in puppetCandleSpecs)
            {
                var c = new GameObject(cs.name).transform;
                c.SetParent(puppetCandleRoot, false);
                c.position = cs.pos;
                // Vintage brass saucer + stepped pedestal + warm ivory wax pillar + clear-amber hurricane glass chimney
                CoffeeUrpMeshKit.Cyl(bundle, "saucer", c, new Vector3(0f, 0.006f, 0f), 0.048f, 0.012f, brass, default, 16);
                CoffeeUrpMeshKit.Cyl(bundle, "pedestal", c, new Vector3(0f, 0.018f, 0f), 0.032f, 0.016f, brass, default, 14);
                CoffeeUrpMeshKit.Cyl(bundle, "wax", c, new Vector3(0f, 0.048f, 0f), 0.020f, 0.052f, waxM, default, 14);
                DisableShadows(CoffeeUrpMeshKit.Cyl(bundle, "chimney", c, new Vector3(0f, 0.072f, 0f), 0.038f, 0.118f, glassTintM, default, 16));
                CoffeeUrpMeshKit.Cyl(bundle, "rim_top", c, new Vector3(0f, 0.130f, 0f), 0.040f, 0.006f, brass, default, 16);

                // Living animated teardrop flame pivot (flickers scale & gentle sway in CoffeePilotDriverV5!)
                var flPiv = new GameObject("FlamePivot").transform;
                flPiv.SetParent(c, false);
                flPiv.localPosition = new Vector3(0f, 0.074f, 0f);
                var flMesh = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                flMesh.name = "Flame";
                UnityEngine.Object.DestroyImmediate(flMesh.GetComponent<Collider>());
                flMesh.transform.SetParent(flPiv, false);
                flMesh.transform.localPosition = new Vector3(0f, 0.016f, 0f);
                flMesh.transform.localScale = new Vector3(0.018f, 0.038f, 0.018f);
                var fmr = flMesh.GetComponent<MeshRenderer>();
                fmr.sharedMaterial = flameGlowM;
                fmr.shadowCastingMode = ShadowCastingMode.Off;

                var halo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                halo.name = "FlameHalo";
                UnityEngine.Object.DestroyImmediate(halo.GetComponent<Collider>());
                halo.transform.SetParent(flPiv, false);
                halo.transform.localPosition = new Vector3(0f, 0.018f, 0f);
                halo.transform.localScale = Vector3.one * 0.088f;
                var hmr = halo.GetComponent<MeshRenderer>();
                hmr.sharedMaterial = haloM;
                hmr.shadowCastingMode = ShadowCastingMode.Off;

                // Real flickering warm Point Light slightly above flame so light spills smoothly across table & puppet faces!
                var lGo = new GameObject("CandleLight");
                lGo.transform.SetParent(c, false);
                lGo.transform.localPosition = new Vector3(0f, 0.155f, 0f);
                var cl = lGo.AddComponent<Light>();
                cl.type = LightType.Point;
                cl.color = new Color(1.0f, 0.80f, 0.50f);
                cl.intensity = cs.baseInt;
                cl.range = Mathf.Min(cs.range, 1.50f); // stops 43cm below +2.88m ceiling -> ZERO candle flicker ever reaches the roof!
                cl.shadows = LightShadows.None;
            }

            sb.AppendLine($"Built French Chanson Coffered Ceiling (hid {ductsHidden} industrial AC/cable objects), 4 opal chandeliers, 2 festoons, Boiserie/Mirror/4 Posters/Sconces, West velvet drapes, 3 corner plants, 17 dressed tables & 6 real flickering PuppetTableCandles");
        }

        // ------------------------------------------------------------------ 7b2. Vintage 1950s Parisian Walnut Credenza & Retro CRT Café Television (v5.3)
        static void BuildRetroCafeTvV5(Transform stageRoot, CoffeeUrpMeshKit.MeshBundle bundle, StringBuilder sb)
        {
            var oldTv = stageRoot.Find("V5_RetroCafeTV");
            if (oldTv != null) UnityEngine.Object.DestroyImmediate(oldTv.gameObject);

            var root = new GameObject("V5_RetroCafeTV").transform;
            root.SetParent(stageRoot, false);
            // Flush in open North-East Bar corner (8cm clear of Z=+1.34 wall, 93cm North of EastBar, 1.55m East of Boy's Table!)
            root.position = new Vector3(6.55f, FloorY, 0.92f);
            root.eulerAngles = new Vector3(0f, 18f, 0f); // local -Z faces South-West into café dining floor & SE Booth!

            var walnut = CoffeeUrpMeshKit.SolidMat("FrenchStage", "fs_walnut", new Color(0.24f, 0.13f, 0.08f), 0.10f, 0.44f);
            var walnutDark = CoffeeUrpMeshKit.SolidMat("FrenchStage", "fs_walnutDark", new Color(0.14f, 0.08f, 0.05f), 0.10f, 0.36f);
            var brass = CoffeeUrpMeshKit.SolidMat("FrenchStage", "fs_brass", new Color(0.78f, 0.62f, 0.26f), 0.78f, 0.52f);
            var ivoryBezel = CoffeeUrpMeshKit.CardM("v5_tv_ivory_bezel", new Color(0.86f, 0.81f, 0.71f), 0.18f, 0);
            var doilyM = CoffeeUrpMeshKit.CardM("v5_tv_doily", new Color(0.90f, 0.85f, 0.75f), 0.06f, 0);
            var bakeliteM = CoffeeUrpMeshKit.SolidMat("V5", "v5_tv_bakelite", new Color(0.12f, 0.10f, 0.09f), 0.12f, 0.52f);
            var grillBgM = CoffeeUrpMeshKit.SolidMat("V5", "v5_tv_grill_bg", new Color(0.16f, 0.13f, 0.10f), 0.05f, 0.12f);
            var ceramicVaseM = CoffeeUrpMeshKit.SolidMat("V5", "v5_vase_terracotta", new Color(0.64f, 0.34f, 0.22f), 0.04f, 0.32f);
            var pilotGlowM = CoffeeUrpMeshKit.SolidMat("V5", "v5_tv_pilot_amber", new Color(1.0f, 0.76f, 0.34f), 0f, 0f);
            pilotGlowM.shader = Shader.Find("Universal Render Pipeline/Unlit");
            pilotGlowM.SetColor("_BaseColor", new Color(1.0f, 0.76f, 0.34f));

            // ---- A. Mid-Century French Walnut Credenza (top at FloorY + 0.88m) ----
            var cred = new GameObject("TV_Credenza").transform;
            cred.SetParent(root, false);
            foreach (float lx in new[] { -0.40f, +0.40f })
                foreach (float lz in new[] { -0.16f, +0.16f })
                {
                    CoffeeUrpMeshKit.Cyl(bundle, "cred_leg", cred, new Vector3(lx, 0.17f, lz), 0.022f, 0.34f, walnutDark, default, 12);
                    CoffeeUrpMeshKit.Cyl(bundle, "cred_foot", cred, new Vector3(lx, 0.03f, lz), 0.024f, 0.06f, brass, default, 12);
                }
            CoffeeUrpMeshKit.ChamferBox(bundle, "cred_body", cred, new Vector3(0f, 0.60f, 0f), new Vector3(0.94f, 0.52f, 0.42f), walnut, default, 0.008f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "cred_top", cred, new Vector3(0f, 0.870f, 0f), new Vector3(0.98f, 0.028f, 0.45f), walnutDark, default, 0.006f);
            // Double cabinet front panels & brass handles
            foreach (float dx in new[] { -0.22f, +0.22f })
            {
                CoffeeUrpMeshKit.ChamferBox(bundle, "cred_door", cred, new Vector3(dx, 0.60f, -0.214f), new Vector3(0.40f, 0.42f, 0.016f), walnutDark, default, 0.004f);
                CoffeeUrpMeshKit.Cyl(bundle, "cred_knob", cred, new Vector3(dx * 0.22f, 0.61f, -0.232f), 0.014f, 0.022f, brass, new Vector3(90f, 0f, 0f), 12);
            }
            // Soft vintage linen runner on top of credenza + small bud vase accent on far right
            CoffeeUrpMeshKit.ChamferBox(bundle, "cred_doily", cred, new Vector3(0f, 0.887f, 0f), new Vector3(0.84f, 0.006f, 0.36f), doilyM, default, 0.001f);
            CoffeeUrpMeshKit.Cyl(bundle, "cred_vase", cred, new Vector3(0.39f, 0.935f, -0.04f), 0.032f, 0.095f, ceramicVaseM, default, 14);
            CoffeeUrpMeshKit.Cyl(bundle, "cred_vase_neck", cred, new Vector3(0.39f, 0.995f, -0.04f), 0.016f, 0.036f, ceramicVaseM, default, 12);

            // ---- B. 1950s French Wood-Cabinet CRT Television (sitting on top at y=0.888m..1.38m) ----
            var tv = new GameObject("CRT_Cabinet").transform;
            tv.SetParent(root, false);
            tv.localPosition = new Vector3(-0.04f, 0.888f, 0f);
            // Rubber/brass feet
            foreach (float fx in new[] { -0.25f, +0.25f })
                foreach (float fz in new[] { -0.14f, +0.14f })
                    CoffeeUrpMeshKit.Cyl(bundle, "tv_foot", tv, new Vector3(fx, 0.012f, fz), 0.020f, 0.024f, brass, default, 12);
            // Outer polished walnut TV box (0.64m W x 0.47m H x 0.36m D, centered y=0.255m -> top y=0.49m = FloorY+1.38m!)
            CoffeeUrpMeshKit.ChamferBox(bundle, "tv_shell", tv, new Vector3(0f, 0.255f, 0.012f), new Vector3(0.64f, 0.47f, 0.35f), walnut, default, 0.014f);
            // Recessed back CRT neck housing
            CoffeeUrpMeshKit.ChamferBox(bundle, "tv_rear_bump", tv, new Vector3(-0.055f, 0.255f, 0.205f), new Vector3(0.28f, 0.24f, 0.07f), walnutDark, default, 0.010f);
            // Front brass surround frame
            CoffeeUrpMeshKit.ChamferBox(bundle, "tv_front_brass", tv, new Vector3(0f, 0.255f, -0.166f), new Vector3(0.61f, 0.44f, 0.014f), brass, default, 0.004f);
            // Cream-ivory vintage inner CRT mask frame on left side (frames 4:3 screen)
            CoffeeUrpMeshKit.ChamferBox(bundle, "tv_ivory_mask", tv, new Vector3(-0.068f, 0.255f, -0.174f), new Vector3(0.456f, 0.376f, 0.012f), ivoryBezel, default, 0.006f);
            // Dark recessed bezel backing behind screen quad
            CoffeeUrpMeshKit.ChamferBox(bundle, "tv_screen_recess", tv, new Vector3(-0.068f, 0.255f, -0.178f), new Vector3(0.432f, 0.330f, 0.008f), bakeliteM, default, 0.003f);

            // 4:3 CRT Screen Quad (Unlit, faces -Z into room!)
            string crtMatPath = "Assets/CoffeeMV/Materials/V5/v5_crt_screen_mat.mat";
            var crtMat = AssetDatabase.LoadAssetAtPath<Material>(crtMatPath);
            if (crtMat == null)
            {
                crtMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                crtMat.SetColor("_BaseColor", new Color(0.95f, 0.92f, 0.86f));
                AssetDatabase.CreateAsset(crtMat, crtMatPath);
            }
            var qScreen = GameObject.CreatePrimitive(PrimitiveType.Quad);
            qScreen.name = "CRT_ScreenQuad";
            UnityEngine.Object.DestroyImmediate(qScreen.GetComponent<Collider>());
            qScreen.transform.SetParent(tv, false);
            qScreen.transform.localPosition = new Vector3(-0.068f, 0.255f, -0.184f);
            qScreen.transform.localScale = new Vector3(0.424f, 0.318f, 1f);
            var qMr = qScreen.GetComponent<MeshRenderer>();
            qMr.sharedMaterial = crtMat;
            qMr.shadowCastingMode = ShadowCastingMode.Off;

            // Right-hand vintage control panel (2 rotary tuning dials + gold louvered speaker grille + warm pilot jewel)
            CoffeeUrpMeshKit.ChamferBox(bundle, "tv_ctrl_plate", tv, new Vector3(0.228f, 0.255f, -0.173f), new Vector3(0.118f, 0.376f, 0.010f), grillBgM, default, 0.003f);
            // 2 rotary VHF/Volume Bakelite + brass knobs
            foreach (float ky in new[] { 0.375f, 0.295f })
            {
                CoffeeUrpMeshKit.Cyl(bundle, "tv_dial_ring", tv, new Vector3(0.228f, ky, -0.181f), 0.028f, 0.010f, brass, new Vector3(90f, 0f, 0f), 18);
                CoffeeUrpMeshKit.Cyl(bundle, "tv_dial_knob", tv, new Vector3(0.228f, ky, -0.194f), 0.020f, 0.020f, bakeliteM, new Vector3(90f, 0f, 0f), 16);
                CoffeeUrpMeshKit.ChamferBox(bundle, "tv_dial_bar", tv, new Vector3(0.228f, ky, -0.205f), new Vector3(0.006f, 0.030f, 0.006f), brass, new Vector3(0f, 0f, 25f), 0.001f);
            }
            // Warm amber power indicator jewel
            var pilot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            pilot.name = "tv_pilot_lamp";
            UnityEngine.Object.DestroyImmediate(pilot.GetComponent<Collider>());
            pilot.transform.SetParent(tv, false);
            pilot.transform.localPosition = new Vector3(0.228f, 0.238f, -0.182f);
            pilot.transform.localScale = Vector3.one * 0.016f;
            pilot.GetComponent<MeshRenderer>().sharedMaterial = pilotGlowM;
            // Thick anti-flicker brass speaker louver slats (>= 6mm thick!)
            for (int li = 0; li < 6; li++)
                CoffeeUrpMeshKit.ChamferBox(bundle, $"tv_louver_{li}", tv, new Vector3(0.228f, 0.095f + li * 0.020f, -0.180f), new Vector3(0.092f, 0.007f, 0.006f), brass, default, 0.001f);

            // Classic brass V-shaped telescopic rabbit-ear antenna (1.3cm diameter rods -> zero aliasing!)
            CoffeeUrpMeshKit.Cyl(bundle, "ant_base", tv, new Vector3(-0.04f, 0.502f, -0.02f), 0.036f, 0.024f, bakeliteM, default, 14);
            CoffeeUrpMeshKit.Rod(bundle, "ant_L", tv, new Vector3(-0.04f, 0.510f, -0.02f), new Vector3(-0.22f, 0.72f, -0.03f), 0.0065f, brass, 10);
            CoffeeUrpMeshKit.Rod(bundle, "ant_R", tv, new Vector3(-0.04f, 0.510f, -0.02f), new Vector3(+0.15f, 0.70f, -0.01f), 0.0065f, brass, 10);
            foreach (var tip in new[] { new Vector3(-0.22f, 0.72f, -0.03f), new Vector3(+0.15f, 0.70f, -0.01f) })
            {
                var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                ball.name = "ant_tip";
                UnityEngine.Object.DestroyImmediate(ball.GetComponent<Collider>());
                ball.transform.SetParent(tv, false);
                ball.transform.localPosition = tip;
                ball.transform.localScale = Vector3.one * 0.020f;
                ball.GetComponent<MeshRenderer>().sharedMaterial = brass;
            }

            // Soft local warm CRT screen glow light (range=1.45m -> stops 1.5m below ceiling, zero roof spill!)
            var tvLGo = new GameObject("CRT_ScreenGlow");
            tvLGo.transform.SetParent(tv, false);
            tvLGo.transform.localPosition = new Vector3(-0.06f, 0.26f, -0.34f);
            var tvL = tvLGo.AddComponent<Light>();
            tvL.type = LightType.Point;
            tvL.color = new Color(1.0f, 0.90f, 0.74f);
            tvL.intensity = 0.42f;
            tvL.range = 1.45f;
            tvL.shadows = LightShadows.None;

            sb.AppendLine("Built 1950s Parisian Walnut Credenza & Retro CRT Café Television 'V5_RetroCafeTV' at (6.55, FloorY, 0.92) rotY=18deg");
        }

        // ------------------------------------------------------------------ 7c. Clean Cone-Free Soft-Warm Stage Spotlights (v5.3: ZERO moving ceiling lights, ZERO low-poly cones!)
        static void BuildDynamicWarmStageLightsV5(Transform stageRoot, CoffeeUrpMeshKit.MeshBundle bundle, StringBuilder sb)
        {
            var stageNorth = stageRoot.Find("FrenchStage_North");
            if (stageNorth == null) return;

            // 1) COMPLETELY DESTROY ALL inherited v4 StageVolumetric_Shell* low-poly cone meshes & old v5 stage lights!
            for (int ci = stageNorth.childCount - 1; ci >= 0; ci--)
            {
                var ch = stageNorth.GetChild(ci);
                if (ch.name.StartsWith("StageVolumetric_Shell", StringComparison.OrdinalIgnoreCase)
                    || ch.name == "StageSpot_LeftWarm" || ch.name == "StageSpot_RightWarm"
                    || ch.name == "StageFoot_Bounce" || ch.name == "StageSideHousing_L" || ch.name == "StageSideHousing_R")
                {
                    UnityEngine.Object.DestroyImmediate(ch.gameObject);
                }
            }
            // Also destroy any stray VolBeamRoot anywhere in stageRoot AND completely delete V5_CafeDynamicBeams (CafeSweepSpot_A/B)!
            var oldCafeBeams = stageRoot.Find("V5_CafeDynamicBeams");
            if (oldCafeBeams != null) UnityEngine.Object.DestroyImmediate(oldCafeBeams.gameObject);
            foreach (var tr in stageRoot.GetComponentsInChildren<Transform>(true))
            {
                if (tr != null && tr.name == "VolBeamRoot")
                    UnityEngine.Object.DestroyImmediate(tr.gameObject);
            }

            var iron = CoffeeUrpMeshKit.SolidMat("FrenchStage", "fs_iron", new Color(0.11f, 0.10f, 0.10f), 0.55f, 0.32f);
            var brass = CoffeeUrpMeshKit.SolidMat("FrenchStage", "fs_brass", new Color(0.76f, 0.60f, 0.24f), 0.72f, 0.48f);
            Vector3 linFaceW = new Vector3(1.66f, FloorY + 1.48f, 3.28f);

            Light MakeStageSpot(Transform parentTr, string name, Vector3 worldPos, Vector3 aimW, Color col, float intensity, float range, float spotAng, float innerAng)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parentTr, true);
                go.transform.position = worldPos;
                go.transform.rotation = Quaternion.LookRotation((aimW - worldPos).normalized, Vector3.up);
                var l = go.AddComponent<Light>();
                l.type = LightType.Spot;
                l.color = col;
                l.intensity = intensity;
                l.range = range;
                l.spotAngle = spotAng;
                l.innerSpotAngle = innerAng;
                l.shadows = LightShadows.None;
                return l;
            }

            // Angle 2: Left-Front 45deg Pale Honey Warm Key (REAL smooth URP spot, ZERO polygon cone mesh!)
            Vector3 leftPosW = new Vector3(0.42f, FloorY + 2.48f, 2.02f);
            MakeStageSpot(stageNorth, "StageSpot_LeftWarm", leftPosW, linFaceW, new Color(1.0f, 0.892f, 0.700f), 1.6f, 4.6f, 44f, 22f);

            // Angle 3: Right-Front 45deg Soft Candle Apricot Key (illuminates ST4 / S46 / S13 face warmly, ZERO polygon cone mesh!)
            Vector3 rightPosW = new Vector3(2.96f, FloorY + 2.48f, 2.12f);
            MakeStageSpot(stageNorth, "StageSpot_RightWarm", rightPosW, linFaceW, new Color(1.0f, 0.865f, 0.705f), 1.6f, 4.6f, 44f, 22f);

            // Angle 4b: Very gentle Front Low Warm Foot-Bounce (0.34 baseline -> lifts under-chin shadow WITHOUT flattening nose bridge!)
            Vector3 footPosW = new Vector3(1.82f, FloorY + 0.36f, 2.38f);
            MakeStageSpot(stageNorth, "StageFoot_Bounce", footPosW, new Vector3(1.68f, FloorY + 1.44f, 3.28f), new Color(1.0f, 0.925f, 0.824f), 0.34f, 3.2f, 54f, 26f);

            // Physical vintage brass theatre housings at Left & Right mounts
            void AddMiniCan(string nm, Vector3 worldPos, Vector3 aimW)
            {
                var h = new GameObject(nm).transform;
                h.SetParent(stageNorth, true);
                h.position = worldPos;
                h.rotation = Quaternion.LookRotation((aimW - worldPos).normalized, Vector3.up);
                CoffeeUrpMeshKit.Cyl(bundle, nm + "_can", h, Vector3.zero, 0.048f, 0.12f, iron, new Vector3(90f, 0f, 0f), 12);
                CoffeeUrpMeshKit.Cyl(bundle, nm + "_rim", h, new Vector3(0f, 0f, 0.062f), 0.052f, 0.014f, brass, new Vector3(90f, 0f, 0f), 12);
            }
            AddMiniCan("StageSideHousing_L", new Vector3(0.45f, FloorY + 2.66f, 2.08f), linFaceW);
            AddMiniCan("StageSideHousing_R", new Vector3(2.92f, FloorY + 2.66f, 2.15f), linFaceW);

            sb.AppendLine("Built clean cone-free soft-warm stage spotlights (DESTROYED all StageVolumetric_Shell*, VolBeamRoot, and CafeSweepSpot_A/B -> 100% static steady ceiling!)");
        }
    }
}
