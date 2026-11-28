using System;
using System.Collections.Generic;
using UnityEngine;

namespace CoffeeMV
{
    [Serializable]
    public class PaperV5Frame
    {
        public float t;
        public float[] pl_pos;           // [x, y, z]
        public float pl_yaw;
        public float pl_hip_bob;
        public float pl_hip_roll;
        public float pl_torso_lift;      // optional vertical shoulder/torso startle lift (feet stay 100% planted!)
        public float[] pl_torso;         // [pitch, yaw, roll]
        public float[] pl_head;          // [pitch, yaw, roll]
        public float pl_skirt_roll;
        public float pl_skirt_sit_deg;
        public float[] pl_legL;          // [thighPitch, shinPitch]
        public float[] pl_legR;          // [thighPitch, shinPitch]
        public float[] pl_armL;          // [armPitch, armYaw, armRoll, forePitch, foreYaw]
        public float[] pl_armR;          // [armPitch, armYaw, armRoll, forePitch, foreYaw]
        public float ik_w_L;
        public float[] ik_tgt_L;
        public float[] ik_pole_L;        // optional local pole override (e.g. outward horizontal elbows on table when sleeping!)
        public float ik_w_R;
        public float[] ik_tgt_R;
        public float[] ik_pole_R;

        // Swappable expression plate names (e.g. "Eyes_Open", "Mouth_Smile", "Brow_Flat")
        public string pl_eyes;
        public string pl_mouth;
        public string pl_brow;

        // Tray & Exterior control
        public float[] tray_pos;
        public float tray_yaw;
        public float[] tray_rot;         // optional full [rx, ry, rz] euler (overrides tray_yaw when length >= 3)
        public int tray_cup_vis;         // 0=untouched, 1=show ServingTray/Cup2_Saucer, -1=hide
        public int exterior_mode;        // 0 = ParisStreet, 1 = BridgeSeine
        public float boat_z;

        // S01 Dimmer & Dynamic Hall / Stage Lighting (0 = leave at scene baseline!)
        public float dimmer_deg;         // DimmerKnob Z rotation degrees
        public float hall_dim_scale;     // >0 scales interior hall lights smoothly (S01 on-twos dimming, 1.0 = normal)
        public float stage_spot_scale;   // >0 scales FrenchStage_North HeroKey/Rim/WarmFill (S02 rise, S20 peak, S46 narrow, S52 warm)

        // Interactive Serving Counter Props (vis: 0=untouched, 1=show, -1=hide)
        public int tikka_vis;
        public int korma_vis;
        public int gambas_vis;
        public int fork_vis;
        public float[] tikka_pos;        // Dish_PouletTikka world pos
        public float[] korma_pos;        // Dish_AgneauKorma world pos
        public float[] gambas_pos;       // Dish_GambasRaisins world pos
        public float[] fork_pos;         // StaffFork world pos (when fork_attach_hand == 0)
        public float[] fork_rot;         // StaffFork world euler (when fork_attach_hand == 0)
        public int fork_attach_hand;     // 0=free, 1=handL (anat right), 2=handR (anat left)
        public float[] fork_local_pos;   // local pos offset in hand space when attached
        public float[] fork_local_rot;   // local euler in hand space when attached
        public int shrimp_mode;          // 0=on plate, 1=speared on StaffFork tines, 2=eaten(hidden)
        public float bell_press;         // 0..1 ServiceBell button depression

        // Act 1 Boy Table & Bar Menu Props
        public float[] boy_cup_pos;      // Boy_Cup_Saucer world pos
        public int boy_cup_vis;          // 0=untouched, 1=show, -1=hide
        public float[] boy_chair_pos;    // Unstacked_1_N483 world pos (Paper_Lin pulls out in S06)
        public float boy_chair_yaw;      // optional yaw (used when boy_chair_pos length >= 3)
        public float[] menu_bar_pos;     // Menu_Bar/MenuCard world pos (when lifted/flipped in S11-S12)
        public float[] menu_bar_rot;     // Menu_Bar/MenuCard world euler
        public float menu_bar_flip;      // local Y rotation when still in stand (0=POUR DEUX, 180=POUR UN)
        public int menu_bar_in_stand;    // 0=untouched, 1=reset cleanly to stand local pos + menu_bar_flip

        // Act 3 V60 Pour-Over & Cups
        public float[] v60_1_pos;        // V60_Dripper_1 world pos
        public float[] v60_2_pos;        // V60_Dripper_2 world pos
        public float[] kettle_pos;       // ElectricKettle world pos
        public float[] kettle_rot;       // ElectricKettle world euler
        public int stream_on;            // 0=off, 1=pouring stream active
        public float[] stream_pos;       // top of stream world pos
        public float stream_len;         // vertical stream length in meters
        public float[] cup1_pos;         // EastBar/BarProps/Cup1_Saucer world pos (P3's coffee!)
        public int cup1_vis;             // 0=untouched, 1=show, -1=hide
        public float cup1_fill;          // >0 fills cup1 disc (0..1)
        public float[] se_cup_pos;       // V5_StoryProps/SE_Cup2_Saucer world pos (Paper_Lin's Cup #2 across Acts 3-4!)
        public float[] se_cup_rot;       // optional euler for SE_Cup2_Saucer
        public int se_cup_vis;           // 0=untouched, 1=show, -1=hide
        public float steam_phase;        // >0 shows on-twos rising craft-paper steam wisps above active cup!
        public float[] steam_pos;        // optional world pos override for steam wisps (defaults to seCupTr when empty!)

        // Act 4 SE Booth Calendar, Menu & Beige Scarf Continuity
        public float cal_flip_deg;       // CalendarPegPivot local Y rotation (0=front, 180=back out in S43!)
        public int cal_mer_vis;          // 0=untouched, 1=show Page_Mercredi, -1=hide (after S45 tear!)
        public float[] torn_page_pos;    // TornPage_Mercredi_OnTable world pos
        public float[] torn_page_rot;    // TornPage_Mercredi_OnTable world euler
        public int torn_page_vis;        // 0=untouched, 1=show, -1=hide
        public float[] menu_se_pos;      // Menu_SE/MenuCard world pos (when held/flipped in S47/S51)
        public float[] menu_se_rot;      // Menu_SE/MenuCard world euler
        public int menu_se_vis;          // 0=untouched, 1=show stand+card, -1=hide (once folded in S51)
        public int menu_se_in_stand;     // 0=untouched, 1=reset card into Menu_SE stand
        public float menu_se_flip;       // local Y rotation in stand (0=POUR DEUX, 180=POUR UN)
        public int menu_se_folded_vis;   // 0=untouched, 1=show Menu_SE_FoldedUnderCup, -1=hide
        public int scarf_mode;           // 0=untouched, 1=folded on bar/in P3 hands, 2=draped over Paper_Lin's shoulders!
        public float[] scarf_pos;        // folded scarf world pos (mode=1)
        public float[] scarf_rot;        // folded scarf world euler (mode=1)
        public float scarf_pull_up;      // 0..1 gentle pull-up motion in sleep (S60, mode=2)

        // Paper_P3 full articulated animation (S17 bar + S34-S38 + S56-S60 dismount, W7 walk & scarf drape!)
        public float[] p3_pos;           // optional world root pos
        public float p3_yaw;             // used when p3_pos length >= 3
        public float p3_hip_y;           // >0 overrides P3 HipPivot local y (0.768 seated, 0.855 standing!)
        public float[] p3_legL;          // [thighPitch, shinPitch]
        public float[] p3_legR;          // [thighPitch, shinPitch]
        public float[] p3_body;          // [pitch, yaw, roll]
        public float[] p3_head;          // [pitch, yaw, roll]
        public float[] p3_armL;          // optional FK [ap, ay, ar, fp, fy]
        public float[] p3_armR;          // optional FK [ap, ay, ar, fp, fy]
        public float p3_ik_w_L;
        public float[] p3_ik_tgt_L;
        public float p3_ik_w_R;
        public float[] p3_ik_tgt_R;
        public string p3_eyes;
        public string p3_mouth;
        public string p3_brow;

        // Paper_P6 animation
        public float[] p6_body;          // [pitch, yaw, roll]
        public float[] p6_head;          // [pitch, yaw, roll]
        public float[] p6_armR;          // optional FK [ap, ay, ar, fp, fy]
        public float p6_ik_w_L;
        public float[] p6_ik_tgt_L;
        public string p6_eyes;
        public string p6_mouth;
        public string p6_brow;

        // Paper_Boy animation (Act 1 S03-S08 + Act 4 S53 toast!)
        public float boy_yaw;            // >0 overrides Paper_Boy root yaw (default 270; 340 in S53!)
        public float[] boy_body;         // [pitch, yaw, roll]
        public float[] boy_head;         // [pitch, yaw, roll]
        public float[] boy_armL;         // optional FK [ap, ay, ar, fp, fy]
        public float[] boy_armR;         // optional FK [ap, ay, ar, fp, fy]
        public float boy_ik_w_L;
        public float[] boy_ik_tgt_L;
        public float boy_ik_w_R;
        public float[] boy_ik_tgt_R;
        public string boy_eyes;
        public string boy_mouth;
        public string boy_brow;

        // Paper_P4 animation (Act 2 S21-S23 + Act 3 S29 laugh & toast!)
        public float[] p4_body;          // [pitch, yaw, roll]
        public float[] p4_head;          // [pitch, yaw, roll]
        public float[] p4_armL;          // optional FK [ap, ay, ar, fp, fy]
        public float[] p4_armR;          // optional FK [ap, ay, ar, fp, fy]
        public float p4_ik_w_L;
        public float[] p4_ik_tgt_L;
        public float p4_ik_w_R;
        public float[] p4_ik_tgt_R;
        public string p4_eyes;
        public string p4_mouth;
        public string p4_brow;
        public float[] p4_cup_pos;       // P4_Cup world pos
        public int p4_cup_vis;           // 0=untouched, 1=show, -1=hide

        // Chorus Ensemble Patrons (P1, P2, P5 — static in 24fps stage shots, distinct sway in S22 & S53!)
        public float[] p1_body;
        public float[] p1_head;
        public float[] p2_body;
        public float[] p2_head;
        public float[] p5_body;
        public float[] p5_head;
        public float[] p5_armL;
        public float[] p5_armR;

        // v5.3 Vintage French Retro CRT Café Television (on-twos frame-accurate procedural channel playback!)
        public string tv_clip;           // folder under work/v5/tv_frames/ (e.g. "ch1_waltz", "ch2_tikka", "ch4_nuit")
        public int tv_frame;             // 0-based frame index inside tv_clip
    }

