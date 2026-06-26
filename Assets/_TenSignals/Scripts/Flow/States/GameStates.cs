namespace TenSignals
{
    // M7 = 루프 완성. 타이머/단어수 기반 자동 전이.
    // 타이머 카운트다운은 GameFlowServer.Update가 중앙 처리, 상태는 Enter에서 초기값 + Tick에서 전이조건만.

    public class LobbyState : IGameState
    {
        readonly GameFlowServer m_Flow;
        public LobbyState(GameFlowServer flow) { m_Flow = flow; }

        public void Enter()
        {
            m_Flow.State.CurrentPhase.Value = Phase.Lobby;
            m_Flow.State.Timer.Value = 0f;
        }
        public void Tick(float dt) { } // Lobby→Meeting은 호스트 Next 버튼으로 수동 시작.
        public void Exit() { }
    }

    public class MeetingState : IGameState
    {
        readonly GameFlowServer m_Flow;
        public MeetingState(GameFlowServer flow) { m_Flow = flow; }

        public void Enter()
        {
            m_Flow.State.CurrentPhase.Value = Phase.Meeting;
            m_Flow.State.Timer.Value = m_Flow.MeetingSeconds;
        }
        public void Tick(float dt)
        {
            if (m_Flow.State.Timer.Value <= 0f)
            {
                m_Flow.ChangeState(m_Flow.Playing);
            }
        }
        public void Exit() { }
    }

    public class PlayingState : IGameState
    {
        readonly GameFlowServer m_Flow;
        public PlayingState(GameFlowServer flow) { m_Flow = flow; }

        public void Enter()
        {
            m_Flow.State.CurrentPhase.Value = Phase.Playing;
            m_Flow.State.Timer.Value = m_Flow.PlaySeconds;
            m_Flow.State.WordIndex.Value = 0;

            // 역할 배정 + 첫 단어 출제 (서버).
            if (RoleAssigner.Instance != null)
            {
                RoleAssigner.Instance.AssignRoles();
                if (WordManager.Instance != null)
                {
                    WordManager.Instance.StartWord(0, RoleAssigner.Instance.ExpresserClientId);
                }
            }
        }
        public void Tick(float dt)
        {
            // 5단어 다 풀었거나(WordIndex가 WordsPerRound 도달) 시간 종료 → 결과.
            if (m_Flow.State.WordIndex.Value >= m_Flow.WordsPerRound || m_Flow.State.Timer.Value <= 0f)
            {
                m_Flow.ChangeState(m_Flow.Result);
            }
        }
        public void Exit() { }
    }

    public class ResultState : IGameState
    {
        readonly GameFlowServer m_Flow;
        public ResultState(GameFlowServer flow) { m_Flow = flow; }

        public void Enter()
        {
            m_Flow.State.CurrentPhase.Value = Phase.Result;
            m_Flow.State.Timer.Value = 0f;
        }
        public void Tick(float dt) { } // Result→다음 라운드는 호스트 Next 버튼(Round++).
        public void Exit() { }
    }
}
