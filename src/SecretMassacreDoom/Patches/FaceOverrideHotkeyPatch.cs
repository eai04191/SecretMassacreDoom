using ExposureUnnoticed2.Object3D.Player.Scripts;
using HarmonyLib;
using UnityEngine.InputSystem;

namespace SecretMassacreDoom.Patches;

[HarmonyPatch(typeof(PlayerController), nameof(PlayerController.OnUpdate))]
internal static class FaceOverrideHotkeyPatch
{
    [HarmonyPostfix]
    private static void Postfix(PlayerController __instance)
    {
        var kb = Keyboard.current;
        if (kb == null)
            return;

        if (kb[Key.F8].wasPressedThisFrame)
        {
            if (FaceOverrideController.IsActive)
                FaceOverrideController.Disable();
            else
            {
                var pfc = __instance.Pca?.PlayerFaceController;
                if (pfc != null)
                    FaceOverrideController.Enable(pfc);
                else
                    Plugin.Log.LogWarning("[FaceOverride] PCA.PlayerFaceController is null");
            }
        }

        if (!FaceOverrideController.IsActive)
            return;

        if (kb[Key.F9].wasPressedThisFrame)
        {
            FaceOverrideController.CurrentFaceId = (FaceOverrideController.CurrentFaceId + 1) % 12;
            Plugin.Log.LogInfo($"[FaceOverride] id={FaceOverrideController.CurrentFaceId}");
        }
        if (kb[Key.F10].wasPressedThisFrame)
        {
            FaceOverrideController.CurrentFaceId = (FaceOverrideController.CurrentFaceId + 11) % 12;
            Plugin.Log.LogInfo($"[FaceOverride] id={FaceOverrideController.CurrentFaceId}");
        }
        if (kb[Key.F7].wasPressedThisFrame)
        {
            DumpAnimator(__instance);
        }
    }

    private static void DumpAnimator(PlayerController pc)
    {
        try
        {
            var animator = pc.Pca?.Animator;
            if (animator == null)
            {
                Plugin.Log.LogWarning("[Anim] Animator null");
                return;
            }
            Plugin.Log.LogInfo(
                $"[Anim] parameterCount={animator.parameterCount} layerCount={animator.layerCount}"
            );
            string[] cand =
            {
                "FaceId",
                "Face",
                "FaceType",
                "Expression",
                "TargetFaceId",
                "FaceIndex",
            };
            foreach (var n in cand)
            {
                try
                {
                    Plugin.Log.LogInfo($"[Anim] int '{n}' = {animator.GetInteger(n)}");
                }
                catch { }
            }
            for (int i = 0; i < animator.layerCount; i++)
            {
                var name = animator.GetLayerName(i);
                var st = animator.GetCurrentAnimatorStateInfo(i);
                Plugin.Log.LogInfo(
                    $"[Anim] layer{i} '{name}' weight={animator.GetLayerWeight(i):F2} stateHash={st.shortNameHash} normalizedTime={st.normalizedTime:F2}"
                );
            }
        }
        catch (System.Exception e)
        {
            Plugin.Log.LogError($"[Anim] dump failed: {e}");
        }
    }
}
