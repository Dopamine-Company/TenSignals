using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;

namespace TenSignals.Network
{
    /// <summary>
    /// UGS Relay 접속 (raw API). 할당이 비동기라 transport 설정은 별도 async 메서드에서 수행하고,
    /// 상태머신 Enter의 동기 SetupXxxConnection은 no-op (이미 설정됨).
    /// </summary>
    public class ConnectionMethodRelay : ConnectionMethodBase
    {
        public ConnectionMethodRelay(NetworkManager networkManager) : base(networkManager) { }

        /// <summary>호스트 Relay 할당 + transport 설정. 조인코드 반환.</summary>
        public async Task<string> SetupHostAllocationAsync(int maxConnections)
        {
            await EnsureSignedIn();
            Allocation allocation = await RelayService.Instance.CreateAllocationAsync(maxConnections);
            string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
            Transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation, "dtls"));
            return joinCode;
        }

        /// <summary>클라 Relay 조인 + transport 설정.</summary>
        public async Task SetupClientAllocationAsync(string joinCode)
        {
            await EnsureSignedIn();
            JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(joinCode);
            Transport.SetRelayServerData(AllocationUtils.ToRelayServerData(joinAllocation, "dtls"));
        }

        // transport는 위 async 메서드에서 이미 설정됨 → 상태머신 진입 시 할 일 없음.
        public override void SetupHostConnection() { }
        public override void SetupClientConnection() { }

        UnityTransport Transport => (UnityTransport)m_NetworkManager.NetworkConfig.NetworkTransport;

        static async Task EnsureSignedIn()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                await UnityServices.InitializeAsync();
            }
            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }
        }
    }
}
