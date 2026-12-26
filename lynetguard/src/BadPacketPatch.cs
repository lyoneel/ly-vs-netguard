using HarmonyLib;
using Vintagestory.Server.Network;

namespace lynetguard
{
    [HarmonyPatch(typeof(TcpNetConnection), "DisconnectForBadPacket")]
    static class BadPacketPatch
    {
        static void Postfix(TcpNetConnection __instance, string msg)
        {
            NetGuardRuntime.RecordBadPacket(__instance.Address, msg);
        }
    }
}
