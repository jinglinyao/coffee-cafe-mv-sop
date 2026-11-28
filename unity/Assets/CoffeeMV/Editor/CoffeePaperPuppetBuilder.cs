using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CoffeeMV.Editor
{
    [Serializable]
    public class PaperCustomerSpec
    {
        public string id;
        public string name;
        public float x;
        public float z;
        public float yaw;
        public float unity_36people_rotY;
        public float seatY;
        public string pose;
    }

    /// <summary>
    /// Builds all 6 seated French faceted origami paper-cutout customers (P1..P6)
    /// directly matched to layout_spec_v2.json (local -Z front, speech_bracket & base_fin removed,
    /// brass paper fasteners, 12mm chamfered paper layers, Red + Grey choice cards, on twos rig naming).
    /// </summary>
    public static class CoffeePaperPuppetBuilder
    {
        const float T = 0.012f;

        public static List<Transform> BuildAll(Transform parent, CoffeeUrpMeshKit.MeshBundle bundle, float floorY, List<PaperCustomerSpec> specs, Dictionary<string, float> tableGaps)
        {
            var built = new List<Transform>();
            var brass = CoffeeUrpMeshKit.SolidMat("Paper", "brass_fastener", new Color(0.76f, 0.58f, 0.25f), 0.78f, 0.52f);
            var stickM = CoffeeUrpMeshKit.CardM("kraft_brace", new Color(0.56f, 0.44f, 0.30f), 0.10f, 2);
            var tapeM = CoffeeUrpMeshKit.CardM("masking_tape", new Color(0.84f, 0.78f, 0.62f), 0.14f, 0);
            var pencilM = CoffeeUrpMeshKit.CardM("pencil_mark", new Color(0.30f, 0.29f, 0.28f), 0.08f, 0);
            var shoeM = CoffeeUrpMeshKit.CardM("shoe_dark", new Color(0.08f, 0.07f, 0.07f), 0.20f, 1);
            var gloveM = CoffeeUrpMeshKit.CardM("cream_hand", new Color(0.86f, 0.80f, 0.71f), 0.09f, 0);
            var redCardM = CoffeeUrpMeshKit.CardM("choice_red_card", new Color(0.76f, 0.15f, 0.14f), 0.08f, 0);
            var greyCardM = CoffeeUrpMeshKit.CardM("choice_grey_card", new Color(0.42f, 0.45f, 0.50f), 0.08f, 0);
            var eyeBackM = CoffeeUrpMeshKit.CardM("eye_slot_dark", new Color(0.05f, 0.04f, 0.04f), 0.05f, 0);
            var eyeWhiteM = CoffeeUrpMeshKit.CardM("eye_paper_dot", new Color(0.92f, 0.89f, 0.82f), 0.10f, 0);

            // Per-customer thigh length to knee so vertical shins always fall ~3cm outside real seat front lips (and P3 clears Stool_2 r=0.258m cushion then tucks cleanly to r=0.220m footrest)
            var kneeDists = new Dictionary<string, float>
            {
                ["P1"] = 0.355f,
                ["P2"] = 0.350f,
                ["P3"] = 0.285f,
                ["P4"] = 0.270f,
                ["P5"] = 0.345f,
                ["P6"] = 0.350f,
            };

            // Refined French café palette (coat, trouser, skinTone, hair/hat accent)
            var palettes = new Dictionary<string, (Color coat, Color leg, Color skin, Color hair, Color hat)>
            {
                ["P1"] = (new Color(0.24f, 0.31f, 0.38f), new Color(0.15f, 0.16f, 0.20f), new Color(0.88f, 0.80f, 0.70f), new Color(0.18f, 0.14f, 0.12f), new Color(0.62f, 0.16f, 0.20f)),
                ["P2"] = (new Color(0.22f, 0.26f, 0.34f), new Color(0.14f, 0.15f, 0.18f), new Color(0.85f, 0.78f, 0.69f), new Color(0.28f, 0.26f, 0.25f), new Color(0.32f, 0.27f, 0.22f)),
                ["P3"] = (new Color(0.62f, 0.42f, 0.26f), new Color(0.24f, 0.18f, 0.15f), new Color(0.90f, 0.82f, 0.74f), new Color(0.20f, 0.13f, 0.10f), new Color(0.72f, 0.24f, 0.26f)),
                ["P4"] = (new Color(0.31f, 0.36f, 0.25f), new Color(0.19f, 0.18f, 0.15f), new Color(0.89f, 0.81f, 0.72f), new Color(0.16f, 0.12f, 0.10f), new Color(0.76f, 0.21f, 0.17f)),
                ["P5"] = (new Color(0.46f, 0.43f, 0.38f), new Color(0.23f, 0.22f, 0.20f), new Color(0.87f, 0.79f, 0.69f), new Color(0.24f, 0.20f, 0.17f), new Color(0.76f, 0.58f, 0.25f)),
                ["P6"] = (new Color(0.29f, 0.30f, 0.33f), new Color(0.18f, 0.18f, 0.20f), new Color(0.86f, 0.78f, 0.68f), new Color(0.17f, 0.14f, 0.12f), new Color(0.40f, 0.34f, 0.29f)),
            };

            for (int idx = 0; idx < specs.Count; idx++)
            {
                var spec = specs[idx];
                var pal = palettes.ContainsKey(spec.id) ? palettes[spec.id] : palettes["P1"];
                float gapM = tableGaps != null && tableGaps.ContainsKey(spec.id) ? tableGaps[spec.id] : 0.20f;
                bool isBarStool = spec.pose == "bar_stool";

                var root = new GameObject($"Paper_{spec.id}").transform;
                root.SetParent(parent, false);
                root.position = new Vector3(spec.x, floorY + spec.seatY, spec.z);
                root.eulerAngles = new Vector3(0f, spec.unity_36people_rotY, 0f);

                var coatM = CoffeeUrpMeshKit.CardM($"coat_{spec.id}", pal.coat, 0.09f, 1);
                var coatD = CoffeeUrpMeshKit.CardM($"coatD_{spec.id}", pal.coat * 0.72f, 0.09f, 1);
                var edgeM = CoffeeUrpMeshKit.CardM($"edge_{spec.id}", Color.Lerp(pal.coat, new Color(0.86f, 0.81f, 0.72f), 0.52f), 0.09f, 0);
                var legM = CoffeeUrpMeshKit.CardM($"leg_{spec.id}", pal.leg, 0.09f, 1);
                var skinM = CoffeeUrpMeshKit.CardM($"skin_{spec.id}", pal.skin, 0.08f, 0);
                var hairM = CoffeeUrpMeshKit.CardM($"hair_{spec.id}", pal.hair, 0.08f, 2);
                var hatM = CoffeeUrpMeshKit.CardM($"hat_{spec.id}", pal.hat, 0.09f, 0);

                // ---- Legs (seated: thighs extend outside real cushion front lip, shins connect knee cleanly to ankle on FloorY or Stool_2 +0.242m footrest ring)
                float kneeDist = kneeDists.ContainsKey(spec.id) ? kneeDists[spec.id] : 0.34f;
                float thighLen = kneeDist + 0.025f;
                float thighCenterZ = 0.5f * (0.025f - kneeDist);
                float shoeBottomLocalY = isBarStool ? (-spec.seatY + 0.242f) : (-spec.seatY);
                float shoeCenterY = shoeBottomLocalY + 0.024f;
                float shinTopY = 0.042f;
                float shinBottomY = shoeBottomLocalY + 0.036f;
                float ankleZ = isBarStool ? -0.220f : -kneeDist;
                float shoeCenterZ = isBarStool ? -0.220f : -(kneeDist + 0.025f);
                float shoeLenZ = isBarStool ? 0.105f : 0.115f;
                var legs = new GameObject("Legs").transform;
                legs.SetParent(root, false);
                foreach (float s in new[] { -1f, 1f })
                {
                    float lx = s * 0.068f;
                    CoffeeUrpMeshKit.ChamferBox(bundle, "thigh", legs, new Vector3(lx, 0.042f, thighCenterZ), new Vector3(0.092f, 0.072f, thighLen), legM, default, 0.003f);
                    CoffeeUrpMeshKit.Cyl(bundle, "knee_pin", legs, new Vector3(lx, 0.042f, -kneeDist), 0.012f, 0.014f, brass, new Vector3(0f, 0f, 90f));
                    Vector3 kTop = new Vector3(lx, shinTopY, -kneeDist);
                    Vector3 aBot = new Vector3(lx, shinBottomY, ankleZ);
                    Vector3 seg = aBot - kTop;
                    Vector3 shinEuler = Quaternion.FromToRotation(Vector3.down, seg.normalized).eulerAngles;
                    CoffeeUrpMeshKit.ChamferBox(bundle, "shin", legs, 0.5f * (kTop + aBot), new Vector3(0.086f, seg.magnitude, T), legM, shinEuler, 0.002f);
                    CoffeeUrpMeshKit.ChamferBox(bundle, "shoe", legs, new Vector3(lx, shoeCenterY, shoeCenterZ), new Vector3(0.100f, 0.048f, shoeLenZ), shoeM, default, 0.002f);
                }
                // Paper seat tab resting flat on seat cushion (replaces protruding base_fin)
                CoffeeUrpMeshKit.ChamferBox(bundle, "seat_pad", legs, new Vector3(0f, 0.006f, 0.00f), new Vector3(0.24f, 0.010f, 0.14f), stickM, default, 0.002f);

                // ---- Upper Body (articulated anchor for 12fps lean/sway; speech_bracket & base_fin omitted for seated back clearance)
                var body = new GameObject("Body").transform;
                body.SetParent(root, false);
                body.localPosition = new Vector3(0f, 0.04f, 0f);

                // Multi-layered coat (center y=0.29m, height=0.52m -> reaches local y=+0.55m above seat)
                CoffeeUrpMeshKit.ChamferBox(bundle, "coat_back", body, new Vector3(0f, 0.28f, 0.008f), new Vector3(0.34f, 0.52f, T), coatD);
                foreach (float s in new[] { -1f, 1f })
                {
                    CoffeeUrpMeshKit.ChamferBox(bundle, "coat_front", body, new Vector3(s * 0.082f + 0.008f, 0.275f, -0.007f), new Vector3(0.185f, 0.52f, T), coatM, new Vector3(0f, 0f, s * 1.1f));
                    CoffeeUrpMeshKit.ChamferBox(bundle, "pocket_flap", body, new Vector3(s * 0.096f, 0.16f, -0.016f), new Vector3(0.085f, 0.030f, 0.006f), coatD, new Vector3(0f, 0f, s * 2.5f));
                    CoffeeUrpMeshKit.ChamferBox(bundle, "coat_edge", body, new Vector3(s * 0.172f, 0.275f, -0.0075f), new Vector3(0.003f, 0.50f, T + 0.001f), edgeM, default, 0f);
                }
                CoffeeUrpMeshKit.ChamferBox(bundle, "coat_center_edge", body, new Vector3(0.010f, 0.275f, -0.014f), new Vector3(0.003f, 0.49f, 0.002f), edgeM, default, 0f);

                // Crisp Tri3 lapels + collar
                CoffeeUrpMeshKit.Tri3(bundle, "lapel_L", body, new Vector3(-0.005f, 0.52f, -0.015f), new Vector3(-0.088f, 0.51f, -0.015f), new Vector3(-0.022f, 0.34f, -0.015f), 0.006f, coatD);
                CoffeeUrpMeshKit.Tri3(bundle, "lapel_R", body, new Vector3(0.024f, 0.52f, -0.016f), new Vector3(0.102f, 0.51f, -0.016f), new Vector3(0.038f, 0.34f, -0.016f), 0.006f, coatD);
                CoffeeUrpMeshKit.Tri3(bundle, "collar_L", body, new Vector3(-0.012f, 0.555f, -0.020f), new Vector3(-0.096f, 0.545f, -0.020f), new Vector3(-0.068f, 0.485f, -0.020f), 0.006f, coatM);
                CoffeeUrpMeshKit.Tri3(bundle, "collar_R", body, new Vector3(0.012f, 0.555f, -0.020f), new Vector3(0.068f, 0.485f, -0.020f), new Vector3(0.096f, 0.545f, -0.020f), 0.006f, coatM);
                CoffeeUrpMeshKit.ChamferBox(bundle, "collar_stand", body, new Vector3(0f, 0.545f, 0.004f), new Vector3(0.14f, 0.042f, T), coatD);
                CoffeeUrpMeshKit.ChamferBox(bundle, "shoulder_bar", body, new Vector3(0f, 0.515f, 0.004f), new Vector3(0.39f, 0.056f, T), coatD);
                for (int k = 0; k < 3; k++)
                    CoffeeUrpMeshKit.Cyl(bundle, "button", body, new Vector3(0.024f, 0.33f - 0.095f * k, -0.016f), 0.011f, 0.006f, brass, new Vector3(90f, 0f, 0f));

                // Clean artisan back markings (diagonal wood strip brace + masking tape tabs + tally strokes; NO speech_bracket)
                CoffeeUrpMeshKit.ChamferBox(bundle, "back_brace", body, new Vector3(0f, 0.28f, 0.017f), new Vector3(0.020f, 0.46f, 0.007f), stickM, new Vector3(0f, 0f, 22f), 0f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "back_tape1", body, new Vector3(-0.09f, 0.44f, 0.0145f), new Vector3(0.065f, 0.032f, 0.0015f), tapeM, new Vector3(0f, 0f, 8f), 0f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "back_tape2", body, new Vector3(0.085f, 0.14f, 0.0145f), new Vector3(0.065f, 0.032f, 0.0015f), tapeM, new Vector3(0f, 0f, -6f), 0f);
                for (int k = 0; k <= idx; k++)
                    CoffeeUrpMeshKit.ChamferBox(bundle, "tally", body, new Vector3(0.09f - 0.016f * k, 0.41f, 0.0145f), new Vector3(0.004f, 0.045f, 0.001f), pencilM, new Vector3(0f, 0f, 6f), 0f);

                // ---- Articulated Seated Arms + Choice Cards (tucked safely behind BarFront cup zone and lifted above tabletop +0.343m)
                float upperPitch = 8f;
                float forePitch = isBarStool ? 84f : 96f;
                foreach (float s in new[] { -1f, 1f })
                {
                    bool rightSide = s > 0f;
                    string armName = rightSide ? "ArmR" : "ArmL";
                    string foreName = rightSide ? "ForeR" : "ForeL";

                    var arm = new GameObject(armName).transform;
                    arm.SetParent(body, false);
                    arm.localPosition = new Vector3(s * 0.188f, 0.505f, -0.014f);
                    arm.localEulerAngles = new Vector3(upperPitch, s * -6f, s * 4f);

                    CoffeeUrpMeshKit.ChamferBox(bundle, "upper", arm, new Vector3(0f, -0.105f, 0f), new Vector3(0.072f, 0.23f, T), coatM);
                    CoffeeUrpMeshKit.Cyl(bundle, "shoulder_pin", arm, new Vector3(0f, 0f, -0.009f), 0.012f, 0.008f, brass, new Vector3(90f, 0f, 0f));

                    var fore = new GameObject(foreName).transform;
                    fore.SetParent(arm, false);
                    fore.localPosition = new Vector3(0f, -0.195f, -0.012f);
                    fore.localEulerAngles = new Vector3(forePitch, s * 14f, s * -8f);

                    CoffeeUrpMeshKit.ChamferBox(bundle, "fore", fore, new Vector3(0f, -0.078f, 0f), new Vector3(0.062f, 0.175f, T), coatM);
                    CoffeeUrpMeshKit.Cyl(bundle, "elbow_pin", fore, new Vector3(0f, 0f, -0.009f), 0.010f, 0.008f, brass, new Vector3(90f, 0f, 0f));
                    CoffeeUrpMeshKit.ChamferBox(bundle, "cuff", fore, new Vector3(0f, -0.150f, -0.002f), new Vector3(0.070f, 0.026f, T + 0.004f), coatD);
                    CoffeeUrpMeshKit.ChamferBox(bundle, "hand", fore, new Vector3(0f, -0.180f, 0f), new Vector3(0.052f, 0.056f, 0.010f), gloveM);

                    // Choice card fanned UPWARD from hand so cards clear both Cup1_Saucer on bar and all tabletops
                    string cardName = rightSide ? "CardRed" : "CardGrey";
                    var card = new GameObject(cardName).transform;
                    card.SetParent(fore, false);
                    card.localPosition = new Vector3(-s * 0.008f, -0.188f, -0.012f);
                    card.localEulerAngles = new Vector3(-65f, s * 16f, s * -10f);
                    Material cm = rightSide ? redCardM : greyCardM;
                    CoffeeUrpMeshKit.ChamferBox(bundle, "card_leaf", card, new Vector3(0f, 0.032f, 0f), new Vector3(0.068f, 0.098f, 0.003f), cm, default, 0f);
                    CoffeeUrpMeshKit.ChamferBox(bundle, "card_emblem_F", card, new Vector3(0f, 0.032f, -0.0018f), new Vector3(0.026f, 0.038f, 0.0008f), eyeWhiteM, default, 0f);
                    CoffeeUrpMeshKit.ChamferBox(bundle, "card_emblem_B", card, new Vector3(0f, 0.032f, 0.0018f), new Vector3(0.026f, 0.038f, 0.0008f), eyeWhiteM, default, 0f);
                }

                // ---- Neck & Bespoke French Origami Portrait Head (neck spans 0.495..0.595m solidly into collar & head_core, zero air gap)
                CoffeeUrpMeshKit.ChamferBox(bundle, "neck", body, new Vector3(0f, 0.545f, 0.002f), new Vector3(0.044f, 0.100f, T), skinM);
                var head = new GameObject("Head").transform;
                head.SetParent(body, false);
                head.localPosition = new Vector3(0f, 0.535f, 0f);

                BuildFrenchOrigamiHead(bundle, spec.id, head, skinM, coatD, hairM, hatM, brass, eyeBackM, eyeWhiteM);

                // Extra persona prop on torso/neck for silhouette contrast
                if (spec.id == "P4")
                {
                    // Multi-layered origami red scarf wrapped around collar + hanging front fold
                    CoffeeUrpMeshKit.ChamferBox(bundle, "scarf_ring", body, new Vector3(0f, 0.562f, -0.006f), new Vector3(0.165f, 0.056f, 0.056f), hatM, new Vector3(6f, 0f, -3f));
                    CoffeeUrpMeshKit.ChamferBox(bundle, "scarf_tail1", body, new Vector3(-0.042f, 0.435f, -0.026f), new Vector3(0.058f, 0.21f, 0.010f), hatM, new Vector3(-3f, 0f, 7f));
                    CoffeeUrpMeshKit.ChamferBox(bundle, "scarf_tail2", body, new Vector3(0.028f, 0.465f, -0.032f), new Vector3(0.054f, 0.15f, 0.010f), hatM, new Vector3(-4f, 0f, -6f));
                }
                else if (spec.id == "P3")
                {
                    // Origami pearl collar beads along neckline
                    for (int b = -2; b <= 2; b++)
                        CoffeeUrpMeshKit.Cyl(bundle, "pearl", body, new Vector3(b * 0.024f, 0.538f - Mathf.Abs(b) * 0.006f, -0.022f), 0.009f, 0.006f, eyeWhiteM, new Vector3(90f, 0f, 0f));
                }
                else if (spec.id == "P5")
                {
                    // Crisp striped paper tie
                    CoffeeUrpMeshKit.Tri3(bundle, "tie_knot", body, new Vector3(-0.016f, 0.545f, -0.020f), new Vector3(0.016f, 0.545f, -0.020f), new Vector3(0f, 0.515f, -0.022f), 0.005f, coatD);
                    CoffeeUrpMeshKit.ChamferBox(bundle, "tie_blade", body, new Vector3(0f, 0.435f, -0.020f), new Vector3(0.028f, 0.16f, 0.004f), coatD);
                }
                else if (spec.id == "P6")
                {
                    // Pocket square
                    CoffeeUrpMeshKit.Tri3(bundle, "pocket_sq", body, new Vector3(0.072f, 0.425f, -0.017f), new Vector3(0.110f, 0.425f, -0.017f), new Vector3(0.095f, 0.458f, -0.019f), 0.003f, eyeWhiteM);
                }

                // Subtle forward-leaning idle pose distinction at rest (local -Z front => negative X Euler leans forward!)
                body.localEulerAngles = new Vector3(spec.id == "P3" ? -4f : (spec.id == "P2" ? -3f : -1.5f), 0f, (idx % 2 == 0 ? 1.5f : -1.5f));
                head.localEulerAngles = new Vector3(spec.id == "P3" ? 4f : -2f, spec.id == "P6" ? -8f : (spec.id == "P1" ? 6f : -4f), 0f);

                built.Add(root);
            }
            return built;
        }

        static void BuildFrenchOrigamiHead(CoffeeUrpMeshKit.MeshBundle bundle, string id, Transform head, Material skinM, Material shadowSkinM, Material hairM, Material hatM, Material brass, Material eyeBackM, Material eyeWhiteM)
        {
            var faceShadow = CoffeeUrpMeshKit.CardM($"faceSh_{id}", skinM.GetColor("_BaseColor") * 0.86f, 0.08f, 0);

            // Layered faceted cardstock face (back slab + sculpted cheek/jaw facets facing -Z + forehead fold)
            CoffeeUrpMeshKit.ChamferBox(bundle, "head_core", head, new Vector3(0f, 0.135f, 0.004f), new Vector3(0.145f, 0.195f, 0.036f), faceShadow);
            CoffeeUrpMeshKit.ChamferBox(bundle, "face_plane", head, new Vector3(0f, 0.132f, -0.016f), new Vector3(0.128f, 0.168f, 0.018f), skinM);
            // Faceted cheeks + jaw wedge (adds origami angular planes that catch rim light)
            CoffeeUrpMeshKit.Tri3(bundle, "jaw_L", head, new Vector3(-0.064f, 0.085f, -0.025f), new Vector3(-0.024f, 0.044f, -0.026f), new Vector3(-0.012f, 0.095f, -0.028f), 0.008f, faceShadow);
            CoffeeUrpMeshKit.Tri3(bundle, "jaw_R", head, new Vector3(0.064f, 0.085f, -0.025f), new Vector3(0.012f, 0.095f, -0.028f), new Vector3(0.024f, 0.044f, -0.026f), 0.008f, faceShadow);
            // Folded cardstock nose ridge (recessed at z=-0.033 so P5's brass glasses at z=-0.039 clear cleanly)
            CoffeeUrpMeshKit.Tri3(bundle, "nose_bridge", head, new Vector3(0f, 0.165f, -0.025f), new Vector3(-0.010f, 0.112f, -0.033f), new Vector3(0.010f, 0.112f, -0.033f), 0.006f, skinM);
            CoffeeUrpMeshKit.ChamferBox(bundle, "brow_fold", head, new Vector3(0f, 0.172f, -0.027f), new Vector3(0.112f, 0.016f, 0.012f), faceShadow);
            // Gentle closed smile seam
            CoffeeUrpMeshKit.ChamferBox(bundle, "mouth_crease", head, new Vector3(0f, 0.078f, -0.027f), new Vector3(0.036f, 0.004f, 0.004f), shadowSkinM, default, 0f);

            // Recessed paper eyes + eye cutout lids (animatable EyeL / EyeR)
            foreach (float sx in new[] { -1f, 1f })
            {
                string en = sx > 0f ? "EyeR" : "EyeL";
                CoffeeUrpMeshKit.ChamferBox(bundle, "eye_recess", head, new Vector3(sx * 0.030f, 0.146f, -0.0255f), new Vector3(0.024f, 0.015f, 0.003f), eyeBackM, default, 0f);
                var eye = new GameObject(en).transform;
                eye.SetParent(head, false);
                eye.localPosition = new Vector3(sx * 0.030f, 0.146f, -0.0275f);
                CoffeeUrpMeshKit.Cyl(bundle, "pupil", eye, Vector3.zero, 0.0065f, 0.003f, eyeWhiteM, new Vector3(90f, 0f, 0f), 12);
                CoffeeUrpMeshKit.ChamferBox(bundle, "Lid", eye, new Vector3(0f, 0.006f, -0.001f), new Vector3(0.024f, 0.005f, 0.003f), faceShadow, default, 0f);
            }

            // Side paper hair tufts + back hair sheet
            CoffeeUrpMeshKit.ChamferBox(bundle, "hair_back", head, new Vector3(0f, 0.155f, 0.026f), new Vector3(0.156f, 0.19f, 0.016f), hairM);
            foreach (float sx in new[] { -1f, 1f })
                CoffeeUrpMeshKit.ChamferBox(bundle, "hair_side", head, new Vector3(sx * 0.074f, 0.165f, -0.004f), new Vector3(0.016f, 0.105f, 0.038f), hairM);

            // Distinct French headgear / signature props
            if (id == "P1")
            {
                // Tilted French artist beret
                var beret = new GameObject("Beret").transform;
                beret.SetParent(head, false);
                beret.localPosition = new Vector3(0.018f, 0.228f, 0.002f);
                beret.localEulerAngles = new Vector3(4f, 0f, -15f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "beret_band", beret, new Vector3(0f, -0.010f, 0f), new Vector3(0.150f, 0.024f, 0.082f), hairM);
                CoffeeUrpMeshKit.Cyl(bundle, "beret_crown", beret, new Vector3(0.010f, 0.022f, 0f), 0.118f, 0.044f, hatM, default, 12);
                CoffeeUrpMeshKit.Cyl(bundle, "beret_stem", beret, new Vector3(0.012f, 0.052f, 0f), 0.008f, 0.022f, hatM, default, 8);
            }
            else if (id == "P2")
            {
                // Newspaper-reader classic fedora + folded paper mustache
                var hat = new GameObject("Fedora").transform;
                hat.SetParent(head, false);
                hat.localPosition = new Vector3(0f, 0.230f, -0.004f);
                hat.localEulerAngles = new Vector3(8f, 0f, 4f);
                CoffeeUrpMeshKit.Cyl(bundle, "brim", hat, new Vector3(0f, -0.004f, -0.006f), 0.140f, 0.010f, hatM, default, 14);
                CoffeeUrpMeshKit.ChamferBox(bundle, "ribbon", hat, new Vector3(0f, 0.015f, 0f), new Vector3(0.144f, 0.020f, 0.130f), shadowSkinM);
                CoffeeUrpMeshKit.ChamferBox(bundle, "crown", hat, new Vector3(0f, 0.056f, 0f), new Vector3(0.122f, 0.072f, 0.116f), hatM);
                CoffeeUrpMeshKit.ChamferBox(bundle, "mustache", head, new Vector3(0f, 0.095f, -0.032f), new Vector3(0.064f, 0.016f, 0.010f), hairM, new Vector3(0f, 0f, 4f));
            }
            else if (id == "P3")
            {
                // French bell cloche hat + ribbon bow + bob hair
                CoffeeUrpMeshKit.ChamferBox(bundle, "bob_L", head, new Vector3(-0.078f, 0.110f, 0.002f), new Vector3(0.022f, 0.13f, 0.044f), hairM, new Vector3(0f, 0f, 6f));
                CoffeeUrpMeshKit.ChamferBox(bundle, "bob_R", head, new Vector3(0.078f, 0.110f, 0.002f), new Vector3(0.022f, 0.13f, 0.044f), hairM, new Vector3(0f, 0f, -6f));
                var cloche = new GameObject("ClocheHat").transform;
                cloche.SetParent(head, false);
                cloche.localPosition = new Vector3(0f, 0.205f, -0.004f);
                cloche.localEulerAngles = new Vector3(-6f, 0f, 3f);
                CoffeeUrpMeshKit.Cyl(bundle, "dome_lo", cloche, new Vector3(0f, 0.010f, 0f), 0.118f, 0.036f, hatM, default, 14);
                CoffeeUrpMeshKit.Cyl(bundle, "dome_mid", cloche, new Vector3(0f, 0.044f, 0f), 0.092f, 0.040f, hatM, default, 14);
                CoffeeUrpMeshKit.Cyl(bundle, "dome_top", cloche, new Vector3(0f, 0.074f, 0f), 0.060f, 0.026f, hatM, default, 12);
                CoffeeUrpMeshKit.Tri3(bundle, "bow_wing", cloche, new Vector3(-0.074f, 0.004f, -0.040f), new Vector3(-0.102f, 0.020f, -0.048f), new Vector3(-0.098f, -0.010f, -0.045f), 0.006f, eyeWhiteM);
            }
            else if (id == "P4")
            {
                // Layered short origami hair crown
                CoffeeUrpMeshKit.ChamferBox(bundle, "hair_top", head, new Vector3(0f, 0.228f, 0.002f), new Vector3(0.158f, 0.044f, 0.064f), hairM, new Vector3(-6f, 0f, 0f));
                CoffeeUrpMeshKit.Tri3(bundle, "bangs", head, new Vector3(-0.068f, 0.215f, -0.026f), new Vector3(0.068f, 0.215f, -0.026f), new Vector3(0.012f, 0.180f, -0.032f), 0.008f, hairM);
            }
            else if (id == "P5")
            {
                // Tidy side-part hair + thin brass wire round spectacles
                CoffeeUrpMeshKit.ChamferBox(bundle, "hair_part", head, new Vector3(0.006f, 0.226f, 0.002f), new Vector3(0.152f, 0.040f, 0.058f), hairM, new Vector3(0f, 0f, -4f));
                var glass = new GameObject("Glasses").transform;
                glass.SetParent(head, false);
                glass.localPosition = new Vector3(0f, 0.146f, -0.043f);
                CoffeeUrpMeshKit.Rod(bundle, "bridge", glass, new Vector3(-0.014f, 0.003f, 0f), new Vector3(0.014f, 0.003f, 0f), 0.0022f, brass);
                foreach (float sx in new[] { -1f, 1f })
                {
                    float cx = sx * 0.030f, r = 0.018f;
                    int segs = 12;
                    for (int s = 0; s < segs; s++)
                    {
                        float a0 = s * Mathf.PI * 2f / segs, a1 = (s + 1) * Mathf.PI * 2f / segs;
                        CoffeeUrpMeshKit.Rod(bundle, "rim", glass,
                            new Vector3(cx + Mathf.Cos(a0) * r, Mathf.Sin(a0) * r, 0f),
                            new Vector3(cx + Mathf.Cos(a1) * r, Mathf.Sin(a1) * r, 0f),
                            0.0020f, brass, 6);
                    }
                    CoffeeUrpMeshKit.Rod(bundle, "temple", glass, new Vector3(cx + sx * r, 0.002f, 0f), new Vector3(sx * 0.072f, 0.004f, 0.047f), 0.0018f, brass, 6);
                }
            }
            else
            {
                // P6: Traveler's brisk trilby
                var hat = new GameObject("Trilby").transform;
                hat.SetParent(head, false);
                hat.localPosition = new Vector3(0f, 0.228f, -0.002f);
                hat.localEulerAngles = new Vector3(6f, 0f, -5f);
                CoffeeUrpMeshKit.Cyl(bundle, "brim", hat, new Vector3(0f, -0.004f, -0.004f), 0.130f, 0.009f, hatM, default, 14);
                CoffeeUrpMeshKit.ChamferBox(bundle, "crown", hat, new Vector3(0f, 0.044f, 0f), new Vector3(0.116f, 0.064f, 0.108f), hatM);
                CoffeeUrpMeshKit.ChamferBox(bundle, "band", hat, new Vector3(0f, 0.012f, 0f), new Vector3(0.122f, 0.016f, 0.114f), eyeBackM);
            }
        }
    }
}
