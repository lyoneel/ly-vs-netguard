using System;
using HarmonyLib;
using Vintagestory.Server;

namespace lynetguard
{
    [HarmonyPatch(typeof(ServerMain), "HandlePlayerIdentification")]
    static class IdentificationPatch
    {
        static bool Prefix(ServerMain __instance, Packet_Client p, ConnectedClient client)
        {
            if (p?.Identification == null || client == null) return true;

            string address = client.Socket?.RemoteEndPoint()?.Address?.ToString();
            if (NetGuardRuntime.IsWhitelisted(__instance, p.Identification.Playername, p.Identification.PlayerUID, client.IsLocalConnection)) {
                return true;
            }

            if (!NetGuardRuntime.ShouldRefuse(address)) return true;

            NetGuardRuntime.LogRefuse(address);
            __instance.DisconnectPlayer(client, null, "lynetguard: connection refused");
            return false;
        }
    }
}
