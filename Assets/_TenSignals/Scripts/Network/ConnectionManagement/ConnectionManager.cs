using System;
using System.Threading.Tasks;
using Unity.Netcode;
using UnityEngine;

namespace TenSignals.Network
{
    /// <summary>
    /// 접속 상태머신 본체. NGO 콜백을 구독해 현재 ConnectionState로 위임.
    /// UI는 StartHostIp/StartClientIp/RequestShutdown 호출 + OnStatusChanged 구독.
    /// (Boss Room ConnectionManager의 Phase 0 트림 — VContainer/Pub-Sub/재접속 제거.)
    /// </summary>
    public class ConnectionManager : MonoBehaviour
    {
        [SerializeField] NetworkManager m_NetworkManager;
        public NetworkManager NetworkManager => m_NetworkManager;

        /// <summary>접속 상태가 변할 때 UI에 통보.</summary>
        public event Action<ConnectStatus> OnStatusChanged;

        ConnectionState m_CurrentState;

        // 상태 인스턴스 (상태끼리 전이하려면 매니저가 들고 있어야 함).
        public OfflineState Offline { get; private set; }
        public StartingHostState StartingHost { get; private set; }
        public HostingState Hosting { get; private set; }
        public ClientConnectingState ClientConnecting { get; private set; }
        public ClientConnectedState ClientConnected { get; private set; }

        void Awake()
        {
            if (m_NetworkManager == null)
            {
                m_NetworkManager = NetworkManager.Singleton;
            }

            Offline = new OfflineState(this);
            StartingHost = new StartingHostState(this);
            Hosting = new HostingState(this);
            ClientConnecting = new ClientConnectingState(this);
            ClientConnected = new ClientConnectedState(this);

            // 초기 상태 = Offline (Enter 호출 안 함 → 시작부터 Shutdown 하지 않음).
            m_CurrentState = Offline;
        }

        void Start()
        {
            // NGO 콜백 구독 — StartHost/Client 호출 전에 걸려있어야 전이를 놓치지 않음.
            m_NetworkManager.OnConnectionEvent += OnConnectionEvent;
            m_NetworkManager.OnServerStarted += OnServerStarted;
            m_NetworkManager.OnServerStopped += OnServerStopped;
            m_NetworkManager.OnTransportFailure += OnTransportFailure;
        }

        void OnDestroy()
        {
            if (m_NetworkManager == null)
            {
                return;
            }
            m_NetworkManager.OnConnectionEvent -= OnConnectionEvent;
            m_NetworkManager.OnServerStarted -= OnServerStarted;
            m_NetworkManager.OnServerStopped -= OnServerStopped;
            m_NetworkManager.OnTransportFailure -= OnTransportFailure;
        }

        internal void ChangeState(ConnectionState next)
        {
            Debug.Log($"[ConnectionManager] {m_CurrentState?.GetType().Name} → {next.GetType().Name}");
            m_CurrentState?.Exit();
            m_CurrentState = next;
            m_CurrentState.Enter();
        }

        internal void ChangeStatus(ConnectStatus status)
        {
            OnStatusChanged?.Invoke(status);
        }

        // ── NGO 콜백 → 현재 상태로 위임 ──
        void OnConnectionEvent(NetworkManager nm, ConnectionEventData data)
        {
            switch (data.EventType)
            {
                case ConnectionEvent.ClientConnected:
                    m_CurrentState.OnClientConnected(data.ClientId);
                    break;
                case ConnectionEvent.ClientDisconnected:
                    m_CurrentState.OnClientDisconnect(data.ClientId);
                    break;
            }
        }

        void OnServerStarted() => m_CurrentState.OnServerStarted();
        void OnServerStopped(bool _) => m_CurrentState.OnServerStopped();
        void OnTransportFailure() => m_CurrentState.OnTransportFailure();

        // ── UI 진입점 → 현재 상태로 위임 ──
        public void StartHostIp(string ip, ushort port) => m_CurrentState.StartHostIp(ip, port);
        public void StartClientIp(string ip, ushort port) => m_CurrentState.StartClientIp(ip, port);
        public void RequestShutdown() => m_CurrentState.OnUserRequestedShutdown();

        // ── M8: Relay 진입점 (비동기 할당 후 IP와 동일한 상태머신 경로로 진입) ──
        public async Task<string> StartHostRelay(int maxConnections = 1)
        {
            var method = new ConnectionMethodRelay(m_NetworkManager);
            string joinCode = await method.SetupHostAllocationAsync(maxConnections);
            ChangeState(StartingHost.Configure(method));
            return joinCode;
        }

        public async Task StartClientRelay(string joinCode)
        {
            var method = new ConnectionMethodRelay(m_NetworkManager);
            await method.SetupClientAllocationAsync(joinCode);
            ChangeState(ClientConnecting.Configure(method));
        }
    }
}
