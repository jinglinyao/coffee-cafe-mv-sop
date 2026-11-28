using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CoffeeMV.Editor
{
    /// <summary>
    /// v5 Craft-Paper Puppet Builder (D3 & Section 6.3 of Outline):
    /// - True folded-cardstock aesthetic: every limb is a 2-plane folded paper prism with visible crease shading,
    ///   warm kraft cut-edge bevels, matte PBR paper grain, and brass fasteners (zero thin flat white sticks).
    /// - Swappable physical paper expression cutout plates (Eyes_Open/Half/Closed/Wide/Happy,
    ///   Mouth_Neutral/Smile/Pout/Yawn/TalkOpen, Brow_Flat/Raise/Frown) under Head/Expr for 12-fps stop-motion.
    /// - Builds:
    ///   1) Paper_Lin (1.71m, 0.255+0.255m folded prism arms, hinged sitting skirt flaps)
    ///   2) Paper_Boy (NEW, seated only at Boy's table West end; cobalt-blue folded sweater, round 3.2mm glasses, NO scarf/beret)
    ///   3) Paper_P3 (redesigned flat tilted French red beret — zero lampshade silhouette from any angle — + full standing/walking rig!)
    ///   4) Paper_P4 (relocated to East end of SM_Table10 facing West -X toward window; olive coat + red scarf + laugh expression)
    ///   5) Paper_P6 (slate coat + trilby + happy expression)
    ///   6) Paper_P1, Paper_P2, Paper_P5 (upgraded to folded-prism cardstock craft quality)
    /// </summary>
    public static class CoffeePaperPuppetV5Builder
    {
        /// <summary>
        /// Builds a folded 2-plane V-crease cardstock limb prism (extending downward from pivot along -Y).
        /// Front-left and front-right angled paper panels meet at a central crease ridge with a kraft inner core,
        /// giving unmistakable handmade folded-paper light/shadow separation from every camera angle!
        /// </summary>
        static void BuildFoldedLimbPrism(
            CoffeeUrpMeshKit.MeshBundle bundle,
            string name,
            Transform parent,
            Vector3 center,
            float width,
            float length,
            float depth,
            Material mainM,
            Material shadeM,
            Material edgeM)
        {
            // Back kraft support core (slightly recessed so front fold catches raking light)
            CoffeeUrpMeshKit.ChamferBox(bundle, name + "_core", parent,
                center + new Vector3(0f, 0f, depth * 0.22f),
                new Vector3(width * 0.86f, length, depth * 0.45f), shadeM, default, 0.002f);

            // Two angled front folded paper faces forming a crisp origami ridge along local -Z
            float halfW = width * 0.56f;
            float panelT = Mathf.Max(0.008f, depth * 0.38f);
            CoffeeUrpMeshKit.ChamferBox(bundle, name + "_foldL", parent,
                center + new Vector3(-width * 0.24f, 0f, -depth * 0.14f),
                new Vector3(halfW, length, panelT), mainM, new Vector3(0f, 18f, 0f), 0.002f);
            CoffeeUrpMeshKit.ChamferBox(bundle, name + "_foldR", parent,
                center + new Vector3(+width * 0.24f, 0f, -depth * 0.14f),
                new Vector3(halfW, length, panelT), shadeM, new Vector3(0f, -18f, 0f), 0.002f);

            // Crisp cream paper-edge highlight along central ridge (thick enough >= 4mm to never alias!)
            CoffeeUrpMeshKit.ChamferBox(bundle, name + "_crease", parent,
                center + new Vector3(0f, 0f, -depth * 0.34f),
                new Vector3(0.005f, length * 0.96f, 0.004f), edgeM, default, 0f);
        }

        /// <summary>
        /// Attaches physical swappable paper expression cutouts under head/Expr.
        /// Default active set: Eyes_Open, Mouth_Neutral, Brow_Flat.
        /// </summary>
        static void BuildExpressionPlates(
            CoffeeUrpMeshKit.MeshBundle bundle,
            Transform head,
            float faceFrontZ,
            float eyeY,
            float mouthY,
            float browY,
            Material darkInkM,
            Material irisM,
            Material whitePaperM,
            Material lipM,
            Material mouthInsideM,
            Material skinM,
            Material skinShM)
        {
            var expr = new GameObject("Expr").transform;
            expr.SetParent(head, false);
            expr.localPosition = Vector3.zero;

            float zPlate = faceFrontZ - 0.0035f; // proud by 3.5mm so physical paper cards cast subtle shadow, zero z-fighting!

            // ---- EYES (5 variants) ----
            var eyesOpen = new GameObject("Eyes_Open").transform;
            eyesOpen.SetParent(expr, false);
            foreach (float sx in new[] { -1f, 1f })
            {
                CoffeeUrpMeshKit.ChamferBox(bundle, "lash", eyesOpen, new Vector3(sx * 0.033f, eyeY + 0.015f, zPlate - 0.001f), new Vector3(0.032f, 0.006f, 0.004f), darkInkM, new Vector3(0f, 0f, sx * -6f), 0f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "iris", eyesOpen, new Vector3(sx * 0.033f, eyeY, zPlate), new Vector3(0.026f, 0.026f, 0.004f), irisM, default, 0.001f);
                CoffeeUrpMeshKit.Cyl(bundle, "hi", eyesOpen, new Vector3(sx * 0.037f, eyeY + 0.006f, zPlate - 0.0025f), 0.0055f, 0.003f, whitePaperM, new Vector3(90f, 0f, 0f), 10);
            }

            var eyesHalf = new GameObject("Eyes_Half").transform;
            eyesHalf.SetParent(expr, false);
            foreach (float sx in new[] { -1f, 1f })
            {
                CoffeeUrpMeshKit.ChamferBox(bundle, "iris_h", eyesHalf, new Vector3(sx * 0.033f, eyeY - 0.005f, zPlate), new Vector3(0.026f, 0.014f, 0.004f), irisM, default, 0.001f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "lid_h", eyesHalf, new Vector3(sx * 0.033f, eyeY + 0.007f, zPlate - 0.0015f), new Vector3(0.032f, 0.014f, 0.004f), skinShM, default, 0.001f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "lash_h", eyesHalf, new Vector3(sx * 0.033f, eyeY + 0.001f, zPlate - 0.0025f), new Vector3(0.032f, 0.005f, 0.003f), darkInkM, default, 0f);
            }
            eyesHalf.gameObject.SetActive(false);

            var eyesClosed = new GameObject("Eyes_Closed").transform;
            eyesClosed.SetParent(expr, false);
            foreach (float sx in new[] { -1f, 1f })
            {
                // Gentle downward-curved relaxed closed eyelids (u u), NOT happy (^ ^)!
                CoffeeUrpMeshKit.ChamferBox(bundle, "arc_c1", eyesClosed, new Vector3(sx * 0.025f, eyeY - 0.002f, zPlate - 0.001f), new Vector3(0.015f, 0.005f, 0.004f), darkInkM, new Vector3(0f, 0f, sx * -16f), 0f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "arc_c2", eyesClosed, new Vector3(sx * 0.039f, eyeY - 0.002f, zPlate - 0.001f), new Vector3(0.015f, 0.005f, 0.004f), darkInkM, new Vector3(0f, 0f, sx * +16f), 0f);
            }
            eyesClosed.gameObject.SetActive(false);

            var eyesWide = new GameObject("Eyes_Wide").transform;
            eyesWide.SetParent(expr, false);
            foreach (float sx in new[] { -1f, 1f })
            {
                CoffeeUrpMeshKit.Cyl(bundle, "sclera_w", eyesWide, new Vector3(sx * 0.033f, eyeY + 0.002f, zPlate + 0.0005f), 0.018f, 0.004f, whitePaperM, new Vector3(90f, 0f, 0f), 14);
                CoffeeUrpMeshKit.Cyl(bundle, "pupil_w", eyesWide, new Vector3(sx * 0.033f, eyeY + 0.002f, zPlate - 0.0020f), 0.010f, 0.003f, irisM, new Vector3(90f, 0f, 0f), 12);
                CoffeeUrpMeshKit.Cyl(bundle, "hi_w", eyesWide, new Vector3(sx * 0.037f, eyeY + 0.006f, zPlate - 0.0035f), 0.0045f, 0.002f, whitePaperM, new Vector3(90f, 0f, 0f), 10);
            }
            eyesWide.gameObject.SetActive(false);

            var eyesHappy = new GameObject("Eyes_Happy").transform;
            eyesHappy.SetParent(expr, false);
            foreach (float sx in new[] { -1f, 1f })
            {
                CoffeeUrpMeshKit.ChamferBox(bundle, "hap1", eyesHappy, new Vector3(sx * 0.026f, eyeY + 0.004f, zPlate - 0.001f), new Vector3(0.018f, 0.006f, 0.004f), darkInkM, new Vector3(0f, 0f, sx * -22f), 0f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "hap2", eyesHappy, new Vector3(sx * 0.040f, eyeY + 0.004f, zPlate - 0.001f), new Vector3(0.018f, 0.006f, 0.004f), darkInkM, new Vector3(0f, 0f, sx * 22f), 0f);
            }
            eyesHappy.gameObject.SetActive(false);

            // ---- MOUTHS (5 variants) ----
            var mNeut = new GameObject("Mouth_Neutral").transform;
            mNeut.SetParent(expr, false);
            CoffeeUrpMeshKit.ChamferBox(bundle, "m_neut", mNeut, new Vector3(0f, mouthY, zPlate - 0.001f), new Vector3(0.032f, 0.0065f, 0.004f), lipM, default, 0f);

            var mSmile = new GameObject("Mouth_Smile").transform;
            mSmile.SetParent(expr, false);
            CoffeeUrpMeshKit.ChamferBox(bundle, "ms_c", mSmile, new Vector3(0f, mouthY - 0.003f, zPlate - 0.001f), new Vector3(0.024f, 0.0065f, 0.004f), lipM, default, 0f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "ms_l", mSmile, new Vector3(-0.017f, mouthY + 0.003f, zPlate - 0.001f), new Vector3(0.016f, 0.006f, 0.004f), lipM, new Vector3(0f, 0f, -26f), 0f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "ms_r", mSmile, new Vector3(+0.017f, mouthY + 0.003f, zPlate - 0.001f), new Vector3(0.016f, 0.006f, 0.004f), lipM, new Vector3(0f, 0f, +26f), 0f);
            mSmile.gameObject.SetActive(false);

            var mPout = new GameObject("Mouth_Pout").transform;
            mPout.SetParent(expr, false);
            CoffeeUrpMeshKit.ChamferBox(bundle, "mp_c", mPout, new Vector3(0f, mouthY + 0.004f, zPlate - 0.001f), new Vector3(0.022f, 0.007f, 0.004f), lipM, default, 0f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "mp_l", mPout, new Vector3(-0.015f, mouthY - 0.003f, zPlate - 0.001f), new Vector3(0.015f, 0.006f, 0.004f), lipM, new Vector3(0f, 0f, +28f), 0f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "mp_r", mPout, new Vector3(+0.015f, mouthY - 0.003f, zPlate - 0.001f), new Vector3(0.015f, 0.006f, 0.004f), lipM, new Vector3(0f, 0f, -28f), 0f);
            mPout.gameObject.SetActive(false);

            var mYawn = new GameObject("Mouth_Yawn").transform;
            mYawn.SetParent(expr, false);
            CoffeeUrpMeshKit.Cyl(bundle, "my_rim", mYawn, new Vector3(0f, mouthY - 0.003f, zPlate), 0.017f, 0.004f, lipM, new Vector3(90f, 0f, 0f), 14);
            var myIn = CoffeeUrpMeshKit.Cyl(bundle, "my_in", mYawn, new Vector3(0f, mouthY - 0.003f, zPlate - 0.002f), 0.012f, 0.003f, mouthInsideM, new Vector3(90f, 0f, 0f), 14);
            myIn.transform.localScale = new Vector3(0.95f, 1.0f, 1.25f);
            mYawn.gameObject.SetActive(false);

            var mTalk = new GameObject("Mouth_TalkOpen").transform;
            mTalk.SetParent(expr, false);
            CoffeeUrpMeshKit.ChamferBox(bundle, "mt_rim", mTalk, new Vector3(0f, mouthY - 0.002f, zPlate), new Vector3(0.036f, 0.020f, 0.004f), lipM, default, 0.002f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "mt_in", mTalk, new Vector3(0f, mouthY - 0.002f, zPlate - 0.002f), new Vector3(0.028f, 0.013f, 0.003f), mouthInsideM, default, 0.001f);
            mTalk.gameObject.SetActive(false);

            // Wide joyful open-mouth big laugh (P4 "大笑"!)
            var mLaugh = new GameObject("Mouth_Laugh").transform;
            mLaugh.SetParent(expr, false);
            CoffeeUrpMeshKit.ChamferBox(bundle, "ml_rim", mLaugh, new Vector3(0f, mouthY - 0.002f, zPlate), new Vector3(0.052f, 0.028f, 0.004f), lipM, default, 0.003f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "ml_in", mLaugh, new Vector3(0f, mouthY - 0.004f, zPlate - 0.002f), new Vector3(0.044f, 0.020f, 0.003f), mouthInsideM, default, 0.002f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "ml_teeth", mLaugh, new Vector3(0f, mouthY + 0.005f, zPlate - 0.003f), new Vector3(0.042f, 0.007f, 0.002f), whitePaperM, default, 0f);
            mLaugh.gameObject.SetActive(false);

            // ---- BROWS (3 variants) ----
            var bFlat = new GameObject("Brow_Flat").transform;
            bFlat.SetParent(expr, false);
            foreach (float sx in new[] { -1f, 1f })
                CoffeeUrpMeshKit.ChamferBox(bundle, "bf", bFlat, new Vector3(sx * 0.033f, browY, zPlate - 0.0015f), new Vector3(0.032f, 0.006f, 0.004f), darkInkM, new Vector3(0f, 0f, sx * -3f), 0f);

            var bRaise = new GameObject("Brow_Raise").transform;
            bRaise.SetParent(expr, false);
            foreach (float sx in new[] { -1f, 1f })
                // Surprised/happy raised brows arch UP in center & taper gently outward (/ \), NOT angry (\ /)!
                CoffeeUrpMeshKit.ChamferBox(bundle, "br", bRaise, new Vector3(sx * 0.033f, browY + 0.011f, zPlate - 0.0015f), new Vector3(0.030f, 0.006f, 0.004f), darkInkM, new Vector3(0f, 0f, sx * -12f), 0f);
            bRaise.gameObject.SetActive(false);

            var bFrown = new GameObject("Brow_Frown").transform;
            bFrown.SetParent(expr, false);
            foreach (float sx in new[] { -1f, 1f })
                CoffeeUrpMeshKit.ChamferBox(bundle, "bfr", bFrown, new Vector3(sx * 0.032f, browY - 0.003f, zPlate - 0.0015f), new Vector3(0.030f, 0.0065f, 0.004f), darkInkM, new Vector3(0f, 0f, sx * +14f), 0f);
            bFrown.gameObject.SetActive(false);
        }

        /// <summary>
        /// Builds redesigned 1:1 (~1.71m) folded-cardstock Paper_Lin with prism limbs, visible crease shading,
        /// hinged sitting skirt flaps, and full swappable expression paper plates.
        /// </summary>
        public static Transform BuildPaperLinV5(Transform stageRoot, CoffeeUrpMeshKit.MeshBundle bundle, float floorY)
        {
            var old = stageRoot.Find("Paper_Lin");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

            const float T = 0.014f;
            var root = new GameObject("Paper_Lin").transform;
            root.SetParent(stageRoot, false);
            root.position = new Vector3(7.38f, floorY, -1.00f);
            root.eulerAngles = new Vector3(0f, 90f, 0f);

            var brass = CoffeeUrpMeshKit.SolidMat("Paper", "brass_fastener", new Color(0.78f, 0.60f, 0.26f), 0.78f, 0.52f);
            var skinM = CoffeeUrpMeshKit.CardM("v5_plin_skin", new Color(0.91f, 0.83f, 0.74f), 0.06f, 0);
            var skinSh = CoffeeUrpMeshKit.CardM("v5_plin_skinSh", new Color(0.79f, 0.70f, 0.61f), 0.06f, 0);
            var cheekM = CoffeeUrpMeshKit.CardM("v5_plin_cheek", new Color(0.89f, 0.71f, 0.66f), 0.06f, 0);
            var hairM = CoffeeUrpMeshKit.CardM("v5_plin_hair", new Color(0.67f, 0.58f, 0.50f), 0.07f, 1); // warm ash-beige matching 3D lin!
            var hairD = CoffeeUrpMeshKit.CardM("v5_plin_hairD", new Color(0.51f, 0.43f, 0.36f), 0.07f, 1);
            var hairEdge = CoffeeUrpMeshKit.CardM("v5_plin_hairEdge", new Color(0.78f, 0.70f, 0.60f), 0.06f, 0);
            var blouseM = CoffeeUrpMeshKit.CardM("v5_plin_blouse", new Color(0.88f, 0.83f, 0.76f), 0.07f, 0);
            var blouseSh = CoffeeUrpMeshKit.CardM("v5_plin_blouseSh", new Color(0.74f, 0.69f, 0.62f), 0.07f, 1);
            var skirtM = CoffeeUrpMeshKit.CardM("v5_plin_skirt", new Color(0.15f, 0.15f, 0.18f), 0.08f, 1);
            var skirtD = CoffeeUrpMeshKit.CardM("v5_plin_skirtD", new Color(0.09f, 0.09f, 0.12f), 0.08f, 1);
            var kraftEdge = CoffeeUrpMeshKit.CardM("v5_kraft_edge", new Color(0.83f, 0.76f, 0.65f), 0.06f, 2);
            var darkInk = CoffeeUrpMeshKit.CardM("v5_dark_ink", new Color(0.14f, 0.10f, 0.09f), 0.05f, 0);
            var eyeIris = CoffeeUrpMeshKit.CardM("v5_plin_iris", new Color(0.36f, 0.21f, 0.12f), 0.06f, 0);
            var eyeWhite = CoffeeUrpMeshKit.CardM("v5_paper_white", new Color(0.95f, 0.92f, 0.87f), 0.06f, 0);
            var lipM = CoffeeUrpMeshKit.CardM("v5_plin_lip", new Color(0.75f, 0.40f, 0.38f), 0.06f, 0);
            var mouthInM = CoffeeUrpMeshKit.CardM("v5_mouth_in", new Color(0.42f, 0.16f, 0.18f), 0.05f, 0);
            var shoeM = CoffeeUrpMeshKit.CardM("v5_plin_shoe", new Color(0.11f, 0.10f, 0.11f), 0.14f, 1);
            var stickM = CoffeeUrpMeshKit.CardM("kraft_brace", new Color(0.56f, 0.44f, 0.30f), 0.08f, 2);
            var tapeM = CoffeeUrpMeshKit.CardM("masking_tape", new Color(0.84f, 0.78f, 0.62f), 0.10f, 0);

            var hip = new GameObject("HipPivot").transform;
            hip.SetParent(root, false);
            hip.localPosition = new Vector3(0f, 0.90f, 0f);

            // Folded-prism legs (NO flat sticks!)
            foreach (float s in new[] { -1f, 1f })
            {
                bool right = s > 0f;
                var leg = new GameObject(right ? "LegR" : "LegL").transform;
                leg.SetParent(hip, false);
                leg.localPosition = new Vector3(s * 0.082f, -0.02f, 0f);
                BuildFoldedLimbPrism(bundle, "thigh", leg, new Vector3(0f, -0.22f, 0f), 0.086f, 0.44f, 0.044f, skinM, skinSh, kraftEdge);
                CoffeeUrpMeshKit.Cyl(bundle, "knee_pin", leg, new Vector3(0f, -0.43f, -0.022f), 0.011f, 0.010f, brass, new Vector3(90f, 0f, 0f));

                var shin = new GameObject(right ? "ShinR" : "ShinL").transform;
                shin.SetParent(leg, false);
                shin.localPosition = new Vector3(0f, -0.43f, 0f);
                BuildFoldedLimbPrism(bundle, "calf", shin, new Vector3(0f, -0.19f, 0f), 0.072f, 0.40f, 0.036f, skinM, skinSh, kraftEdge);
                CoffeeUrpMeshKit.ChamferBox(bundle, "sock", shin, new Vector3(0f, -0.37f, -0.002f), new Vector3(0.080f, 0.078f, 0.044f), blouseM, default, 0.003f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "shoe", shin, new Vector3(0f, -0.422f, -0.036f), new Vector3(0.086f, 0.056f, 0.150f), shoeM, default, 0.004f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "shoe_strap", shin, new Vector3(0f, -0.398f, -0.020f), new Vector3(0.090f, 0.012f, 0.022f), kraftEdge, default, 0f);
            }

            // Single Continuous 2-Segment Articulated Origami Skirt (v5.2 — ZERO mesh swapping! ZERO sudden pop! ZERO sofa/table clip!)
            // Upper panels (0.26m) hug thighs continuously from 5deg (standing) -> 88deg (seated);
            // Lower panels (0.20m, hinged at knees) drape continuously straight down over shins (4deg -> -74deg);
            // Back upper yoke (0.09m) stays >=+0.56m above cushion (+0.539m), while Back lower tail folds smoothly forward above cushion!
            var skirt = new GameObject("SkirtPivot").transform;
            skirt.SetParent(hip, false);
            skirt.localPosition = new Vector3(0f, 0.06f, 0f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "waistband", skirt, new Vector3(0f, 0.00f, 0f), new Vector3(0.255f, 0.056f, 0.145f), skirtD, default, 0.004f);

            // A. Front 2-Segment Pleated Apron (SkirtFrontFlap 0.365m = exact hip-to-knee length -> SkirtFrontLower 0.095m knee drape + petticoat!)
            var skirtFront = new GameObject("SkirtFrontFlap").transform;
            skirtFront.SetParent(skirt, false);
            skirtFront.localPosition = new Vector3(0f, -0.02f, -0.064f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "skirt_front_UC", skirtFront, new Vector3(0f, -0.182f, -0.010f), new Vector3(0.155f, 0.365f, T), skirtM, new Vector3(3f, 0f, 0f), 0.002f);
            foreach (float s in new[] { -1f, 1f })
            {
                CoffeeUrpMeshKit.ChamferBox(bundle, "skirt_pleat_U", skirtFront, new Vector3(s * 0.104f, -0.182f, -0.006f), new Vector3(0.112f, 0.365f, T), skirtD, new Vector3(3f, s * -12f, s * 2f), 0.002f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "skirt_edge_U", skirtFront, new Vector3(s * 0.148f, -0.182f, -0.012f), new Vector3(0.005f, 0.360f, 0.005f), kraftEdge, new Vector3(3f, 0f, s * 2f), 0f);
                CoffeeUrpMeshKit.Cyl(bundle, "skirt_btn_top", skirtFront, new Vector3(s * 0.054f, -0.080f, -0.014f), 0.014f, 0.009f, brass, new Vector3(87f, 0f, 0f), 12);
                CoffeeUrpMeshKit.Cyl(bundle, "skirt_btn_bot", skirtFront, new Vector3(s * 0.056f, -0.200f, -0.020f), 0.014f, 0.009f, brass, new Vector3(87f, 0f, 0f), 12);
            }
            var skirtFrontLower = new GameObject("SkirtFrontLower").transform;
            skirtFrontLower.SetParent(skirtFront, false);
            skirtFrontLower.localPosition = new Vector3(0f, -0.360f, -0.020f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "skirt_front_LC", skirtFrontLower, new Vector3(0f, -0.048f, -0.004f), new Vector3(0.165f, 0.098f, T), skirtM, new Vector3(3f, 0f, 0f), 0.002f);
            foreach (float s in new[] { -1f, 1f })
            {
                CoffeeUrpMeshKit.ChamferBox(bundle, "skirt_pleat_L", skirtFrontLower, new Vector3(s * 0.110f, -0.048f, -0.002f), new Vector3(0.114f, 0.098f, T), skirtD, new Vector3(3f, s * -12f, s * 2f), 0.002f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "skirt_edge_L", skirtFrontLower, new Vector3(s * 0.156f, -0.048f, -0.006f), new Vector3(0.005f, 0.096f, 0.005f), kraftEdge, new Vector3(3f, 0f, s * 2f), 0f);
            }
            CoffeeUrpMeshKit.ChamferBox(bundle, "petticoat_F", skirtFrontLower, new Vector3(0f, -0.100f, -0.008f), new Vector3(0.35f, 0.030f, 0.010f), blouseM, new Vector3(3f, 0f, 0f), 0f);

            // B. Back 2-Segment Accordion Flap (short 9cm upper yoke strictly above sofa cushion + sleek vertical lower tail that folds cleanly forward!)
            var skirtBack = new GameObject("SkirtBackFlap").transform;
            skirtBack.SetParent(skirt, false);
            skirtBack.localPosition = new Vector3(0f, -0.02f, 0.056f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "skirt_back_U", skirtBack, new Vector3(0f, -0.044f, 0.002f), new Vector3(0.260f, 0.090f, T), skirtD, default, 0.002f);
            var skirtBackLower = new GameObject("SkirtBackLower").transform;
            skirtBackLower.SetParent(skirtBack, false);
            skirtBackLower.localPosition = new Vector3(0f, -0.086f, 0.002f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "skirt_back_L", skirtBackLower, new Vector3(0f, -0.180f, 0.004f), new Vector3(0.275f, 0.365f, T), skirtD, new Vector3(-2f, 0f, 0f), 0.002f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "petticoat_B", skirtBackLower, new Vector3(0f, -0.365f, 0.010f), new Vector3(0.33f, 0.030f, 0.010f), blouseSh, new Vector3(-2f, 0f, 0f), 0f);

            // C. Left/Right 2-Segment Side Pleats (0.365m upper hugging entire outer thigh + 0.095m lower knee drape; sleek 9.2cm depth -> +8cm above cushion & -3cm under tabletop!)
            foreach (float s in new[] { -1f, 1f })
            {
                var skirtSide = new GameObject(s > 0f ? "SkirtSideR" : "SkirtSideL").transform;
                skirtSide.SetParent(skirt, false);
                skirtSide.localPosition = new Vector3(s * 0.126f, -0.02f, -0.018f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "skirt_side_U", skirtSide, new Vector3(s * 0.016f, -0.182f, -0.004f), new Vector3(0.022f, 0.365f, 0.092f), skirtM, new Vector3(2f, 0f, s * 5f), 0.003f);
                var skirtSideLower = new GameObject(s > 0f ? "SkirtSideLowerR" : "SkirtSideLowerL").transform;
                skirtSideLower.SetParent(skirtSide, false);
                skirtSideLower.localPosition = new Vector3(s * 0.028f, -0.360f, -0.008f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "skirt_side_L", skirtSideLower, new Vector3(s * 0.008f, -0.048f, -0.002f), new Vector3(0.020f, 0.098f, 0.092f), skirtD, new Vector3(2f, 0f, s * 3f), 0.003f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "petticoat_S", skirtSideLower, new Vector3(s * 0.012f, -0.100f, -0.004f), new Vector3(0.012f, 0.028f, 0.090f), blouseSh, default, 0f);
            }

            // Folded-cardstock torso (layered V-folded blouse + ruffled origami bib + visible kraft backing)
            var torso = new GameObject("TorsoPivot").transform;
            torso.SetParent(hip, false);
            torso.localPosition = new Vector3(0f, 0.05f, 0f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "blouse_back", torso, new Vector3(0f, 0.21f, 0.028f), new Vector3(0.26f, 0.42f, 0.028f), blouseSh, default, 0.003f);
            // Left & right slightly V-angled chest paper panels meeting at center crease
            CoffeeUrpMeshKit.ChamferBox(bundle, "blouse_front_L", torso, new Vector3(-0.062f, 0.21f, -0.022f), new Vector3(0.135f, 0.41f, 0.028f), blouseM, new Vector3(-3f, 10f, 0f), 0.003f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "blouse_front_R", torso, new Vector3(+0.062f, 0.21f, -0.022f), new Vector3(0.135f, 0.41f, 0.028f), blouseSh, new Vector3(-3f, -10f, 0f), 0.003f);
            CoffeeUrpMeshKit.Tri3(bundle, "ruffle_C", torso, new Vector3(-0.088f, 0.37f, -0.048f), new Vector3(0.088f, 0.37f, -0.048f), new Vector3(0f, 0.265f, -0.058f), 0.008f, blouseM);
            foreach (float s in new[] { -1f, 1f })
            {
                CoffeeUrpMeshKit.Tri3(bundle, "ruffle_S", torso, new Vector3(s * 0.045f, 0.38f, -0.050f), new Vector3(s * 0.118f, 0.36f, -0.044f), new Vector3(s * 0.072f, 0.285f, -0.054f), 0.007f, blouseSh);
                CoffeeUrpMeshKit.ChamferBox(bundle, "strap", torso, new Vector3(s * 0.098f, 0.40f, -0.002f), new Vector3(0.034f, 0.098f, 0.082f), blouseM, default, 0.002f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "blouse_edge", torso, new Vector3(s * 0.128f, 0.21f, -0.020f), new Vector3(0.005f, 0.40f, 0.038f), kraftEdge, default, 0f);
            }
            CoffeeUrpMeshKit.Tri3(bundle, "bow_L", torso, new Vector3(0f, 0.345f, -0.060f), new Vector3(-0.044f, 0.365f, -0.064f), new Vector3(-0.038f, 0.322f, -0.064f), 0.006f, skirtM);
            CoffeeUrpMeshKit.Tri3(bundle, "bow_R", torso, new Vector3(0f, 0.345f, -0.060f), new Vector3(0.038f, 0.322f, -0.064f), new Vector3(0.044f, 0.365f, -0.064f), 0.006f, skirtM);
            CoffeeUrpMeshKit.ChamferBox(bundle, "back_brace", torso, new Vector3(0f, 0.20f, 0.048f), new Vector3(0.022f, 0.38f, 0.009f), stickM, new Vector3(0f, 0f, 18f), 0f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "back_tape1", torso, new Vector3(-0.075f, 0.32f, 0.044f), new Vector3(0.058f, 0.028f, 0.003f), tapeM, new Vector3(0f, 0f, 10f), 0f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "back_tape2", torso, new Vector3(0.070f, 0.10f, 0.044f), new Vector3(0.058f, 0.028f, 0.003f), tapeM, new Vector3(0f, 0f, -8f), 0f);

            // Neck + Sculpted Folded-Paper Head + Swappable Expression Plates
            CoffeeUrpMeshKit.ChamferBox(bundle, "neck", torso, new Vector3(0f, 0.455f, -0.002f), new Vector3(0.058f, 0.100f, 0.036f), skinSh, default, 0.003f);
            var head = new GameObject("HeadPivot").transform;
            head.SetParent(torso, false);
            head.localPosition = new Vector3(0f, 0.485f, -0.004f);

            CoffeeUrpMeshKit.ChamferBox(bundle, "head_core", head, new Vector3(0f, 0.120f, 0.012f), new Vector3(0.158f, 0.202f, 0.098f), skinSh, default, 0.005f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "face_plane", head, new Vector3(0f, 0.112f, -0.042f), new Vector3(0.138f, 0.174f, 0.026f), skinM, default, 0.005f);
            CoffeeUrpMeshKit.Tri3(bundle, "nose", head, new Vector3(0f, 0.132f, -0.056f), new Vector3(-0.009f, 0.094f, -0.070f), new Vector3(0.009f, 0.094f, -0.070f), 0.006f, skinM);
            foreach (float sx in new[] { -1f, 1f })
                CoffeeUrpMeshKit.ChamferBox(bundle, "cheek", head, new Vector3(sx * 0.044f, 0.088f, -0.0555f), new Vector3(0.022f, 0.010f, 0.003f), cheekM, default, 0.001f);

            // Swappable expression plates!
            BuildExpressionPlates(bundle, head, -0.055f, 0.118f, 0.058f, 0.146f, darkInk, eyeIris, eyeWhite, lipM, mouthInM, skinM, skinSh);

            // Layered folded bob hair
            CoffeeUrpMeshKit.Cyl(bundle, "hair_dome_lo", head, new Vector3(0f, 0.195f, 0.012f), 0.110f, 0.044f, hairM, default, 14);
            CoffeeUrpMeshKit.Cyl(bundle, "hair_dome_hi", head, new Vector3(0f, 0.228f, 0.010f), 0.086f, 0.036f, hairM, default, 14);
            CoffeeUrpMeshKit.ChamferBox(bundle, "hair_back_outer", head, new Vector3(0f, 0.105f, 0.068f), new Vector3(0.184f, 0.205f, 0.034f), hairM, new Vector3(6f, 0f, 0f), 0.005f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "hair_nape_flick", head, new Vector3(0f, 0.015f, 0.072f), new Vector3(0.186f, 0.046f, 0.020f), hairD, new Vector3(12f, 0f, 0f), 0.003f);
            CoffeeUrpMeshKit.Tri3(bundle, "bang_C", head, new Vector3(-0.038f, 0.205f, -0.060f), new Vector3(0.038f, 0.205f, -0.060f), new Vector3(-0.004f, 0.168f, -0.066f), 0.008f, hairM);
            CoffeeUrpMeshKit.Tri3(bundle, "bang_L", head, new Vector3(-0.084f, 0.200f, -0.054f), new Vector3(-0.026f, 0.205f, -0.060f), new Vector3(-0.064f, 0.156f, -0.064f), 0.008f, hairD);
            CoffeeUrpMeshKit.Tri3(bundle, "bang_R", head, new Vector3(0.026f, 0.205f, -0.060f), new Vector3(0.084f, 0.200f, -0.054f), new Vector3(0.064f, 0.156f, -0.064f), 0.008f, hairD);
            foreach (float sx in new[] { -1f, 1f })
            {
                CoffeeUrpMeshKit.ChamferBox(bundle, "bob_side", head, new Vector3(sx * 0.094f, 0.105f, 0.008f), new Vector3(0.032f, 0.195f, 0.120f), hairM, new Vector3(0f, 0f, sx * -10f), 0.005f);
                CoffeeUrpMeshKit.Tri3(bundle, "bob_tip", head, new Vector3(sx * 0.084f, 0.045f, -0.036f), new Vector3(sx * 0.112f, 0.045f, 0.012f), new Vector3(sx * 0.084f, -0.038f, -0.020f), 0.009f, hairD);
                CoffeeUrpMeshKit.ChamferBox(bundle, "hair_edge", head, new Vector3(sx * 0.110f, 0.105f, -0.042f), new Vector3(0.005f, 0.175f, 0.006f), hairEdge, new Vector3(0f, 0f, sx * -10f), 0f);
            }

            // Full-scale folded-prism arms (L1=0.255m, L2=0.255m; NO thin flat white sticks!)
            foreach (float s in new[] { -1f, 1f })
            {
                bool posX = s > 0f;
                var arm = new GameObject(posX ? "ArmR" : "ArmL").transform;
                arm.SetParent(torso, false);
                arm.localPosition = new Vector3(s * 0.158f, 0.395f, -0.004f);
                BuildFoldedLimbPrism(bundle, "upper_arm", arm, new Vector3(0f, -0.128f, 0f), 0.060f, 0.270f, 0.036f, skinM, skinSh, kraftEdge);
                CoffeeUrpMeshKit.Cyl(bundle, "shoulder_pin", arm, new Vector3(0f, 0f, -0.020f), 0.012f, 0.010f, brass, new Vector3(90f, 0f, 0f));

                var fore = new GameObject(posX ? "ForeR" : "ForeL").transform;
                fore.SetParent(arm, false);
                fore.localPosition = new Vector3(0f, -0.255f, 0f);
                BuildFoldedLimbPrism(bundle, "fore_arm", fore, new Vector3(0f, -0.125f, 0f), 0.052f, 0.255f, 0.032f, skinM, skinSh, kraftEdge);
                CoffeeUrpMeshKit.Cyl(bundle, "elbow_pin", fore, new Vector3(0f, 0f, -0.018f), 0.010f, 0.010f, brass, new Vector3(90f, 0f, 0f));
                CoffeeUrpMeshKit.ChamferBox(bundle, "lace_cuff", fore, new Vector3(0f, -0.215f, 0f), new Vector3(0.076f, 0.058f, 0.044f), blouseM, new Vector3(0f, 0f, s * 6f), 0.003f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "lace_trim", fore, new Vector3(0f, -0.192f, -0.022f), new Vector3(0.080f, 0.012f, 0.006f), kraftEdge, default, 0f);

                var hand = new GameObject(posX ? "HandR" : "HandL").transform;
                hand.SetParent(fore, false);
                hand.localPosition = new Vector3(0f, -0.265f, 0f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "hand_palm", hand, new Vector3(0f, -0.010f, 0f), new Vector3(0.052f, 0.070f, 0.018f), skinM, default, 0.003f);
            }

            return root;
        }

        /// <summary>
        /// Builds NEW v5 seated Paper_Boy (round brass glasses, cobalt-blue folded sweater, NO scarf, NO beret)
        /// at the West end of Boy's table SM_Table19 (4.08, floorY+0.49, 0.22) facing East (rotY=270).
        /// </summary>
        public static Transform BuildPaperBoyV5(Transform parent, CoffeeUrpMeshKit.MeshBundle bundle, float floorY)
        {
            var old = parent.Find("Paper_Boy");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

            const float seatY = 0.49f;
            var root = new GameObject("Paper_Boy").transform;
            root.SetParent(parent, false);
            root.position = new Vector3(4.08f, floorY + seatY, 0.22f);
            root.eulerAngles = new Vector3(0f, 270f, 0f); // local -Z faces East (+X) across SM_Table19!

            var brass = CoffeeUrpMeshKit.SolidMat("Paper", "brass_fastener", new Color(0.78f, 0.60f, 0.26f), 0.78f, 0.52f);
            var sweaterM = CoffeeUrpMeshKit.CardM("v5_boy_sweater", new Color(0.22f, 0.39f, 0.62f), 0.07f, 1);
            var sweaterD = CoffeeUrpMeshKit.CardM("v5_boy_sweaterD", new Color(0.15f, 0.28f, 0.47f), 0.07f, 1);
            var collarM = CoffeeUrpMeshKit.CardM("v5_boy_collar", new Color(0.90f, 0.87f, 0.80f), 0.07f, 0);
            var trouserM = CoffeeUrpMeshKit.CardM("v5_boy_trouser", new Color(0.16f, 0.18f, 0.24f), 0.08f, 1);
            var trouserD = CoffeeUrpMeshKit.CardM("v5_boy_trouserD", new Color(0.11f, 0.13f, 0.18f), 0.08f, 1);
            var skinM = CoffeeUrpMeshKit.CardM("v5_boy_skin", new Color(0.90f, 0.81f, 0.72f), 0.06f, 0);
            var skinSh = CoffeeUrpMeshKit.CardM("v5_boy_skinSh", new Color(0.78f, 0.69f, 0.60f), 0.06f, 0);
            var hairM = CoffeeUrpMeshKit.CardM("v5_boy_hair", new Color(0.22f, 0.16f, 0.13f), 0.07f, 2);
            var hairD = CoffeeUrpMeshKit.CardM("v5_boy_hairD", new Color(0.15f, 0.11f, 0.09f), 0.07f, 2);
            var kraftEdge = CoffeeUrpMeshKit.CardM("v5_kraft_edge", new Color(0.83f, 0.76f, 0.65f), 0.06f, 2);
            var darkInk = CoffeeUrpMeshKit.CardM("v5_dark_ink", new Color(0.14f, 0.10f, 0.09f), 0.05f, 0);
            var eyeWhite = CoffeeUrpMeshKit.CardM("v5_paper_white", new Color(0.95f, 0.92f, 0.87f), 0.06f, 0);
            var lipM = CoffeeUrpMeshKit.CardM("v5_boy_lip", new Color(0.68f, 0.42f, 0.38f), 0.06f, 0);
            var mouthInM = CoffeeUrpMeshKit.CardM("v5_mouth_in", new Color(0.42f, 0.16f, 0.18f), 0.05f, 0);
            var shoeM = CoffeeUrpMeshKit.CardM("v5_boy_shoe", new Color(0.16f, 0.12f, 0.10f), 0.14f, 1);
            var stickM = CoffeeUrpMeshKit.CardM("kraft_brace", new Color(0.56f, 0.44f, 0.30f), 0.08f, 2);
            var tapeM = CoffeeUrpMeshKit.CardM("masking_tape", new Color(0.84f, 0.78f, 0.62f), 0.10f, 0);

            // Seated folded-prism legs (resting cleanly on floorY)
            var legs = new GameObject("Legs").transform;
            legs.SetParent(root, false);
            float kneeDist = 0.32f;
            foreach (float s in new[] { -1f, 1f })
            {
                float lx = s * 0.075f;
                CoffeeUrpMeshKit.ChamferBox(bundle, "thigh", legs, new Vector3(lx, 0.045f, -kneeDist * 0.48f), new Vector3(0.096f, 0.078f, kneeDist + 0.03f), trouserM, default, 0.004f);
                CoffeeUrpMeshKit.Cyl(bundle, "knee_pin", legs, new Vector3(lx, 0.045f, -kneeDist), 0.012f, 0.014f, brass, new Vector3(0f, 0f, 90f));
                BuildFoldedLimbPrism(bundle, "shin", legs, new Vector3(lx, -0.21f, -kneeDist), 0.082f, seatY - 0.01f, 0.042f, trouserM, trouserD, kraftEdge);
                CoffeeUrpMeshKit.ChamferBox(bundle, "shoe", legs, new Vector3(lx, -seatY + 0.028f, -kneeDist - 0.035f), new Vector3(0.096f, 0.056f, 0.140f), shoeM, default, 0.004f);
            }
            CoffeeUrpMeshKit.ChamferBox(bundle, "seat_pad", legs, new Vector3(0f, 0.008f, 0f), new Vector3(0.24f, 0.012f, 0.14f), stickM, default, 0.002f);

            // Upper Body (V-folded cobalt blue sweater + crisp white shirt V-collar; NO scarf!)
            var body = new GameObject("Body").transform;
            body.SetParent(root, false);
            body.localPosition = new Vector3(0f, 0.04f, 0f);

            CoffeeUrpMeshKit.ChamferBox(bundle, "sw_back", body, new Vector3(0f, 0.27f, 0.024f), new Vector3(0.32f, 0.50f, 0.028f), sweaterD, default, 0.004f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "sw_front_L", body, new Vector3(-0.078f, 0.27f, -0.020f), new Vector3(0.168f, 0.49f, 0.028f), sweaterM, new Vector3(0f, 10f, 0f), 0.004f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "sw_front_R", body, new Vector3(+0.078f, 0.27f, -0.020f), new Vector3(0.168f, 0.49f, 0.028f), sweaterD, new Vector3(0f, -10f, 0f), 0.004f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "sw_hem", body, new Vector3(0f, 0.045f, -0.004f), new Vector3(0.33f, 0.052f, 0.076f), sweaterD, default, 0.003f);
            // Crisp white shirt V-collar peeking out of blue sweater neckline
            CoffeeUrpMeshKit.Tri3(bundle, "vneck_shirt", body, new Vector3(-0.055f, 0.515f, -0.038f), new Vector3(0.055f, 0.515f, -0.038f), new Vector3(0f, 0.415f, -0.042f), 0.007f, collarM);
            CoffeeUrpMeshKit.Tri3(bundle, "collar_L", body, new Vector3(-0.008f, 0.525f, -0.044f), new Vector3(-0.072f, 0.518f, -0.040f), new Vector3(-0.044f, 0.468f, -0.046f), 0.006f, collarM);
            CoffeeUrpMeshKit.Tri3(bundle, "collar_R", body, new Vector3(0.008f, 0.525f, -0.044f), new Vector3(0.044f, 0.468f, -0.046f), new Vector3(0.072f, 0.518f, -0.040f), 0.006f, collarM);
            CoffeeUrpMeshKit.ChamferBox(bundle, "back_brace", body, new Vector3(0f, 0.27f, 0.044f), new Vector3(0.020f, 0.44f, 0.008f), stickM, new Vector3(0f, 0f, -18f), 0f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "back_tape", body, new Vector3(0.07f, 0.36f, 0.041f), new Vector3(0.058f, 0.028f, 0.003f), tapeM, new Vector3(0f, 0f, 8f), 0f);

            // Folded-prism articulated arms resting cleanly +4cm ABOVE tabletop height (ZERO table/cup clipping!)
            foreach (float s in new[] { -1f, 1f })
            {
                bool rightSide = s > 0f;
                var arm = new GameObject(rightSide ? "ArmR" : "ArmL").transform;
                arm.SetParent(body, false);
                arm.localPosition = new Vector3(s * 0.178f, 0.485f, -0.008f);
                arm.localEulerAngles = new Vector3(18f, s * -8f, s * 6f);
                BuildFoldedLimbPrism(bundle, "upper", arm, new Vector3(0f, -0.115f, 0f), 0.074f, 0.240f, 0.042f, sweaterM, sweaterD, kraftEdge);
                CoffeeUrpMeshKit.Cyl(bundle, "shoulder_pin", arm, new Vector3(0f, 0f, -0.024f), 0.012f, 0.010f, brass, new Vector3(90f, 0f, 0f));

                var fore = new GameObject(rightSide ? "ForeR" : "ForeL").transform;
                fore.SetParent(arm, false);
                fore.localPosition = new Vector3(0f, -0.220f, -0.006f);
                fore.localEulerAngles = new Vector3(76f, s * 16f, s * -4f);
                BuildFoldedLimbPrism(bundle, "fore", fore, new Vector3(0f, -0.095f, 0f), 0.064f, 0.200f, 0.036f, sweaterM, sweaterD, kraftEdge);
                CoffeeUrpMeshKit.Cyl(bundle, "elbow_pin", fore, new Vector3(0f, 0f, -0.020f), 0.010f, 0.010f, brass, new Vector3(90f, 0f, 0f));
                CoffeeUrpMeshKit.ChamferBox(bundle, "cuff", fore, new Vector3(0f, -0.175f, 0f), new Vector3(0.072f, 0.028f, 0.042f), sweaterD, default, 0.003f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "hand", fore, new Vector3(0f, -0.205f, 0f), new Vector3(0.054f, 0.064f, 0.018f), skinM, default, 0.003f);
            }

            // Neck + Head + Round Wire Glasses (thickened 3.2mm radius so zero aliasing!) + NO beret!
            CoffeeUrpMeshKit.ChamferBox(bundle, "neck", body, new Vector3(0f, 0.530f, 0f), new Vector3(0.056f, 0.095f, 0.036f), skinSh, default, 0.003f);
            var head = new GameObject("Head").transform;
            head.SetParent(body, false);
            head.localPosition = new Vector3(0f, 0.550f, -0.002f);

            CoffeeUrpMeshKit.ChamferBox(bundle, "head_core", head, new Vector3(0f, 0.125f, 0.010f), new Vector3(0.152f, 0.196f, 0.092f), skinSh, default, 0.005f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "face_plane", head, new Vector3(0f, 0.120f, -0.040f), new Vector3(0.134f, 0.170f, 0.024f), skinM, default, 0.005f);
            CoffeeUrpMeshKit.Tri3(bundle, "nose", head, new Vector3(0f, 0.138f, -0.054f), new Vector3(-0.008f, 0.100f, -0.066f), new Vector3(0.008f, 0.100f, -0.066f), 0.005f, skinM);

            BuildExpressionPlates(bundle, head, -0.053f, 0.128f, 0.068f, 0.155f, darkInk, darkInk, eyeWhite, lipM, mouthInM, skinM, skinSh);

            // Layered messy short folded-paper hair (NO beret!)
            CoffeeUrpMeshKit.ChamferBox(bundle, "hair_back", head, new Vector3(0f, 0.145f, 0.058f), new Vector3(0.168f, 0.185f, 0.036f), hairD, default, 0.005f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "hair_top", head, new Vector3(0f, 0.222f, 0.006f), new Vector3(0.168f, 0.054f, 0.118f), hairM, new Vector3(-5f, 0f, -4f), 0.006f);
            CoffeeUrpMeshKit.Tri3(bundle, "hair_tuft1", head, new Vector3(-0.072f, 0.215f, -0.048f), new Vector3(0.020f, 0.222f, -0.054f), new Vector3(-0.032f, 0.164f, -0.060f), 0.009f, hairM);
            CoffeeUrpMeshKit.Tri3(bundle, "hair_tuft2", head, new Vector3(0.008f, 0.220f, -0.054f), new Vector3(0.078f, 0.212f, -0.048f), new Vector3(0.046f, 0.166f, -0.060f), 0.009f, hairD);
            foreach (float sx in new[] { -1f, 1f })
                CoffeeUrpMeshKit.ChamferBox(bundle, "hair_side", head, new Vector3(sx * 0.082f, 0.160f, 0.004f), new Vector3(0.022f, 0.112f, 0.088f), hairM, default, 0.004f);

            // Round brass spectacles (3.2mm rod radius so cleanly >= 3px at close/mid range, zero flicker!)
            var glass = new GameObject("Glasses").transform;
            glass.SetParent(head, false);
            glass.localPosition = new Vector3(0f, 0.128f, -0.068f);
            CoffeeUrpMeshKit.Rod(bundle, "bridge", glass, new Vector3(-0.013f, 0.003f, 0f), new Vector3(0.013f, 0.003f, 0f), 0.0032f, brass, 8);
            foreach (float sx in new[] { -1f, 1f })
            {
                float cx = sx * 0.034f, r = 0.021f;
                int segs = 14;
                for (int k = 0; k < segs; k++)
                {
                    float a0 = k * Mathf.PI * 2f / segs, a1 = (k + 1) * Mathf.PI * 2f / segs;
                    CoffeeUrpMeshKit.Rod(bundle, "rim", glass,
                        new Vector3(cx + Mathf.Cos(a0) * r, Mathf.Sin(a0) * r, 0f),
                        new Vector3(cx + Mathf.Cos(a1) * r, Mathf.Sin(a1) * r, 0f),
                        0.0030f, brass, 8);
                }
                CoffeeUrpMeshKit.Rod(bundle, "temple", glass, new Vector3(cx + sx * r, 0.002f, 0f), new Vector3(sx * 0.078f, 0.006f, 0.076f), 0.0028f, brass, 8);
            }

            body.localEulerAngles = new Vector3(-3f, 0f, 0f);
            head.localEulerAngles = new Vector3(10f, 0f, 0f); // looking down at menu on table in S03
            return root;
        }

        /// <summary>
        /// Builds redesigned Paper_P3 with:
        /// 1) Full standing/walking articulated rig (HipPivot -> LegL/ShinL/LegR/ShinR + TorsoPivot -> Head/ArmL/ForeL/ArmR/ForeR)
        ///    so P3 can sit on Stool_2 (6.32,-0.95), dismount cleanly, and walk W7 to SE booth!
        /// 2) Authentic flat wide-disc tilted French Red Beret (ZERO cone/lampshade shape from any angle!).
        /// 3) Swappable expression plates (Eyes_Open/Happy, Mouth_Neutral/Smile).
        /// </summary>
        public static Transform BuildPaperP3V5(Transform parent, CoffeeUrpMeshKit.MeshBundle bundle, float floorY)
        {
            var old = parent.Find("Paper_P3");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

            var root = new GameObject("Paper_P3").transform;
            root.SetParent(parent, false);
            // Default seated on Stool_2 (6.32, -0.95), facing East bar (rotY=270 => local -Z faces +X toward bar!)
            root.position = new Vector3(6.32f, floorY, -0.95f);
            root.eulerAngles = new Vector3(0f, 270f, 0f);

            var brass = CoffeeUrpMeshKit.SolidMat("Paper", "brass_fastener", new Color(0.78f, 0.60f, 0.26f), 0.78f, 0.52f);
            var coatM = CoffeeUrpMeshKit.CardM("v5_p3_coat", new Color(0.64f, 0.44f, 0.28f), 0.07f, 1);
            var coatD = CoffeeUrpMeshKit.CardM("v5_p3_coatD", new Color(0.47f, 0.31f, 0.19f), 0.07f, 1);
            var legM = CoffeeUrpMeshKit.CardM("v5_p3_leg", new Color(0.22f, 0.17f, 0.14f), 0.08f, 1);
            var legD = CoffeeUrpMeshKit.CardM("v5_p3_legD", new Color(0.15f, 0.12f, 0.10f), 0.08f, 1);
            var skinM = CoffeeUrpMeshKit.CardM("v5_p3_skin", new Color(0.91f, 0.83f, 0.75f), 0.06f, 0);
            var skinSh = CoffeeUrpMeshKit.CardM("v5_p3_skinSh", new Color(0.79f, 0.71f, 0.63f), 0.06f, 0);
            var hairM = CoffeeUrpMeshKit.CardM("v5_p3_hair", new Color(0.20f, 0.13f, 0.10f), 0.07f, 2);
            var hairD = CoffeeUrpMeshKit.CardM("v5_p3_hairD", new Color(0.13f, 0.08f, 0.06f), 0.07f, 2);
            var beretM = CoffeeUrpMeshKit.CardM("v5_p3_beret", new Color(0.74f, 0.19f, 0.20f), 0.08f, 1);
            var beretD = CoffeeUrpMeshKit.CardM("v5_p3_beretD", new Color(0.54f, 0.13f, 0.14f), 0.08f, 1);
            var kraftEdge = CoffeeUrpMeshKit.CardM("v5_kraft_edge", new Color(0.83f, 0.76f, 0.65f), 0.06f, 2);
            var darkInk = CoffeeUrpMeshKit.CardM("v5_dark_ink", new Color(0.14f, 0.10f, 0.09f), 0.05f, 0);
            var eyeWhite = CoffeeUrpMeshKit.CardM("v5_paper_white", new Color(0.95f, 0.92f, 0.87f), 0.06f, 0);
            var lipM = CoffeeUrpMeshKit.CardM("v5_p3_lip", new Color(0.74f, 0.28f, 0.28f), 0.06f, 0);
            var mouthInM = CoffeeUrpMeshKit.CardM("v5_mouth_in", new Color(0.42f, 0.16f, 0.18f), 0.05f, 0);
            var shoeM = CoffeeUrpMeshKit.CardM("v5_p3_shoe", new Color(0.12f, 0.09f, 0.09f), 0.15f, 1);
            var stickM = CoffeeUrpMeshKit.CardM("kraft_brace", new Color(0.56f, 0.44f, 0.30f), 0.08f, 2);
            var tapeM = CoffeeUrpMeshKit.CardM("masking_tape", new Color(0.84f, 0.78f, 0.62f), 0.10f, 0);

            // Full walking HipPivot (local y=0.835 sits flush ON TOP of Stool_2 h=0.795m -> ZERO seat penetration!, or y=0.86 when standing!)
            var hip = new GameObject("HipPivot").transform;
            hip.SetParent(root, false);
            hip.localPosition = new Vector3(0f, 0.835f, 0f); // seated cleanly ON TOP of Stool_2 cushion!

            // Articulated folded-prism legs (seated angle by default: thighs +82deg forward, shins -82deg down!)
            foreach (float s in new[] { -1f, 1f })
            {
                bool right = s > 0f;
                var leg = new GameObject(right ? "LegR" : "LegL").transform;
                leg.SetParent(hip, false);
                leg.localPosition = new Vector3(s * 0.074f, -0.01f, 0f);
                leg.localEulerAngles = new Vector3(+82f, 0f, 0f); // seated forward (-Z) on stool!
                BuildFoldedLimbPrism(bundle, "thigh", leg, new Vector3(0f, -0.17f, 0f), 0.082f, 0.34f, 0.044f, legM, legD, kraftEdge);
                CoffeeUrpMeshKit.Cyl(bundle, "knee_pin", leg, new Vector3(0f, -0.33f, -0.020f), 0.011f, 0.010f, brass, new Vector3(90f, 0f, 0f));

                var shin = new GameObject(right ? "ShinR" : "ShinL").transform;
                shin.SetParent(leg, false);
                shin.localPosition = new Vector3(0f, -0.33f, 0f);
                shin.localEulerAngles = new Vector3(-84f, 0f, 0f); // vertical shins reaching footrest!
                BuildFoldedLimbPrism(bundle, "calf", shin, new Vector3(0f, -0.20f, 0f), 0.070f, 0.42f, 0.036f, legM, legD, kraftEdge);
                CoffeeUrpMeshKit.ChamferBox(bundle, "shoe", shin, new Vector3(0f, -0.43f, -0.035f), new Vector3(0.084f, 0.052f, 0.135f), shoeM, default, 0.004f);
            }

            // Folded tweed pelvis bridge directly on HipPivot (bottom at hip - 0.014 = +0.761m -> cleanly above +0.680m stool cushion!)
            CoffeeUrpMeshKit.ChamferBox(bundle, "p3_pelvis_bridge", hip, new Vector3(0f, 0.022f, 0.002f), new Vector3(0.265f, 0.072f, 0.088f), coatD, default, 0.004f);

            // Torso ("Body" alias so both v4-style & v5-style queries find it cleanly)
            var body = new GameObject("Body").transform;
            body.SetParent(hip, false);
            body.localPosition = new Vector3(0f, 0.03f, 0f);

            CoffeeUrpMeshKit.ChamferBox(bundle, "coat_back", body, new Vector3(0f, 0.275f, 0.024f), new Vector3(0.30f, 0.48f, 0.028f), coatD, default, 0.004f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "coat_front_L", body, new Vector3(-0.074f, 0.275f, -0.020f), new Vector3(0.160f, 0.48f, 0.026f), coatM, new Vector3(0f, 10f, 0f), 0.004f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "coat_front_R", body, new Vector3(+0.074f, 0.275f, -0.020f), new Vector3(0.160f, 0.48f, 0.026f), coatD, new Vector3(0f, -10f, 0f), 0.004f);
            CoffeeUrpMeshKit.Tri3(bundle, "lapel_L", body, new Vector3(-0.005f, 0.50f, -0.036f), new Vector3(-0.082f, 0.49f, -0.034f), new Vector3(-0.022f, 0.34f, -0.038f), 0.007f, coatD);
            CoffeeUrpMeshKit.Tri3(bundle, "lapel_R", body, new Vector3(0.005f, 0.50f, -0.036f), new Vector3(0.022f, 0.34f, -0.038f), new Vector3(0.082f, 0.49f, -0.034f), 0.007f, coatD);
            for (int b = -2; b <= 2; b++)
                CoffeeUrpMeshKit.Cyl(bundle, "pearl", body, new Vector3(b * 0.022f, 0.515f - Mathf.Abs(b) * 0.006f, -0.042f), 0.0085f, 0.006f, eyeWhite, new Vector3(90f, 0f, 0f));
            for (int k = 0; k < 3; k++)
                CoffeeUrpMeshKit.Cyl(bundle, "btn", body, new Vector3(0.020f, 0.31f - 0.088f * k, -0.038f), 0.011f, 0.006f, brass, new Vector3(90f, 0f, 0f));
            CoffeeUrpMeshKit.ChamferBox(bundle, "back_brace", body, new Vector3(0f, 0.27f, 0.044f), new Vector3(0.020f, 0.44f, 0.008f), stickM, new Vector3(0f, 0f, 20f), 0f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "back_tape", body, new Vector3(-0.07f, 0.38f, 0.041f), new Vector3(0.056f, 0.026f, 0.003f), tapeM, new Vector3(0f, 0f, -6f), 0f);

            // Articulated folded-prism arms resting cleanly above bar top (ZERO bar clip!)
            foreach (float s in new[] { -1f, 1f })
            {
                bool rightSide = s > 0f;
                var arm = new GameObject(rightSide ? "ArmR" : "ArmL").transform;
                arm.SetParent(body, false);
                arm.localPosition = new Vector3(s * 0.168f, 0.485f, -0.006f);
                arm.localEulerAngles = new Vector3(8f, s * -8f, s * 8f);
                BuildFoldedLimbPrism(bundle, "upper", arm, new Vector3(0f, -0.115f, 0f), 0.068f, 0.240f, 0.038f, coatM, coatD, kraftEdge);
                CoffeeUrpMeshKit.Cyl(bundle, "shoulder_pin", arm, new Vector3(0f, 0f, -0.022f), 0.011f, 0.010f, brass, new Vector3(90f, 0f, 0f));

                var fore = new GameObject(rightSide ? "ForeR" : "ForeL").transform;
                fore.SetParent(arm, false);
                fore.localPosition = new Vector3(0f, -0.220f, -0.006f);
                fore.localEulerAngles = new Vector3(86f, s * 14f, s * -4f);
                BuildFoldedLimbPrism(bundle, "fore", fore, new Vector3(0f, -0.095f, 0f), 0.058f, 0.200f, 0.034f, coatM, coatD, kraftEdge);
                CoffeeUrpMeshKit.Cyl(bundle, "elbow_pin", fore, new Vector3(0f, 0f, -0.018f), 0.009f, 0.010f, brass, new Vector3(90f, 0f, 0f));
                CoffeeUrpMeshKit.ChamferBox(bundle, "cuff", fore, new Vector3(0f, -0.175f, 0f), new Vector3(0.068f, 0.026f, 0.040f), coatD, default, 0.003f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "hand", fore, new Vector3(0f, -0.205f, 0f), new Vector3(0.050f, 0.062f, 0.016f), skinM, default, 0.003f);
            }

            // Neck + Head + Swappable Expression Plates + AUTHENTIC FLAT TILTED FRENCH BERET (ZERO LAMPSHADE!)
            CoffeeUrpMeshKit.ChamferBox(bundle, "neck", body, new Vector3(0f, 0.525f, 0f), new Vector3(0.052f, 0.095f, 0.034f), skinSh, default, 0.003f);
            var head = new GameObject("Head").transform;
            head.SetParent(body, false);
            head.localPosition = new Vector3(0f, 0.545f, -0.002f);

            CoffeeUrpMeshKit.ChamferBox(bundle, "head_core", head, new Vector3(0f, 0.122f, 0.010f), new Vector3(0.148f, 0.192f, 0.090f), skinSh, default, 0.005f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "face_plane", head, new Vector3(0f, 0.118f, -0.039f), new Vector3(0.130f, 0.166f, 0.024f), skinM, default, 0.005f);
            CoffeeUrpMeshKit.Tri3(bundle, "nose", head, new Vector3(0f, 0.135f, -0.052f), new Vector3(-0.008f, 0.098f, -0.064f), new Vector3(0.008f, 0.098f, -0.064f), 0.005f, skinM);

            BuildExpressionPlates(bundle, head, -0.052f, 0.125f, 0.066f, 0.152f, darkInk, darkInk, eyeWhite, lipM, mouthInM, skinM, skinSh);

            // Soft wavy Parisian bob hair framing face (tucks cleanly beneath the tilted beret!)
            CoffeeUrpMeshKit.ChamferBox(bundle, "hair_back", head, new Vector3(0f, 0.118f, 0.062f), new Vector3(0.172f, 0.195f, 0.038f), hairM, new Vector3(6f, 0f, 0f), 0.005f);
            foreach (float sx in new[] { -1f, 1f })
            {
                CoffeeUrpMeshKit.ChamferBox(bundle, "bob_side", head, new Vector3(sx * 0.084f, 0.115f, 0.006f), new Vector3(0.026f, 0.168f, 0.096f), hairM, new Vector3(0f, 0f, sx * -7f), 0.005f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "bob_curl", head, new Vector3(sx * 0.078f, 0.032f, 0.012f), new Vector3(0.030f, 0.044f, 0.088f), hairD, new Vector3(0f, 0f, sx * 16f), 0.004f);
            }
            CoffeeUrpMeshKit.Tri3(bundle, "bang_sweep", head, new Vector3(-0.074f, 0.196f, -0.048f), new Vector3(0.068f, 0.204f, -0.048f), new Vector3(-0.046f, 0.156f, -0.056f), 0.008f, hairD);

            // Authentic Flat Asymmetric French Red Beret snugly seated on skull (zero floating gap from side/back!)
            var beret = new GameObject("FrenchBeretV5").transform;
            beret.SetParent(head, false);
            beret.localPosition = new Vector3(0.018f, 0.204f, 0.006f);
            beret.localEulerAngles = new Vector3(5f, 0f, -15f);
            // Narrow inner headband snugly hugging skull
            CoffeeUrpMeshKit.Cyl(bundle, "beret_band", beret, new Vector3(-0.006f, -0.012f, 0f), 0.082f, 0.026f, beretD, default, 18);
            // Lower bevel of flat pancake disc (flares outward, NOT downward like a lampshade!)
            var discLo = CoffeeUrpMeshKit.Cyl(bundle, "beret_disc_lo", beret, new Vector3(0.012f, 0.006f, 0f), 0.128f, 0.020f, beretD, default, 20);
            discLo.transform.localScale = new Vector3(1.06f, 1.0f, 0.96f);
            // Flat soft top crown (slightly smaller radius, low height 0.022m -> unmistakable flat beret profile from EVERY angle!)
            var discHi = CoffeeUrpMeshKit.Cyl(bundle, "beret_disc_hi", beret, new Vector3(0.010f, 0.022f, 0f), 0.118f, 0.018f, beretM, default, 20);
            discHi.transform.localScale = new Vector3(1.04f, 1.0f, 0.95f);
            // Tiny flat cap & iconic Parisian cabillou stem on top center
            var discCap = CoffeeUrpMeshKit.Cyl(bundle, "beret_cap", beret, new Vector3(0.008f, 0.032f, 0f), 0.078f, 0.008f, beretM, default, 16);
            discCap.transform.localScale = new Vector3(1.02f, 1.0f, 0.95f);
            CoffeeUrpMeshKit.Cyl(bundle, "beret_stem", beret, new Vector3(0.008f, 0.044f, 0f), 0.0065f, 0.018f, beretD, new Vector3(8f, 0f, -10f), 10);

            body.localEulerAngles = new Vector3(-3f, 0f, 0f);
            return root;
        }

        /// <summary>
        /// Builds redesigned folded-cardstock seated customer (P1, P2, P4, P5, P6) with folded-prism limbs
        /// and swappable expression plates.
        /// Note: P4 is placed at the East end of SM_Table10 (1.50, floorY+0.49, -1.57) facing West (rotY=90)!
        /// </summary>
        public static Transform BuildCustomerV5(Transform parent, CoffeeUrpMeshKit.MeshBundle bundle, float floorY, PaperCustomerSpec spec, int idx)
        {
            var old = parent.Find($"Paper_{spec.id}");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

            var palettes = new Dictionary<string, (Color coat, Color leg, Color skin, Color hair, Color hat)>
            {
                ["P1"] = (new Color(0.24f, 0.31f, 0.38f), new Color(0.15f, 0.16f, 0.20f), new Color(0.89f, 0.81f, 0.71f), new Color(0.18f, 0.14f, 0.12f), new Color(0.62f, 0.16f, 0.20f)),
                ["P2"] = (new Color(0.22f, 0.26f, 0.34f), new Color(0.14f, 0.15f, 0.18f), new Color(0.86f, 0.78f, 0.69f), new Color(0.28f, 0.26f, 0.25f), new Color(0.32f, 0.27f, 0.22f)),
                ["P4"] = (new Color(0.31f, 0.38f, 0.25f), new Color(0.19f, 0.18f, 0.15f), new Color(0.90f, 0.82f, 0.73f), new Color(0.18f, 0.13f, 0.10f), new Color(0.76f, 0.20f, 0.17f)),
                ["P5"] = (new Color(0.46f, 0.43f, 0.38f), new Color(0.23f, 0.22f, 0.20f), new Color(0.88f, 0.80f, 0.70f), new Color(0.24f, 0.20f, 0.17f), new Color(0.76f, 0.58f, 0.25f)),
                ["P6"] = (new Color(0.29f, 0.30f, 0.34f), new Color(0.18f, 0.18f, 0.20f), new Color(0.87f, 0.79f, 0.69f), new Color(0.17f, 0.14f, 0.12f), new Color(0.40f, 0.34f, 0.29f)),
            };
            var pal = palettes.ContainsKey(spec.id) ? palettes[spec.id] : palettes["P1"];

            var brass = CoffeeUrpMeshKit.SolidMat("Paper", "brass_fastener", new Color(0.78f, 0.60f, 0.26f), 0.78f, 0.52f);
            var coatM = CoffeeUrpMeshKit.CardM($"v5_coat_{spec.id}", pal.coat, 0.07f, 1);
            var coatD = CoffeeUrpMeshKit.CardM($"v5_coatD_{spec.id}", pal.coat * 0.72f, 0.07f, 1);
            var legM = CoffeeUrpMeshKit.CardM($"v5_leg_{spec.id}", pal.leg, 0.08f, 1);
            var legD = CoffeeUrpMeshKit.CardM($"v5_legD_{spec.id}", pal.leg * 0.72f, 0.08f, 1);
            var skinM = CoffeeUrpMeshKit.CardM($"v5_skin_{spec.id}", pal.skin, 0.06f, 0);
            var skinSh = CoffeeUrpMeshKit.CardM($"v5_skinSh_{spec.id}", pal.skin * 0.86f, 0.06f, 0);
            var hairM = CoffeeUrpMeshKit.CardM($"v5_hair_{spec.id}", pal.hair, 0.07f, 2);
            var hatM = CoffeeUrpMeshKit.CardM($"v5_hat_{spec.id}", pal.hat, 0.08f, 1);
            var hatD = CoffeeUrpMeshKit.CardM($"v5_hatD_{spec.id}", pal.hat * 0.74f, 0.08f, 1);
            var kraftEdge = CoffeeUrpMeshKit.CardM("v5_kraft_edge", new Color(0.83f, 0.76f, 0.65f), 0.06f, 2);
            var darkInk = CoffeeUrpMeshKit.CardM("v5_dark_ink", new Color(0.14f, 0.10f, 0.09f), 0.05f, 0);
            var eyeWhite = CoffeeUrpMeshKit.CardM("v5_paper_white", new Color(0.95f, 0.92f, 0.87f), 0.06f, 0);
            var lipM = CoffeeUrpMeshKit.CardM($"v5_lip_{spec.id}", new Color(0.68f, 0.38f, 0.36f), 0.06f, 0);
            var mouthInM = CoffeeUrpMeshKit.CardM("v5_mouth_in", new Color(0.42f, 0.16f, 0.18f), 0.05f, 0);
            var shoeM = CoffeeUrpMeshKit.CardM("v5_shoe_dark", new Color(0.10f, 0.09f, 0.09f), 0.16f, 1);
            var stickM = CoffeeUrpMeshKit.CardM("kraft_brace", new Color(0.56f, 0.44f, 0.30f), 0.08f, 2);
            var tapeM = CoffeeUrpMeshKit.CardM("masking_tape", new Color(0.84f, 0.78f, 0.62f), 0.10f, 0);

            var root = new GameObject($"Paper_{spec.id}").transform;
            root.SetParent(parent, false);
            root.position = new Vector3(spec.x, floorY + spec.seatY, spec.z);
            root.eulerAngles = new Vector3(0f, spec.unity_36people_rotY, 0f);

            // Folded-prism seated legs
            var legs = new GameObject("Legs").transform;
            legs.SetParent(root, false);
            float kneeDist = spec.id == "P4" ? 0.28f : (spec.id == "P6" ? 0.32f : 0.34f);
            foreach (float s in new[] { -1f, 1f })
            {
                float lx = s * 0.072f;
                CoffeeUrpMeshKit.ChamferBox(bundle, "thigh", legs, new Vector3(lx, 0.044f, -kneeDist * 0.48f), new Vector3(0.094f, 0.076f, kneeDist + 0.03f), legM, default, 0.004f);
                CoffeeUrpMeshKit.Cyl(bundle, "knee_pin", legs, new Vector3(lx, 0.044f, -kneeDist), 0.012f, 0.014f, brass, new Vector3(0f, 0f, 90f));
                BuildFoldedLimbPrism(bundle, "shin", legs, new Vector3(lx, -spec.seatY * 0.46f, -kneeDist), 0.080f, spec.seatY - 0.02f, 0.040f, legM, legD, kraftEdge);
                CoffeeUrpMeshKit.ChamferBox(bundle, "shoe", legs, new Vector3(lx, -spec.seatY + 0.026f, -kneeDist - 0.032f), new Vector3(0.096f, 0.052f, 0.132f), shoeM, default, 0.004f);
            }
            CoffeeUrpMeshKit.ChamferBox(bundle, "seat_pad", legs, new Vector3(0f, 0.006f, 0f), new Vector3(0.24f, 0.010f, 0.14f), stickM, default, 0.002f);

            // Upper body (V-folded coat panels)
            var body = new GameObject("Body").transform;
            body.SetParent(root, false);
            body.localPosition = new Vector3(0f, 0.04f, 0f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "coat_back", body, new Vector3(0f, 0.275f, 0.024f), new Vector3(0.33f, 0.51f, 0.028f), coatD, default, 0.004f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "coat_front_L", body, new Vector3(-0.082f, 0.275f, -0.020f), new Vector3(0.172f, 0.50f, 0.026f), coatM, new Vector3(0f, 10f, 0f), 0.004f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "coat_front_R", body, new Vector3(+0.082f, 0.275f, -0.020f), new Vector3(0.172f, 0.50f, 0.026f), coatD, new Vector3(0f, -10f, 0f), 0.004f);
            CoffeeUrpMeshKit.Tri3(bundle, "lapel_L", body, new Vector3(-0.006f, 0.51f, -0.036f), new Vector3(-0.086f, 0.50f, -0.034f), new Vector3(-0.022f, 0.34f, -0.038f), 0.007f, coatD);
            CoffeeUrpMeshKit.Tri3(bundle, "lapel_R", body, new Vector3(0.006f, 0.51f, -0.036f), new Vector3(0.022f, 0.34f, -0.038f), new Vector3(0.086f, 0.50f, -0.034f), 0.007f, coatD);
            for (int k = 0; k < 3; k++)
                CoffeeUrpMeshKit.Cyl(bundle, "button", body, new Vector3(0.024f, 0.32f - 0.092f * k, -0.038f), 0.011f, 0.006f, brass, new Vector3(90f, 0f, 0f));
            CoffeeUrpMeshKit.ChamferBox(bundle, "back_brace", body, new Vector3(0f, 0.27f, 0.044f), new Vector3(0.020f, 0.44f, 0.008f), stickM, new Vector3(0f, 0f, 20f), 0f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "back_tape", body, new Vector3(-0.08f, 0.40f, 0.041f), new Vector3(0.060f, 0.028f, 0.003f), tapeM, new Vector3(0f, 0f, 8f), 0f);

            // Articulated folded-prism arms resting cleanly +4cm ABOVE tabletop (ZERO wood sinking!)
            foreach (float s in new[] { -1f, 1f })
            {
                bool rightSide = s > 0f;
                var arm = new GameObject(rightSide ? "ArmR" : "ArmL").transform;
                arm.SetParent(body, false);
                arm.localPosition = new Vector3(s * 0.180f, 0.495f, -0.008f);
                arm.localEulerAngles = new Vector3(18f, s * -8f, s * 6f);
                BuildFoldedLimbPrism(bundle, "upper", arm, new Vector3(0f, -0.115f, 0f), 0.072f, 0.240f, 0.040f, coatM, coatD, kraftEdge);
                CoffeeUrpMeshKit.Cyl(bundle, "shoulder_pin", arm, new Vector3(0f, 0f, -0.022f), 0.012f, 0.010f, brass, new Vector3(90f, 0f, 0f));

                var fore = new GameObject(rightSide ? "ForeR" : "ForeL").transform;
                fore.SetParent(arm, false);
                fore.localPosition = new Vector3(0f, -0.220f, -0.006f);
                fore.localEulerAngles = new Vector3(76f, s * 16f, s * -4f);
                BuildFoldedLimbPrism(bundle, "fore", fore, new Vector3(0f, -0.095f, 0f), 0.062f, 0.200f, 0.036f, coatM, coatD, kraftEdge);
                CoffeeUrpMeshKit.Cyl(bundle, "elbow_pin", fore, new Vector3(0f, 0f, -0.018f), 0.010f, 0.010f, brass, new Vector3(90f, 0f, 0f));
                CoffeeUrpMeshKit.ChamferBox(bundle, "cuff", fore, new Vector3(0f, -0.175f, 0f), new Vector3(0.070f, 0.026f, 0.042f), coatD, default, 0.003f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "hand", fore, new Vector3(0f, -0.205f, 0f), new Vector3(0.052f, 0.062f, 0.016f), skinM, default, 0.003f);
            }

            // Persona torso accents
            if (spec.id == "P4")
            {
                // Vibrant folded red origami scarf wrapped around collar
                CoffeeUrpMeshKit.ChamferBox(bundle, "scarf_ring", body, new Vector3(0f, 0.542f, -0.004f), new Vector3(0.178f, 0.060f, 0.088f), hatM, new Vector3(6f, 0f, -3f), 0.005f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "scarf_tail1", body, new Vector3(-0.044f, 0.420f, -0.044f), new Vector3(0.062f, 0.21f, 0.016f), hatM, new Vector3(-3f, 0f, 7f), 0.003f);
                CoffeeUrpMeshKit.ChamferBox(bundle, "scarf_tail2", body, new Vector3(0.032f, 0.448f, -0.048f), new Vector3(0.058f, 0.16f, 0.016f), hatD, new Vector3(-4f, 0f, -6f), 0.003f);
            }
            else if (spec.id == "P5")
            {
                CoffeeUrpMeshKit.Tri3(bundle, "tie_knot", body, new Vector3(-0.016f, 0.525f, -0.040f), new Vector3(0.016f, 0.525f, -0.040f), new Vector3(0f, 0.495f, -0.042f), 0.006f, coatD);
                CoffeeUrpMeshKit.ChamferBox(bundle, "tie_blade", body, new Vector3(0f, 0.415f, -0.040f), new Vector3(0.030f, 0.16f, 0.006f), coatD);
            }
            else if (spec.id == "P6")
            {
                CoffeeUrpMeshKit.Tri3(bundle, "pocket_sq", body, new Vector3(0.070f, 0.415f, -0.036f), new Vector3(0.112f, 0.415f, -0.036f), new Vector3(0.095f, 0.452f, -0.039f), 0.004f, eyeWhite);
            }

            // Neck + Head + Swappable Expression Plates
            CoffeeUrpMeshKit.ChamferBox(bundle, "neck", body, new Vector3(0f, 0.530f, 0f), new Vector3(0.052f, 0.095f, 0.034f), skinSh, default, 0.003f);
            var head = new GameObject("Head").transform;
            head.SetParent(body, false);
            head.localPosition = new Vector3(0f, 0.550f, -0.002f);

            CoffeeUrpMeshKit.ChamferBox(bundle, "head_core", head, new Vector3(0f, 0.125f, 0.010f), new Vector3(0.150f, 0.194f, 0.090f), skinSh, default, 0.005f);
            CoffeeUrpMeshKit.ChamferBox(bundle, "face_plane", head, new Vector3(0f, 0.120f, -0.039f), new Vector3(0.132f, 0.168f, 0.024f), skinM, default, 0.005f);
            CoffeeUrpMeshKit.Tri3(bundle, "nose", head, new Vector3(0f, 0.138f, -0.052f), new Vector3(-0.008f, 0.100f, -0.064f), new Vector3(0.008f, 0.100f, -0.064f), 0.005f, skinM);
            CoffeeUrpMeshKit.ChamferBox(bundle, "hair_back", head, new Vector3(0f, 0.140f, 0.056f), new Vector3(0.160f, 0.182f, 0.032f), hairM, default, 0.004f);
            foreach (float sx in new[] { -1f, 1f })
                CoffeeUrpMeshKit.ChamferBox(bundle, "hair_side", head, new Vector3(sx * 0.078f, 0.155f, 0.004f), new Vector3(0.020f, 0.105f, 0.080f), hairM, default, 0.004f);

            BuildExpressionPlates(bundle, head, -0.052f, 0.128f, 0.068f, 0.154f, darkInk, darkInk, eyeWhite, lipM, mouthInM, skinM, skinSh);

            // Signature headgear
            if (spec.id == "P1")
            {
                var beret = new GameObject("Beret").transform;
                beret.SetParent(head, false);
                beret.localPosition = new Vector3(0.018f, 0.218f, 0.006f);
                beret.localEulerAngles = new Vector3(4f, 0f, -15f);
                CoffeeUrpMeshKit.Cyl(bundle, "beret_band", beret, new Vector3(-0.006f, -0.010f, 0f), 0.076f, 0.020f, hatD, default, 16);
                CoffeeUrpMeshKit.Cyl(bundle, "beret_crown", beret, new Vector3(0.010f, 0.012f, 0f), 0.118f, 0.026f, hatM, default, 18);
                CoffeeUrpMeshKit.Cyl(bundle, "beret_stem", beret, new Vector3(0.010f, 0.032f, 0f), 0.006f, 0.018f, hatD, default, 8);
            }
            else if (spec.id == "P2")
            {
                var hat = new GameObject("Fedora").transform;
                hat.SetParent(head, false);
                hat.localPosition = new Vector3(0f, 0.218f, 0.004f);
                hat.localEulerAngles = new Vector3(8f, 0f, 4f);
                CoffeeUrpMeshKit.Cyl(bundle, "brim", hat, new Vector3(0f, -0.004f, -0.004f), 0.140f, 0.012f, hatM, default, 16);
                CoffeeUrpMeshKit.ChamferBox(bundle, "ribbon", hat, new Vector3(0f, 0.015f, 0f), new Vector3(0.144f, 0.020f, 0.132f), darkInk);
                CoffeeUrpMeshKit.ChamferBox(bundle, "crown", hat, new Vector3(0f, 0.056f, 0f), new Vector3(0.122f, 0.072f, 0.118f), hatM);
                CoffeeUrpMeshKit.ChamferBox(bundle, "mustache", head, new Vector3(0f, 0.088f, -0.056f), new Vector3(0.062f, 0.015f, 0.010f), hairM, new Vector3(0f, 0f, 4f));
            }
            else if (spec.id == "P4")
            {
                CoffeeUrpMeshKit.ChamferBox(bundle, "hair_top", head, new Vector3(0f, 0.220f, 0.006f), new Vector3(0.162f, 0.048f, 0.112f), hairM, new Vector3(-6f, 0f, 0f), 0.005f);
                CoffeeUrpMeshKit.Tri3(bundle, "bangs", head, new Vector3(-0.070f, 0.208f, -0.048f), new Vector3(0.070f, 0.208f, -0.048f), new Vector3(0.014f, 0.168f, -0.056f), 0.009f, hairM);
            }
            else if (spec.id == "P5")
            {
                CoffeeUrpMeshKit.ChamferBox(bundle, "hair_part", head, new Vector3(0.006f, 0.218f, 0.006f), new Vector3(0.156f, 0.044f, 0.106f), hairM, new Vector3(0f, 0f, -4f), 0.005f);
                // Thickened 3.0mm brass spectacles so zero aliasing
                var glass = new GameObject("Glasses").transform;
                glass.SetParent(head, false);
                glass.localPosition = new Vector3(0f, 0.128f, -0.066f);
                CoffeeUrpMeshKit.Rod(bundle, "bridge", glass, new Vector3(-0.013f, 0.003f, 0f), new Vector3(0.013f, 0.003f, 0f), 0.0030f, brass, 8);
                foreach (float sx in new[] { -1f, 1f })
                {
                    float cx = sx * 0.032f, r = 0.019f;
                    for (int k = 0; k < 12; k++)
                    {
                        float a0 = k * Mathf.PI * 2f / 12, a1 = (k + 1) * Mathf.PI * 2f / 12;
                        CoffeeUrpMeshKit.Rod(bundle, "rim", glass,
                            new Vector3(cx + Mathf.Cos(a0) * r, Mathf.Sin(a0) * r, 0f),
                            new Vector3(cx + Mathf.Cos(a1) * r, Mathf.Sin(a1) * r, 0f),
                            0.0028f, brass, 8);
                    }
                    CoffeeUrpMeshKit.Rod(bundle, "temple", glass, new Vector3(cx + sx * r, 0.002f, 0f), new Vector3(sx * 0.076f, 0.004f, 0.072f), 0.0026f, brass, 8);
                }
            }
            else if (spec.id == "P6")
            {
                var hat = new GameObject("Trilby").transform;
                hat.SetParent(head, false);
                hat.localPosition = new Vector3(0f, 0.218f, 0.004f);
                hat.localEulerAngles = new Vector3(6f, 0f, -5f);
                CoffeeUrpMeshKit.Cyl(bundle, "brim", hat, new Vector3(0f, -0.004f, -0.004f), 0.132f, 0.011f, hatM, default, 16);
                CoffeeUrpMeshKit.ChamferBox(bundle, "crown", hat, new Vector3(0f, 0.044f, 0f), new Vector3(0.118f, 0.064f, 0.112f), hatM);
                CoffeeUrpMeshKit.ChamferBox(bundle, "band", hat, new Vector3(0f, 0.012f, 0f), new Vector3(0.124f, 0.016f, 0.118f), darkInk);
            }

            body.localEulerAngles = new Vector3(spec.id == "P2" ? -3f : -1.5f, 0f, (idx % 2 == 0 ? 1.2f : -1.2f));
            head.localEulerAngles = new Vector3(-2f, spec.id == "P6" ? -6f : 0f, 0f);
            return root;
        }
    }
}
