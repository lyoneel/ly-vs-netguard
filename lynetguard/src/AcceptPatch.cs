using HarmonyLib;
using Vintagestory.Server.Network;

namespace lynetguard
{
    [HarmonyPatch(typeof(TcpNetConnection), "StartReceiving")]
    static class AcceptPatch
    {
        static bool Prefix(TcpNetConnection __instance)
        {
            if (!NetGuardRuntime.ShouldRefuseAtAccept(__instance.Address)) return true;

            NetGuardRuntime.LogRefuse(__instance.Address);
            __instance.TcpSocket?.Close();
            return false;
        }
    }
}
