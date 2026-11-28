using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UniVRM10;
using UnityEngine;

namespace CoffeeMV
{
    #region JSON Schema Models
    [Serializable] public class ArmMotion { public float[] pos, pole, fin, palm, curl; public float spread, grip; }
    [Serializable] public class FootMotion { public float[] pos; public float yaw, pitch; }
    [Serializable] public class FaceMotion { public float A, I, U, E, O, Close, BlinkL, BlinkR, Fun, Joy, Sorrow; }
    [Serializable] public class KettleMotion { public float[] spout; public float yaw, tilt; public bool stream; }
    [Serializable] public class CupMotion { public float[] pos; public float fill; }
    [Serializable] public class TrayMotion { public float[] pos; public float yaw, cup2_fill; }
    [Serializable] public class PaperP3Motion { public float body_pitch, head_pitch, head_yaw, armL_pitch, foreL_pitch, armR_pitch, foreR_pitch; }

    [Serializable]
    public class PilotFrame
    {
        public int f;
        public float t;
        public string shot, shot2, light, light2;
        public float blend_w2, cam_focal, cam2_focal, root_yaw, hips_dy;
        public float[] cam_pos, cam_tgt, cam2_pos, cam2_tgt, root_pos, hips_rot, torso_rot, head_rot, shrug, gaze_tgt;
        public ArmMotion armL, armR;
        public FootMotion footL, footR;
        public FaceMotion face;
        public KettleMotion kettle;
        public CupMotion cup1;
        public TrayMotion tray;
        public PaperP3Motion p3;
    }

    [Serializable]
    public class PilotMotionRoot
    {
        public int fps, pre_frames, main_frames;
        public float t_start, t_end, floor_y;
        public List<PilotFrame> frames;
    }
    #endregion

    /// <summary>
    /// Deterministic frame driver for Pilot S32-S35 in CoffeeShop_MV.unity.
    /// Applies baked IK/FK human curves, French IPA blendshapes, world gaze, Spout-Pivot kettle pour,
    /// CoffeeStream scaling, 12fps Paper_P3 joints, and seated VRM10 SpringBone skirt colliders.
    /// Completely reversible via BackupState() / RestoreState() without dirtying the saved scene.
    /// </summary>
    public class CoffeePilotDriver
    {
        public const float DefaultRootOffsetBelowFloor = 0.0303f;
        public const float StandingHipsHeightAboveFloor = 0.9623f;

        public GameObject linGo;
        public Animator anim;
        public Vrm10Instance vrm;
        public SkinnedMeshRenderer faceSmr, bodySmr;
        public CoffeeLightRig lightRig;
        public Transform kettleTr, spoutPivotTr, coffeeStreamTr, trayTr, cup1Tr, cup2Tr;
        public Transform p3Root, p3Body, p3Head, p3ArmL, p3ForeL, p3ArmR, p3ForeR;

        public readonly Dictionary<HumanBodyBones, Transform> bones = new Dictionary<HumanBodyBones, Transform>();
        readonly Dictionary<HumanBodyBones, Vector3> restLocalPos = new Dictionary<HumanBodyBones, Vector3>();
        readonly Dictionary<HumanBodyBones, Quaternion> restLocalRot = new Dictionary<HumanBodyBones, Quaternion>();
        Quaternion restFootLRelRoot, restFootRRelRoot;
        Vector3 localSpoutInKettle;

        // Backup buffers
        bool backedUp;
        Vector3 savedLinPos;
        Quaternion savedLinRot;
        readonly Dictionary<Transform, (Vector3 pos, Quaternion rot)> savedBoneState = new Dictionary<Transform, (Vector3, Quaternion)>();
        readonly Dictionary<SkinnedMeshRenderer, bool> savedForceRecalc = new Dictionary<SkinnedMeshRenderer, bool>();
        float[] savedFaceWeights;
        Vrm10Instance.UpdateTypes savedVrmUpdateType;
        readonly List<GameObject> tempColliderObjects = new List<GameObject>();
        readonly List<VRM10SpringBoneColliderGroup> tempAddedGroups = new List<VRM10SpringBoneColliderGroup>();
        readonly Dictionary<Transform, (Vector3 pos, Quaternion rot, Vector3 scale, bool active)> savedProps = new Dictionary<Transform, (Vector3, Quaternion, Vector3, bool)>();
        CoffeeLightingState savedLightState;

