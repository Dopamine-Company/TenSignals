namespace TenSignals
{
    /// <summary>게임 페이즈. 서버 상태머신이 전이, GameStateNet으로 전 클라에 복제.</summary>
    public enum Phase
    {
        Lobby,
        Meeting,
        Playing,
        Result,
    }
}
