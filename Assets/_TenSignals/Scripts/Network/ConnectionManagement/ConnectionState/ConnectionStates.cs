using Unity.Netcode;

namespace TenSignals.Network
{
    /// <summary>NetworkManager 꺼진 대기 상태. 여기서만 Host/Client 시작.</summary>
    public class OfflineState : ConnectionState
    {
        public OfflineState(ConnectionManager cm) : base(cm) { }

        public override void Enter()
        {
            m_ConnectionManager.NetworkManager.Shutdown();
        }

        public override void Exit() { }

        public override void StartHostIp(string ip, ushort port)
        {
            var method = new ConnectionMethodIP(ip, port, m_ConnectionManager.NetworkManager);
            m_ConnectionManager.ChangeState(m_ConnectionManager.StartingHost.Configure(method));
        }

        public override void StartClientIp(string ip, ushort port)
        {
            var method = new ConnectionMethodIP(ip, port, m_ConnectionManager.NetworkManager);
            m_ConnectionManager.ChangeState(m_ConnectionManager.ClientConnecting.Configure(method));
        }
    }

    /// <summary>호스트 시작 시도. 성공(OnServerStarted)→Hosting, 실패→Offline.</summary>
    public class StartingHostState : ConnectionState
    {
        ConnectionMethodBase m_ConnectionMethod;

        public StartingHostState(ConnectionManager cm) : base(cm) { }

        public StartingHostState Configure(ConnectionMethodBase method)
        {
            m_ConnectionMethod = method;
            return this;
        }

        public override void Enter()
        {
            m_ConnectionMethod.SetupHostConnection();
            if (!m_ConnectionManager.NetworkManager.StartHost())
            {
                StartHostFailed();
            }
        }

        public override void Exit() { }

        public override void OnServerStarted()
        {
            m_ConnectionManager.ChangeStatus(ConnectStatus.Success);
            m_ConnectionManager.ChangeState(m_ConnectionManager.Hosting);
        }

        public override void OnServerStopped()
        {
            StartHostFailed();
        }

        void StartHostFailed()
        {
            m_ConnectionManager.ChangeStatus(ConnectStatus.StartHostFailed);
            m_ConnectionManager.ChangeState(m_ConnectionManager.Offline);
        }
    }

    /// <summary>호스트 운영 중. 종료 요청/서버 중단 시 Offline.</summary>
    public class HostingState : ConnectionState
    {
        public HostingState(ConnectionManager cm) : base(cm) { }

        public override void Enter() { }
        public override void Exit() { }

        public override void OnUserRequestedShutdown()
        {
            m_ConnectionManager.ChangeStatus(ConnectStatus.UserRequestedDisconnect);
            m_ConnectionManager.ChangeState(m_ConnectionManager.Offline);
        }

        public override void OnServerStopped()
        {
            m_ConnectionManager.ChangeStatus(ConnectStatus.GenericDisconnect);
            m_ConnectionManager.ChangeState(m_ConnectionManager.Offline);
        }
    }

    /// <summary>클라 접속 시도. 성공(OnClientConnected)→ClientConnected, 실패→Offline.</summary>
    public class ClientConnectingState : ConnectionState
    {
        ConnectionMethodBase m_ConnectionMethod;

        public ClientConnectingState(ConnectionManager cm) : base(cm) { }

        public ClientConnectingState Configure(ConnectionMethodBase method)
        {
            m_ConnectionMethod = method;
            return this;
        }

        public override void Enter()
        {
            m_ConnectionMethod.SetupClientConnection();
            if (!m_ConnectionManager.NetworkManager.StartClient())
            {
                StartClientFailed();
            }
        }

        public override void Exit() { }

        public override void OnClientConnected(ulong clientId)
        {
            m_ConnectionManager.ChangeStatus(ConnectStatus.Success);
            m_ConnectionManager.ChangeState(m_ConnectionManager.ClientConnected);
        }

        public override void OnClientDisconnect(ulong clientId)
        {
            StartClientFailed();
        }

        void StartClientFailed()
        {
            m_ConnectionManager.ChangeStatus(ConnectStatus.StartClientFailed);
            m_ConnectionManager.ChangeState(m_ConnectionManager.Offline);
        }
    }

    /// <summary>클라 연결 유지. 끊기면 Offline.</summary>
    public class ClientConnectedState : ConnectionState
    {
        public ClientConnectedState(ConnectionManager cm) : base(cm) { }

        public override void Enter() { }
        public override void Exit() { }

        public override void OnClientDisconnect(ulong clientId)
        {
            m_ConnectionManager.ChangeStatus(ConnectStatus.GenericDisconnect);
            m_ConnectionManager.ChangeState(m_ConnectionManager.Offline);
        }

        public override void OnUserRequestedShutdown()
        {
            m_ConnectionManager.ChangeStatus(ConnectStatus.UserRequestedDisconnect);
            m_ConnectionManager.ChangeState(m_ConnectionManager.Offline);
        }
    }
}