        readonly int[] bsMouth = new int[6]; // A, I, U, E, O, Close
        int bsBlinkL = -1, bsBlinkR = -1, bsFun = -1, bsJoy = -1, bsSorrow = -1, bsBrwJoy = -1, bsBrwSorrow = -1;
        int bsEyeFun = -1, bsEyeJoy = -1, bsEyeSorrow = -1, bsMthFun = -1, bsMthJoy = -1, bsMthSorrow = -1;
        float prevEyeYaw, prevEyePitch;
        bool hasPrevEye;
        public float lastEyeYawDeg { get; private set; }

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

            kettleTr = (GameObject.Find("ElectricKettle") ?? throw new InvalidOperationException("ElectricKettle missing")).transform;
            spoutPivotTr = lightRig != null && lightRig.kettleSpoutPivot != null ? lightRig.kettleSpoutPivot : GameObject.Find("KettleSpoutPivot")?.transform;
            coffeeStreamTr = lightRig != null ? lightRig.coffeeStream : null;
            trayTr = lightRig != null && lightRig.servingTray != null ? lightRig.servingTray : GameObject.Find("ServingTray")?.transform;
            cup1Tr = lightRig != null && lightRig.cup1Saucer != null ? lightRig.cup1Saucer : GameObject.Find("Cup1_Saucer")?.transform;
            cup2Tr = lightRig != null && lightRig.cup2Saucer != null ? lightRig.cup2Saucer : GameObject.Find("Cup2_Saucer")?.transform;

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

            // Build avatar T-pose rest map strictly from avatar.humanDescription.skeleton
            var skelMap = new Dictionary<string, SkeletonBone>();
            foreach (var sk in anim.avatar.humanDescription.skeleton) skelMap[sk.name] = sk;

            bones.Clear();
            restLocalPos.Clear();
            restLocalRot.Clear();
            foreach (HumanBodyBones hb in Enum.GetValues(typeof(HumanBodyBones)))
            {
                if (hb == HumanBodyBones.LastBone) continue;
                var t = anim.GetBoneTransform(hb);
                if (t == null) continue;
                bones[hb] = t;
                if (skelMap.TryGetValue(t.name, out var sk))
                {
                    restLocalPos[hb] = sk.position;
                    restLocalRot[hb] = sk.rotation;
                }
                else
                {
                    restLocalPos[hb] = t.localPosition;
                    restLocalRot[hb] = t.localRotation;
                }
            }

            // Measure localSpoutInKettle in unscaled local coordinate (using current scene phase2 spout position)
            if (kettleTr != null && spoutPivotTr != null)
                localSpoutInKettle = kettleTr.InverseTransformPoint(spoutPivotTr.position);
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
            bsFun = FindBS("Fcl_ALL_Fun");
            bsJoy = FindBS("Fcl_ALL_Joy");
            bsSorrow = FindBS("Fcl_ALL_Sorrow");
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
                int n = faceSmr.sharedMesh.blendShapeCount;
                savedFaceWeights = new float[n];
                for (int i = 0; i < n; i++) savedFaceWeights[i] = faceSmr.GetBlendShapeWeight(i);
            }

            savedVrmUpdateType = vrm.UpdateType;

