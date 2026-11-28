using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UniVRM10;

namespace CoffeeMV
{
    #region V3 JSON Schema
    [Serializable]
    public class BakedClipData
    {
        public string name;
        public int fps, count;
        public float length;
        public int[] bones;
        public float[] pos;
        public float[] rot;
        [NonSerialized] public Dictionary<int, int> boneIndex;
        [NonSerialized] public Vector3 p0;
    }

    [Serializable]
    public class CarafeMotionV3
    {
        public float[] pos;   // carafe base center world pos
        public float yaw, tilt;
        public bool stream;
        public float stream_scale; // 0..1 smooth pour start/end taper
    }

    [Serializable]
    public class PilotFrameV3
    {
        public int f;
        public float t;
        public string shot, shot2, light, light2;
        public float blend_w2, cam_focal, cam2_focal;
        public float[] cam_pos, cam_tgt, cam2_pos, cam2_tgt;

        // Root & Real Mocap/Humanoid Base Clip Blending
        public float[] root_pos;
        public float root_yaw;
        public string clip_a, clip_b;
        public float clip_a_t, clip_b_t, clip_blend;
        public float clip_hips_y_override; // if > -50, smoothly pin hips Y (e.g., exact cushion sit height)
        public float clip_hips_y_weight;
        public float[] torso_add, head_add; // additive organic gaze/lean offset on top of mocap

        // Selective Arm IK Overlays (0 = 100% pure mocap arms/fingers, 1 = clean interactive IK)
        public float ik_w_L, ik_w_R;
        public ArmMotion armL, armR;

        // Saccade Gaze & Expressions
        public float[] gaze_tgt;
        public float head_aim_w; // 0..1 smooth head-led gaze alignment so eyes NEVER fight head or pin to socket corners!
        public FaceMotion face;

        // Live Chest-Attached Tray Drive (keeps tray moving organically WITH torso during walk & sit -> ZERO 180deg zombie arms!)
        public float tray_attach_chest;     // 0..1 blend from baked tray.pos -> live Chest + root-frame offset
        public float[] tray_chest_offset;   // [fwd, up, right] relative to live Chest bone
        public float tray_use_live_ik;      // 0..1 blend arm targets from baked armL/R -> live tray-cradle pose
        public float tray_grip_side;        // 0 = palms cleanly UNDER wood tray bottom, 1 = hands on OUTER side rims for table placement

        // Props & Paper_P3
        public CarafeMotionV3 carafe;
        public CupMotion cup1;
        public TrayMotion tray;
        public PaperP3Motion p3;
        public float seat_collider_w; // 0 while standing, 1 when sitting so skirt never blasts while standing!
    }

    [Serializable]
    public class PilotMotionRootV3
    {
        public int fps, pre_frames, main_frames;
        public float t_start, t_end, floor_y;
        public List<PilotFrameV3> frames;
    }
    #endregion

    /// <summary>
    /// Plan C (Pilot v3) Mocap + Selective IK Driver for CoffeeShop_MV_v3.unity:
    /// - Drives full-body posture/gait/singing/sitting directly from real BEAT2 mocap & Quaternius CC0 Humanoid clips.
    /// - Layers clean surgical Arm IK ONLY where hands interact with Carafe handle, Cup1 saucer rim, or ServingTray underside.
    /// - Enforces true human saccade gaze with full downward look range (-12..+22 deg), 5-substep damped SpringBone skirt physics,
    ///   and sit-gated cushion colliders so standing skirt never explodes.
    /// - Never moves scene spotlights (fixed motivated warm cafe lighting).
    /// </summary>
    public class CoffeePilotDriverV3
    {
        public const float DefaultRootOffsetBelowFloor = 0.0303f;
        public const float FootSoleOffsetY = 0.1069f;

        public GameObject linGo;
        public Animator anim;
        public Vrm10Instance vrm;
        public SkinnedMeshRenderer faceSmr, bodySmr;
        public CoffeeLightRig lightRig;
        public Transform carafeTr, carafeSpoutTr, streamArcTr, trayTr, cup1Tr, cup2Tr;
        public Transform p3Root, p3Body, p3Head, p3ArmL, p3ForeL, p3ArmR, p3ForeR;

        public readonly Dictionary<HumanBodyBones, Transform> bones = new Dictionary<HumanBodyBones, Transform>();
        readonly Dictionary<HumanBodyBones, Vector3> restLocalPos = new Dictionary<HumanBodyBones, Vector3>();
        readonly Dictionary<HumanBodyBones, Quaternion> restLocalRot = new Dictionary<HumanBodyBones, Quaternion>();
        readonly Dictionary<string, BakedClipData> clips = new Dictionary<string, BakedClipData>();

        bool backedUp;
        Vector3 savedLinPos;
        Quaternion savedLinRot;
        readonly Dictionary<Transform, (Vector3 pos, Quaternion rot)> savedBoneState = new Dictionary<Transform, (Vector3, Quaternion)>();
        readonly Dictionary<SkinnedMeshRenderer, bool> savedForceRecalc = new Dictionary<SkinnedMeshRenderer, bool>();
        readonly Dictionary<Transform, (Vector3 pos, Quaternion rot, Vector3 scale, bool active)> savedProps = new Dictionary<Transform, (Vector3, Quaternion, Vector3, bool)>();
        float[] savedFaceWeights;
        Vrm10Instance.UpdateTypes savedVrmUpdateType;
        CoffeeLightingState savedLightState;

        readonly List<GameObject> tempColliderObjects = new List<GameObject>();
        readonly List<VRM10SpringBoneColliderGroup> tempAddedGroups = new List<VRM10SpringBoneColliderGroup>();
        Transform seatColHostTr;
        Transform tableColHostTr;

        readonly int[] bsMouth = new int[6];
        int bsBlinkL = -1, bsBlinkR = -1, bsBrwJoy = -1, bsBrwSorrow = -1;
        int bsEyeFun = -1, bsEyeJoy = -1, bsEyeSorrow = -1, bsMthFun = -1, bsMthJoy = -1, bsMthSorrow = -1;
        float prevEyeYaw, prevEyePitch;
        bool hasPrevEye;
        int lastAppliedFrame = -9999;
        Vector3 lastRootPos;
        public float lastEyeYawDeg { get; private set; }
        public float lastEyePitchDeg { get; private set; }
        public Vector3 lastLiveHandLTarget { get; private set; }
        public Vector3 lastLiveHandRTarget { get; private set; }

