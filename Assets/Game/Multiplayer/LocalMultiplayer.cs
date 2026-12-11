using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace Paramon.Multiplayer
{
    public enum SessionState
    {
        Idle, Hosting, Browsing, Connecting, Connected, Disconnected, Failed
    }

    public sealed class Room
    {
        public string Id { get; }
        public string Name { get; }

        internal Room(string id, string name)
        {
            Id = id;
            Name = name;
        }
    }

    public readonly struct MatchStart
    {
        public int Seed { get; }
        public string SettingsJson { get; }

        internal MatchStart(int seed, string settingsJson)
        {
            Seed = seed;
            SettingsJson = settingsJson;
        }
    }

    public sealed class LocalMultiplayer : IDisposable
    {
#if UNITY_IOS && !UNITY_EDITOR
        private IntPtr handle = Native.paramon_local_create();
#endif

        public bool IsSupported
        {
            get
            {
#if UNITY_IOS && !UNITY_EDITOR
                return handle != IntPtr.Zero;
#else
                return false;
#endif
            }
        }

        public SessionState State { get; private set; }
        public IReadOnlyList<Room> Rooms { get; private set; } = Array.Empty<Room>();
        public string PeerName { get; private set; } = "";
        public string Error { get; private set; } = "";
        public bool IsHost { get; private set; }

        public event Action<MatchStart> MatchStarted;
        public event Action<string> ActionReceived;

        public void Host(string roomName, string playerName)
        {
            IsHost = true;
            ResetView();
#if UNITY_IOS && !UNITY_EDITOR
            if (IsSupported)
                Native.paramon_local_host(handle, Utf8(roomName), Utf8(playerName));
#else
            SetUnsupported();
#endif
        }

        public void Browse(string playerName)
        {
            IsHost = false;
            ResetView();
#if UNITY_IOS && !UNITY_EDITOR
            if (IsSupported)
                Native.paramon_local_browse(handle, Utf8(playerName));
#else
            SetUnsupported();
#endif
        }

        public void Join(string roomId)
        {
#if UNITY_IOS && !UNITY_EDITOR
            if (IsSupported)
                Native.paramon_local_join(handle, Utf8(roomId));
#endif
        }

        public void Retry()
        {
#if UNITY_IOS && !UNITY_EDITOR
            if (IsSupported)
                Native.paramon_local_retry(handle);
#endif
        }

        public void Stop()
        {
#if UNITY_IOS && !UNITY_EDITOR
            if (IsSupported)
                Native.paramon_local_stop(handle);
#endif
            IsHost = false;
            ResetView();
        }

        public void StartMatch(int seed, string settingsJson)
        {
#if UNITY_IOS && !UNITY_EDITOR
            if (IsSupported)
                Native.paramon_local_start_match(handle, seed, Utf8(settingsJson));
#endif
        }

        public void SendAction(string actionJson)
        {
#if UNITY_IOS && !UNITY_EDITOR
            if (IsSupported)
                Native.paramon_local_send_action(handle, Utf8(actionJson));
#endif
        }

        public void Poll()
        {
#if UNITY_IOS && !UNITY_EDITOR
            while (IsSupported)
            {
                IntPtr json = Native.paramon_local_poll(handle);
                if (json == IntPtr.Zero)
                    return;

                string text;
                try
                {
                    text = Marshal.PtrToStringUTF8(json);
                }
                finally
                {
                    Native.paramon_local_free(json);
                }

                Apply(JsonUtility.FromJson<NativeEvent>(text));
            }
#endif
        }

        public void Dispose()
        {
            Stop();
#if UNITY_IOS && !UNITY_EDITOR
            if (IsSupported)
            {
                Native.paramon_local_destroy(handle);
                handle = IntPtr.Zero;
            }
#endif
        }

        private void ResetView()
        {
            State = SessionState.Idle;
            PeerName = "";
            Error = "";
            Rooms = Array.Empty<Room>();
        }

#if UNITY_IOS && !UNITY_EDITOR
        private static byte[] Utf8(string text) => Encoding.UTF8.GetBytes(text + "\0");

        private void Apply(NativeEvent message)
        {
            switch (message.kind)
            {
                case "state":
                    State = Enum.Parse<SessionState>(message.state);
                    PeerName = message.peerName;
                    Error = message.error;
                    if (State != SessionState.Browsing)
                        Rooms = Array.Empty<Room>();
                    break;
                case "rooms":
                    Rooms = Array.ConvertAll(message.rooms, room => new Room(room.id, room.name));
                    break;
                case "match":
                    MatchStarted?.Invoke(new MatchStart(message.seed, message.payload));
                    break;
                case "action":
                    ActionReceived?.Invoke(message.payload);
                    break;
            }
        }

        [Serializable]
        private sealed class NativeEvent
        {
            public string kind;
            public string state;
            public string peerName;
            public string error;
            public NativeRoom[] rooms;
            public int seed;
            public string payload;
        }

        [Serializable]
        private sealed class NativeRoom
        {
            public string id;
            public string name;
        }

        private static class Native
        {
            [DllImport("__Internal")] internal static extern IntPtr paramon_local_create();
            [DllImport("__Internal")] internal static extern void paramon_local_destroy(IntPtr handle);
            [DllImport("__Internal")] internal static extern void paramon_local_host(IntPtr handle, byte[] room, byte[] player);
            [DllImport("__Internal")] internal static extern void paramon_local_browse(IntPtr handle, byte[] player);
            [DllImport("__Internal")] internal static extern void paramon_local_join(IntPtr handle, byte[] room);
            [DllImport("__Internal")] internal static extern void paramon_local_retry(IntPtr handle);
            [DllImport("__Internal")] internal static extern void paramon_local_stop(IntPtr handle);
            [DllImport("__Internal")] internal static extern void paramon_local_start_match(IntPtr handle, int seed, byte[] settings);
            [DllImport("__Internal")] internal static extern void paramon_local_send_action(IntPtr handle, byte[] action);
            [DllImport("__Internal")] internal static extern IntPtr paramon_local_poll(IntPtr handle);
            [DllImport("__Internal")] internal static extern void paramon_local_free(IntPtr json);
        }
#else
        private void SetUnsupported()
        {
            State = SessionState.Failed;
            Error = "ローカル対戦は iPhone と iPad で遊べます。";
        }
#endif
    }
}