            void SaveProp(Transform tr)
            {
                if (tr != null && !savedProps.ContainsKey(tr))
                    savedProps[tr] = (tr.localPosition, tr.localRotation, tr.localScale, tr.gameObject.activeSelf);
            }
            SaveProp(kettleTr);
            SaveProp(spoutPivotTr);
            SaveProp(coffeeStreamTr);
            SaveProp(trayTr);
            SaveProp(cup1Tr);
            SaveProp(cup2Tr);
            if (lightRig != null)
            {
                SaveProp(lightRig.cup1FillDisc);
                SaveProp(lightRig.cup2FillDisc);
                if (lightRig.linKeySpot != null) SaveProp(lightRig.linKeySpot.transform);
                if (lightRig.linRimSpot != null) SaveProp(lightRig.linRimSpot.transform);
                savedLightState = lightRig.currentState;
            }
            SaveProp(p3Body); SaveProp(p3Head); SaveProp(p3ArmL); SaveProp(p3ForeL); SaveProp(p3ArmR); SaveProp(p3ForeR);

            // Compute exact T-pose restFootLRelRoot & restFootRRelRoot
            ResetToTPose();
            restFootLRelRoot = Quaternion.Inverse(linGo.transform.rotation) * bones[HumanBodyBones.LeftFoot].rotation;
            restFootRRelRoot = Quaternion.Inverse(linGo.transform.rotation) * bones[HumanBodyBones.RightFoot].rotation;

