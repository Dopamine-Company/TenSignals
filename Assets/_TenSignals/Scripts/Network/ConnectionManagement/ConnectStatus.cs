namespace TenSignals.Network
{
    /// <summary>
    /// 접속 결과 상태. ConnectionManager가 UI에 통보할 때 씀.
    /// Boss Room ConnectStatus의 Phase 0 축소판.
    /// </summary>
    public enum ConnectStatus
    {
        Undefined,                // 초기값 (아직 시도 안 함)
        Success,                  // 접속 성공 (호스트 시작 or 클라 연결됨)
        GenericDisconnect,        // 서버 끊김, 사유 불명
        UserRequestedDisconnect,  // 사용자가 직접 종료
        StartHostFailed,          // 호스트 시작 실패 (포트 bind 실패 등)
        StartClientFailed,        // 클라 접속 실패 (서버 없음/주소 틀림)
    }
}