    [Serializable]
    public class PaperV5Track
    {
        public int fps;
        public float t0;
        public float t1;
        public PaperV5Frame[] frames;
        public PaperV5Frame[] frames_b;
    }

    /// <summary>
    /// Unified 60-Shot v5 Paper Puppet & Story Prop Runtime Driver:
    /// - Drives Paper_Lin (exact 2-bone analytical IK, folded-prism limbs, hinged skirt flaps, swappable expression cutouts)
    /// - Drives Paper_Boy, Paper_P3 (seated & walking + beige scarf drape), Paper_P4, Paper_P6, P1/P2/P5
    /// - Drives all v5 story props: DimmerKnob + on-twos hall lights, stage spot modulation, Boy cup/chair,
    ///   dual-sided Bar & SE menus, Chalkboard/Dishes/Fork/Bell, V60 drippers/kettle/stream/cups,
    ///   on-twos coffee steam wisps, SE rotatable tear-off calendar, and folded/draped beige scarf!
    /// - 100% backward-compatible with Pass 20 pilot_s14_s19/paper_v5.json.
    /// </summary>
    [ExecuteAlways]
    public class CoffeePilotDriverV5 : MonoBehaviour
    {
        [NonSerialized] public PaperV5Track track;
        [NonSerialized] bool bound;

        [NonSerialized] public Transform paperLin, hipP, torsoP, headP, skirtP;
        [NonSerialized] public Transform skirtFrontFlap, skirtFrontLower, skirtBackFlap, skirtBackLower, skirtSideL, skirtSideLowerL, skirtSideR, skirtSideLowerR;
        [NonSerialized] public Transform legL, shinL, legR, shinR;
        [NonSerialized] public Transform armL, foreL, handL, armR, foreR, handR;
        [NonSerialized] public Transform trayTr, trayCupTr, extStreet, extBridge, extBoat;
        [NonSerialized] public Transform dimmerKnobTr;
        [NonSerialized] public Transform tikkaTr, kormaTr, gambasTr, gambasShrimpTr, forkTr, bellBtnTr;
        [NonSerialized] public Transform boyCupTr, boyChairTr, menuBarRoot, menuBarCard;
        [NonSerialized] public Transform v60_1Tr, v60_2Tr, kettleTr, streamTr, cup1Tr, cup1FillTr, seCupTr, steamRoot;
        [NonSerialized] public Transform calPegTr, calMerTr, tornPageTr, menuSeRoot, menuSeCard, menuSeFoldedTr;
        [NonSerialized] public Transform scarfFoldedTr, scarfDrapedTr, p4CupTr;

        [NonSerialized] public Transform p3Root, p3Hip, p3LegL, p3ShinL, p3LegR, p3ShinR, p3Body, p3Head, p3ArmL, p3ForeL, p3HandL, p3ArmR, p3ForeR, p3HandR;
        [NonSerialized] public Transform p6Root, p6Body, p6Head, p6ArmL, p6ForeL, p6HandL, p6ArmR, p6ForeR;
        [NonSerialized] public Transform boyRoot, boyBody, boyHead, boyArmL, boyForeL, boyHandL, boyArmR, boyForeR, boyHandR;
        [NonSerialized] public Transform p4Root, p4Body, p4Head, p4ArmL, p4ForeL, p4HandL, p4ArmR, p4ForeR, p4HandR;
        [NonSerialized] public Transform p1Body, p1Head, p2Body, p2Head, p5Body, p5Head, p5ArmL, p5ForeL, p5ArmR, p5ForeR;

        [NonSerialized] public float lastIkErrL, lastIkErrR, lastP3IkErrL, lastP6IkErrL, lastBoyIkErr, lastP4IkErr;
        [NonSerialized] public float lastElbowAngleL, lastElbowAngleR;

        Vector3 hipBaseLocal;
        Vector3 torsoBaseLocal;
        Vector3 skirtFrontBaseLocal, skirtBackBaseLocal, skirtSideLBaseLocal, skirtSideRBaseLocal;
        Vector3 bellBtnBaseLocal;
        Vector3 shrimpBaseLocal;
        Quaternion shrimpBaseLocalRot;
        Transform shrimpOrigParent, forkOrigParent;
        Vector3 menuBarCardLocalBase, menuSeCardLocalBase;
        Vector3 p3ArmLBaseRot, p3ForeLBaseRot, p3ArmRBaseRot, p3ForeRBaseRot, p6ArmLBaseRot, p6ForeLBaseRot;
        Vector3 boyArmLBaseRot, boyForeLBaseRot, boyArmRBaseRot, boyForeRBaseRot;
        Vector3 p4ArmLBaseRot, p4ForeLBaseRot, p4ArmRBaseRot, p4ForeRBaseRot;

        readonly List<(Light l, float baseIntensity)> hallLights = new List<(Light, float)>();
        readonly List<(Light l, float baseIntensity)> stageLights = new List<(Light, float)>();
        readonly List<(Light l, Transform flamePiv, float baseI, float seed)> puppetCandles = new List<(Light, Transform, float, float)>();
        Transform[] steamWisps;
        [NonSerialized] Material crtScreenMat;
        [NonSerialized] string lastTvKey;
        [NonSerialized] float boatBaseY = -999f;
        readonly Dictionary<string, Texture2D> tvTexCache = new Dictionary<string, Texture2D>();

        public void LoadJson(string jsonPath)
        {
            track = JsonUtility.FromJson<PaperV5Track>(System.IO.File.ReadAllText(jsonPath));
            bound = false;
            EnsureBound();
        }

