using Unity.Netcode;

namespace TenSignals.Network
{
    /// <summary>
    /// 접속 상태 1개를 나타내는 base. ConnectionManager가 현재 상태를 들고 있다가
    /// NGO 콜백·UI 입력을 현재 상태로 위임. 각 구체 상태는 관심있는 것만 override.
    /// (Boss Room ConnectionState.cs의 Phase 0 트림 — VContainer/Pub-Sub 제거.)
    /// </summary>
    public abstract class ConnectionState
    {
        protected readonly ConnectionManager m_ConnectionManager;

        protected ConnectionState(ConnectionManager connectionManager)
        {
            m_ConnectionManager = connectionManager;
        }

        // 상태 진입/이탈 — 필수 구현.
        public abstract void Enter();
        public abstract void Exit();

        // ── NGO 콜백 (ConnectionManager가 라우팅). 기본 no-op. ──
        public virtual void OnClientConnected(ulong clientId) { }
        public virtual void OnClientDisconnect(ulong clientId) { }
        public virtual void OnServerStarted() { }
        public virtual void OnServerStopped() { }
        public virtual void OnTransportFailure() { }

        // ── UI 진입점. 기본 no-op (그 상태에서 의미없으면 무시됨). ──
        public virtual void StartHostIp(string ip, ushort port) { }
        public virtual void StartClientIp(string ip, ushort port) { }
        public virtual void OnUserRequestedShutdown() { }
    }
}
