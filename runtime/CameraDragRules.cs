// Regras puras de sensibilidade de arraste e inercia da camera (independente de FPS).
// Compativel com Add-Type do Windows PowerShell (C# 5) e netstandard2.1 em src/JimeMods.csproj:
// sem dependencia de UnityEngine, sem using no topo e sem sintaxe C# 6+.
namespace JimeMods
{
    public static class CameraDragRules
    {
        public const float ReferenceFps = 60.0f;
        public const float ReferenceFrameDelta = 1.0f / 60.0f;
        public const float MinMomentumStepScale = 0.05f;
        public const float MaxMomentumStepScale = 2.0f;

        public static float ComputeDragStep(bool isKeyboardPan, float frameDeltaTime)
        {
            if (isKeyboardPan)
            {
                return frameDeltaTime > 0f ? frameDeltaTime : 0f;
            }
            return ReferenceFrameDelta;
        }

        public static float ComputeMomentumStepScale(float realDeltaTime)
        {
            if (realDeltaTime <= 0f)
            {
                return MinMomentumStepScale;
            }
            float scale = realDeltaTime * ReferenceFps;
            if (scale < MinMomentumStepScale)
            {
                return MinMomentumStepScale;
            }
            if (scale > MaxMomentumStepScale)
            {
                return MaxMomentumStepScale;
            }
            return scale;
        }
    }
}