        public void EnsureBound()
        {
            if (bound) return;
            var stage = GameObject.Find("MV_Stage")?.transform ?? transform;
            paperLin = stage.Find("Paper_Lin");
            if (paperLin != null)
            {
                hipP = paperLin.Find("HipPivot");
                if (hipP != null)
                {
                    hipBaseLocal = hipP.localPosition;
                    skirtP = hipP.Find("SkirtPivot");
                    if (skirtP != null)
                    {
                        skirtFrontFlap = skirtP.Find("SkirtFrontFlap");
                        skirtFrontLower = skirtFrontFlap?.Find("SkirtFrontLower");
                        skirtBackFlap = skirtP.Find("SkirtBackFlap");
                        skirtBackLower = skirtBackFlap?.Find("SkirtBackLower");
                        skirtSideL = skirtP.Find("SkirtSideL");
                        skirtSideLowerL = skirtSideL?.Find("SkirtSideLowerL");
                        skirtSideR = skirtP.Find("SkirtSideR");
                        skirtSideLowerR = skirtSideR?.Find("SkirtSideLowerR");
                        if (skirtFrontFlap != null) skirtFrontBaseLocal = skirtFrontFlap.localPosition;
                        if (skirtBackFlap != null) skirtBackBaseLocal = skirtBackFlap.localPosition;
                        if (skirtSideL != null) skirtSideLBaseLocal = skirtSideL.localPosition;
                        if (skirtSideR != null) skirtSideRBaseLocal = skirtSideR.localPosition;
                    }
                    legL = hipP.Find("LegL"); shinL = legL?.Find("ShinL");
                    legR = hipP.Find("LegR"); shinR = legR?.Find("ShinR");
                    torsoP = hipP.Find("TorsoPivot");
                    if (torsoP != null)
                    {
                        torsoBaseLocal = torsoP.localPosition;
                        headP = torsoP.Find("HeadPivot");
                        armL = torsoP.Find("ArmL"); foreL = armL?.Find("ForeL"); handL = foreL?.Find("HandL");
                        armR = torsoP.Find("ArmR"); foreR = armR?.Find("ForeR"); handR = foreR?.Find("HandR");
                    }
                }
            }

            var barProps = stage.Find("EastBar/BarProps");
            trayTr = barProps?.Find("ServingTray");
            trayCupTr = trayTr?.Find("Cup2_Saucer");
            cup1Tr = barProps?.Find("Cup1_Saucer");
            cup1FillTr = cup1Tr?.Find("Cup1_CoffeeFill");
            if (cup1FillTr == null && cup1Tr != null)
            {
                foreach (Transform ch in cup1Tr)
                    if (ch.name.IndexOf("Fill", StringComparison.OrdinalIgnoreCase) >= 0 || ch.name.IndexOf("Coffee", StringComparison.OrdinalIgnoreCase) >= 0)
                    { cup1FillTr = ch; break; }
            }
            kettleTr = barProps?.Find("ElectricKettle") ?? GameObject.Find("ElectricKettle")?.transform;
            if (kettleTr == null && barProps != null)
            {
                foreach (Transform ch in barProps)
                    if (ch.name.IndexOf("Kettle", StringComparison.OrdinalIgnoreCase) >= 0) { kettleTr = ch; break; }
            }

            var extRoot = stage.Find("V5_WestWindowAndExteriors");
            extStreet = extRoot?.Find("Exterior_ParisStreet");
            extBridge = extRoot?.Find("Exterior_BridgeSeine");
            extBoat = extBridge?.Find("Exterior_TrackBoat");
            if (extBoat != null && boatBaseY < -900f) boatBaseY = extBoat.position.y;

            // Bind Retro CRT Café TV screen material instance (zero asset mutation!)
            var crtMr = stage.Find("V5_RetroCafeTV/CRT_Cabinet/CRT_ScreenQuad")?.GetComponent<MeshRenderer>();
            if (crtMr != null)
            {
                crtScreenMat = new Material(crtMr.sharedMaterial);
                crtMr.sharedMaterial = crtScreenMat;
                lastTvKey = null;
            }

            boyChairTr = GameObject.Find("Unstacked_1_N483")?.transform;

            var props = stage.Find("V5_StoryProps");
            if (props != null)
            {
                dimmerKnobTr = props.Find("DimmerUnit/DimmerKnob");
                tikkaTr = props.Find("Dish_PouletTikka");
                kormaTr = props.Find("Dish_AgneauKorma");
                gambasTr = props.Find("Dish_GambasRaisins");
                if (gambasTr != null)
                {
                    int sCount = 0;
                    for (int i = 0; i < gambasTr.childCount; i++)
                    {
                        var ch = gambasTr.GetChild(i);
                        if (ch.name == "shrimp")
                        {
                            sCount++;
                            if (sCount == 3)
                            {
                                gambasShrimpTr = ch;
                                shrimpOrigParent = gambasTr;
                                shrimpBaseLocal = ch.localPosition;
                                shrimpBaseLocalRot = ch.localRotation;
                            }
                        }
                    }
                }
                forkTr = props.Find("StaffFork");
                if (forkTr != null) forkOrigParent = forkTr.parent;
                var bellTr = props.Find("ServiceBell");
                bellBtnTr = bellTr?.Find("bell_btn");
                if (bellBtnTr != null) bellBtnBaseLocal = bellBtnTr.localPosition;

                boyCupTr = props.Find("Boy_Cup_Saucer");
                menuBarRoot = props.Find("Menu_Bar");
                menuBarCard = menuBarRoot?.Find("MenuCard");
                if (menuBarCard != null) menuBarCardLocalBase = menuBarCard.localPosition;

                v60_1Tr = props.Find("V60_DripSet/V60_Dripper_1");
                v60_2Tr = props.Find("V60_DripSet/V60_Dripper_2");
                seCupTr = props.Find("SE_Cup2_Saucer");

                calPegTr = props.Find("SE_WallCalendar/CalendarPegPivot");
                calMerTr = calPegTr?.Find("Page_Mercredi");
                tornPageTr = props.Find("TornPage_Mercredi_OnTable");
                menuSeRoot = props.Find("Menu_SE");
                menuSeCard = menuSeRoot?.Find("MenuCard");
                if (menuSeCard != null) menuSeCardLocalBase = menuSeCard.localPosition;
                menuSeFoldedTr = props.Find("Menu_SE_FoldedUnderCup");
                scarfFoldedTr = props.Find("P3_BeigeScarf_Folded");

                EnsureRuntimeProps(props);
            }

            var cust = stage.Find("PaperCustomers");
            if (cust != null)
            {
                p3Root = cust.Find("Paper_P3");
                if (p3Root != null)
                {
                    p3Hip = p3Root.Find("HipPivot");
                    p3LegL = p3Hip?.Find("LegL"); p3ShinL = p3LegL?.Find("ShinL");
                    p3LegR = p3Hip?.Find("LegR"); p3ShinR = p3LegR?.Find("ShinR");
                    p3Body = p3Hip?.Find("Body");
                    p3Head = p3Body?.Find("Head");
                    p3ArmL = p3Body?.Find("ArmL"); p3ForeL = p3ArmL?.Find("ForeL"); p3HandL = p3ForeL?.Find("hand");
                    p3ArmR = p3Body?.Find("ArmR"); p3ForeR = p3ArmR?.Find("ForeR"); p3HandR = p3ForeR?.Find("hand");
                    if (p3ArmL != null) p3ArmLBaseRot = p3ArmL.localEulerAngles;
                    if (p3ForeL != null) p3ForeLBaseRot = p3ForeL.localEulerAngles;
                    if (p3ArmR != null) p3ArmRBaseRot = p3ArmR.localEulerAngles;
                    if (p3ForeR != null) p3ForeRBaseRot = p3ForeR.localEulerAngles;
                }
                p6Root = cust.Find("Paper_P6");
                if (p6Root != null)
                {
                    p6Body = p6Root.Find("Body");
                    p6Head = p6Body?.Find("Head");
                    p6ArmL = p6Body?.Find("ArmL"); p6ForeL = p6ArmL?.Find("ForeL"); p6HandL = p6ForeL?.Find("hand");
                    p6ArmR = p6Body?.Find("ArmR"); p6ForeR = p6ArmR?.Find("ForeR");
                    if (p6ArmL != null) p6ArmLBaseRot = p6ArmL.localEulerAngles;
                    if (p6ForeL != null) p6ForeLBaseRot = p6ForeL.localEulerAngles;
                }
                boyRoot = cust.Find("Paper_Boy");
                if (boyRoot != null)
                {
                    boyBody = boyRoot.Find("Body");
                    boyHead = boyBody?.Find("Head");
                    boyArmL = boyBody?.Find("ArmL"); boyForeL = boyArmL?.Find("ForeL"); boyHandL = boyForeL?.Find("hand");
                    boyArmR = boyBody?.Find("ArmR"); boyForeR = boyArmR?.Find("ForeR"); boyHandR = boyForeR?.Find("hand");
                    if (boyArmL != null) boyArmLBaseRot = boyArmL.localEulerAngles;
                    if (boyForeL != null) boyForeLBaseRot = boyForeL.localEulerAngles;
                    if (boyArmR != null) boyArmRBaseRot = boyArmR.localEulerAngles;
                    if (boyForeR != null) boyForeRBaseRot = boyForeR.localEulerAngles;
                }
                p4Root = cust.Find("Paper_P4");
                if (p4Root != null)
                {
                    p4Body = p4Root.Find("Body");
                    p4Head = p4Body?.Find("Head");
                    p4ArmL = p4Body?.Find("ArmL"); p4ForeL = p4ArmL?.Find("ForeL"); p4HandL = p4ForeL?.Find("hand");
                    p4ArmR = p4Body?.Find("ArmR"); p4ForeR = p4ArmR?.Find("ForeR"); p4HandR = p4ForeR?.Find("hand");
                    if (p4ArmL != null) p4ArmLBaseRot = p4ArmL.localEulerAngles;
                    if (p4ForeL != null) p4ForeLBaseRot = p4ForeL.localEulerAngles;
                    if (p4ArmR != null) p4ArmRBaseRot = p4ArmR.localEulerAngles;
                    if (p4ForeR != null) p4ForeRBaseRot = p4ForeR.localEulerAngles;
                }
                p1Body = cust.Find("Paper_P1/Body"); p1Head = p1Body?.Find("Head");
                p2Body = cust.Find("Paper_P2/Body"); p2Head = p2Body?.Find("Head");
                p5Body = cust.Find("Paper_P5/Body"); p5Head = p5Body?.Find("Head");
                p5ArmL = p5Body?.Find("ArmL"); p5ForeL = p5ArmL?.Find("ForeL");
                p5ArmR = p5Body?.Find("ArmR"); p5ForeR = p5ArmR?.Find("ForeR");
            }

            // Cache interior hall lights, puppet-table flickering candles & FrenchStage_North spotlights once!
            hallLights.Clear();
            stageLights.Clear();
            puppetCandles.Clear();
            var stageNorth = stage.Find("FrenchStage_North");
            var cafeBeams = stage.Find("V5_CafeDynamicBeams");
            var candleGroup = stage.Find("V5_FrenchCeilingAndDecor/PuppetTableCandles");
            if (candleGroup != null)
            {
                for (int ci = 0; ci < candleGroup.childCount; ci++)
                {
                    var ch = candleGroup.GetChild(ci);
                    var cl = ch.Find("CandleLight")?.GetComponent<Light>();
                    var fp = ch.Find("FlamePivot");
                    if (cl != null) puppetCandles.Add((cl, fp, cl.intensity, 1.3f + ci * 2.17f));
                }
            }
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l == null || !l.gameObject.activeInHierarchy) continue;
                if (stageNorth != null && l.transform.IsChildOf(stageNorth))
                {
                    if (l.name.Contains("StageSpot_HeroKey") || l.name.Contains("StageSpot_HeroRim") || l.name.Contains("StageSpot_WarmFill")
                        || l.name.Contains("StageSpot_LeftWarm") || l.name.Contains("StageSpot_RightWarm") || l.name.Contains("StageFoot_Bounce"))
                        stageLights.Add((l, l.intensity));
                }
                else if (cafeBeams != null && l.transform.IsChildOf(cafeBeams))
                {
                    continue; // driven dynamically by music sweep choreography!
                }
                else if (candleGroup != null && l.transform.IsChildOf(candleGroup))
                {
                    continue; // puppet-table romantic candles stay warmly flickering even when hall dims!
                }
                else if (extRoot != null && l.transform.IsChildOf(extRoot))
                {
                    continue; // never dim exterior streetlamps/Seine dusk!
                }
                else if (l.intensity > 0.01f)
                {
                    hallLights.Add((l, l.intensity));
                }
            }

