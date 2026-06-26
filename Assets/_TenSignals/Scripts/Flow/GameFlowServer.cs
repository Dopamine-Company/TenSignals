using Unity.Netcode;
using UnityEngine;

namespace TenSignals
{
    /// <summary>
    /// 서버 권위 게임 흐름 상태머신. 서버에서만 로직 동작.
    /// 페이즈 전이 + 타이머 카운트다운을 GameStateNet에 써서 전 클라에 복제.
    /// </summary>
    public class GameFlowServer : NetworkBehaviour
    {
        public static GameFlowServer Instance { get; private set; }

        [SerializeField] GameStateNet m_State;
        [SerializeField] GameConfigSO m_Config;
        public GameStateNet State => m_State;

        // 설정값 (미할당 시 기본값 fallback).
        public float MeetingSeconds => m_Config != null ? m_Config.MeetingSeconds : 30f;
        public float PlaySeconds => m_Config != null ? m_Config.PlaySeconds : 300f;
        public int WordsPerRound => m_Config != null ? m_Config.WordsPerRound : 5;

        IGameState m_Current;

        public LobbyState Lobby { get; private set; }
        public MeetingState Meeting { get; private set; }
        public PlayingState Playing { get; private set; }
        public ResultState Result { get; private set; }

        void Awake()
        {
            if (m_State == null)
            {
                m_State = GetComponent<GameStateNet>();
            }
            Lobby = new LobbyState(this);
            Meeting = new MeetingState(this);
            Playing = new PlayingState(this);
            Result = new ResultState(this);
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (IsServer)
            {
                ChangeState(Lobby);
            }
        }

        public override void OnNetworkDespawn()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        void Update()
        {
            if (!IsServer)
            {
                return;
            }

            float dt = Time.deltaTime;

            // 타이머 중앙 카운트다운 (상태는 Enter에서 초기값만 세팅).
            if (m_State.Timer.Value > 0f)
            {
                m_State.Timer.Value = Mathf.Max(0f, m_State.Timer.Value - dt);
            }

            m_Current?.Tick(dt);
        }

        public void ChangeState(IGameState next)
        {
            m_Current?.Exit();
            m_Current = next;
            m_Current.Enter();
        }

        /// <summary>호스트 진행 버튼: 다음 페이즈. Result→Meeting 시 Round++ (다음 라운드).</summary>
        [Rpc(SendTo.Server)]
        public void RequestNextPhaseRpc()
        {
            switch (m_State.CurrentPhase.Value)
            {
                case Phase.Lobby:   ChangeState(Meeting); break;
                case Phase.Meeting: ChangeState(Playing); break;
                case Phase.Playing: ChangeState(Result);  break;
                case Phase.Result:
                    m_State.Round.Value++;
                    ChangeState(Meeting);
                    break;
            }
        }
    }
}
