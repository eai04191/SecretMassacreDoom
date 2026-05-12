using ExposureUnnoticed2.Object3D.Player.Scripts;
using HarmonyLib;

namespace SecretMassacreDoom.Patches;

[HarmonyPatch(typeof(PlayerFaceController), nameof(PlayerFaceController.OnUpdate))]
internal static class PlayerFaceControllerOnUpdatePatch
{
    [HarmonyPostfix]
    private static void Postfix(PlayerFaceController __instance)
    {
        if (!FaceOverrideController.IsActive)
            return;
        if (FaceOverrideController.Pfc != __instance)
            return;
        var animator = __instance.pca?.Animator;
        if (animator == null)
            return;
        animator.SetInteger("FaceId", FaceOverrideController.CurrentFaceId);
    }
}
