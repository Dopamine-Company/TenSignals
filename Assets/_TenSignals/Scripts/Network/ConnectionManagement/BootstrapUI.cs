using System.Threading.Tasks;
using UnityEngine;

namespace TenSignals.Network
{
    /// <summary>
    /// M0/M8 임시 부트스트랩 UI (IMGUI = 캔버스 와이어링 0).
    /// localhost(IP) 버튼 + Relay 호스트/조인(조인코드) 버튼 + 접속상태 표시.
    /// </summary>
    [RequireComponent(typeof(ConnectionManager))]
    public class BootstrapUI : MonoBehaviour
    {
        const string k_Ip = "127.0.0.1";
        const ushort k_Port = 7777;

        ConnectionManager m_ConnectionManager;
        ConnectStatus m_Status = ConnectStatus.Undefined;

        string m_JoinInput = "";
        string m_HostJoinCode = "";

        void Awake()
        {
            m_ConnectionManager = GetComponent<ConnectionManager>();
        }

        void OnEnable()
        {
            m_ConnectionManager.OnStatusChanged += OnStatusChanged;
        }

        void OnDisable()
        {
            m_ConnectionManager.OnStatusChanged -= OnStatusChanged;
        }

        void OnStatusChanged(ConnectStatus status)
        {
            m_Status = status;
        }

        void OnGUI()
        {
            GUILayout.BeginArea(new Rect(10, 10, 240, 300), GUI.skin.box);

            var nm = m_ConnectionManager.NetworkManager;
            bool running = nm != null && (nm.IsServer || nm.IsClient);

            if (!running)
            {
                GUILayout.Label("— Local (IP) —");
                if (GUILayout.Button("Start Host"))
                {
                    m_ConnectionManager.StartHostIp(k_Ip, k_Port);
                }
                if (GUILayout.Button("Start Client"))
                {
                    m_ConnectionManager.StartClientIp(k_Ip, k_Port);
                }

                GUILayout.Space(8);
                GUILayout.Label("— Relay —");
                if (GUILayout.Button("Host (Relay)"))
                {
                    _ = HostRelay();
                }
                m_JoinInput = GUILayout.TextField(m_JoinInput);
                if (GUILayout.Button("Join (Relay)"))
                {
                    _ = ClientRelay(m_JoinInput);
                }
            }
            else
            {
                string role = nm.IsHost ? "HOST" : (nm.IsServer ? "SERVER" : "CLIENT");
                GUILayout.Label($"Role: {role}");
                GUILayout.Label($"ClientId: {nm.LocalClientId}");
                if (nm.IsServer)
                {
                    GUILayout.Label($"Connected: {nm.ConnectedClientsIds.Count}");
                    if (!string.IsNullOrEmpty(m_HostJoinCode))
                    {
                        GUILayout.Label($"Join Code: {m_HostJoinCode}");
                    }
                }
                if (GUILayout.Button("Shutdown"))
                {
                    m_ConnectionManager.RequestShutdown();
                }
            }

            GUILayout.Label($"Status: {m_Status}");
            GUILayout.EndArea();
        }

        async Task HostRelay()
        {
            try
            {
                m_HostJoinCode = await m_ConnectionManager.StartHostRelay(1);
                Debug.Log($"[BootstrapUI] Relay join code: {m_HostJoinCode}");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[BootstrapUI] Relay host failed: {e.Message}");
            }
        }

        async Task ClientRelay(string joinCode)
        {
            try
            {
                await m_ConnectionManager.StartClientRelay(joinCode);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[BootstrapUI] Relay join failed: {e.Message}");
            }
        }
    }
}