        public void BindScene()
        {
            linGo = GameObject.Find("Lin_Front") ?? throw new InvalidOperationException("Lin_Front not found");
            anim = linGo.GetComponent<Animator>() ?? throw new InvalidOperationException("Lin Animator missing");
            vrm = linGo.GetComponent<Vrm10Instance>() ?? throw new InvalidOperationException("Lin Vrm10Instance missing");
            lightRig = UnityEngine.Object.FindFirstObjectByType<CoffeeLightRig>(FindObjectsInactive.Include);
            if (lightRig != null) lightRig.BindSceneRefs();

            foreach (var smr in linGo.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.name == "Face") faceSmr = smr;
                else if (smr.name == "Body") bodySmr = smr;
            }
            CacheBlendshapeIndices();

            carafeTr = GameObject.Find("CoffeeCarafe")?.transform;
            carafeSpoutTr = GameObject.Find("CarafeSpoutPivot")?.transform;
            streamArcTr = GameObject.Find("CoffeeStreamArc")?.transform ?? lightRig?.coffeeStream;
            trayTr = lightRig?.servingTray ?? GameObject.Find("ServingTray")?.transform;
            cup1Tr = lightRig?.cup1Saucer ?? GameObject.Find("Cup1_Saucer")?.transform;
            cup2Tr = lightRig?.cup2Saucer ?? GameObject.Find("Cup2_Saucer")?.transform;

            var p3 = GameObject.Find("Paper_P3");
            if (p3 != null)
            {
                p3Root = p3.transform;
                p3Body = p3Root.Find("Body");
                p3Head = p3Body != null ? p3Body.Find("Head") : null;
                p3ArmL = p3Body != null ? p3Body.Find("ArmL") : null;
                p3ForeL = p3ArmL != null ? p3ArmL.Find("ForeL") : null;
                p3ArmR = p3Body != null ? p3Body.Find("ArmR") : null;
                p3ForeR = p3ArmR != null ? p3ArmR.Find("ForeR") : null;
            }

            var skelMap = new Dictionary<string, SkeletonBone>();
            foreach (var sk in anim.avatar.humanDescription.skeleton) skelMap[sk.name] = sk;
            bones.Clear(); restLocalPos.Clear(); restLocalRot.Clear();
            foreach (HumanBodyBones hb in Enum.GetValues(typeof(HumanBodyBones)))
            {
                if (hb == HumanBodyBones.LastBone) continue;
                var t = anim.GetBoneTransform(hb);
                if (t == null) continue;
                bones[hb] = t;
                if (skelMap.TryGetValue(t.name, out var sk)) { restLocalPos[hb] = sk.position; restLocalRot[hb] = sk.rotation; }
                else { restLocalPos[hb] = t.localPosition; restLocalRot[hb] = t.localRotation; }
            }

            LoadClipLibrary();
        }

