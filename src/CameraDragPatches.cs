using FFG.Common;
using FFG.JIME;
using HarmonyLib;
using UnityEngine;

namespace JimeMods
{
    /// <summary>
    /// Corrige o bug nativo de UIDraggableCameraNew.Drag/LateUpdate em monitores acima de 60 Hz
    /// ou com VSync desativado pelo Direct3D: mantem arraste e inercia com sensibilidade de 60 FPS,
    /// preservando o comportamento original do teclado (WASD / mPanKeyDown).
    /// </summary>
    public static class CameraDragPatches
    {
        [HarmonyPatch(typeof(UIDraggableCameraNew), "Drag")]
        public static class DragPatch
        {
            public static bool Prefix(
                UIDraggableCameraNew __instance,
                Vector2 delta,
                bool ___mPinching,
                bool ___mRotating,
                bool ___mPanKeyDown,
                ref bool ___mDragStarted,
                ref Vector2 ___mMomentum)
            {
                if (___mPanKeyDown)
                {
                    return true;
                }
                if (!___mPinching && !___mRotating && __instance.InputEnabled && LevelLoader.CurrentScene == Scene.Game)
                {
                    if (__instance.smoothDragStart && !___mDragStarted)
                    {
                        ___mDragStarted = true;
                        return false;
                    }
                    Vector2 scaledDelta = delta * CameraDragRules.ComputeDragStep(false, Time.deltaTime);
                    if (SingletonBehaviour<GameController>.IsInitialized && SingletonBehaviour<GameController>.Instance.CurrentCamera != null)
                    {
                        SingletonBehaviour<GameController>.Instance.CurrentCamera.Drag(-scaledDelta);
                    }
                    ___mMomentum = Vector2.Lerp(___mMomentum, ___mMomentum + scaledDelta * (0.01f * __instance.momentumAmount), 0.67f);
                }
                return false;
            }
        }

        [HarmonyPatch(typeof(UIDraggableCameraNew), "LateUpdate")]
        public static class LateUpdatePatch
        {
            public static bool Prefix(
                UIDraggableCameraNew __instance,
                bool ___mPressed,
                bool ___mPanKeyDown,
                ref Vector2 ___mMomentum,
                ref float ___mScrollMomentum)
            {
                float deltaTime = RealTime.deltaTime;
                if (!___mPressed && !___mPanKeyDown)
                {
                    if (SingletonBehaviour<GameController>.IsInitialized && SingletonBehaviour<GameController>.Instance.CurrentCamera != null)
                    {
                        if (___mMomentum.magnitude > 0.1f)
                        {
                            float stepScale = CameraDragRules.ComputeMomentumStepScale(deltaTime);
                            SingletonBehaviour<GameController>.Instance.CurrentCamera.Drag(-___mMomentum * stepScale);
                        }
                        else
                        {
                            SingletonBehaviour<GameController>.Instance.CurrentCamera.ConstrainToBounds(false);
                        }
                    }
                }
                NGUIMath.SpringDampen(ref ___mMomentum, ___mPressed ? (1.5f * __instance.dampenStrength) : __instance.dampenStrength, deltaTime);
                ___mScrollMomentum = NGUIMath.SpringLerp(___mScrollMomentum, 0f, 20f, deltaTime);
                return false;
            }
        }
    }
}
