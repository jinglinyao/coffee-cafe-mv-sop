using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace CoffeeMV
{
    public enum CoffeeLightingState
    {
        morning_sun,
        warm_bar,
        intimate_booth,
        dusk_nap
    }

    /// <summary>
    /// Phase 2/3 lighting & pour-prop controller for CoffeeShop_MV.unity.
    /// Holds direct scene light bindings and supports switching between the 4 scripted mood states.
    /// </summary>
    [ExecuteAlways]
    public class CoffeeLightRig : MonoBehaviour
    {
        [Header("Current State")]
        public CoffeeLightingState currentState = CoffeeLightingState.morning_sun;

        [Header("Scene Lights")]
        public Light dirLight;
        public Light fillEast;
        public Light fillMid;
        public Light linKeySpot;
        public Light linRimSpot;
        public Light seBoothLight;
        public Light barWarmLight;
        public Light boothWarmLight;
        public Light corridorWarmLight;
        public Volume globalVolume;

        [Header("Interactive Pour & Cup Props (Phase 3 ready)")]
        public Transform servingTray;
        public Transform cup1Saucer;
        public Transform cup2Saucer;
        public Transform cup1FillDisc;
        public Transform cup2FillDisc;
        public Transform kettleSpoutPivot;
        public Transform coffeeStream;

        public void BindSceneRefs()
        {
            if (dirLight == null) dirLight = FindLightByName("Directional Light");
            if (fillEast == null) fillEast = FindLightByName("FillLight_East");
            if (fillMid == null) fillMid = FindLightByName("FillLight_Mid");
            if (linKeySpot == null) linKeySpot = FindLightByName("Lin_KeySpot");
            if (linRimSpot == null) linRimSpot = FindLightByName("Lin_RimSpot");
            if (seBoothLight == null) seBoothLight = FindLightByName("Point Light (9)");
            if (barWarmLight == null) barWarmLight = FindLightByName("MV_BarWarmLight");
            if (boothWarmLight == null) boothWarmLight = FindLightByName("MV_BoothWarmLight");
            if (corridorWarmLight == null) corridorWarmLight = FindLightByName("MV_CorridorWarmLight");
            if (globalVolume == null)
            {
                var gv = GameObject.Find("Global Volume");
                if (gv != null) globalVolume = gv.GetComponent<Volume>();
            }
        }

        static Light FindLightByName(string n)
        {
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l != null && l.name == n) return l;
            }
            return null;
        }

        public void ApplyState(string stateName)
        {
            if (Enum.TryParse<CoffeeLightingState>(stateName, true, out var st))
                ApplyState(st);
            else
                ApplyState(CoffeeLightingState.morning_sun);
        }

        public void ApplyState(CoffeeLightingState state)
        {
            BindSceneRefs();
            currentState = state;

            switch (state)
            {
                case CoffeeLightingState.morning_sun:
                    SetLight(dirLight, 2.00f, new Color(1.00f, 0.93f, 0.84f));
                    SetLight(fillEast, 1.45f, new Color(1.00f, 0.90f, 0.78f));
                    SetLight(fillMid, 1.05f, new Color(1.00f, 0.90f, 0.78f));
                    SetLight(linKeySpot, 1.55f, new Color(1.00f, 0.97f, 0.93f));
                    SetLight(linRimSpot, 1.15f, new Color(0.95f, 0.97f, 1.00f));
                    SetLight(seBoothLight, 1.25f, new Color(1.00f, 0.85f, 0.68f));
                    SetLight(barWarmLight, 1.60f, new Color(1.00f, 0.86f, 0.68f));
                    SetLight(boothWarmLight, 0.60f, new Color(1.00f, 0.83f, 0.62f));
                    break;

                case CoffeeLightingState.warm_bar:
                    SetLight(dirLight, 0.95f, new Color(1.00f, 0.90f, 0.78f));
                    SetLight(fillEast, 1.35f, new Color(1.00f, 0.89f, 0.74f));
                    SetLight(fillMid, 1.05f, new Color(1.00f, 0.89f, 0.75f));
                    SetLight(linKeySpot, 1.15f, new Color(1.00f, 0.94f, 0.85f));
                    SetLight(linRimSpot, 0.85f, new Color(1.00f, 0.93f, 0.84f));
                    SetLight(seBoothLight, 0.85f, new Color(1.00f, 0.84f, 0.64f));
                    SetLight(barWarmLight, 2.35f, new Color(1.00f, 0.84f, 0.60f));
                    SetLight(boothWarmLight, 0.55f, new Color(1.00f, 0.82f, 0.58f));
                    SetLight(corridorWarmLight, 1.85f, new Color(1.00f, 0.86f, 0.64f));
                    break;

                case CoffeeLightingState.intimate_booth:
                    SetLight(dirLight, 0.85f, new Color(1.00f, 0.89f, 0.76f));
                    SetLight(fillEast, 1.15f, new Color(1.00f, 0.88f, 0.73f));
                    SetLight(fillMid, 0.95f, new Color(1.00f, 0.89f, 0.75f));
                    SetLight(linKeySpot, 0.85f, new Color(1.00f, 0.93f, 0.84f));
                    SetLight(linRimSpot, 0.65f, new Color(1.00f, 0.92f, 0.82f));
                    SetLight(seBoothLight, 0.95f, new Color(1.00f, 0.84f, 0.63f));
                    SetLight(barWarmLight, 1.80f, new Color(1.00f, 0.84f, 0.60f));
                    SetLight(boothWarmLight, 0.75f, new Color(1.00f, 0.82f, 0.58f));
                    SetLight(corridorWarmLight, 1.45f, new Color(1.00f, 0.86f, 0.64f));
                    break;

                case CoffeeLightingState.dusk_nap:
                    SetLight(dirLight, 0.65f, new Color(1.00f, 0.77f, 0.56f));
                    SetLight(fillEast, 0.75f, new Color(1.00f, 0.82f, 0.64f));
                    SetLight(fillMid, 0.55f, new Color(1.00f, 0.82f, 0.66f));
                    SetLight(linKeySpot, 0.95f, new Color(1.00f, 0.90f, 0.80f));
                    SetLight(linRimSpot, 0.70f, new Color(0.90f, 0.93f, 1.00f));
                    SetLight(seBoothLight, 1.35f, new Color(1.00f, 0.80f, 0.58f));
                    SetLight(barWarmLight, 1.40f, new Color(1.00f, 0.80f, 0.58f));
                    SetLight(boothWarmLight, 2.10f, new Color(1.00f, 0.78f, 0.54f));
                    break;
            }
        }

        static void SetLight(Light l, float intensity, Color col)
        {
            if (l == null) return;
            l.intensity = intensity;
            l.color = col;
        }

        /// <summary>Re-aim Lin_KeySpot and Lin_RimSpot for her current stage mark.</summary>
        public void FocusLinLights(Vector3 linPos, Vector3 linForward)
        {
            BindSceneRefs();
            Vector3 chest = linPos + Vector3.up * 1.15f;
            Vector3 right = Vector3.Cross(Vector3.up, linForward).normalized;
            if (linKeySpot != null)
            {
                linKeySpot.transform.position = chest + linForward * 1.55f + right * 0.90f + Vector3.up * 0.72f;
                linKeySpot.transform.rotation = Quaternion.LookRotation(chest + Vector3.up * 0.12f - linKeySpot.transform.position);
            }
            if (linRimSpot != null)
            {
                linRimSpot.transform.position = chest - linForward * 1.35f - right * 0.85f + Vector3.up * 0.85f;
                linRimSpot.transform.rotation = Quaternion.LookRotation(chest + Vector3.up * 0.16f - linRimSpot.transform.position);
            }
        }

        public void SetPourState(bool streamActive, float cup1Fill01, float cup2Fill01)
        {
            if (coffeeStream != null)
                coffeeStream.gameObject.SetActive(streamActive);
            ApplyCupFill(cup1FillDisc, cup1Fill01);
            ApplyCupFill(cup2FillDisc, cup2Fill01);
        }

        static void ApplyCupFill(Transform fillDisc, float fill01)
        {
            if (fillDisc == null) return;
            float f = Mathf.Clamp01(fill01);
            fillDisc.gameObject.SetActive(f > 0.01f);
            if (f > 0.01f)
            {
                // Keep X/Z centered on rim axis while interpolating liquid height safely inside cup
                fillDisc.localPosition = new Vector3(0f, Mathf.Lerp(0.022f, 0.048f, f), 0f);
                float r = Mathf.Lerp(0.72f, 1.00f, f);
                fillDisc.localScale = new Vector3(r, 1f, r);
            }
        }
    }
}