        void LoadClipLibrary()
        {
            clips.Clear();
            void TryLoad(string path, string keyOverride = null)
            {
                if (!File.Exists(path)) return;
                var c = JsonUtility.FromJson<BakedClipData>(File.ReadAllText(path));
                if (c == null || c.count < 2) return;
                c.boneIndex = new Dictionary<int, int>();
                for (int i = 0; i < c.bones.Length; i++) c.boneIndex[c.bones[i]] = i;
                c.p0 = new Vector3(c.pos[0], c.pos[1], c.pos[2]);
                clips[keyOverride ?? c.name] = c;
            }
            string ualDir = System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath, "..", "..", "work/pilot/clips"));
            if (Directory.Exists(ualDir))
                foreach (var fp in Directory.GetFiles(ualDir, "*.json")) TryLoad(fp);
            string b2Dir = System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath, "..", "..", "unity/Assets/MV/Data/Clips"));
            if (Directory.Exists(b2Dir))
            {
                TryLoad(Path.Combine(b2Dir, "b2_talk.json"), "b2_talk");
                TryLoad(Path.Combine(b2Dir, "b2_sad.json"), "b2_sad");
                TryLoad(Path.Combine(b2Dir, "b2_c0.json"), "b2_c0");
            }
        }

        void CacheBlendshapeIndices()
        {
            if (faceSmr == null || faceSmr.sharedMesh == null) return;
            var m = faceSmr.sharedMesh;
            int FindBS(string sub)
            {
                for (int i = 0; i < m.blendShapeCount; i++)
                    if (m.GetBlendShapeName(i).Equals(sub, StringComparison.OrdinalIgnoreCase)) return i;
                return -1;
            }
            bsMouth[0] = FindBS("Fcl_MTH_A");
            bsMouth[1] = FindBS("Fcl_MTH_I");
            bsMouth[2] = FindBS("Fcl_MTH_U");
            bsMouth[3] = FindBS("Fcl_MTH_E");
            bsMouth[4] = FindBS("Fcl_MTH_O");
            bsMouth[5] = FindBS("Fcl_MTH_Close");
            bsBlinkL = FindBS("Fcl_EYE_Close_L");
            bsBlinkR = FindBS("Fcl_EYE_Close_R");
            bsBrwJoy = FindBS("Fcl_BRW_Joy");
            bsBrwSorrow = FindBS("Fcl_BRW_Sorrow");
            bsEyeFun = FindBS("Fcl_EYE_Fun");
            bsEyeJoy = FindBS("Fcl_EYE_Joy");
            bsEyeSorrow = FindBS("Fcl_EYE_Sorrow");
            bsMthFun = FindBS("Fcl_MTH_Fun");
            bsMthJoy = FindBS("Fcl_MTH_Joy");
            bsMthSorrow = FindBS("Fcl_MTH_Sorrow");
        }

        public void BackupState()
        {
            if (backedUp) return;
            savedLinPos = linGo.transform.position;
            savedLinRot = linGo.transform.rotation;
            savedBoneState.Clear();
            foreach (var tr in linGo.GetComponentsInChildren<Transform>(true))
                savedBoneState[tr] = (tr.localPosition, tr.localRotation);
            if (faceSmr != null && faceSmr.sharedMesh != null)
            {
                savedFaceWeights = new float[faceSmr.sharedMesh.blendShapeCount];
                for (int i = 0; i < savedFaceWeights.Length; i++) savedFaceWeights[i] = faceSmr.GetBlendShapeWeight(i);
            }
            savedVrmUpdateType = vrm.UpdateType;
            void SaveProp(Transform tr)
            {
                if (tr != null && !savedProps.ContainsKey(tr))
                    savedProps[tr] = (tr.localPosition, tr.localRotation, tr.localScale, tr.gameObject.activeSelf);
            }
            SaveProp(carafeTr); SaveProp(carafeSpoutTr); SaveProp(streamArcTr);
            SaveProp(trayTr); SaveProp(cup1Tr); SaveProp(cup2Tr);
            if (lightRig != null)
            {
                SaveProp(lightRig.cup1FillDisc);
                SaveProp(lightRig.cup2FillDisc);
                savedLightState = lightRig.currentState;
            }
            SaveProp(p3Body); SaveProp(p3Head); SaveProp(p3ArmL); SaveProp(p3ForeL); SaveProp(p3ArmR); SaveProp(p3ForeR);
            backedUp = true;
        }

        public void SetupSkirtPhysicsV3()
        {
            TeardownSkirtPhysicsV3();
            vrm.UpdateType = Vrm10Instance.UpdateTypes.None;

            savedForceRecalc.Clear();
            foreach (var smr in linGo.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                savedForceRecalc[smr] = smr.forceMatrixRecalculationPerRender;
                smr.forceMatrixRecalculationPerRender = true;
            }

            // Tight cushion-hugging colliders hosted on a movable transform that rises into place ONLY when sitting!
            // While standing (seat_collider_w == 0), host sits 1.2m below floor so it NEVER blasts standing skirt!
            var host = new GameObject("__TempPilotV3SeatColliders");
            seatColHostTr = host.transform;
            seatColHostTr.position = new Vector3(0f, -1.5f, 0f);
            tempColliderObjects.Add(host);

            var seatCg = host.AddComponent<VRM10SpringBoneColliderGroup>();
            seatCg.Name = "PilotV3SeatTight";
            void AddCap(Vector3 a, Vector3 b, float r)
            {
                var c = host.AddComponent<VRM10SpringBoneCollider>();
                c.ColliderType = VRM10SpringBoneColliderTypes.Capsule;
                c.Offset = a; c.Tail = b; c.Radius = r;
                seatCg.Colliders.Add(c);
            }
            // Cushion surface sits at -6.2808. Compact 3-row capsules (r=0.18m, top at -6.266, X>=5.06) active ONLY when sitting!
            float cy = -6.2808f + 0.014f - 0.18f;
            AddCap(new Vector3(5.06f, cy, -4.52f), new Vector3(5.06f, cy, -3.40f), 0.18f);
            AddCap(new Vector3(5.24f, cy, -4.52f), new Vector3(5.24f, cy, -3.40f), 0.18f);
            AddCap(new Vector3(5.42f, cy, -4.52f), new Vector3(5.42f, cy, -3.40f), 0.18f);

            // Separate tabletop CEILING collider that descends from ABOVE (+1.5m -> 0) when sitting so it pushes front skirt DOWN under the table, NEVER flipping it up!
            var tblHost = new GameObject("__TempPilotV3TableCeilingCollider");
            tableColHostTr = tblHost.transform;
            tableColHostTr.position = new Vector3(0f, +1.5f, 0f);
            tempColliderObjects.Add(tblHost);
            var tblCg = tblHost.AddComponent<VRM10SpringBoneColliderGroup>();
            tblCg.Name = "PilotV3TableCeiling";
            void AddTblCap(Vector3 a, Vector3 b, float r)
            {
                var c = tblHost.AddComponent<VRM10SpringBoneCollider>();
                c.ColliderType = VRM10SpringBoneColliderTypes.Capsule;
                c.Offset = a; c.Tail = b; c.Radius = r;
                tblCg.Colliders.Add(c);
            }
            // Bottom of capsule sits at SE_TABLE_TOP_Y - 0.025 (-6.0488) -> presses front skirt gently under wooden tabletop
            float ty = -6.0238f - 0.025f + 0.12f;
            AddTblCap(new Vector3(4.62f, ty, -4.55f), new Vector3(4.62f, ty, -3.55f), 0.12f);
            AddTblCap(new Vector3(4.80f, ty, -4.55f), new Vector3(4.80f, ty, -3.55f), 0.12f);

            tempAddedGroups.Add(seatCg);
            tempAddedGroups.Add(tblCg);
            if (!vrm.SpringBone.ColliderGroups.Contains(seatCg)) vrm.SpringBone.ColliderGroups.Add(seatCg);
            if (!vrm.SpringBone.ColliderGroups.Contains(tblCg)) vrm.SpringBone.ColliderGroups.Add(tblCg);
            foreach (var sp in vrm.SpringBone.Springs)
            {
                if (sp.Name != null && sp.Name.IndexOf("Skirt", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (!sp.ColliderGroups.Contains(seatCg)) sp.ColliderGroups.Add(seatCg);
                    if (!sp.ColliderGroups.Contains(tblCg)) sp.ColliderGroups.Add(tblCg);
                }
            }
            vrm.Runtime.ReconstructSpringBone();
        }

        public void TeardownSkirtPhysicsV3()
        {
            bool had = tempAddedGroups.Count > 0;
            if (vrm != null && vrm.SpringBone != null)
            {
                foreach (var g in tempAddedGroups)
                {
                    if (g == null) continue;
                    vrm.SpringBone.ColliderGroups.Remove(g);
                    foreach (var sp in vrm.SpringBone.Springs) sp.ColliderGroups.Remove(g);
                }
            }
            tempAddedGroups.Clear();
            if (had && vrm != null && vrm.Runtime != null) vrm.Runtime.ReconstructSpringBone();
            foreach (var go in tempColliderObjects) if (go != null) UnityEngine.Object.DestroyImmediate(go);
            tempColliderObjects.Clear();
            seatColHostTr = null;
            tableColHostTr = null;
        }

        public void RestoreState()
        {
            if (!backedUp) return;
            TeardownSkirtPhysicsV3();
            foreach (var kv in savedBoneState) { if (kv.Key != null) { kv.Key.localPosition = kv.Value.pos; kv.Key.localRotation = kv.Value.rot; } }
            if (linGo != null) { linGo.transform.position = savedLinPos; linGo.transform.rotation = savedLinRot; }
            if (faceSmr != null && savedFaceWeights != null)
                for (int i = 0; i < savedFaceWeights.Length; i++) faceSmr.SetBlendShapeWeight(i, savedFaceWeights[i]);
            foreach (var kv in savedProps)
            {
                if (kv.Key == null) continue;
                kv.Key.localPosition = kv.Value.pos; kv.Key.localRotation = kv.Value.rot;
                kv.Key.localScale = kv.Value.scale; kv.Key.gameObject.SetActive(kv.Value.active);
            }
            if (lightRig != null) lightRig.ApplyState(savedLightState);
            if (vrm != null)
            {
                vrm.UpdateType = savedVrmUpdateType;
                vrm.Runtime.ReconstructSpringBone();
                vrm.Runtime.SpringBone.RestoreInitialTransform();
            }
            foreach (var kv in savedForceRecalc) if (kv.Key != null) kv.Key.forceMatrixRecalculationPerRender = kv.Value;
            savedForceRecalc.Clear();
            backedUp = false;
        }

        public void ResetToTPose()
        {
            foreach (var kv in bones)
            {
                if (kv.Value == null) continue;
                kv.Value.localPosition = restLocalPos[kv.Key];
                kv.Value.localRotation = restLocalRot[kv.Key];
            }
        }

        static Vector3 V3(float[] a) => new Vector3(a[0], a[1], a[2]);
        static Quaternion QAt(float[] rot, int o) => new Quaternion(rot[o], rot[o + 1], rot[o + 2], rot[o + 3]);

        static bool SampleClipBone(BakedClipData c, float t, HumanBodyBones b, out Quaternion q)
        {
            q = Quaternion.identity;
            if (c == null || !c.boneIndex.TryGetValue((int)b, out int k)) return false;
            float f = Mathf.Clamp(t * c.fps, 0f, c.count - 1);
            int i = (int)f, j = Math.Min(i + 1, c.count - 1);
            int nb = c.bones.Length;
            q = Quaternion.Slerp(QAt(c.rot, (i * nb + k) * 4), QAt(c.rot, (j * nb + k) * 4), f - i);
            return true;
        }

        static Vector3 SampleClipHipsPos(BakedClipData c, float t)
        {
            if (c == null) return new Vector3(0f, 0.945f, 0f);
            float f = Mathf.Clamp(t * c.fps, 0f, c.count - 1);
            int i = (int)f, j = Math.Min(i + 1, c.count - 1);
            Vector3 pa = new Vector3(c.pos[i * 3], c.pos[i * 3 + 1], c.pos[i * 3 + 2]);
            Vector3 pb = new Vector3(c.pos[j * 3], c.pos[j * 3 + 1], c.pos[j * 3 + 2]);
            return Vector3.Lerp(pa, pb, f - i);
        }

        static Quaternion CharDelta(Quaternion rootRot, Vector3 charEuler)
            => rootRot * Quaternion.Euler(charEuler) * Quaternion.Inverse(rootRot);

        static void AimBone(Transform bone, Transform child, Vector3 worldDir)
        {
            if (bone == null || child == null || worldDir.sqrMagnitude < 1e-10f) return;
            Vector3 cur = child.position - bone.position;
            if (cur.sqrMagnitude < 1e-10f) return;
            bone.rotation = Quaternion.FromToRotation(cur.normalized, worldDir.normalized) * bone.rotation;
        }

        void ApplyArmIKBlended(bool right, ArmMotion am, float weight)
        {
            if (weight <= 0.001f || am == null || am.pos == null) return;
            var shId = right ? HumanBodyBones.RightShoulder : HumanBodyBones.LeftShoulder;
            var upId = right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm;
            var loId = right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm;
            var haId = right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand;
            Transform sh = bones.TryGetValue(shId, out var _sh) ? _sh : null;
            Transform up = bones[upId], lo = bones[loId], ha = bones[haId];

            // Capture mocap pose before solving IK so partial blend is completely smooth
            Quaternion sh0 = sh != null ? sh.localRotation : Quaternion.identity;
            Quaternion up0 = up.localRotation, lo0 = lo.localRotation, ha0 = ha.localRotation;

            // Reset arm slightly toward neutral before 2-bone solve so pole & wrist twist are clean
            if (sh != null) sh.localRotation = restLocalRot[shId];
            up.localRotation = restLocalRot[upId];
            lo.localRotation = restLocalRot[loId];
            ha.localRotation = restLocalRot[haId];

            Vector3 target = V3(am.pos);
            Vector3 poleW = V3(am.pole).normalized;
            float a = Vector3.Distance(up.position, lo.position);
            float b = Vector3.Distance(lo.position, ha.position);
            Vector3 S = up.position;
            Vector3 st = target - S;
            float d = Mathf.Clamp(st.magnitude, 0.08f, (a + b) * 0.992f);
            Vector3 dir = st.sqrMagnitude > 1e-10f ? st.normalized : -Vector3.up;

            if (sh != null)
            {
                float lift = Mathf.Clamp01((target.y - (S.y - 0.12f)) / 0.36f) * 6.5f;
                float sgn = right ? 1f : -1f;
                sh.rotation = CharDelta(linGo.transform.rotation, new Vector3(0f, 0f, sgn * lift)) * sh.rotation;
                S = up.position;
                st = target - S;
                d = Mathf.Clamp(st.magnitude, 0.08f, (a + b) * 0.992f);
                dir = st.normalized;
            }

            float cosA = Mathf.Clamp((a * a + d * d - b * b) / (2f * a * d), -1f, 1f);
            float sinA = Mathf.Sqrt(Mathf.Max(0f, 1f - cosA * cosA));
            Vector3 perp = poleW - Vector3.Dot(poleW, dir) * dir;
            if (perp.sqrMagnitude < 1e-8f) perp = Vector3.Cross(dir, linGo.transform.right);
            perp.Normalize();

            AimBone(up, lo, a * (cosA * dir + sinA * perp));
            AimBone(lo, ha, S + dir * d - lo.position);

            // Clean world wrist orientation from fin & palm
            Vector3 f = V3(am.fin).normalized;
            Vector3 p = V3(am.palm).normalized;
            p = (p - Vector3.Dot(p, f) * f).normalized;
            Vector3 yd = -p;
            Vector3 zd = Vector3.Cross(f, yd);
            Quaternion rRoot = linGo.transform.rotation;
            Vector3 xr = rRoot * (right ? Vector3.right : Vector3.left);
            Vector3 yr = rRoot * Vector3.up;
            Vector3 zr = Vector3.Cross(xr, yr);
            ha.rotation = Quaternion.LookRotation(zd, yd) * Quaternion.Inverse(Quaternion.LookRotation(zr, yr)) * rRoot;

            // Distribute 55% forearm twist smoothly so wrist lace cuff NEVER twists or tears!
            Vector3 axis = (ha.position - lo.position).normalized;
            Quaternion rel = ha.rotation * Quaternion.Inverse(lo.rotation);
            rel.ToAngleAxis(out float ang, out Vector3 ax);
            if (ang > 180f) ang -= 360f;
            float twist = Mathf.Clamp(ang * Vector3.Dot(ax.normalized, axis), -75f, 75f);
            Quaternion keep = ha.rotation;
            lo.rotation = Quaternion.AngleAxis(twist * 0.55f, axis) * lo.rotation;
            ha.rotation = keep;

            if (weight < 0.999f)
            {
                if (sh != null) sh.localRotation = Quaternion.Slerp(sh0, sh.localRotation, weight);
                up.localRotation = Quaternion.Slerp(up0, up.localRotation, weight);
                lo.localRotation = Quaternion.Slerp(lo0, lo.localRotation, weight);
                ha.localRotation = Quaternion.Slerp(ha0, ha.localRotation, weight);
            }

            ApplyFingersBlended(right, am.curl, am.spread, weight);
        }

        void ApplyFingersBlended(bool right, float[] curl, float spread, float weight)
        {
            if (curl == null || weight <= 0.001f) return;
            float s = right ? -1f : 1f;
            int baseId = (int)(right ? HumanBodyBones.RightThumbProximal : HumanBodyBones.LeftThumbProximal);
            float[] full = { 70f, 92f, 60f };
            for (int f = 1; f < 5; f++)
            {
                float c = f < curl.Length ? curl[f] : 0.25f;
                float sp = spread * (f == 1 ? 7f : f == 2 ? 1.5f : f == 3 ? -4f : -9f);
                for (int k = 0; k < 3; k++)
                {
                    var id = (HumanBodyBones)(baseId + f * 3 + k);
                    if (!bones.TryGetValue(id, out var t) || t == null) continue;
                    Quaternion q = Quaternion.AngleAxis(s * full[k] * c, Vector3.forward);
                    if (k == 0) q = Quaternion.AngleAxis(-s * sp, Vector3.up) * q;
                    Quaternion targetRot = restLocalRot[id] * q;
                    t.localRotation = weight >= 0.999f ? targetRot : Quaternion.Slerp(t.localRotation, targetRot, weight);
                }
            }
            float tc = curl.Length > 0 ? curl[0] : 0.2f;
            var t0 = bones.GetValueOrDefault((HumanBodyBones)baseId);
            var t1 = bones.GetValueOrDefault((HumanBodyBones)(baseId + 1));
            var t2 = bones.GetValueOrDefault((HumanBodyBones)(baseId + 2));
            if (t0 != null)
            {
                Quaternion q0 = restLocalRot[(HumanBodyBones)baseId] * Quaternion.AngleAxis(s * 34f * tc, Vector3.up) * Quaternion.AngleAxis(s * 20f * tc, Vector3.forward);
                t0.localRotation = weight >= 0.999f ? q0 : Quaternion.Slerp(t0.localRotation, q0, weight);
            }
            if (t1 != null)
            {
                Quaternion q1 = restLocalRot[(HumanBodyBones)(baseId + 1)] * Quaternion.AngleAxis(s * 30f * tc, Vector3.up);
                t1.localRotation = weight >= 0.999f ? q1 : Quaternion.Slerp(t1.localRotation, q1, weight);
            }
            if (t2 != null)
            {
                Quaternion q2 = restLocalRot[(HumanBodyBones)(baseId + 2)] * Quaternion.AngleAxis(s * 42f * tc, Vector3.up);
                t2.localRotation = weight >= 0.999f ? q2 : Quaternion.Slerp(t2.localRotation, q2, weight);
            }
        }

        public void ApplyFrame(PilotFrameV3 pf, float floorY, bool stepSpringBone = true)
        {
            // 1. Place Root & Reset to T-pose
            Vector3 rootPos = new Vector3(pf.root_pos[0], floorY - DefaultRootOffsetBelowFloor, pf.root_pos[2]);
            Quaternion rootRot = Quaternion.Euler(0f, pf.root_yaw, 0f);
            linGo.transform.position = rootPos;
            linGo.transform.rotation = rootRot;
            ResetToTPose();

            // 2. Apply Real Mocap / Humanoid Base Clips (clip_a -> clip_b smooth Slerp)
            clips.TryGetValue(pf.clip_a ?? "ual_idle", out var cA);
            BakedClipData cB = null;
            if (!string.IsNullOrEmpty(pf.clip_b) && pf.clip_blend > 0.001f) clips.TryGetValue(pf.clip_b, out cB);
            float bw = cB != null ? Mathf.Clamp01(pf.clip_blend) : 0f;

            var hips = bones[HumanBodyBones.Hips];
            Vector3 hpA = SampleClipHipsPos(cA, pf.clip_a_t);
            // Keep clip's organic lateral sway X & bob Y while anchoring travel to rootPos!
            hpA.x -= (cA != null ? cA.p0.x : 0f);
            hpA.z -= (cA != null ? cA.p0.z : 0f);
            Vector3 hp = hpA;
            if (cB != null)
            {
                Vector3 hpB = SampleClipHipsPos(cB, pf.clip_b_t);
                hpB.x -= cB.p0.x;
                hpB.z -= cB.p0.z;
                hp = Vector3.Lerp(hpA, hpB, bw);
            }
            // Dampen lateral/fore-aft hips drift gently during b2_talk so she stays centered behind bar
            if (cA != null && cA.name.StartsWith("b2_") && bw < 0.5f)
            {
                hp.x *= 0.35f;
                hp.z *= 0.25f;
                hp.y = 0.955f + (hp.y - 0.875f) * 0.45f;
            }
            Vector3 worldHips = rootPos + rootRot * hp;
            if (pf.clip_hips_y_weight > 0.001f && pf.clip_hips_y_override > -50f)
                worldHips.y = Mathf.Lerp(worldHips.y, pf.clip_hips_y_override, Mathf.Clamp01(pf.clip_hips_y_weight));
            hips.position = worldHips;

            foreach (var kv in bones)
            {
                var hb = kv.Key;
                if (hb == HumanBodyBones.LeftEye || hb == HumanBodyBones.RightEye || hb == HumanBodyBones.Jaw) continue;
                bool hasA = SampleClipBone(cA, pf.clip_a_t, hb, out var qA);
                Quaternion qB = Quaternion.identity;
                bool hasB = cB != null && SampleClipBone(cB, pf.clip_b_t, hb, out qB);
                if (!hasA && !hasB) continue;
                Quaternion q = hasA && hasB ? Quaternion.Slerp(qA, qB, bw) : (hasA ? qA : qB);
                if (hb == HumanBodyBones.Hips)
                {
                    // For b2_talk, keep pelvis upright & centered to bar facing while keeping organic swing
                    if (cA != null && cA.name.StartsWith("b2_") && bw < 0.5f)
                        q = Quaternion.Slerp(Quaternion.identity, q, 0.55f);
                    kv.Value.rotation = rootRot * q;
                }
                else
                {
                    kv.Value.localRotation = q;
                }
            }

            // Auto-ground standing/walking clips so lowest foot sole never sinks below floorY (keeps seated feet natural)
            if (pf.seat_collider_w < 0.3f && bones.TryGetValue(HumanBodyBones.LeftFoot, out var lf) && bones.TryGetValue(HumanBodyBones.RightFoot, out var rf))
            {
                float minFootY = Mathf.Min(lf.position.y, rf.position.y);
                float wantMinFootY = floorY + FootSoleOffsetY;
                float dy = wantMinFootY - minFootY;
                if (Mathf.Abs(dy) < 0.14f) hips.position += Vector3.up * dy;
            }

            // 3. Additive organic torso & head aim adjustments on top of real mocap
            if (pf.torso_add != null)
            {
                Vector3 ta = V3(pf.torso_add);
                if (ta.sqrMagnitude > 1e-5f)
                {
                    bones[HumanBodyBones.Spine].rotation = CharDelta(rootRot, ta * 0.25f) * bones[HumanBodyBones.Spine].rotation;
                    bones[HumanBodyBones.Chest].rotation = CharDelta(rootRot, ta * 0.40f) * bones[HumanBodyBones.Chest].rotation;
                    bones[HumanBodyBones.UpperChest].rotation = CharDelta(rootRot, ta * 0.35f) * bones[HumanBodyBones.UpperChest].rotation;
                }
            }
            if (pf.head_add != null)
            {
                Vector3 ha = V3(pf.head_add);
                if (ha.sqrMagnitude > 1e-5f)
                {
                    bones[HumanBodyBones.Neck].rotation = CharDelta(rootRot, ha * 0.38f) * bones[HumanBodyBones.Neck].rotation;
                    bones[HumanBodyBones.Head].rotation = CharDelta(rootRot, ha * 0.62f) * bones[HumanBodyBones.Head].rotation;
                }
            }

            // 3b. Head-Led Gaze Alignment (Head + Neck carry 80% of target turn so eyes stay centered & focused, NEVER slammed into socket corners!)
            if (pf.head_aim_w > 0.001f && pf.gaze_tgt != null && bones.TryGetValue(HumanBodyBones.Head, out var headBone) && bones.TryGetValue(HumanBodyBones.Neck, out var neckBone))
            {
                Vector3 eyeApprox = headBone.position + headBone.up * 0.08f + headBone.forward * 0.07f;
                Vector3 toTgt = V3(pf.gaze_tgt) - eyeApprox;
                if (toTgt.sqrMagnitude > 1e-4f)
                {
                    Vector3 refUp = bones.TryGetValue(HumanBodyBones.UpperChest, out var uc) ? uc.up : Vector3.up;
                    Vector3 refFwd = uc != null ? uc.forward : rootRot * Vector3.forward;
                    Vector3 refRight = Vector3.Cross(refUp, refFwd).normalized;
                    Vector3 d = toTgt.normalized;
                    float tgtYaw = Mathf.Atan2(Vector3.Dot(d, refRight), Mathf.Max(0.15f, Vector3.Dot(d, refFwd))) * Mathf.Rad2Deg;
                    float tgtPitch = -Mathf.Asin(Mathf.Clamp(Vector3.Dot(d, refUp), -0.75f, 0.55f)) * Mathf.Rad2Deg;
                    tgtYaw = Mathf.Clamp(tgtYaw, -26f, 26f);
                    tgtPitch = Mathf.Clamp(tgtPitch, -14f, 24f);
                    Quaternion refBasis = Quaternion.LookRotation(refFwd, refUp);
                    Quaternion wantHeadWorld = refBasis * Quaternion.Euler(tgtPitch, tgtYaw, 0f);
                    Quaternion wantNeckWorld = refBasis * Quaternion.Euler(tgtPitch * 0.40f, tgtYaw * 0.40f, 0f);
                    float hw = Mathf.Clamp01(pf.head_aim_w);
                    neckBone.rotation = Quaternion.Slerp(neckBone.rotation, wantNeckWorld, hw * 0.55f);
                    headBone.rotation = Quaternion.Slerp(headBone.rotation, wantHeadWorld, hw);
                }
            }

            // 4a. Live Chest-Attached Tray Drive (keeps tray riding organically with torso through walk & ual_sit_enter -> ZERO 180deg zombie arms!)
            Vector3 liveTrayPos = (pf.tray != null && pf.tray.pos != null) ? V3(pf.tray.pos) : Vector3.zero;
            float liveTrayYaw = pf.tray != null ? pf.tray.yaw : 0f;
            if (pf.tray_attach_chest > 0.001f && pf.tray_chest_offset != null && pf.tray_chest_offset.Length >= 3 && bones.TryGetValue(HumanBodyBones.Chest, out var chestBone))
            {
                Vector3 rFwd = rootRot * Vector3.forward;
                Vector3 rRight = rootRot * Vector3.right;
                Vector3 chestBased = chestBone.position
                    + rFwd * pf.tray_chest_offset[0]
                    + Vector3.up * pf.tray_chest_offset[1]
                    + rRight * pf.tray_chest_offset[2];
                // While sitting in S35, keep chest-attached tray strictly >= 9.5cm ABOVE SE tabletop (-6.0238) so tray NEVER dips into wood!
                if (pf.t >= 126.60f) chestBased.y = Mathf.Max(chestBased.y, -5.928f);
                liveTrayPos = Vector3.Lerp(liveTrayPos, chestBased, Mathf.Clamp01(pf.tray_attach_chest));
            }
            if (trayTr != null && pf.tray != null)
            {
                trayTr.position = liveTrayPos;
                trayTr.rotation = Quaternion.Euler(0f, liveTrayYaw, 0f);
            }

            // Synthesize live tray-cradle arm targets from liveTrayPos whenever tray_use_live_ik > 0!
            ArmMotion effArmL = pf.armL;
            ArmMotion effArmR = pf.armR;
            if (pf.tray_use_live_ik > 0.001f && pf.tray != null)
            {
                float ry = liveTrayYaw * Mathf.Deg2Rad;
                Vector3 zAx = new Vector3(Mathf.Sin(ry), 0f, Mathf.Cos(ry));
                Vector3 xAx = new Vector3(Mathf.Cos(ry), 0f, -Mathf.Sin(ry));
                float gs = Mathf.Clamp01(pf.tray_grip_side);
                // gs=0: flat supportive palms strictly UNDER wooden bottom (y=-0.032, edge=0.148);
                // gs=1: fingers slide smoothly to OUTER side rims (y=+0.024, edge=0.180, backOff=+0.045) -> 100% clear of Cup2 & tabletop!
                float edgeD = Mathf.Lerp(0.148f, 0.180f, gs);
                float wy = Mathf.Lerp(-0.032f, 0.024f, gs);
                float backOff = Mathf.Lerp(0.016f, 0.045f, gs);
                Vector3 pL = liveTrayPos - zAx * edgeD + xAx * backOff + Vector3.up * wy;
                Vector3 pR = liveTrayPos + zAx * edgeD + xAx * backOff + Vector3.up * wy;
                Vector3 poleL = (-zAx * 0.22f + xAx * 0.45f + Vector3.down * 0.86f).normalized;
                Vector3 poleR = (zAx * 0.22f + xAx * 0.45f + Vector3.down * 0.86f).normalized;
                Vector3 palmL = Vector3.Lerp((zAx * 0.18f + Vector3.up * 0.98f).normalized, (zAx * 0.88f + Vector3.down * 0.48f).normalized, gs).normalized;
                Vector3 palmR = Vector3.Lerp((-zAx * 0.18f + Vector3.up * 0.98f).normalized, (-zAx * 0.88f + Vector3.down * 0.48f).normalized, gs).normalized;
                Vector3 finL = (-xAx * 0.88f + zAx * Mathf.Lerp(0.47f, 0.15f, gs)).normalized;
                Vector3 finR = (-xAx * 0.88f - zAx * Mathf.Lerp(0.47f, 0.15f, gs)).normalized;
                float[] liveCurl = new[] { 0.08f + 0.14f * gs, 0.08f + 0.14f * gs, 0.10f + 0.16f * gs, 0.12f + 0.16f * gs, 0.14f + 0.18f * gs };

                float lw = Mathf.Clamp01(pf.tray_use_live_ik);
                ArmMotion BlendArm(ArmMotion baked, Vector3 lp, Vector3 lpole, Vector3 lfin, Vector3 lpalm)
                {
                    if (baked == null || baked.pos == null || lw >= 0.999f)
                        return new ArmMotion { pos = new[] { lp.x, lp.y, lp.z }, pole = new[] { lpole.x, lpole.y, lpole.z }, fin = new[] { lfin.x, lfin.y, lfin.z }, palm = new[] { lpalm.x, lpalm.y, lpalm.z }, curl = liveCurl, spread = 0.04f };
                    Vector3 bp = V3(baked.pos), bpo = V3(baked.pole), bfi = V3(baked.fin), bpa = V3(baked.palm);
                    Vector3 mp = Vector3.Lerp(bp, lp, lw);
                    Vector3 mpo = Vector3.Lerp(bpo, lpole, lw).normalized;
                    Vector3 mfi = Vector3.Lerp(bfi, lfin, lw).normalized;
                    Vector3 mpa = Vector3.Lerp(bpa, lpalm, lw).normalized;
                    float[] mc = new float[5];
                    for (int k = 0; k < 5; k++) mc[k] = Mathf.Lerp(baked.curl != null && k < baked.curl.Length ? baked.curl[k] : 0.2f, liveCurl[k], lw);
                    return new ArmMotion { pos = new[] { mp.x, mp.y, mp.z }, pole = new[] { mpo.x, mpo.y, mpo.z }, fin = new[] { mfi.x, mfi.y, mfi.z }, palm = new[] { mpa.x, mpa.y, mpa.z }, curl = mc, spread = 0.04f };
                }
                effArmL = BlendArm(pf.armL, pL, poleL, finL, palmL);
                effArmR = BlendArm(pf.armR, pR, poleR, finR, palmR);
            }
            lastLiveHandLTarget = (effArmL != null && effArmL.pos != null) ? V3(effArmL.pos) : Vector3.zero;
            lastLiveHandRTarget = (effArmR != null && effArmR.pos != null) ? V3(effArmR.pos) : Vector3.zero;

            // 4b. Selective Surgical Arm IK Overlay (0 = 100% pure mocap, 1 = clean interactive IK)
            ApplyArmIKBlended(false, effArmL, pf.ik_w_L);
            ApplyArmIKBlended(true, effArmR, pf.ik_w_R);

            // 5. Focused Subtle Eyes (Head already aims at subject via Step 3b -> eyes only make tight +/-5.5 deg micro-focus using pure Quaternion.identity neutral!)
            if (pf.f <= -24) hasPrevEye = false;
            if (bones.TryGetValue(HumanBodyBones.LeftEye, out var le) && bones.TryGetValue(HumanBodyBones.RightEye, out var re))
            {
                var head = bones[HumanBodyBones.Head];
                Vector3 eyeMid = 0.5f * (le.position + re.position);
                Vector3 wDir = (V3(pf.gaze_tgt) - eyeMid).normalized;
                Vector3 localDir = head.InverseTransformDirection(wDir);
                float coneWeight = Mathf.Clamp01((localDir.z - 0.25f) / 0.25f);
                float rawYaw = Mathf.Clamp(Mathf.Atan2(localDir.x, Mathf.Max(0.35f, localDir.z)) * Mathf.Rad2Deg, -5.5f, 5.5f) * coneWeight;
                float rawPitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(localDir.y, -0.45f, 0.30f)) * Mathf.Rad2Deg, -4.5f, 6.5f) * coneWeight;
                // Smooth realistic eye tracking (max 3.5 deg/frame -> crisp focus, ZERO jitter or corner pinning!)
                float eYaw = hasPrevEye ? prevEyeYaw + Mathf.Clamp(rawYaw - prevEyeYaw, -3.5f, 3.5f) : rawYaw;
                float ePitch = hasPrevEye ? prevEyePitch + Mathf.Clamp(rawPitch - prevEyePitch, -3.5f, 3.5f) : rawPitch;
                prevEyeYaw = eYaw; prevEyePitch = ePitch;
                lastEyeYawDeg = eYaw; lastEyePitchDeg = ePitch;
                hasPrevEye = true;
                // Apply relative to VRM10 T-pose bind rotation restLocalRot[LeftEye/RightEye] so irises ALWAYS face forward cleanly!
                Quaternion gDelta = CharDelta(head.rotation, new Vector3(ePitch, eYaw, 0f));
                le.rotation = gDelta * (head.rotation * restLocalRot[HumanBodyBones.LeftEye]);
                re.rotation = gDelta * (head.rotation * restLocalRot[HumanBodyBones.RightEye]);
            }

            // 6. Face Blendshapes (calibrated French IPA + alive brow/eye/smile expressions)
            if (faceSmr != null && faceSmr.sharedMesh != null)
            {
                int nBs = faceSmr.sharedMesh.blendShapeCount;
                for (int i = 0; i < nBs; i++) faceSmr.SetBlendShapeWeight(i, 0f);
                void SetW(int idx, float v01) { if (idx >= 0) faceSmr.SetBlendShapeWeight(idx, Mathf.Clamp01(v01) * 100f); }
                float vowelSum = pf.face.A + pf.face.I + pf.face.U + pf.face.E + pf.face.O;
                float closeWeight = vowelSum > 0.02f ? pf.face.Close : Mathf.Clamp01(pf.face.Close) * 0.18f;
                float mthAllow = 1f - Mathf.Clamp01(pf.face.Close) * 0.65f; // allow gentle closed-lip warm smile even when not singing!
                SetW(bsMouth[0], pf.face.A); SetW(bsMouth[1], pf.face.I); SetW(bsMouth[2], pf.face.U);
                SetW(bsMouth[3], pf.face.E); SetW(bsMouth[4], pf.face.O); SetW(bsMouth[5], closeWeight);
                SetW(bsBlinkL, pf.face.BlinkL); SetW(bsBlinkR, pf.face.BlinkR);
                SetW(bsBrwJoy, pf.face.Fun * 0.55f + pf.face.Joy * 0.85f);
                SetW(bsBrwSorrow, pf.face.Sorrow * 0.65f);
                SetW(bsEyeFun, pf.face.Fun * 0.50f);
                SetW(bsEyeJoy, pf.face.Joy * 0.45f);
                SetW(bsEyeSorrow, pf.face.Sorrow * 0.30f);
                SetW(bsMthFun, pf.face.Fun * 0.45f * mthAllow);
                SetW(bsMthJoy, pf.face.Joy * 0.38f * mthAllow);
                SetW(bsMthSorrow, pf.face.Sorrow * 0.20f * mthAllow);
            }

            // 7. Props: Side-Handle Gooseneck Carafe + Curved Parabolic Stream + Cup1 + ServingTray+Cup2
            if (carafeTr != null && pf.carafe != null && pf.carafe.pos != null)
            {
                carafeTr.position = V3(pf.carafe.pos);
                carafeTr.rotation = Quaternion.Euler(0f, pf.carafe.yaw, pf.carafe.tilt);
                if (carafeSpoutTr != null)
                {
                    // Exact spout tip in carafe local coords: (-0.078, 0.138, 0)
                    carafeSpoutTr.position = carafeTr.TransformPoint(new Vector3(-0.078f, 0.138f, 0f));
                    carafeSpoutTr.rotation = Quaternion.Euler(0f, pf.carafe.yaw, 0f);
                }
            }
            if (cup1Tr != null) cup1Tr.position = V3(pf.cup1.pos);
            // (trayTr already placed via live chest-attached drive in Step 4a!)
            if (lightRig != null)
            {
                lightRig.SetPourState(pf.carafe != null && pf.carafe.stream, pf.cup1.fill, pf.tray.cup2_fill);
                if (streamArcTr != null && pf.carafe != null && pf.carafe.stream && carafeSpoutTr != null)
                {
                    float surfY = cup1Tr.position.y + Mathf.Lerp(0.022f, 0.048f, pf.cup1.fill);
                    float len = Mathf.Max(0.04f, carafeSpoutTr.position.y - surfY);
                    float sc = Mathf.Clamp01(pf.carafe.stream_scale);
                    streamArcTr.localScale = new Vector3(Mathf.Lerp(0.45f, 1.0f, sc), (len / 0.220f) * sc, Mathf.Lerp(0.45f, 1.0f, sc));
                }
                // Fixed motivated café lighting ONLY — NEVER call FocusLinLights!
                lightRig.ApplyState(pf.light);
            }

            // 8. Paper_P3 smooth 12 fps on-twos reaction
            if (p3Body != null && savedProps.ContainsKey(p3Body))
            {
                Quaternion B0(Transform t) => savedProps[t].rot;
                p3Body.localRotation = B0(p3Body) * Quaternion.Euler(-pf.p3.body_pitch, 0f, 0f);
                if (p3Head != null) p3Head.localRotation = B0(p3Head) * Quaternion.Euler(-pf.p3.head_pitch, pf.p3.head_yaw, 0f);
                if (p3ArmL != null) p3ArmL.localRotation = Quaternion.Euler(pf.p3.armL_pitch, 6f, 356f);
                if (p3ForeL != null) p3ForeL.localRotation = Quaternion.Euler(pf.p3.foreL_pitch, 348f, 6f);
                if (p3ArmR != null) p3ArmR.localRotation = Quaternion.Euler(pf.p3.armR_pitch, 354f, 4f);
                if (p3ForeR != null) p3ForeR.localRotation = Quaternion.Euler(pf.p3.foreR_pitch, 12f, 354f);
            }

            // 9. Sit-gated seat & tabletop ceiling colliders + cut-safe SpringBone reset + strict zero-clip skirt clamp!
            float sw = Mathf.Clamp01(pf.seat_collider_w);
            if (seatColHostTr != null)
                seatColHostTr.position = new Vector3(0f, Mathf.Lerp(-1.5f, 0f, sw), 0f);
            if (tableColHostTr != null)
                tableColHostTr.position = new Vector3(0f, Mathf.Lerp(+1.5f, 0f, sw), 0f);
            if (stepSpringBone && vrm != null && vrm.Runtime != null && vrm.Runtime.SpringBone != null)
            {
                // Detect cut teleport (>28cm jump in 1 frame): reset & warmup SpringBone cleanly so f177-f179 NEVER flips skirt!
                bool cutJump = (lastAppliedFrame < -500) || (Mathf.Abs(pf.f - lastAppliedFrame) > 1) || (Vector3.Distance(rootPos, lastRootPos) > 0.28f);
                if (cutJump)
                {
                    vrm.Runtime.SpringBone.RestoreInitialTransform();
                    for (int w = 0; w < 15; w++)
                        vrm.Runtime.SpringBone.Process(1f / 120f);
                }
                else
                {
                    const int substeps = 5;
                    float subDt = (1f / 24f) / substeps;
                    for (int s = 0; s < substeps; s++)
                        vrm.Runtime.SpringBone.Process(subDt);
                }

                // Strict SE booth skirt geometric clearance (keeps skirt strictly ABOVE cushion & strictly OUTSIDE tabletop slab!)
                if (pf.t >= 126.60f)
                {
                    const float seCushionMinY = -6.266f;  // 1.5cm above cushion top (-6.2808)
                    const float tblEdgeX = 4.795f;        // 2cm east of SE table edge (4.775)
                    const float tblTopMaxY = -6.020f;
                    const float tblBotMinY = -6.108f;
                    foreach (var sp in vrm.SpringBone.Springs)
                    {
                        if (sp.Name == null || sp.Name.IndexOf("Skirt", StringComparison.OrdinalIgnoreCase) < 0) continue;
                        for (int j = 0; j < sp.Joints.Count - 1; j++)
                        {
                            var parentTr = sp.Joints[j]?.transform;
                            var childTr = sp.Joints[j + 1]?.transform;
                            if (parentTr == null || childTr == null) continue;
                            Vector3 cp = childTr.position;
                            Vector3 tgt = cp;
                            bool fix = false;
                            // 1) Never dip into leather bench cushion
                            if (sw > 0.1f && cp.x >= 4.95f && cp.x <= 5.65f && cp.z >= -4.55f && cp.z <= -3.35f && cp.y < seCushionMinY)
                            {
                                tgt.y = seCushionMinY;
                                fix = true;
                            }
                            // 2) While SEATED only (sw > 0.35), keep front skirt neatly beneath wooden tabletop slab — NEVER squeeze standing skirt into a bulge!
                            if (sw > 0.35f && cp.x < 4.96f && cp.z >= -4.55f && cp.z <= -3.80f && cp.y > -6.095f)
                            {
                                tgt.y = Mathf.Min(tgt.y, -6.105f);
                                fix = true;
                            }
                            if (fix) AimBone(parentTr, childTr, tgt - parentTr.position);
                        }
                    }
                }
            }
            lastAppliedFrame = pf.f;
            lastRootPos = rootPos;
        }
    }
}