            bound = true;
        }

        void EnsureRuntimeProps(Transform props)
        {
            // 1) Pour-over coffee stream (S35-S36)
            streamTr = props.Find("__V5_CoffeeStream");
            if (streamTr == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                go.name = "__V5_CoffeeStream";
                Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(props, false);
                var mr = go.GetComponent<MeshRenderer>();
                var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                m.SetColor("_BaseColor", new Color(0.18f, 0.09f, 0.04f));
                m.SetFloat("_Smoothness", 0.72f);
                mr.sharedMaterial = m;
                go.SetActive(false);
                streamTr = go.transform;
            }

            // 2) P4 ceramic teacup (S29 toast!)
            p4CupTr = props.Find("__V5_P4_Cup");
            if (p4CupTr == null)
            {
                var root = new GameObject("__V5_P4_Cup").transform;
                root.SetParent(props, false);
                var cerMat = seCupTr != null ? seCupTr.GetComponentInChildren<MeshRenderer>()?.sharedMaterial : null;
                var cup = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                cup.name = "cup";
                Destroy(cup.GetComponent<Collider>());
                cup.transform.SetParent(root, false);
                cup.transform.localPosition = new Vector3(0f, 0.040f, 0f);
                cup.transform.localScale = new Vector3(0.082f, 0.040f, 0.082f);
                if (cerMat != null) cup.GetComponent<MeshRenderer>().sharedMaterial = cerMat;
                var cof = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                cof.name = "coffee";
                Destroy(cof.GetComponent<Collider>());
                cof.transform.SetParent(root, false);
                cof.transform.localPosition = new Vector3(0f, 0.078f, 0f);
                cof.transform.localScale = new Vector3(0.070f, 0.004f, 0.070f);
                var cm = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                cm.SetColor("_BaseColor", new Color(0.16f, 0.09f, 0.05f));
                cof.GetComponent<MeshRenderer>().sharedMaterial = cm;
                root.gameObject.SetActive(false);
                p4CupTr = root;
            }

            // 3) Soft organic translucent coffee steam wisps (v5.3: smooth feathered PNG quads, ZERO Minecraft cube blocks!)
            steamRoot = props.Find("__V5_CoffeeSteam");
            if (steamRoot != null) Destroy(steamRoot.gameObject);
            steamRoot = new GameObject("__V5_CoffeeSteam").transform;
            steamRoot.SetParent(props, false);
            var sm = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            sm.SetColor("_BaseColor", new Color(0.98f, 0.95f, 0.89f, 0.56f));
            sm.SetFloat("_Surface", 1f); // Transparent
            sm.SetFloat("_Cull", 0f);    // Double-sided
            sm.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            sm.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            sm.SetInt("_ZWrite", 0);
            sm.renderQueue = 3050;
            string steamPng = System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath, "..", "..", "unity/Assets/CoffeeMV/Textures/V5/coffee_steam_soft_v5.png"));
            if (System.IO.File.Exists(steamPng))
            {
                var stex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (ImageConversion.LoadImage(stex, System.IO.File.ReadAllBytes(steamPng)))
                {
                    stex.wrapMode = TextureWrapMode.Clamp;
                    sm.SetTexture("_BaseMap", stex);
                }
            }
            steamWisps = new Transform[3];
            for (int w = 0; w < 3; w++)
            {
                var wisp = new GameObject($"wisp_{w}").transform;
                wisp.SetParent(steamRoot, false);
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(q.GetComponent<Collider>());
                q.transform.SetParent(wisp, false);
                q.transform.localPosition = new Vector3(0f, 0.095f, 0f);
                q.transform.localScale = new Vector3(0.092f, 0.21f, 1f);
                q.transform.localEulerAngles = new Vector3(0f, w * 58f, 0f);
                var qmr = q.GetComponent<MeshRenderer>();
                qmr.sharedMaterial = sm;
                qmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                steamWisps[w] = wisp;
            }
            steamRoot.gameObject.SetActive(false);

            // 4) Sculpted cozy cream-oatmeal & burgundy-terracotta woven wool shawl draped cleanly over reclined sleeping Paper_Lin's shoulders & front chest (S58 & S60!)
            scarfDrapedTr = torsoP != null ? torsoP.Find("__V5_BeigeScarf_Draped") : null;
            if (scarfDrapedTr != null) Destroy(scarfDrapedTr.gameObject);
            if (torsoP != null)
            {
                scarfDrapedTr = new GameObject("__V5_BeigeScarf_Draped").transform;
                scarfDrapedTr.SetParent(torsoP, false);
                scarfDrapedTr.localPosition = new Vector3(0f, 0.24f, 0.00f);
                var sMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                sMat.SetColor("_BaseColor", new Color(0.94f, 0.87f, 0.74f));
                sMat.SetFloat("_Smoothness", 0.06f);
                var sTrim = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                sTrim.SetColor("_BaseColor", new Color(0.62f, 0.22f, 0.18f)); // warm Parisian wine-terracotta woven border stripe!
                sTrim.SetFloat("_Smoothness", 0.08f);
                void AddPanel(string nm, Vector3 lp, Vector3 sc, Vector3 rot, Material mat = null)
                {
                    var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    g.name = nm;
                    Destroy(g.GetComponent<Collider>());
                    g.transform.SetParent(scarfDrapedTr, false);
                    g.transform.localPosition = lp;
                    g.transform.localScale = sc;
                    g.transform.localEulerAngles = rot;
                    g.GetComponent<MeshRenderer>().sharedMaterial = mat != null ? mat : sMat;
                }
                // Cohesive cross-wrapped cream-oatmeal & burgundy-terracotta wool shawl (unified folded wrap, ZERO split cabinet-door gap!)
                AddPanel("shoulder_top", new Vector3(0f, 0.206f, 0.002f), new Vector3(0.40f, 0.038f, 0.168f), new Vector3(-4f, 0f, 0f));
                AddPanel("collar_wrap", new Vector3(0f, 0.194f, -0.070f), new Vector3(0.36f, 0.078f, 0.042f), new Vector3(14f, 0f, 0f));
                AddPanel("collar_stripe", new Vector3(0f, 0.165f, -0.084f), new Vector3(0.364f, 0.020f, 0.022f), new Vector3(14f, 0f, 0f), sTrim);
                AddPanel("front_wrap_main", new Vector3(0f, 0.045f, -0.072f), new Vector3(0.34f, 0.28f, 0.026f), new Vector3(-4f, 0f, 0f));
                AddPanel("front_wrap_diag", new Vector3(0.012f, 0.068f, -0.084f), new Vector3(0.33f, 0.17f, 0.022f), new Vector3(-5f, -4f, -14f));
                AddPanel("front_diag_stripe", new Vector3(0.012f, -0.004f, -0.095f), new Vector3(0.335f, 0.022f, 0.014f), new Vector3(-5f, -4f, -14f), sTrim);
                AddPanel("front_hem_stripe", new Vector3(0f, -0.074f, -0.082f), new Vector3(0.345f, 0.026f, 0.018f), new Vector3(-4f, 0f, 0f), sTrim);
                AddPanel("drape_L", new Vector3(-0.192f, 0.055f, -0.004f), new Vector3(0.032f, 0.29f, 0.155f), new Vector3(0f, 0f, 5f));
                AddPanel("drape_R", new Vector3(+0.192f, 0.055f, -0.004f), new Vector3(0.032f, 0.29f, 0.155f), new Vector3(0f, 0f, -5f));
                AddPanel("back_main", new Vector3(0f, 0.055f, 0.074f), new Vector3(0.38f, 0.30f, 0.024f), new Vector3(4f, 0f, 0f));
                for (int fi = -3; fi <= 3; fi++)
                    AddPanel($"front_fringe_{fi}", new Vector3(fi * 0.046f, -0.114f, -0.076f), new Vector3(0.016f, 0.042f, 0.012f), new Vector3(-6f, 0f, 0f), (fi % 2 == 0) ? sMat : sTrim);
                scarfDrapedTr.gameObject.SetActive(false);
            }

            // 5) Unify P3_BeigeScarf_Folded color with __V5_BeigeScarf_Draped warm cream-oatmeal!
            if (scarfFoldedTr != null)
            {
                var creamFoldMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                creamFoldMat.SetColor("_BaseColor", new Color(0.95f, 0.90f, 0.78f));
                creamFoldMat.SetFloat("_Smoothness", 0.08f);
                foreach (var r in scarfFoldedTr.GetComponentsInChildren<MeshRenderer>(true))
                    r.sharedMaterial = creamFoldMat;
            }

            // 6) Rotate Menu_Boy card 180deg so red MENU POUR DEUX faces Paper_Boy & Act 1 cameras!
            var menuBoyCard = props.Find("Menu_Boy/MenuCard");
            if (menuBoyCard != null)
                menuBoyCard.localEulerAngles = new Vector3(0f, 180f, 0f);

            // 7) Sleek dark slate V60 Drip Tray on East Bar (S34-S37!)
            if (props.Find("__V5_BarDripTray") == null)
            {
                var dt = GameObject.CreatePrimitive(PrimitiveType.Cube);
                dt.name = "__V5_BarDripTray";
                Destroy(dt.GetComponent<Collider>());
                dt.transform.SetParent(props, false);
                dt.transform.position = new Vector3(7.04f, -6.8168f + 0.884f, -1.47f);
                dt.transform.localScale = new Vector3(0.16f, 0.008f, 0.24f);
                var dm = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                dm.SetColor("_BaseColor", new Color(0.14f, 0.13f, 0.12f));
                dm.SetFloat("_Smoothness", 0.22f);
                dt.GetComponent<MeshRenderer>().sharedMaterial = dm;
            }

            // 8) Runtime-only French Wall Chalkboard replacement (loads PNG directly from disk & sets ShaderGraph Texture2D_2A1A8040!)
            string frPngPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath, "..", "..", "unity/Assets/CoffeeMV/Textures/V5/T_PropDecals_French_v5.png"));
            if (System.IO.File.Exists(frPngPath))
            {
                var frenchTex = new Texture2D(2, 2, TextureFormat.RGBA32, true);
                if (ImageConversion.LoadImage(frenchTex, System.IO.File.ReadAllBytes(frPngPath)))
                {
                    frenchTex.name = "T_PropDecals_French_v5_Runtime";
                    var matCache = new Dictionary<Material, Material>();
                    foreach (var rend in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                    {
                        if (rend == null) continue;
                        var mats = rend.sharedMaterials;
                        bool changed = false;
                        for (int mi = 0; mi < mats.Length; mi++)
                        {
                            var m = mats[mi];
                            if (m == null) continue;
                            bool isWallProp = m.name.Equals("M_WallProps", StringComparison.OrdinalIgnoreCase)
                                || m.name.Equals("M_WallProps (Instance)", StringComparison.OrdinalIgnoreCase);
                            if (isWallProp)
                            {
                                if (!matCache.TryGetValue(m, out var inst))
                                {
                                    inst = new Material(m);
                                    if (inst.HasProperty("Texture2D_2A1A8040")) inst.SetTexture("Texture2D_2A1A8040", frenchTex);
                                    if (inst.HasProperty("_BaseMap")) inst.SetTexture("_BaseMap", frenchTex);
                                    if (inst.HasProperty("_MainTex")) inst.SetTexture("_MainTex", frenchTex);
                                    matCache[m] = inst;
                                }
                                mats[mi] = inst;
                                changed = true;
                            }
                        }
                        if (changed) rend.sharedMaterials = mats;
                    }
                }
            }
        }

        public void ApplyHallLightMultiplier(float mult)
        {
            EnsureBound();
            foreach (var (l, baseI) in hallLights)
                if (l != null) l.intensity = baseI * mult;
        }

        public void ApplyCandleFlicker(float tEval)
        {
            EnsureBound();
            Color warmLow = new Color(1.00f, 0.68f, 0.32f);
            Color warmHi  = new Color(1.00f, 0.86f, 0.56f);
            foreach (var (l, flamePiv, baseI, seed) in puppetCandles)
            {
                if (l == null) continue;
                // Organic multi-harmonic French candle flicker (authentic warm dance, zero harsh strobe!)
                float wave = 0.20f * Mathf.Sin(tEval * 5.7f + seed)
                           + 0.11f * Mathf.Sin(tEval * 12.9f + seed * 1.9f)
                           + 0.06f * Mathf.Cos(tEval * 21.3f + seed * 0.7f);
                float mult = Mathf.Clamp(1.0f + wave, 0.68f, 1.32f);
                l.intensity = baseI * mult;
                float uCol = Mathf.Clamp01((mult - 0.68f) / 0.64f);
                l.color = Color.Lerp(warmLow, warmHi, uCol);
                if (flamePiv != null)
                {
                    float sway = 10.5f * Mathf.Sin(tEval * 7.3f + seed * 1.4f) + 4.5f * Mathf.Cos(tEval * 15.1f + seed);
                    flamePiv.localEulerAngles = new Vector3(sway * 0.45f, 0f, sway);
                    flamePiv.localScale = new Vector3(0.92f + 0.14f * uCol, 0.78f + 0.48f * uCol, 0.92f + 0.14f * uCol);
                }
            }
        }

        public static void SetExpression(Transform headTr, string eyes, string mouth, string brow)
        {
            if (headTr == null) return;
            var expr = headTr.Find("Expr");
            if (expr == null) return;
            for (int i = 0; i < expr.childCount; i++)
            {
                var c = expr.GetChild(i);
                string n = c.name;
                if (n.StartsWith("Eyes_") && !string.IsNullOrEmpty(eyes)) c.gameObject.SetActive(n == eyes);
                else if (n.StartsWith("Mouth_") && !string.IsNullOrEmpty(mouth)) c.gameObject.SetActive(n == mouth);
                else if (n.StartsWith("Brow_") && !string.IsNullOrEmpty(brow)) c.gameObject.SetActive(n == brow);
            }
        }

        static void ApplyVis(Transform tr, int vis)
        {
            if (tr == null || vis == 0) return;
            tr.gameObject.SetActive(vis > 0);
        }

        static float SolvePaperArm(Transform arm, Transform fore, Transform hand, Vector3 targetW, Vector3 poleW, out float elbowFlexDeg)
        {
            elbowFlexDeg = 0f;
            if (arm == null || fore == null || hand == null) return 0f;
            Vector3 S = arm.position;
            float L1 = Vector3.Distance(S, fore.position);
            float L2 = Vector3.Distance(fore.position, hand.position);
            if (L1 < 1e-4f || L2 < 1e-4f) return 0f;

            Vector3 toT = targetW - S;
            float dist = toT.magnitude;
            float d = Mathf.Clamp(dist, Mathf.Abs(L1 - L2) + 0.015f, (L1 + L2) * 0.996f);
            Vector3 dir = dist > 1e-5f ? (toT / dist) : Vector3.down;

            Vector3 perp = poleW - Vector3.Dot(poleW, dir) * dir;
            if (perp.sqrMagnitude < 1e-6f) perp = Vector3.Cross(dir, Vector3.up);
            if (perp.sqrMagnitude < 1e-6f) perp = Vector3.right;
            perp.Normalize();

            float cosA = Mathf.Clamp((L1 * L1 + d * d - L2 * L2) / (2f * L1 * d), -1f, 1f);
            float sinA = Mathf.Sqrt(Mathf.Max(0f, 1f - cosA * cosA));
            Vector3 E = S + dir * (L1 * cosA) + perp * (L1 * sinA);

            Vector3 uDir = (E - S).normalized;
            Vector3 uFwd = Vector3.Cross(perp, uDir);
            if (uFwd.sqrMagnitude < 1e-6f) uFwd = Vector3.forward;
            arm.rotation = Quaternion.LookRotation(uFwd.normalized, -uDir);

            Vector3 fDir = (S + dir * d - fore.position).normalized;
            Vector3 fFwd = Vector3.Cross(perp, fDir);
            if (fFwd.sqrMagnitude < 1e-6f) fFwd = uFwd;
            fore.rotation = Quaternion.LookRotation(fFwd.normalized, -fDir);

            elbowFlexDeg = Vector3.Angle(uDir, fDir);
            return Vector3.Distance(hand.position, targetW);
        }

        public void ApplyFrameIndex(int idx, bool useAltB = false)
        {
            if (track == null || track.frames == null || track.frames.Length == 0) return;
            EnsureBound();
            idx = Mathf.Clamp(idx, 0, track.frames.Length - 1);
            PaperV5Frame f = track.frames[idx];
            if (useAltB && track.frames_b != null && idx < track.frames_b.Length && track.frames_b[idx] != null && track.frames_b[idx].pl_pos != null && track.frames_b[idx].pl_pos.Length >= 3)
                f = track.frames_b[idx];
            ApplyFrame(f);
        }

        public void ApplyFrame(PaperV5Frame f)
        {
            EnsureBound();
            if (f == null) return;

            // ---- 1. Paper_Lin ----
            if (paperLin != null && f.pl_pos != null && f.pl_pos.Length >= 3)
            {
                paperLin.position = new Vector3(f.pl_pos[0], f.pl_pos[1], f.pl_pos[2]);
                paperLin.eulerAngles = new Vector3(0f, f.pl_yaw, 0f);
            }
            if (hipP != null)
            {
                hipP.localPosition = hipBaseLocal + new Vector3(0f, f.pl_hip_bob, 0f);
                hipP.localEulerAngles = new Vector3(0f, 0f, f.pl_hip_roll);
            }
            if (torsoP != null)
            {
                torsoP.localPosition = torsoBaseLocal + new Vector3(0f, f.pl_torso_lift, 0f);
                if (f.pl_torso != null && f.pl_torso.Length >= 3)
                    torsoP.localEulerAngles = new Vector3(f.pl_torso[0], f.pl_torso[1], f.pl_torso[2]);
            }
            if (headP != null && f.pl_head != null && f.pl_head.Length >= 3)
                headP.localEulerAngles = new Vector3(f.pl_head[0], f.pl_head[1], f.pl_head[2]);
            SetExpression(headP, f.pl_eyes, f.pl_mouth, f.pl_brow);

            if (skirtP != null)
            {
                skirtP.localEulerAngles = new Vector3(0f, 0f, f.pl_skirt_roll);
                float sit = f.pl_skirt_sit_deg;
                float uSit = Mathf.Clamp01(sit / 80f);
                float fwdLeg = 0f, backLeg = 0f, shinDeg = 0f;
                if (f.pl_legL != null && f.pl_legL.Length >= 1) { fwdLeg = Mathf.Max(fwdLeg, f.pl_legL[0]); backLeg = Mathf.Min(backLeg, f.pl_legL[0]); }
                if (f.pl_legR != null && f.pl_legR.Length >= 1) { fwdLeg = Mathf.Max(fwdLeg, f.pl_legR[0]); backLeg = Mathf.Min(backLeg, f.pl_legR[0]); }
                if (f.pl_legL != null && f.pl_legL.Length >= 2) shinDeg = Mathf.Min(shinDeg, f.pl_legL[1]);
                if (f.pl_legR != null && f.pl_legR.Length >= 2) shinDeg = Mathf.Min(shinDeg, f.pl_legR[1]);

                // Single Continuous 2-Segment Origami Skirt (0.365m hip-to-knee + 0.095m knee drape -> ZERO mesh swap, ZERO thigh poke-through, ZERO sofa/table clip!)
                float frontUpperDeg = (uSit < 0.01f) ? (fwdLeg * 0.90f + 4f) : Mathf.Lerp(4f, Mathf.Max(fwdLeg + 5f, sit * 1.14f), uSit);
                float kneeDrapeDeg  = (uSit < 0.01f) ? 2f : Mathf.Lerp(2f, shinDeg + 6f, uSit);

                if (skirtFrontFlap != null)
                {
                    skirtFrontFlap.localPosition = skirtFrontBaseLocal + new Vector3(0f, 0.022f * uSit, 0f);
                    skirtFrontFlap.localEulerAngles = new Vector3(frontUpperDeg, 0f, 0f);
                    skirtFrontFlap.localScale = Vector3.one;
                }
                if (skirtFrontLower != null)
                {
                    skirtFrontLower.localEulerAngles = new Vector3(kneeDrapeDeg, 0f, 0f);
                    skirtFrontLower.localScale = Vector3.one;
                }

                // Back flap: short 9cm upper yoke stays >=+0.56m above sofa cushion; lower tail folds smoothly forward BEFORE hip crosses cushion lip!
                float uBack = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(uSit / 0.18f));
                if (skirtBackFlap != null)
                {
                    float walkBackDeg = (uSit < 0.01f) ? (backLeg * 0.85f - 3f) : Mathf.Lerp(-3f, 0f, uSit);
                    skirtBackFlap.localPosition = skirtBackBaseLocal + new Vector3(0f, 0.016f * uSit, -0.010f * uSit);
                    skirtBackFlap.localEulerAngles = new Vector3(walkBackDeg, 0f, 0f);
                    skirtBackFlap.localScale = Vector3.one;
                }
                if (skirtBackLower != null)
                {
                    skirtBackLower.localEulerAngles = new Vector3(Mathf.Lerp(0f, 88f, uBack), 0f, 0f);
                    skirtBackLower.localScale = new Vector3(1f, Mathf.Lerp(1f, 0.24f, uBack), 1f);
                }

                // Side pleats: rotate continuously forward along outer thighs + lower half drapes cleanly down over knees!
                float sideUpperDeg = (uSit < 0.01f) ? (fwdLeg * 0.45f) : Mathf.Lerp(0f, Mathf.Max(fwdLeg + 3f, sit * 1.11f), uSit);
                if (skirtSideL != null)
                {
                    skirtSideL.localPosition = skirtSideLBaseLocal + new Vector3(-0.006f * uSit, 0.022f * uSit, -0.012f * uSit);
                    skirtSideL.localEulerAngles = new Vector3(sideUpperDeg, 0f, Mathf.Lerp(0f, -8f, uSit));
                    skirtSideL.localScale = Vector3.one;
                }
                if (skirtSideLowerL != null)
                    skirtSideLowerL.localEulerAngles = new Vector3(kneeDrapeDeg, 0f, 0f);

                if (skirtSideR != null)
                {
                    skirtSideR.localPosition = skirtSideRBaseLocal + new Vector3(+0.006f * uSit, 0.022f * uSit, -0.012f * uSit);
                    skirtSideR.localEulerAngles = new Vector3(sideUpperDeg, 0f, Mathf.Lerp(0f, +8f, uSit));
                    skirtSideR.localScale = Vector3.one;
                }
                if (skirtSideLowerR != null)
                    skirtSideLowerR.localEulerAngles = new Vector3(kneeDrapeDeg, 0f, 0f);
            }

            if (legL != null && f.pl_legL != null && f.pl_legL.Length >= 2)
            {
                legL.localEulerAngles = new Vector3(f.pl_legL[0], 0f, 0f);
                if (shinL != null) shinL.localEulerAngles = new Vector3(f.pl_legL[1], 0f, 0f);
            }
            if (legR != null && f.pl_legR != null && f.pl_legR.Length >= 2)
            {
                legR.localEulerAngles = new Vector3(f.pl_legR[0], 0f, 0f);
                if (shinR != null) shinR.localEulerAngles = new Vector3(f.pl_legR[1], 0f, 0f);
            }
            if (armL != null && f.pl_armL != null && f.pl_armL.Length >= 5)
            {
                armL.localEulerAngles = new Vector3(f.pl_armL[0], f.pl_armL[1], f.pl_armL[2]);
                if (foreL != null) foreL.localEulerAngles = new Vector3(f.pl_armL[3], f.pl_armL[4], 0f);
            }
            if (armR != null && f.pl_armR != null && f.pl_armR.Length >= 5)
            {
                armR.localEulerAngles = new Vector3(f.pl_armR[0], f.pl_armR[1], f.pl_armR[2]);
                if (foreR != null) foreR.localEulerAngles = new Vector3(f.pl_armR[3], f.pl_armR[4], 0f);
            }

            lastIkErrL = 0f; lastIkErrR = 0f;
            lastElbowAngleL = 0f; lastElbowAngleR = 0f;
            if (paperLin != null)
            {
                Vector3 localPoleL = (f.ik_pole_L != null && f.ik_pole_L.Length >= 3)
                    ? new Vector3(f.ik_pole_L[0], f.ik_pole_L[1], f.ik_pole_L[2])
                    : new Vector3(-0.22f, -0.78f, 0.58f);
                Vector3 localPoleR = (f.ik_pole_R != null && f.ik_pole_R.Length >= 3)
                    ? new Vector3(f.ik_pole_R[0], f.ik_pole_R[1], f.ik_pole_R[2])
                    : new Vector3(+0.22f, -0.78f, 0.58f);
                Vector3 poleL = paperLin.TransformDirection(localPoleL).normalized;
                Vector3 poleR = paperLin.TransformDirection(localPoleR).normalized;
                if (f.ik_w_L > 0.5f && f.ik_tgt_L != null && f.ik_tgt_L.Length >= 3)
                    lastIkErrL = SolvePaperArm(armL, foreL, handL, new Vector3(f.ik_tgt_L[0], f.ik_tgt_L[1], f.ik_tgt_L[2]), poleL, out lastElbowAngleL);
                if (f.ik_w_R > 0.5f && f.ik_tgt_R != null && f.ik_tgt_R.Length >= 3)
                    lastIkErrR = SolvePaperArm(armR, foreR, handR, new Vector3(f.ik_tgt_R[0], f.ik_tgt_R[1], f.ik_tgt_R[2]), poleR, out lastElbowAngleR);
            }

            // ---- 2. Tray & Exterior ----
            if (trayTr != null && f.tray_pos != null && f.tray_pos.Length >= 3)
            {
                trayTr.position = new Vector3(f.tray_pos[0], f.tray_pos[1], f.tray_pos[2]);
                if (f.tray_rot != null && f.tray_rot.Length >= 3)
                    trayTr.eulerAngles = new Vector3(f.tray_rot[0], f.tray_rot[1], f.tray_rot[2]);
                else
                    trayTr.eulerAngles = new Vector3(0f, f.tray_yaw, 0f);
            }
            ApplyVis(trayCupTr, f.tray_cup_vis);
            if (extStreet != null) extStreet.gameObject.SetActive(f.exterior_mode == 0);
            if (extBridge != null) extBridge.gameObject.SetActive(f.exterior_mode == 1);
            if (extBoat != null && f.exterior_mode == 1)
            {
                float by = (boatBaseY > -900f ? boatBaseY : extBoat.position.y) + 0.018f * Mathf.Sin(f.t * 2.4f);
                extBoat.position = new Vector3(extBoat.position.x, by, f.boat_z);
            }

            // ---- 2b. Retro CRT Café TV Screen Frame Update ----
            if (crtScreenMat != null && !string.IsNullOrEmpty(f.tv_clip))
            {
                string key = $"{f.tv_clip}/tv_{Mathf.Max(0, f.tv_frame):D3}.png";
                if (key != lastTvKey)
                {
                    if (!tvTexCache.TryGetValue(key, out var tex))
                    {
                        string fp = System.IO.Path.Combine(System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath, "..", "..", "work/v5/tv_frames")), f.tv_clip, $"tv_{Mathf.Max(0, f.tv_frame):D3}.png");
                        if (System.IO.File.Exists(fp))
                        {
                            tex = new Texture2D(2, 2, TextureFormat.RGB24, false);
                            ImageConversion.LoadImage(tex, System.IO.File.ReadAllBytes(fp));
                            tex.wrapMode = TextureWrapMode.Clamp;
                            tvTexCache[key] = tex;
                        }
                    }
                    if (tex != null)
                    {
                        crtScreenMat.SetTexture("_BaseMap", tex);
                        lastTvKey = key;
                    }
                }
            }

            // ---- 3. Dimmer & Hall/Stage Lights ----
            if (dimmerKnobTr != null)
                dimmerKnobTr.localEulerAngles = new Vector3(0f, 0f, f.dimmer_deg);
            if (f.hall_dim_scale > 0.001f)
            {
                foreach (var (l, baseI) in hallLights)
                    if (l != null) l.intensity = baseI * f.hall_dim_scale;
            }
            if (f.stage_spot_scale > 0.001f)
            {
                foreach (var (l, baseI) in stageLights)
                    if (l != null) l.intensity = baseI * f.stage_spot_scale;
            }

            // ---- 4. Serving Counter Dishes & Fork & Bell ----
            ApplyVis(tikkaTr, f.tikka_vis);
            ApplyVis(kormaTr, f.korma_vis);
            ApplyVis(gambasTr, f.gambas_vis);
            ApplyVis(forkTr, f.fork_vis);

            if (tikkaTr != null && f.tikka_pos != null && f.tikka_pos.Length >= 3)
                tikkaTr.position = new Vector3(f.tikka_pos[0], f.tikka_pos[1], f.tikka_pos[2]);
            if (kormaTr != null && f.korma_pos != null && f.korma_pos.Length >= 3)
                kormaTr.position = new Vector3(f.korma_pos[0], f.korma_pos[1], f.korma_pos[2]);
            if (gambasTr != null && f.gambas_pos != null && f.gambas_pos.Length >= 3)
                gambasTr.position = new Vector3(f.gambas_pos[0], f.gambas_pos[1], f.gambas_pos[2]);

            if (forkTr != null)
            {
                if (f.fork_attach_hand == 1 && handL != null)
                {
                    forkTr.SetParent(handL, false);
                    forkTr.localPosition = (f.fork_local_pos != null && f.fork_local_pos.Length >= 3)
                        ? new Vector3(f.fork_local_pos[0], f.fork_local_pos[1], f.fork_local_pos[2])
                        : new Vector3(0f, -0.025f, -0.030f);
                    forkTr.localEulerAngles = (f.fork_local_rot != null && f.fork_local_rot.Length >= 3)
                        ? new Vector3(f.fork_local_rot[0], f.fork_local_rot[1], f.fork_local_rot[2])
                        : new Vector3(15f, 0f, 0f);
                }
                else if (f.fork_attach_hand == 2 && handR != null)
                {
                    forkTr.SetParent(handR, false);
                    forkTr.localPosition = (f.fork_local_pos != null && f.fork_local_pos.Length >= 3)
                        ? new Vector3(f.fork_local_pos[0], f.fork_local_pos[1], f.fork_local_pos[2])
                        : new Vector3(0f, -0.025f, -0.030f);
                    forkTr.localEulerAngles = (f.fork_local_rot != null && f.fork_local_rot.Length >= 3)
                        ? new Vector3(f.fork_local_rot[0], f.fork_local_rot[1], f.fork_local_rot[2])
                        : new Vector3(15f, 0f, 0f);
                }
                else
                {
                    if (forkOrigParent != null && forkTr.parent != forkOrigParent)
                        forkTr.SetParent(forkOrigParent, true);
                    if (f.fork_pos != null && f.fork_pos.Length >= 3)
                        forkTr.position = new Vector3(f.fork_pos[0], f.fork_pos[1], f.fork_pos[2]);
                    if (f.fork_rot != null && f.fork_rot.Length >= 3)
                        forkTr.eulerAngles = new Vector3(f.fork_rot[0], f.fork_rot[1], f.fork_rot[2]);
                }
            }

            if (gambasShrimpTr != null)
            {
                if (f.shrimp_mode == 1 && forkTr != null)
                {
                    gambasShrimpTr.gameObject.SetActive(true);
                    gambasShrimpTr.SetParent(forkTr, false);
                    gambasShrimpTr.localPosition = new Vector3(0f, 0.004f, -0.048f);
                    gambasShrimpTr.localEulerAngles = new Vector3(0f, 25f, 10f);
                }
                else if (f.shrimp_mode == 2)
                {
                    gambasShrimpTr.gameObject.SetActive(false);
                }
                else
                {
                    gambasShrimpTr.gameObject.SetActive(true);
                    if (shrimpOrigParent != null && gambasShrimpTr.parent != shrimpOrigParent)
                        gambasShrimpTr.SetParent(shrimpOrigParent, false);
                    gambasShrimpTr.localPosition = shrimpBaseLocal;
                    gambasShrimpTr.localRotation = shrimpBaseLocalRot;
                }
            }

            if (bellBtnTr != null)
                bellBtnTr.localPosition = bellBtnBaseLocal + new Vector3(0f, -0.0045f * Mathf.Clamp01(f.bell_press), 0f);

            // ---- 5. Act 1 Boy Cup/Chair & Menu_Bar ----
            ApplyVis(boyCupTr, f.boy_cup_vis);
            if (boyCupTr != null && f.boy_cup_pos != null && f.boy_cup_pos.Length >= 3)
                boyCupTr.position = new Vector3(f.boy_cup_pos[0], f.boy_cup_pos[1], f.boy_cup_pos[2]);
            if (boyChairTr != null && f.boy_chair_pos != null && f.boy_chair_pos.Length >= 3)
            {
                boyChairTr.position = new Vector3(f.boy_chair_pos[0], f.boy_chair_pos[1], f.boy_chair_pos[2]);
                boyChairTr.eulerAngles = new Vector3(0f, f.boy_chair_yaw, 0f);
            }
            if (menuBarCard != null)
            {
                if (f.menu_bar_in_stand > 0)
                {
                    menuBarCard.localPosition = menuBarCardLocalBase;
                    menuBarCard.localEulerAngles = new Vector3(0f, f.menu_bar_flip, 0f);
                }
                else if (f.menu_bar_pos != null && f.menu_bar_pos.Length >= 3)
                {
                    menuBarCard.position = new Vector3(f.menu_bar_pos[0], f.menu_bar_pos[1], f.menu_bar_pos[2]);
                    if (f.menu_bar_rot != null && f.menu_bar_rot.Length >= 3)
                        menuBarCard.eulerAngles = new Vector3(f.menu_bar_rot[0], f.menu_bar_rot[1], f.menu_bar_rot[2]);
                }
            }

            // ---- 6. Act 3 V60, Kettle, Stream, Cup #1 & Cup #2 (SE_Cup2_Saucer) & Steam ----
            if (v60_1Tr != null && f.v60_1_pos != null && f.v60_1_pos.Length >= 3)
                v60_1Tr.position = new Vector3(f.v60_1_pos[0], f.v60_1_pos[1], f.v60_1_pos[2]);
            if (v60_2Tr != null && f.v60_2_pos != null && f.v60_2_pos.Length >= 3)
                v60_2Tr.position = new Vector3(f.v60_2_pos[0], f.v60_2_pos[1], f.v60_2_pos[2]);
            if (kettleTr != null && f.kettle_pos != null && f.kettle_pos.Length >= 3)
            {
                kettleTr.position = new Vector3(f.kettle_pos[0], f.kettle_pos[1], f.kettle_pos[2]);
                if (f.kettle_rot != null && f.kettle_rot.Length >= 3)
                    kettleTr.eulerAngles = new Vector3(f.kettle_rot[0], f.kettle_rot[1], f.kettle_rot[2]);
            }
            if (streamTr != null)
            {
                bool on = f.stream_on > 0 && f.stream_pos != null && f.stream_pos.Length >= 3;
                streamTr.gameObject.SetActive(on);
                if (on)
                {
                    float len = Mathf.Max(0.04f, f.stream_len > 0.001f ? f.stream_len : 0.14f);
                    streamTr.position = new Vector3(f.stream_pos[0], f.stream_pos[1] - len * 0.5f, f.stream_pos[2]);
                    streamTr.localScale = new Vector3(0.009f, len * 0.5f, 0.009f);
                }
            }
            ApplyVis(cup1Tr, f.cup1_vis);
            if (cup1Tr != null && f.cup1_pos != null && f.cup1_pos.Length >= 3)
                cup1Tr.position = new Vector3(f.cup1_pos[0], f.cup1_pos[1], f.cup1_pos[2]);
            if (cup1FillTr != null && f.cup1_fill > 0.001f)
            {
                cup1FillTr.gameObject.SetActive(true);
                cup1FillTr.localPosition = new Vector3(0f, Mathf.Lerp(0.022f, 0.048f, Mathf.Clamp01(f.cup1_fill)), 0f);
            }
            ApplyVis(seCupTr, f.se_cup_vis);
            if (seCupTr != null && f.se_cup_pos != null && f.se_cup_pos.Length >= 3)
            {
                seCupTr.position = new Vector3(f.se_cup_pos[0], f.se_cup_pos[1], f.se_cup_pos[2]);
                if (f.se_cup_rot != null && f.se_cup_rot.Length >= 3)
                    seCupTr.eulerAngles = new Vector3(f.se_cup_rot[0], f.se_cup_rot[1], f.se_cup_rot[2]);
            }
            if (steamRoot != null)
            {
                bool hasCustomSteam = f.steam_pos != null && f.steam_pos.Length >= 3;
                bool stOn = f.steam_phase > 0.001f && (hasCustomSteam || (seCupTr != null && seCupTr.gameObject.activeSelf));
                steamRoot.gameObject.SetActive(stOn);
                if (stOn)
                {
                    Vector3 steamBase = hasCustomSteam
                        ? new Vector3(f.steam_pos[0], f.steam_pos[1], f.steam_pos[2])
                        : seCupTr.position;
                    steamRoot.position = steamBase + new Vector3(0f, 0.068f, 0f);
                    for (int w = 0; w < steamWisps.Length; w++)
                    {
                        float ph = (f.steam_phase + w * 0.33f) % 1.0f;
                        float ang = w * 2.094f + f.steam_phase * 2.2f;
                        steamWisps[w].localPosition = new Vector3(Mathf.Cos(ang) * 0.004f, ph * 0.105f, Mathf.Sin(ang) * 0.004f);
                        float sc = Mathf.Sin(ph * Mathf.PI);
                        steamWisps[w].localScale = new Vector3(0.75f + 0.45f * sc, 0.55f + 0.65f * sc, 0.75f + 0.45f * sc);
                    }
                }
            }

            // ---- 7. Act 4 SE Calendar, SE Menu & Beige Scarf ----
            if (calPegTr != null)
                calPegTr.localEulerAngles = new Vector3(0f, f.cal_flip_deg, 0f);
            ApplyVis(calMerTr, f.cal_mer_vis);
            ApplyVis(tornPageTr, f.torn_page_vis);
            if (tornPageTr != null && f.torn_page_pos != null && f.torn_page_pos.Length >= 3)
            {
                tornPageTr.position = new Vector3(f.torn_page_pos[0], f.torn_page_pos[1], f.torn_page_pos[2]);
                if (f.torn_page_rot != null && f.torn_page_rot.Length >= 3)
                    tornPageTr.eulerAngles = new Vector3(f.torn_page_rot[0], f.torn_page_rot[1], f.torn_page_rot[2]);
            }
            ApplyVis(menuSeRoot, f.menu_se_vis);
            if (menuSeCard != null)
            {
                if (f.menu_se_in_stand > 0)
                {
                    menuSeCard.localPosition = menuSeCardLocalBase;
                    menuSeCard.localEulerAngles = new Vector3(0f, f.menu_se_flip, 0f);
                }
                else if (f.menu_se_pos != null && f.menu_se_pos.Length >= 3)
                {
                    menuSeCard.position = new Vector3(f.menu_se_pos[0], f.menu_se_pos[1], f.menu_se_pos[2]);
                    if (f.menu_se_rot != null && f.menu_se_rot.Length >= 3)
                        menuSeCard.eulerAngles = new Vector3(f.menu_se_rot[0], f.menu_se_rot[1], f.menu_se_rot[2]);
                }
            }
            ApplyVis(menuSeFoldedTr, f.menu_se_folded_vis);

            if (f.scarf_mode == 1)
            {
                if (scarfFoldedTr != null)
                {
                    scarfFoldedTr.gameObject.SetActive(true);
                    if (f.scarf_pos != null && f.scarf_pos.Length >= 3)
                        scarfFoldedTr.position = new Vector3(f.scarf_pos[0], f.scarf_pos[1], f.scarf_pos[2]);
                    if (f.scarf_rot != null && f.scarf_rot.Length >= 3)
                        scarfFoldedTr.eulerAngles = new Vector3(f.scarf_rot[0], f.scarf_rot[1], f.scarf_rot[2]);
                }
                if (scarfDrapedTr != null) scarfDrapedTr.gameObject.SetActive(false);
            }
            else if (f.scarf_mode == 2)
            {
                if (scarfFoldedTr != null) scarfFoldedTr.gameObject.SetActive(false);
                if (scarfDrapedTr != null)
                {
                    scarfDrapedTr.gameObject.SetActive(true);
                    float pull = Mathf.Clamp01(f.scarf_pull_up);
                    scarfDrapedTr.localPosition = new Vector3(0f, 0.24f + 0.045f * pull, 0.02f - 0.015f * pull);
                }
            }

            // ---- 8. Paper_P3 (seated, dismount, walk W7, drape scarf) ----
            lastP3IkErrL = 0f;
            if (p3Root != null && f.p3_pos != null && f.p3_pos.Length >= 3)
            {
                p3Root.position = new Vector3(f.p3_pos[0], f.p3_pos[1], f.p3_pos[2]);
                p3Root.eulerAngles = new Vector3(0f, f.p3_yaw, 0f);
            }
            if (p3Hip != null && f.p3_hip_y > 0.01f)
                p3Hip.localPosition = new Vector3(0f, f.p3_hip_y, 0f);
            if (p3LegL != null && f.p3_legL != null && f.p3_legL.Length >= 2)
            {
                p3LegL.localEulerAngles = new Vector3(f.p3_legL[0], 0f, 0f);
                if (p3ShinL != null) p3ShinL.localEulerAngles = new Vector3(f.p3_legL[1], 0f, 0f);
            }
            if (p3LegR != null && f.p3_legR != null && f.p3_legR.Length >= 2)
            {
                p3LegR.localEulerAngles = new Vector3(f.p3_legR[0], 0f, 0f);
                if (p3ShinR != null) p3ShinR.localEulerAngles = new Vector3(f.p3_legR[1], 0f, 0f);
            }
            if (p3Body != null)
            {
                if (f.p3_body != null && f.p3_body.Length >= 3)
                    p3Body.localEulerAngles = new Vector3(f.p3_body[0], f.p3_body[1], f.p3_body[2]);
                if (p3Head != null && f.p3_head != null && f.p3_head.Length >= 3)
                    p3Head.localEulerAngles = new Vector3(f.p3_head[0], f.p3_head[1], f.p3_head[2]);
                SetExpression(p3Head, f.p3_eyes, f.p3_mouth, f.p3_brow);
                if (f.p3_ik_w_L > 0.5f && f.p3_ik_tgt_L != null && f.p3_ik_tgt_L.Length >= 3 && p3Root != null)
                {
                    Vector3 poleP3 = p3Root.TransformDirection(new Vector3(-0.30f, -0.78f, 0.55f)).normalized;
                    lastP3IkErrL = Mathf.Max(lastP3IkErrL, SolvePaperArm(p3ArmL, p3ForeL, p3HandL,
                        new Vector3(f.p3_ik_tgt_L[0], f.p3_ik_tgt_L[1], f.p3_ik_tgt_L[2]), poleP3, out _));
                }
                else if (p3ArmL != null && f.p3_armL != null && f.p3_armL.Length >= 5)
                {
                    p3ArmL.localEulerAngles = new Vector3(f.p3_armL[0], f.p3_armL[1], f.p3_armL[2]);
                    if (p3ForeL != null) p3ForeL.localEulerAngles = new Vector3(f.p3_armL[3], f.p3_armL[4], 0f);
                }
                else if (p3ArmL != null && p3ForeL != null && f.p3_body != null && f.p3_body.Length >= 3)
                {
                    p3ArmL.localEulerAngles = p3ArmLBaseRot;
                    p3ForeL.localEulerAngles = p3ForeLBaseRot;
                }
                if (f.p3_ik_w_R > 0.5f && f.p3_ik_tgt_R != null && f.p3_ik_tgt_R.Length >= 3 && p3Root != null)
                {
                    Vector3 poleP3R = p3Root.TransformDirection(new Vector3(+0.30f, -0.78f, 0.55f)).normalized;
                    lastP3IkErrL = Mathf.Max(lastP3IkErrL, SolvePaperArm(p3ArmR, p3ForeR, p3HandR,
                        new Vector3(f.p3_ik_tgt_R[0], f.p3_ik_tgt_R[1], f.p3_ik_tgt_R[2]), poleP3R, out _));
                }
                else if (p3ArmR != null && f.p3_armR != null && f.p3_armR.Length >= 5)
                {
                    p3ArmR.localEulerAngles = new Vector3(f.p3_armR[0], f.p3_armR[1], f.p3_armR[2]);
                    if (p3ForeR != null) p3ForeR.localEulerAngles = new Vector3(f.p3_armR[3], f.p3_armR[4], 0f);
                }
                else if (p3ArmR != null && p3ForeR != null && f.p3_body != null && f.p3_body.Length >= 3)
                {
                    p3ArmR.localEulerAngles = p3ArmRBaseRot;
                    p3ForeR.localEulerAngles = p3ForeRBaseRot;
                }
            }

            // ---- 9. Paper_P6 ----
            lastP6IkErrL = 0f;
            if (p6Body != null)
            {
                if (f.p6_body != null && f.p6_body.Length >= 3)
                    p6Body.localEulerAngles = new Vector3(f.p6_body[0], f.p6_body[1], f.p6_body[2]);
                if (p6Head != null && f.p6_head != null && f.p6_head.Length >= 3)
                    p6Head.localEulerAngles = new Vector3(f.p6_head[0], f.p6_head[1], f.p6_head[2]);
                SetExpression(p6Head, f.p6_eyes, f.p6_mouth, f.p6_brow);
                if (f.p6_ik_w_L > 0.5f && f.p6_ik_tgt_L != null && f.p6_ik_tgt_L.Length >= 3 && p6Root != null)
                {
                    Vector3 poleP6 = p6Root.TransformDirection(new Vector3(-0.35f, -0.78f, 0.52f)).normalized;
                    lastP6IkErrL = SolvePaperArm(p6ArmL, p6ForeL, p6HandL,
                        new Vector3(f.p6_ik_tgt_L[0], f.p6_ik_tgt_L[1], f.p6_ik_tgt_L[2]), poleP6, out _);
                }
                else if (p6ArmL != null && p6ForeL != null && f.p6_body != null && f.p6_body.Length >= 3)
                {
                    p6ArmL.localEulerAngles = p6ArmLBaseRot;
                    p6ForeL.localEulerAngles = p6ForeLBaseRot;
                }
                if (p6ArmR != null && f.p6_armR != null && f.p6_armR.Length >= 5)
                {
                    p6ArmR.localEulerAngles = new Vector3(f.p6_armR[0], f.p6_armR[1], f.p6_armR[2]);
                    if (p6ForeR != null) p6ForeR.localEulerAngles = new Vector3(f.p6_armR[3], f.p6_armR[4], 0f);
                }
            }

            // ---- 10. Paper_Boy ----
            lastBoyIkErr = 0f;
            if (boyRoot != null && f.boy_yaw > 0.01f)
                boyRoot.eulerAngles = new Vector3(0f, f.boy_yaw, 0f);
            if (boyBody != null)
            {
                if (f.boy_body != null && f.boy_body.Length >= 3)
                    boyBody.localEulerAngles = new Vector3(f.boy_body[0], f.boy_body[1], f.boy_body[2]);
                if (boyHead != null && f.boy_head != null && f.boy_head.Length >= 3)
                    boyHead.localEulerAngles = new Vector3(f.boy_head[0], f.boy_head[1], f.boy_head[2]);
                SetExpression(boyHead, f.boy_eyes, f.boy_mouth, f.boy_brow);
                if (f.boy_ik_w_L > 0.5f && f.boy_ik_tgt_L != null && f.boy_ik_tgt_L.Length >= 3 && boyRoot != null)
                {
                    Vector3 poleBL = boyRoot.TransformDirection(new Vector3(-0.30f, -0.78f, 0.55f)).normalized;
                    lastBoyIkErr = Mathf.Max(lastBoyIkErr, SolvePaperArm(boyArmL, boyForeL, boyHandL,
                        new Vector3(f.boy_ik_tgt_L[0], f.boy_ik_tgt_L[1], f.boy_ik_tgt_L[2]), poleBL, out _));
                }
                else if (boyArmL != null && f.boy_armL != null && f.boy_armL.Length >= 5)
                {
                    boyArmL.localEulerAngles = new Vector3(f.boy_armL[0], f.boy_armL[1], f.boy_armL[2]);
                    if (boyForeL != null) boyForeL.localEulerAngles = new Vector3(f.boy_armL[3], f.boy_armL[4], 0f);
                }
                else if (boyArmL != null && boyForeL != null && f.boy_body != null && f.boy_body.Length >= 3)
                {
                    boyArmL.localEulerAngles = boyArmLBaseRot;
                    boyForeL.localEulerAngles = boyForeLBaseRot;
                }
                if (f.boy_ik_w_R > 0.5f && f.boy_ik_tgt_R != null && f.boy_ik_tgt_R.Length >= 3 && boyRoot != null)
                {
                    Vector3 poleBR = boyRoot.TransformDirection(new Vector3(+0.30f, -0.78f, 0.55f)).normalized;
                    lastBoyIkErr = Mathf.Max(lastBoyIkErr, SolvePaperArm(boyArmR, boyForeR, boyHandR,
                        new Vector3(f.boy_ik_tgt_R[0], f.boy_ik_tgt_R[1], f.boy_ik_tgt_R[2]), poleBR, out _));
                }
                else if (boyArmR != null && f.boy_armR != null && f.boy_armR.Length >= 5)
                {
                    boyArmR.localEulerAngles = new Vector3(f.boy_armR[0], f.boy_armR[1], f.boy_armR[2]);
                    if (boyForeR != null) boyForeR.localEulerAngles = new Vector3(f.boy_armR[3], f.boy_armR[4], 0f);
                }
                else if (boyArmR != null && boyForeR != null && f.boy_body != null && f.boy_body.Length >= 3)
                {
                    boyArmR.localEulerAngles = boyArmRBaseRot;
                    boyForeR.localEulerAngles = boyForeRBaseRot;
                }
            }

            // ---- 11. Paper_P4 & P4_Cup ----
            lastP4IkErr = 0f;
            if (p4Body != null)
            {
                if (f.p4_body != null && f.p4_body.Length >= 3)
                    p4Body.localEulerAngles = new Vector3(f.p4_body[0], f.p4_body[1], f.p4_body[2]);
                if (p4Head != null && f.p4_head != null && f.p4_head.Length >= 3)
                    p4Head.localEulerAngles = new Vector3(f.p4_head[0], f.p4_head[1], f.p4_head[2]);
                SetExpression(p4Head, f.p4_eyes, f.p4_mouth, f.p4_brow);
                if (f.p4_ik_w_L > 0.5f && f.p4_ik_tgt_L != null && f.p4_ik_tgt_L.Length >= 3 && p4Root != null)
                {
                    Vector3 pole4L = p4Root.TransformDirection(new Vector3(-0.30f, -0.78f, 0.55f)).normalized;
                    lastP4IkErr = Mathf.Max(lastP4IkErr, SolvePaperArm(p4ArmL, p4ForeL, p4HandL,
                        new Vector3(f.p4_ik_tgt_L[0], f.p4_ik_tgt_L[1], f.p4_ik_tgt_L[2]), pole4L, out _));
                }
                else if (p4ArmL != null && f.p4_armL != null && f.p4_armL.Length >= 5)
                {
                    p4ArmL.localEulerAngles = new Vector3(f.p4_armL[0], f.p4_armL[1], f.p4_armL[2]);
                    if (p4ForeL != null) p4ForeL.localEulerAngles = new Vector3(f.p4_armL[3], f.p4_armL[4], 0f);
                }
                else if (p4ArmL != null && p4ForeL != null && f.p4_body != null && f.p4_body.Length >= 3)
                {
                    p4ArmL.localEulerAngles = p4ArmLBaseRot;
                    p4ForeL.localEulerAngles = p4ForeLBaseRot;
                }
                if (f.p4_ik_w_R > 0.5f && f.p4_ik_tgt_R != null && f.p4_ik_tgt_R.Length >= 3 && p4Root != null)
                {
                    Vector3 pole4R = p4Root.TransformDirection(new Vector3(+0.30f, -0.78f, 0.55f)).normalized;
                    lastP4IkErr = Mathf.Max(lastP4IkErr, SolvePaperArm(p4ArmR, p4ForeR, p4HandR,
                        new Vector3(f.p4_ik_tgt_R[0], f.p4_ik_tgt_R[1], f.p4_ik_tgt_R[2]), pole4R, out _));
                }
                else if (p4ArmR != null && f.p4_armR != null && f.p4_armR.Length >= 5)
                {
                    p4ArmR.localEulerAngles = new Vector3(f.p4_armR[0], f.p4_armR[1], f.p4_armR[2]);
                    if (p4ForeR != null) p4ForeR.localEulerAngles = new Vector3(f.p4_armR[3], f.p4_armR[4], 0f);
                }
                else if (p4ArmR != null && p4ForeR != null && f.p4_body != null && f.p4_body.Length >= 3)
                {
                    p4ArmR.localEulerAngles = p4ArmRBaseRot;
                    p4ForeR.localEulerAngles = p4ForeRBaseRot;
                }
            }
            ApplyVis(p4CupTr, f.p4_cup_vis);
            if (p4CupTr != null && f.p4_cup_pos != null && f.p4_cup_pos.Length >= 3)
                p4CupTr.position = new Vector3(f.p4_cup_pos[0], f.p4_cup_pos[1], f.p4_cup_pos[2]);

            // ---- 12. Chorus Ensemble Patrons (P1, P2, P5) ----
            if (p1Body != null && f.p1_body != null && f.p1_body.Length >= 3)
                p1Body.localEulerAngles = new Vector3(f.p1_body[0], f.p1_body[1], f.p1_body[2]);
            if (p1Head != null && f.p1_head != null && f.p1_head.Length >= 3)
                p1Head.localEulerAngles = new Vector3(f.p1_head[0], f.p1_head[1], f.p1_head[2]);
            if (p2Body != null && f.p2_body != null && f.p2_body.Length >= 3)
                p2Body.localEulerAngles = new Vector3(f.p2_body[0], f.p2_body[1], f.p2_body[2]);
            if (p2Head != null && f.p2_head != null && f.p2_head.Length >= 3)
                p2Head.localEulerAngles = new Vector3(f.p2_head[0], f.p2_head[1], f.p2_head[2]);
            if (p5Body != null && f.p5_body != null && f.p5_body.Length >= 3)
                p5Body.localEulerAngles = new Vector3(f.p5_body[0], f.p5_body[1], f.p5_body[2]);
            if (p5Head != null && f.p5_head != null && f.p5_head.Length >= 3)
                p5Head.localEulerAngles = new Vector3(f.p5_head[0], f.p5_head[1], f.p5_head[2]);
            if (p5ArmL != null && f.p5_armL != null && f.p5_armL.Length >= 5)
            {
                p5ArmL.localEulerAngles = new Vector3(f.p5_armL[0], f.p5_armL[1], f.p5_armL[2]);
                if (p5ForeL != null) p5ForeL.localEulerAngles = new Vector3(f.p5_armL[3], f.p5_armL[4], 0f);
            }
            if (p5ArmR != null && f.p5_armR != null && f.p5_armR.Length >= 5)
            {
                p5ArmR.localEulerAngles = new Vector3(f.p5_armR[0], f.p5_armR[1], f.p5_armR[2]);
                if (p5ForeR != null) p5ForeR.localEulerAngles = new Vector3(f.p5_armR[3], f.p5_armR[4], 0f);
            }
        }
    }
}
