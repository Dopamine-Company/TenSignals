using Unity.Netcode;
using Unity.Netcode.Transports.UTP;

namespace TenSignals.Network
{
    /// <summary>
    /// 접속(Host/Client) 시작 직전 transport를 준비하는 방법을 캡슐화.
    /// 상속해서 접속 방식 추가(IP=localhost/LAN, 나중에 Relay). 이게 localhost와 Relay가 갈라지는 seam.
    /// </summary>
    public abstract class ConnectionMethodBase
    {
        protected readonly NetworkManager m_NetworkManager;

        protected ConnectionMethodBase(NetworkManager networkManager)
        {
            m_NetworkManager = networkManager;
        }

        /// <summary>호스트 시작 전 transport 준비.</summary>
        public abstract void SetupHostConnection();

        /// <summary>클라 시작 전 transport 준비.</summary>
        public abstract void SetupClientConnection();
    }

    /// <summary>UnityTransport 직접 IP 접속 (localhost / LAN). Phase 0 기본 방식.</summary>
    public class ConnectionMethodIP : ConnectionMethodBase
    {
        readonly string m_Ip;
        readonly ushort m_Port;

        public ConnectionMethodIP(string ip, ushort port, NetworkManager networkManager)
            : base(networkManager)
        {
            m_Ip = ip;
            m_Port = port;
        }

        public override void SetupHostConnection() => SetTransportData();
        public override void SetupClientConnection() => SetTransportData();

        void SetTransportData()
        {
            var utp = (UnityTransport)m_NetworkManager.NetworkConfig.NetworkTransport;
            utp.SetConnectionData(m_Ip, m_Port);
        }
    }
}