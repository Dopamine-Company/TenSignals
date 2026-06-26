namespace TenSignals
{
    /// <summary>서버 게임 흐름의 한 상태. GameFlowServer가 현재 상태를 Tick.</summary>
    public interface IGameState
    {
        void Enter();
        void Tick(float dt);
        void Exit();
    }
}