            backedUp = true;
        }

        public void SetupSkirtSpringColliders()
        {
            TeardownSkirtSpringColliders();
            vrm.UpdateType = Vrm10Instance.UpdateTypes.None;

            // Force GPU skinning matrix recalculation on every EditMode cam.Render() call!
            savedForceRecalc.Clear();
            foreach (var smr in linGo.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                savedForceRecalc[smr] = smr.forceMatrixRecalculationPerRender;
                smr.forceMatrixRecalculationPerRender = true;
            }

            // Attach static world colliders onto scene seat & table (Lin already has J_Bip_L/R_UpperLeg colliders)
            var worldColHost = new GameObject("__TempPilotSeatColliders");
            tempColliderObjects.Add(worldColHost);
            var seatCg = worldColHost.AddComponent<VRM10SpringBoneColliderGroup>();
            seatCg.Name = "PilotBoothAndTable";

            void AddCapsule(GameObject host, VRM10SpringBoneColliderGroup grp, Vector3 worldStart, Vector3 worldEnd, float r)
            {
                var col = host.AddComponent<VRM10SpringBoneCollider>();
                col.ColliderType = VRM10SpringBoneColliderTypes.Capsule;
                col.Offset = host.transform.InverseTransformPoint(worldStart);
                col.Tail = host.transform.InverseTransformPoint(worldEnd);
                col.Radius = r;
                grp.Colliders.Add(col);
            }

            // SE Booth east cushion top sits at floorY + 0.536 = -6.2808.
            // Use continuous longitudinal Capsules covering cushion & front edge so zero sphere-gap sink occurs,
            // pushing the 2cm joint radius up to -6.20m so lower hem mesh vertices drape cleanly ON TOP OF -6.2808m!
            float seatSurfaceY = -6.2808f;
            float rSeat = 0.38f;
            float cSeatY = seatSurfaceY + 0.110f - rSeat; // center -6.5508, top -6.1708 -> guarantees 0.0000m seated drape
            AddCapsule(worldColHost, seatCg, new Vector3(5.10f, cSeatY, -4.54f), new Vector3(5.10f, cSeatY, -3.36f), rSeat);
            AddCapsule(worldColHost, seatCg, new Vector3(5.30f, cSeatY, -4.54f), new Vector3(5.30f, cSeatY, -3.36f), rSeat);
            AddCapsule(worldColHost, seatCg, new Vector3(5.50f, cSeatY, -4.54f), new Vector3(5.50f, cSeatY, -3.36f), rSeat);

            // Deep table collider (center X=4.55 inside table -> strictly +X push; maxX=4.865 at tabletop Y=-6.05, 4.793 at thigh Y=-6.25)
            AddCapsule(worldColHost, seatCg, new Vector3(4.55f, -6.05f, -4.52f), new Vector3(4.55f, -6.05f, -3.84f), 0.315f);

            tempAddedGroups.Add(seatCg);
            if (!vrm.SpringBone.ColliderGroups.Contains(seatCg)) vrm.SpringBone.ColliderGroups.Add(seatCg);

            foreach (var sp in vrm.SpringBone.Springs)
            {
                if (sp.Name != null && sp.Name.IndexOf("Skirt", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (!sp.ColliderGroups.Contains(seatCg)) sp.ColliderGroups.Add(seatCg);
                }
            }
            vrm.Runtime.ReconstructSpringBone();
        }

        public void TeardownSkirtSpringColliders()
        {
            bool hadTemp = tempAddedGroups.Count > 0;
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
            if (hadTemp && vrm != null && vrm.Runtime != null)
                vrm.Runtime.ReconstructSpringBone();
            foreach (var go in tempColliderObjects)
                if (go != null) UnityEngine.Object.DestroyImmediate(go);
            tempColliderObjects.Clear();
        }

        public void RestoreState()
        {
            if (!backedUp) return;
            TeardownSkirtSpringColliders();

            foreach (var kv in savedBoneState)
            {
                if (kv.Key == null) continue;
                kv.Key.localPosition = kv.Value.pos;
                kv.Key.localRotation = kv.Value.rot;
            }
            if (linGo != null)
            {
                linGo.transform.position = savedLinPos;
                linGo.transform.rotation = savedLinRot;
            }
            if (faceSmr != null && savedFaceWeights != null)
            {
                for (int i = 0; i < savedFaceWeights.Length; i++)
                    faceSmr.SetBlendShapeWeight(i, savedFaceWeights[i]);
            }
            foreach (var kv in savedProps)
            {
                if (kv.Key == null) continue;
                kv.Key.localPosition = kv.Value.pos;
                kv.Key.localRotation = kv.Value.rot;
                kv.Key.localScale = kv.Value.scale;
                kv.Key.gameObject.SetActive(kv.Value.active);
            }
            if (lightRig != null)
                lightRig.ApplyState(savedLightState);

            if (vrm != null)
            {
                vrm.UpdateType = savedVrmUpdateType;
                vrm.Runtime.ReconstructSpringBone();
                vrm.Runtime.SpringBone.RestoreInitialTransform();
            }
            foreach (var kv in savedForceRecalc)
            {
                if (kv.Key != null) kv.Key.forceMatrixRecalculationPerRender = kv.Value;
            }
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

        static void AimBone(Transform bone, Transform child, Vector3 worldDir)
        {
            if (bone == null || child == null || worldDir.sqrMagnitude < 1e-10f) return;
            Vector3 cur = child.position - bone.position;
            if (cur.sqrMagnitude < 1e-10f) return;
            bone.rotation = Quaternion.FromToRotation(cur.normalized, worldDir.normalized) * bone.rotation;
        }

        static Quaternion CharDelta(Quaternion rootRot, Vector3 charEuler)
            => rootRot * Quaternion.Euler(charEuler) * Quaternion.Inverse(rootRot);

        void ApplyArm(bool right, ArmMotion am)
        {
            var shId = right ? HumanBodyBones.RightShoulder : HumanBodyBones.LeftShoulder;
            var upId = right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm;
            var loId = right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm;
            var haId = right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand;
            Transform sh = bones.TryGetValue(shId, out var _sh) ? _sh : null;
            Transform up = bones[upId], lo = bones[loId], ha = bones[haId];

            Vector3 target = V3(am.pos);
            Vector3 poleW = V3(am.pole).normalized;
            float a = Vector3.Distance(up.position, lo.position);
            float b = Vector3.Distance(lo.position, ha.position);
            Vector3 S = up.position;
            Vector3 st = target - S;
            float d = Mathf.Clamp(st.magnitude, 0.06f, (a + b) * 0.996f);
            Vector3 dir = st.sqrMagnitude > 1e-10f ? st.normalized : -Vector3.up;

            // Gentle automatic shoulder lift when raising hand high
            if (sh != null)
            {
                float lift = Mathf.Clamp01((target.y - (S.y - 0.15f)) / 0.35f) * 8f;
                float sgn = right ? 1f : -1f;
                sh.rotation = CharDelta(linGo.transform.rotation, new Vector3(0f, 0f, sgn * lift)) * sh.rotation;
                S = up.position;
                st = target - S;
                d = Mathf.Clamp(st.magnitude, 0.06f, (a + b) * 0.996f);
                dir = st.normalized;
            }

            float cosA = Mathf.Clamp((a * a + d * d - b * b) / (2f * a * d), -1f, 1f);
            float sinA = Mathf.Sqrt(Mathf.Max(0f, 1f - cosA * cosA));
            Vector3 perp = poleW - Vector3.Dot(poleW, dir) * dir;
            if (perp.sqrMagnitude < 1e-8f) perp = Vector3.Cross(dir, linGo.transform.right);
            perp.Normalize();

            AimBone(up, lo, a * (cosA * dir + sinA * perp));
            AimBone(lo, ha, S + dir * d - lo.position);

            // Wrist orientation from fin & palm in world space (exactly matching GestureRig T-pose orientation)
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

            // Distribute 50% twist to forearm so wrist doesn't pinch
            Vector3 axis = (ha.position - lo.position).normalized;
            Quaternion rel = ha.rotation * Quaternion.Inverse(lo.rotation);
            rel.ToAngleAxis(out float ang, out Vector3 ax);
            if (ang > 180f) ang -= 360f;
            float twist = ang * Vector3.Dot(ax.normalized, axis);
            Quaternion keep = ha.rotation;
            lo.rotation = Quaternion.AngleAxis(twist * 0.5f, axis) * lo.rotation;
            ha.rotation = keep;

            ApplyFingers(right, am.curl, am.spread);
        }

        void ApplyFingers(bool right, float[] curl, float spread)
        {
            float s = right ? -1f : 1f;
            int baseId = (int)(right ? HumanBodyBones.RightThumbProximal : HumanBodyBones.LeftThumbProximal);
            float[] full = { 72f, 95f, 62f };
            for (int f = 1; f < 5; f++)
            {
                float c = f < curl.Length ? curl[f] : 0.25f;
                float sp = spread * (f == 1 ? 9f : f == 2 ? 2f : f == 3 ? -5f : -12f);
                for (int k = 0; k < 3; k++)
                {
                    var id = (HumanBodyBones)(baseId + f * 3 + k);
                    if (!bones.TryGetValue(id, out var t) || t == null) continue;
                    Quaternion q = Quaternion.AngleAxis(s * full[k] * c, Vector3.forward);
                    if (k == 0) q = Quaternion.AngleAxis(-s * sp, Vector3.up) * q;
                    t.localRotation = restLocalRot[id] * q;
                }
            }
            float tc = curl.Length > 0 ? curl[0] : 0.2f;
            var t0 = bones.GetValueOrDefault((HumanBodyBones)baseId);
            var t1 = bones.GetValueOrDefault((HumanBodyBones)(baseId + 1));
            var t2 = bones.GetValueOrDefault((HumanBodyBones)(baseId + 2));
            if (t0 != null) t0.localRotation = restLocalRot[(HumanBodyBones)baseId] * Quaternion.AngleAxis(s * 38f * tc, Vector3.up) * Quaternion.AngleAxis(s * 22f * tc, Vector3.forward);
            if (t1 != null) t1.localRotation = restLocalRot[(HumanBodyBones)(baseId + 1)] * Quaternion.AngleAxis(s * 34f * tc, Vector3.up);
            if (t2 != null) t2.localRotation = restLocalRot[(HumanBodyBones)(baseId + 2)] * Quaternion.AngleAxis(s * 48f * tc, Vector3.up);
        }

        void ApplyLeg(bool right, FootMotion fm)
        {
            var upId = right ? HumanBodyBones.RightUpperLeg : HumanBodyBones.LeftUpperLeg;
            var loId = right ? HumanBodyBones.RightLowerLeg : HumanBodyBones.LeftLowerLeg;
            var ftId = right ? HumanBodyBones.RightFoot : HumanBodyBones.LeftFoot;
            Transform up = bones[upId], lo = bones[loId], ft = bones[ftId];

            Vector3 target = V3(fm.pos);
            float a = Vector3.Distance(up.position, lo.position);
            float b = Vector3.Distance(lo.position, ft.position);
            Vector3 S = up.position;
            Vector3 st = target - S;
            float d = Mathf.Clamp(st.magnitude, 0.12f, (a + b) * 0.996f);
            Vector3 dir = st.normalized;
            float cosA = Mathf.Clamp((a * a + d * d - b * b) / (2f * a * d), -1f, 1f);
            float sinA = Mathf.Sqrt(Mathf.Max(0f, 1f - cosA * cosA));
            Vector3 pole = bones[HumanBodyBones.Hips].rotation * Vector3.forward + linGo.transform.right * (right ? 0.08f : -0.08f);
            Vector3 perp = (pole - Vector3.Dot(pole, dir) * dir).normalized;
            AimBone(up, lo, a * (cosA * dir + sinA * perp));
            AimBone(lo, ft, S + dir * d - lo.position);

            Quaternion restRel = right ? restFootRRelRoot : restFootLRelRoot;
            Quaternion yawRot = Quaternion.Euler(0f, fm.yaw, 0f);
            Vector3 pitchAxis = yawRot * Vector3.right;
            ft.rotation = Quaternion.AngleAxis(fm.pitch, pitchAxis) * yawRot * restRel;
        }

        public void ApplyFrame(PilotFrame pf, float floorY, bool stepSpringBone = true)
        {
            // 1. Root + Pure T-pose baseline
            Vector3 rootPos = new Vector3(pf.root_pos[0], floorY - DefaultRootOffsetBelowFloor, pf.root_pos[2]);
            Quaternion rootRot = Quaternion.Euler(0f, pf.root_yaw, 0f);
            linGo.transform.position = rootPos;
            linGo.transform.rotation = rootRot;
            ResetToTPose();

            // 2. Hips position & rotation (hips_dy applied cleanly along world Y)
            var hips = bones[HumanBodyBones.Hips];
            hips.position = new Vector3(pf.root_pos[0], floorY + StandingHipsHeightAboveFloor + pf.hips_dy, pf.root_pos[2]);
            hips.rotation = CharDelta(rootRot, V3(pf.hips_rot)) * hips.rotation;

            // 3. Torso chain (Spine 0.25 / Chest 0.40 / UpperChest 0.35) & Shoulder shrug
            Vector3 tr = V3(pf.torso_rot);
            bones[HumanBodyBones.Spine].rotation = CharDelta(rootRot, tr * 0.25f) * bones[HumanBodyBones.Spine].rotation;
            bones[HumanBodyBones.Chest].rotation = CharDelta(rootRot, tr * 0.40f) * bones[HumanBodyBones.Chest].rotation;
            bones[HumanBodyBones.UpperChest].rotation = CharDelta(rootRot, tr * 0.35f) * bones[HumanBodyBones.UpperChest].rotation;

            if (bones.TryGetValue(HumanBodyBones.LeftShoulder, out var shL))
                shL.rotation = CharDelta(rootRot, new Vector3(0f, 0f, -pf.shrug[0])) * shL.rotation;
            if (bones.TryGetValue(HumanBodyBones.RightShoulder, out var shR))
                shR.rotation = CharDelta(rootRot, new Vector3(0f, 0f, +pf.shrug[1])) * shR.rotation;

            // 4. Head & Neck (0.40 / 0.60)
            Vector3 hr = V3(pf.head_rot);
            bones[HumanBodyBones.Neck].rotation = CharDelta(rootRot, hr * 0.40f) * bones[HumanBodyBones.Neck].rotation;
            bones[HumanBodyBones.Head].rotation = CharDelta(rootRot, hr * 0.60f) * bones[HumanBodyBones.Head].rotation;

            // 5. Legs IK & Arms IK
            ApplyLeg(false, pf.footL);
            ApplyLeg(true, pf.footR);
            ApplyArm(false, pf.armL);
            ApplyArm(true, pf.armR);

            // 6. Eyes world gaze (safe forward-cone fade + <= 6.5 deg/frame delta limit prevents behind-head flip)
            if (pf.f <= -24) hasPrevEye = false;
            if (bones.TryGetValue(HumanBodyBones.LeftEye, out var le) && bones.TryGetValue(HumanBodyBones.RightEye, out var re))
            {
                var head = bones[HumanBodyBones.Head];
                Vector3 eyeMid = 0.5f * (le.position + re.position);
                Vector3 wDir = (V3(pf.gaze_tgt) - eyeMid).normalized;
                Vector3 localDir = head.InverseTransformDirection(wDir);
                float coneWeight = Mathf.Clamp01((localDir.z - 0.05f) / 0.20f);
                float rawYaw = Mathf.Clamp(Mathf.Atan2(localDir.x, Mathf.Max(0.25f, localDir.z)) * Mathf.Rad2Deg, -14f, 14f) * coneWeight;
                float rawPitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(localDir.y, -0.5f, 0.5f)) * Mathf.Rad2Deg, -9f, 9f) * coneWeight;
                float eYaw = hasPrevEye ? prevEyeYaw + Mathf.Clamp(rawYaw - prevEyeYaw, -6.5f, 6.5f) : rawYaw;
                float ePitch = hasPrevEye ? prevEyePitch + Mathf.Clamp(rawPitch - prevEyePitch, -5.0f, 5.0f) : rawPitch;
                prevEyeYaw = eYaw;
                prevEyePitch = ePitch;
                lastEyeYawDeg = eYaw;
                hasPrevEye = true;
                Quaternion gWorldDelta = CharDelta(head.rotation, new Vector3(ePitch, eYaw, 0f));
                le.rotation = gWorldDelta * (head.rotation * restLocalRot[HumanBodyBones.LeftEye]);
                re.rotation = gWorldDelta * (head.rotation * restLocalRot[HumanBodyBones.RightEye]);
            }

            // 7. Face blendshapes (mask emotional mouth-corner weights by (1 - Close) so Gap#2 never cracks open)
            if (faceSmr != null && faceSmr.sharedMesh != null)
            {
                int nBs = faceSmr.sharedMesh.blendShapeCount;
                for (int i = 0; i < nBs; i++) faceSmr.SetBlendShapeWeight(i, 0f);
                void SetW(int idx, float v01) { if (idx >= 0) faceSmr.SetBlendShapeWeight(idx, Mathf.Clamp(v01, 0f, 1f) * 100f); }
                float vowelSum = pf.face.A + pf.face.I + pf.face.U + pf.face.E + pf.face.O;
                float closeWeight = vowelSum > 0.02f ? pf.face.Close : Mathf.Clamp01(pf.face.Close) * 0.22f;
                float mthAllow = 1f - Mathf.Clamp01(pf.face.Close);
                SetW(bsMouth[0], pf.face.A);
                SetW(bsMouth[1], pf.face.I);
                SetW(bsMouth[2], pf.face.U);
                SetW(bsMouth[3], pf.face.E);
                SetW(bsMouth[4], pf.face.O);
                SetW(bsMouth[5], closeWeight);
                SetW(bsBlinkL, pf.face.BlinkL);
                SetW(bsBlinkR, pf.face.BlinkR);
                SetW(bsBrwJoy, pf.face.Fun * 0.5f + pf.face.Joy * 0.8f);
                SetW(bsBrwSorrow, pf.face.Sorrow * 0.7f);
                SetW(bsEyeFun, pf.face.Fun * 0.45f);
                SetW(bsEyeJoy, pf.face.Joy * 0.45f);
                SetW(bsEyeSorrow, pf.face.Sorrow * 0.35f);
                SetW(bsMthFun, pf.face.Fun * 0.35f * mthAllow);
                SetW(bsMthJoy, pf.face.Joy * 0.30f * mthAllow);
                SetW(bsMthSorrow, pf.face.Sorrow * 0.25f * mthAllow);
            }

            // 8. Props (Spout-Pivot Kettle + CoffeeStream + Cup1 + ServingTray+Cup2 + Fills)
            if (kettleTr != null && spoutPivotTr != null)
            {
                Vector3 spoutTarget = V3(pf.kettle.spout);
                Quaternion kRot = Quaternion.Euler(0f, pf.kettle.yaw, 0f) * Quaternion.AngleAxis(-pf.kettle.tilt, Vector3.forward);
                kettleTr.rotation = kRot;
                Vector3 spoutWorldOffset = kettleTr.TransformVector(localSpoutInKettle);
                kettleTr.position = spoutTarget - spoutWorldOffset;

                spoutPivotTr.position = spoutTarget;
                spoutPivotTr.rotation = Quaternion.identity;
            }
            if (cup1Tr != null)
                cup1Tr.position = V3(pf.cup1.pos);
            if (trayTr != null)
            {
                trayTr.position = V3(pf.tray.pos);
                trayTr.rotation = Quaternion.Euler(0f, pf.tray.yaw, 0f);
            }
            if (lightRig != null)
            {
                lightRig.SetPourState(pf.kettle.stream, pf.cup1.fill, pf.tray.cup2_fill);
                if (coffeeStreamTr != null && pf.kettle.stream)
                {
                    // Aim CoffeeStream vertical length precisely down onto active target fill height
                    float surfY = (pf.t < 119.90f && lightRig.cup2FillDisc != null)
                        ? (trayTr.position.y + 0.014f + Mathf.Lerp(0.022f, 0.048f, pf.tray.cup2_fill))
                        : (cup1Tr.position.y + Mathf.Lerp(0.022f, 0.048f, pf.cup1.fill));
                    float len = Mathf.Max(0.03f, spoutPivotTr.position.y - surfY);
                    coffeeStreamTr.localScale = new Vector3(1f, len / 0.220f, 1f);
                }
                lightRig.ApplyState(pf.light);
                lightRig.FocusLinLights(new Vector3(pf.root_pos[0], floorY, pf.root_pos[2]), rootRot * Vector3.forward);
            }

            // 9. Paper_P3 (12 fps quantized baked values added to backed up initial rotations)
            if (p3Body != null && savedProps.ContainsKey(p3Body))
            {
                Quaternion B0(Transform t) => savedProps[t].rot;
                // Note Paper_P3 front face is local -Z, so -pitch leans forward toward Bar/Cup1 while Arms use +pitch forward
                p3Body.localRotation = B0(p3Body) * Quaternion.Euler(-pf.p3.body_pitch, 0f, 0f);
                if (p3Head != null) p3Head.localRotation = B0(p3Head) * Quaternion.Euler(-pf.p3.head_pitch, pf.p3.head_yaw, 0f);
                if (p3ArmL != null) p3ArmL.localRotation = Quaternion.Euler(pf.p3.armL_pitch, 6f, 356f);
                if (p3ForeL != null) p3ForeL.localRotation = Quaternion.Euler(pf.p3.foreL_pitch, 346f, 8f);
                if (p3ArmR != null) p3ArmR.localRotation = Quaternion.Euler(pf.p3.armR_pitch, 354f, 4f);
                if (p3ForeR != null) p3ForeR.localRotation = Quaternion.Euler(pf.p3.foreR_pitch, 14f, 352f);
            }

            // 10. Step VRM10 SpringBone deterministically at 1/24s
            if (stepSpringBone && vrm != null && vrm.Runtime != null && vrm.Runtime.SpringBone != null)
            {
                vrm.Runtime.SpringBone.Process(1f / 24f);
            }
        }
    }
}
