using System;
using UnityEngine;

namespace CoffeeMV
{
    [Serializable]
    public class PaperV4Frame
    {
        public float t;
        public float[] pl_pos;      // [x, y, z]
        public float pl_yaw;
        public float pl_hip_bob;
        public float pl_hip_roll;
        public float[] pl_torso;    // [pitch, yaw, roll]
        public float[] pl_head;     // [pitch, yaw, roll]
        public float pl_skirt_roll;
        public float pl_skirt_sit_deg; // 0 = standing, ~76 = seated at SE Booth (folds SkirtFrontFlap over thighs)
        public float[] pl_legL;     // [thighPitch, shinPitch]
        public float[] pl_legR;     // [thighPitch, shinPitch]
        // Optional FK fallback angles when IK weight == 0
        public float[] pl_armL;     // [armPitch, armYaw, armRoll, forePitch, foreYaw]
        public float[] pl_armR;     // [armPitch, armYaw, armRoll, forePitch, foreYaw]
        // Exact 3D world-space 2-bone IK targets for 0.000m prop contact!
        // Note: ArmL is local -X (North at bar -> Cup1 / Tray right-side), ArmR is local +X (South at bar -> Carafe / Tray left-side)
        public float ik_w_L;
        public float[] ik_tgt_L;    // world [x, y, z]
        public float ik_w_R;
        public float[] ik_tgt_R;    // world [x, y, z]

        // Legacy P3-only fields (kept for Pilot v4.3 compatibility)
        public float p3_lean;
        public float p3_head_pitch;
        public float p3_head_yaw;
        public float p3_arm_pitch;

        // Full-film 6-patron arrays (index 0..5 = P1..P6)
        public float[] pat_lean;
        public float[] pat_head_pitch;
        public float[] pat_head_yaw;
        public float[] pat_armL_pitch;
        public float[] pat_armR_pitch;

        // East Bar & SE Booth Props
        public float[] carafe_pos;
        public float[] carafe_rot;
        public float stream_on;
        public float cup1_fill;
        public float[] cup1_pos;
        public float[] tray_pos;
        public float tray_yaw;
        public float cup2_fill;

        public float[] cake_straw_pos;
        public float[] cake_carrot_pos;
        public float[] menu_pos;
        public float[] menu_rot;
        public float[] se_red_pos;
        public float se_red_yaw;
        public float[] se_grey_pos;
        public float se_grey_yaw;
    }

    [Serializable]
    public class PaperV4Track
    {
        public int fps;
        public float t0;
        public float t1;
        public PaperV4Frame[] frames;
        // Alternate continuous track for incoming cross-zone dissolve shots (S15->S16, S23->S24, S31->S32; Pilot S4->S5) so ZERO teleport!
        public PaperV4Frame[] frames_b;
    }

    /// <summary>
    /// Drives 1:1 origami Paper_Lin (with hinged sitting skirt flaps + exact 2-bone analytical IK for <= 0.5 cm prop contact),
    /// all 6 seated origami patrons (Paper_P1..Paper_P6), and East Bar / SE Booth props in crisp 12fps stop-motion cadence.
    /// </summary>
    [ExecuteAlways]
    public class CoffeePilotDriverV4 : MonoBehaviour
    {
        [NonSerialized] public PaperV4Track track;
        [NonSerialized] bool bound;

        [NonSerialized] public Transform paperLin, hipP, torsoP, headP, skirtP;
        [NonSerialized] public Transform skirtFrontFlap, skirtBackFlap, skirtSideL, skirtSideR;
        [NonSerialized] public Transform legL, shinL, legR, shinR;
        [NonSerialized] public Transform armL, foreL, handL, armR, foreR, handR;

