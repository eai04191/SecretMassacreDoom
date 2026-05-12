using ExposureUnnoticed2.Object3D.Player.Scripts;

namespace SecretMassacreDoom;

internal static class FaceOverrideController
{
    public static PlayerFaceController Pfc { get; private set; }
    public static int CurrentFaceId;
    public static bool IsActive => Pfc != null;

    public static void Enable(PlayerFaceController pfc)
    {
        Pfc = pfc;
        CurrentFaceId = 0;
        Plugin.Log.LogInfo("[FaceOverride] enabled");
    }

    public static void Disable()
    {
        if (Pfc != null)
        {
            try
            {
                Pfc.OverrideFaceId = -1;
            }
            catch { }
        }
        Pfc = null;
        Plugin.Log.LogInfo("[FaceOverride] disabled");
    }
}
