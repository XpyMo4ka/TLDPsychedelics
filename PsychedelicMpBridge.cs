using System.Runtime.CompilerServices;
using TLDRevamp.Multiplayer;
using UnityEngine;

namespace TLDPsychedelics
{
    /// Soft-dependency bridge for TLD-RevaMP (syncs packed bong bowls, remaining puffs/tabs, and remote audio/smoke FX).
    internal static class PsychedelicMpBridge
    {
        public static bool IsHost => !Plugin.RevampPresent || IsHostSafe();
        private static object _modInfoObj;

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool IsHostSafe() => !MpApi.InSession || MpApi.IsHost;

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void Register(ModInfo mod)
        {
            if (mod == null) return;
            _modInfoObj = mod;
            MpApi.OnObjectData(mod, OnObjectDataReceived);
            MpApi.OnEvent(mod, "fx", OnRemoteFxEvent);
        }

        public static void SaveItemState(PsychedelicInteractable item)
        {
            if (item == null || item.gameObject == null) return;
            if (!Plugin.RevampRegistered || _modInfoObj == null) return;
            SaveItemStateSafe(item.gameObject, item.SerializeState());
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void SaveItemStateSafe(GameObject go, byte[] bytes)
        {
            var mod = (ModInfo)_modInfoObj;
            if (MpApi.SimulatedHere(go))
                MpApi.SetObjectData(mod, go, bytes);
        }

        public static byte[] GetItemState(GameObject go)
        {
            if (!Plugin.RevampRegistered || _modInfoObj == null || go == null) return null;
            return GetItemStateSafe(go);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static byte[] GetItemStateSafe(GameObject go) => MpApi.GetObjectData((ModInfo)_modInfoObj, go);

        public static void BroadcastFx(byte fxKind, Vector3 pos)
        {
            if (!Plugin.RevampRegistered || _modInfoObj == null) return;
            BroadcastFxSafe(fxKind, pos);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void BroadcastFxSafe(byte fxKind, Vector3 pos)
        {
            if (!MpApi.InSession) return;
            MpApi.SendEvent((ModInfo)_modInfoObj, "fx", w =>
            {
                w.Byte(fxKind);
                w.Float(pos.x);
                w.Float(pos.y);
                w.Float(pos.z);
            }, EventTarget.Others);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void OnObjectDataReceived(GameObject go, byte[] data, bool isInitial)
        {
            if (go == null || data == null || data.Length == 0) return;
            var item = go.GetComponent<PsychedelicInteractable>();
            if (item != null) item.ApplyState(data);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void OnRemoteFxEvent(ModEvent ev)
        {
            byte kind = ev.Data.Byte();
            var pos = new Vector3(ev.Data.Float(), ev.Data.Float(), ev.Data.Float());
            if (!ev.Data.IsValid) return;
            if (float.IsNaN(pos.x) || float.IsInfinity(pos.x) ||
                float.IsNaN(pos.y) || float.IsInfinity(pos.y) ||
                float.IsNaN(pos.z) || float.IsInfinity(pos.z))
                return;
            PsychedelicAudio.PlayWorldFx(kind, pos);
        }
    }
}