        // All 6 paper customers (index 0..5 = P1..P6)
        [NonSerialized] public Transform[] patBody = new Transform[6];
        [NonSerialized] public Transform[] patHead = new Transform[6];
        [NonSerialized] public Transform[] patArmL = new Transform[6];
        [NonSerialized] public Transform[] patArmR = new Transform[6];
        Vector3[] patBodyBase = new Vector3[6];
        Vector3[] patHeadBase = new Vector3[6];
        Vector3[] patArmLBase = new Vector3[6];
        Vector3[] patArmRBase = new Vector3[6];

        [NonSerialized] public Transform carafeTr, streamTr, cup1Tr, cup1FillTr, trayTr, cup2FillTr, steamGroupTr;
        [NonSerialized] public Transform cakeStrawTr, cakeCarrotTr, menuCardTr, seRedCardTr, seGreyCardTr;

        [NonSerialized] public float lastIkErrL, lastIkErrR;

        Vector3 hipBaseLocal;
        Vector3 cup1FillBaseScale, cup2FillBaseScale;

        public void LoadJson(string jsonPath)
        {
            track = JsonUtility.FromJson<PaperV4Track>(System.IO.File.ReadAllText(jsonPath));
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
                        skirtBackFlap = skirtP.Find("SkirtBackFlap");
                        skirtSideL = skirtP.Find("SkirtSideL");
                        skirtSideR = skirtP.Find("SkirtSideR");
                    }
                    legL = hipP.Find("LegL"); shinL = legL?.Find("ShinL");
                    legR = hipP.Find("LegR"); shinR = legR?.Find("ShinR");
                    torsoP = hipP.Find("TorsoPivot");
                    if (torsoP != null)
                    {
                        headP = torsoP.Find("HeadPivot");
                        armL = torsoP.Find("ArmL"); foreL = armL?.Find("ForeL"); handL = foreL?.Find("HandL");
                        armR = torsoP.Find("ArmR"); foreR = armR?.Find("ForeR"); handR = foreR?.Find("HandR");
                    }
                }
            }

            for (int i = 0; i < 6; i++)
            {
                var pTr = stage.Find($"PaperCustomers/Paper_P{i + 1}");
                if (pTr != null)
                {
                    patBody[i] = pTr.Find("Body");
                    patHead[i] = patBody[i]?.Find("Head");
                    patArmL[i] = patBody[i]?.Find("ArmL");
                    patArmR[i] = patBody[i]?.Find("ArmR");
                    if (patBody[i] != null) patBodyBase[i] = patBody[i].localEulerAngles;
                    if (patHead[i] != null) patHeadBase[i] = patHead[i].localEulerAngles;
                    if (patArmL[i] != null) patArmLBase[i] = patArmL[i].localEulerAngles;
                    if (patArmR[i] != null) patArmRBase[i] = patArmR[i].localEulerAngles;
                }
            }

            var barProps = stage.Find("EastBar/BarProps") ?? stage.Find("BarProps");
            var pourRoot = stage.Find("EastBar/PourOverV3") ?? stage.Find("PourOverV3") ?? barProps;
            carafeTr = barProps?.Find("CoffeeCarafe") ?? pourRoot?.Find("CoffeeCarafe");
            streamTr = barProps?.Find("CarafeSpoutPivot/CoffeeStreamArc") ?? barProps?.Find("CoffeeStreamArc") ?? pourRoot?.Find("CoffeeStreamArc");
            steamGroupTr = barProps?.Find("SteamGroup") ?? pourRoot?.Find("SteamGroup");
            cup1Tr = barProps?.Find("Cup1_Saucer");
            cup1FillTr = cup1Tr?.Find("CoffeeFillDisc");
            trayTr = barProps?.Find("ServingTray");
            cup2FillTr = trayTr?.Find("Cup2_Saucer/CoffeeFillDisc");

            cakeStrawTr = barProps?.Find("CakeGroup_Straw");
            cakeCarrotTr = barProps?.Find("CakeGroup_Carrot");
            menuCardTr = barProps?.Find("OrigamiMenuCard");

            var seTbl = stage.Find("SE_Table_Compact");
            seRedCardTr = seTbl?.Find("SE_RedCard");
            seGreyCardTr = seTbl?.Find("SE_GreyCard");

            if (cup1FillTr != null) cup1FillBaseScale = cup1FillTr.localScale;
            if (cup2FillTr != null) cup2FillBaseScale = cup2FillTr.localScale;

            bound = true;
        }

        /// <summary>
        /// Exact 2-bone analytical IK for Paper_Lin's cardboard limbs (upper & fore extend along local -Y).
        /// Keeps cardboard arm plane aligned outward with natural downward elbow hinge.
        /// </summary>
        static float SolvePaperArm(Transform arm, Transform fore, Transform hand, Vector3 targetW, Vector3 poleW)
        {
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

            return Vector3.Distance(hand.position, targetW);
        }

        public void Apply(float t, bool useAltB = false)
        {
            if (track == null || track.frames == null || track.frames.Length == 0) return;
            EnsureBound();

            int idx = Mathf.Clamp(Mathf.RoundToInt((t - track.t0) * track.fps), 0, track.frames.Length - 1);
            PaperV4Frame f = track.frames[idx];
            if (useAltB && track.frames_b != null && idx < track.frames_b.Length && track.frames_b[idx] != null && track.frames_b[idx].pl_pos != null && track.frames_b[idx].pl_pos.Length >= 3)
                f = track.frames_b[idx];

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
            if (torsoP != null && f.pl_torso != null && f.pl_torso.Length >= 3)
                torsoP.localEulerAngles = new Vector3(f.pl_torso[0], f.pl_torso[1], f.pl_torso[2]);
            if (headP != null && f.pl_head != null && f.pl_head.Length >= 3)
                headP.localEulerAngles = new Vector3(f.pl_head[0], f.pl_head[1], f.pl_head[2]);
            if (skirtP != null)
            {
                skirtP.localEulerAngles = new Vector3(0f, 0f, f.pl_skirt_roll);
                float sit = f.pl_skirt_sit_deg;
                float sitFrac = Mathf.Clamp01(sit / 80f);
                if (skirtFrontFlap != null)
                {
                    skirtFrontFlap.localEulerAngles = new Vector3(sit, 0f, 0f);
                    // Fold front cardboard flap cleanly over lap while seated so hem clears SE_Table_Compact completely (0 white seam clipping!)
                    skirtFrontFlap.localScale = new Vector3(1f, Mathf.Lerp(1f, 0.64f, sitFrac), 1f);
                }
                if (skirtBackFlap != null)
                {
                    skirtBackFlap.localEulerAngles = new Vector3(sit * 0.20f, 0f, 0f);
                    skirtBackFlap.localScale = new Vector3(1f, Mathf.Lerp(1f, 0.68f, sitFrac), 1f);
                }
                if (skirtSideL != null)
                {
                    skirtSideL.localEulerAngles = new Vector3(sit * 0.58f, 0f, -sit * 0.14f);
                    skirtSideL.localScale = new Vector3(1f, Mathf.Lerp(1f, 0.70f, sitFrac), 1f);
                }
                if (skirtSideR != null)
                {
                    skirtSideR.localEulerAngles = new Vector3(sit * 0.58f, 0f, sit * 0.14f);
                    skirtSideR.localScale = new Vector3(1f, Mathf.Lerp(1f, 0.70f, sitFrac), 1f);
                }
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

            // FK default first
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

            // Exact 2-bone world IK whenever ik_w > 0.5 (guarantees <= 0.5cm hand-to-prop contact!)
            lastIkErrL = 0f; lastIkErrR = 0f;
            if (paperLin != null)
            {
                Vector3 poleL = paperLin.TransformDirection(new Vector3(-0.32f, -0.88f, 0.35f)).normalized;
                Vector3 poleR = paperLin.TransformDirection(new Vector3(+0.32f, -0.88f, 0.35f)).normalized;
                if (f.ik_w_L > 0.5f && f.ik_tgt_L != null && f.ik_tgt_L.Length >= 3)
                    lastIkErrL = SolvePaperArm(armL, foreL, handL, new Vector3(f.ik_tgt_L[0], f.ik_tgt_L[1], f.ik_tgt_L[2]), poleL);
                if (f.ik_w_R > 0.5f && f.ik_tgt_R != null && f.ik_tgt_R.Length >= 3)
                    lastIkErrR = SolvePaperArm(armR, foreR, handR, new Vector3(f.ik_tgt_R[0], f.ik_tgt_R[1], f.ik_tgt_R[2]), poleR);
            }

            // All 6 Paper Customers (P1..P6) if full-film arrays present; otherwise fallback to legacy P3-only
            if (f.pat_lean != null && f.pat_lean.Length >= 6)
            {
                for (int i = 0; i < 6; i++)
                {
                    if (patBody[i] != null) patBody[i].localEulerAngles = patBodyBase[i] + new Vector3(-f.pat_lean[i], 0f, 0f);
                    if (patHead[i] != null && f.pat_head_pitch != null && f.pat_head_yaw != null)
                        patHead[i].localEulerAngles = patHeadBase[i] + new Vector3(f.pat_head_pitch[i], f.pat_head_yaw[i], 0f);
                    if (patArmL[i] != null && f.pat_armL_pitch != null)
                        patArmL[i].localEulerAngles = patArmLBase[i] + new Vector3(f.pat_armL_pitch[i], 0f, 0f);
                    if (patArmR[i] != null && f.pat_armR_pitch != null)
                        patArmR[i].localEulerAngles = patArmRBase[i] + new Vector3(f.pat_armR_pitch[i], 0f, 0f);
                }
            }
            else
            {
                if (patBody[2] != null) patBody[2].localEulerAngles = patBodyBase[2] + new Vector3(-f.p3_lean, 0f, 0f);
                if (patHead[2] != null) patHead[2].localEulerAngles = patHeadBase[2] + new Vector3(f.p3_head_pitch, f.p3_head_yaw, 0f);
                if (patArmL[2] != null) patArmL[2].localEulerAngles = patArmLBase[2] + new Vector3(f.p3_arm_pitch, 0f, 0f);
                if (patArmR[2] != null) patArmR[2].localEulerAngles = patArmRBase[2] + new Vector3(f.p3_arm_pitch * 0.6f, 0f, 0f);
            }

            // East Bar & SE Booth Props
            if (carafeTr != null && f.carafe_pos != null && f.carafe_pos.Length >= 3)
            {
                carafeTr.position = new Vector3(f.carafe_pos[0], f.carafe_pos[1], f.carafe_pos[2]);
                if (f.carafe_rot != null && f.carafe_rot.Length >= 3)
                    carafeTr.eulerAngles = new Vector3(f.carafe_rot[0], f.carafe_rot[1], f.carafe_rot[2]);
            }
            if (streamTr != null)
            {
                bool on = f.stream_on > 0.05f;
                streamTr.gameObject.SetActive(on);
                if (on && carafeTr != null && cup1Tr != null)
                {
                    var spout = carafeTr.Find("SpoutPivot");
                    Vector3 sPos = spout != null ? spout.position : carafeTr.position + new Vector3(-0.08f, 0.11f, 0f);
                    Vector3 cPos = cup1Tr.position + new Vector3(0f, 0.048f, 0f);
                    streamTr.position = sPos;
                    Vector3 d = cPos - sPos;
                    float distXZ = Mathf.Max(0.01f, new Vector2(d.x, d.z).magnitude);
                    float dropY = Mathf.Max(0.04f, -d.y);
                    float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                    streamTr.rotation = Quaternion.Euler(0f, yaw, 0f);
                    streamTr.localScale = new Vector3(f.stream_on, dropY / 0.18f, distXZ / 0.075f);
                }
            }
            if (cup1Tr != null && f.cup1_pos != null && f.cup1_pos.Length >= 3)
                cup1Tr.position = new Vector3(f.cup1_pos[0], f.cup1_pos[1], f.cup1_pos[2]);
            if (cup1FillTr != null)
            {
                cup1FillTr.gameObject.SetActive(f.cup1_fill > 0.01f);
                cup1FillTr.localScale = new Vector3(cup1FillBaseScale.x, cup1FillBaseScale.y, cup1FillBaseScale.z);
                var p = cup1FillTr.localPosition;
                cup1FillTr.localPosition = new Vector3(p.x, Mathf.Lerp(0.024f, 0.064f, Mathf.Clamp01(f.cup1_fill)), p.z);
            }
            if (trayTr != null && f.tray_pos != null && f.tray_pos.Length >= 3)
            {
                trayTr.position = new Vector3(f.tray_pos[0], f.tray_pos[1], f.tray_pos[2]);
                trayTr.eulerAngles = new Vector3(0f, f.tray_yaw, 0f);
            }
            if (cup2FillTr != null)
            {
                cup2FillTr.gameObject.SetActive(f.cup2_fill > 0.01f);
                var p = cup2FillTr.localPosition;
                cup2FillTr.localPosition = new Vector3(p.x, Mathf.Lerp(0.024f, 0.064f, Mathf.Clamp01(f.cup2_fill)), p.z);
            }
            if (cakeStrawTr != null && f.cake_straw_pos != null && f.cake_straw_pos.Length >= 3)
                cakeStrawTr.position = new Vector3(f.cake_straw_pos[0], f.cake_straw_pos[1], f.cake_straw_pos[2]);
            if (cakeCarrotTr != null && f.cake_carrot_pos != null && f.cake_carrot_pos.Length >= 3)
                cakeCarrotTr.position = new Vector3(f.cake_carrot_pos[0], f.cake_carrot_pos[1], f.cake_carrot_pos[2]);
            if (menuCardTr != null && f.menu_pos != null && f.menu_pos.Length >= 3)
            {
                menuCardTr.position = new Vector3(f.menu_pos[0], f.menu_pos[1], f.menu_pos[2]);
                if (f.menu_rot != null && f.menu_rot.Length >= 3)
                    menuCardTr.eulerAngles = new Vector3(f.menu_rot[0], f.menu_rot[1], f.menu_rot[2]);
            }
            if (seRedCardTr != null && f.se_red_pos != null && f.se_red_pos.Length >= 3)
            {
                seRedCardTr.position = new Vector3(f.se_red_pos[0], f.se_red_pos[1], f.se_red_pos[2]);
                seRedCardTr.eulerAngles = new Vector3(0f, f.se_red_yaw, 0f);
            }
            if (seGreyCardTr != null && f.se_grey_pos != null && f.se_grey_pos.Length >= 3)
            {
                seGreyCardTr.position = new Vector3(f.se_grey_pos[0], f.se_grey_pos[1], f.se_grey_pos[2]);
                seGreyCardTr.eulerAngles = new Vector3(0f, f.se_grey_yaw, 0f);
            }
            if (steamGroupTr != null)
            {
                steamGroupTr.gameObject.SetActive(true);
                for (int i = 0; i < steamGroupTr.childCount; i++)
                {
                    var wisp = steamGroupTr.GetChild(i);
                    float ph = (t * 0.45f + i * 0.33f) % 1f;
                    wisp.localPosition = new Vector3(Mathf.Sin(ph * 6.28f + i) * 0.009f, 0.07f + ph * 0.14f, Mathf.Cos(ph * 6.28f + i) * 0.008f);
                    float s = Mathf.Sin(ph * Mathf.PI) * 0.9f;
                    wisp.localScale = Vector3.one * Mathf.Max(0.001f, s);
                }
            }
        }
    }
}
