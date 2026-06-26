# TEN SIGNALS — Phase 0 아키텍처 (NGO + LevelUpYourCode 패턴)

> 목표: **2클라 접속 → 이모지 팔레트 → 표현자 신호 → 정답자 채팅 → 서버 자동 채점 → 점수**
> 기준: 서버 권위(server-authoritative) + LevelUpYourCode 설계(상태머신 / SO 이벤트 채널 / SO 데이터 / 단일 책임)
> 프로젝트: **Unity 2D (URP) · UI 중심** · PC(Steam) — 새 프로젝트 생성 시 **2D (URP)** 템플릿 선택. (3D 요소 없음. 화면 전체가 Canvas 위 UI/스프라이트로 구성되는 "UI 게임"에 가까움)

---

## 설계 원칙 (LevelUpYourCode 반영)

1. **서버가 단일 진실.** 정답·점수·타이머·페이즈는 서버만 변경. 클라는 입력만 보내고 결과를 받음.
2. **상태 머신으로 흐름 관리.** 페이즈(Lobby→Meeting→Playing→Result)를 State 패턴으로. 거대한 `Update()` switch 금지.
3. **SO 이벤트 채널로 UI ↔ 로직 분리.** 로직은 UI를 모른다. 이벤트만 쏜다. UI는 구독만 한다. (느슨한 결합)
4. **SO로 데이터·설정 분리.** 단어 DB·타이머 값은 코드가 아니라 ScriptableObject. 디자이너가 코드 없이 조정.
5. **단일 책임.** 한 클래스 = 한 일. 채점기는 채점만, 신호 릴레이는 릴레이만.

---

## 클래스 맵 (한눈에)

```
[접속]
  ConnectionManager .......... UGS Relay/Lobby, Host/Client 시작
  PlayerSpawner .............. 접속 시 PlayerObject 스폰, 역할 배정

[흐름 — 서버 권위 상태머신]
  GameFlowServer (NetworkBehaviour, 서버만)
    └ IGameState : LobbyState / MeetingState / PlayingState / ResultState

[동기화 데이터]
  GameStateNet (NetworkBehaviour) ... NetworkVariable: round, currentTeam,
                                       scores[2], timer, wordIndex, hintLevel, phase
  PaletteNet (NetworkBehaviour) ..... 팀별 SignalSlot[10] (NetworkList)

[역할]
  PlayerRole (NetworkBehaviour) ..... 이 클라의 역할(Expresser/Guesser/Opponent)

[핵심 서버 로직]
  WordManager (서버) ................ 단어 출제·정답 보유·채점·힌트 파생
  SignalRelay (서버) ................ FireSignal 수신 → BroadcastSignal
  ScoreManager (서버) ............... 점수 가감

[데이터 SO]
  WordDatabaseSO .................... words_proto.json → 단어 리스트
  GameConfigSO ...................... 타이머(회의30·플레이300·단어60), 힌트 타이밍

[이벤트 채널 SO]
  PhaseChangedChannel / SignalReceivedChannel /
  GuessResultChannel / ScoreChangedChannel / HintChangedChannel

[UI — 구독만]
  PaletteEditorUI(회의) / ExpresserUI / GuesserUI / OpponentUI / ScoreboardUI
```

---

## 1. 접속 부트스트랩

```csharp
public class ConnectionManager : MonoBehaviour
{
    // UGS 초기화 → Relay 할당/조인 → NGO StartHost/StartClient
    public async Task HostGame();           // Relay 코드 생성, 호스트 시작
    public async Task JoinGame(string code);// Relay 코드로 조인
    // Lobby로 매치메이킹은 Phase 1. Phase 0은 Relay 코드 수동 공유로 충분.
}

public class PlayerSpawner : NetworkBehaviour
{
    // 서버: 클라 접속 시 PlayerObject 스폰 + 팀/역할 배정
    public override void OnNetworkSpawn();   // 서버에서 역할 할당 로직
}
```
> Phase 0 단순화: **Lobby 매치메이킹 생략, Relay 코드 수동 공유.** 2명만 붙이면 됨.

---

## 2. 게임 흐름 — 서버 권위 상태머신

```csharp
public interface IGameState {
    void Enter();
    void Tick(float dt);   // 서버 타이머 등
    void Exit();
}

public class GameFlowServer : NetworkBehaviour   // 서버에서만 동작
{
    IGameState _current;
    // 상태 전환: Lobby → Meeting → Playing → Result → (다음 라운드)Meeting...
    void ChangeState(IGameState next);
    void Update() { if (IsServer) _current?.Tick(Time.deltaTime); }
}

// 각 상태 (서버 로직)
public class MeetingState  : IGameState { /* 30초 카운트, 팔레트 등록 받기 */ }
public class PlayingState  : IGameState { /* 5분/5단어, 단어 출제, 힌트 증가, 채점 트리거 */ }
public class ResultState   : IGameState { /* 점수 집계, 선후공 교대, 다음 라운드 */ }
```
- 상태가 바뀔 때 `GameStateNet.phase` 갱신 → `PhaseChangedChannel` 발행 → UI·통신권한(§12) 전환.

---

## 3. 네트워크 동기화 데이터

```csharp
public class GameStateNet : NetworkBehaviour
{
    public NetworkVariable<int>   Round        = new();
    public NetworkVariable<int>   CurrentTeam  = new();   // 이번 차례
    public NetworkVariable<int>   ScoreA       = new();
    public NetworkVariable<int>   ScoreB       = new();
    public NetworkVariable<float> Timer        = new();
    public NetworkVariable<int>   WordIndex    = new();   // 0~4
    public NetworkVariable<int>   HintLevel    = new();   // 0~3
    public NetworkVariable<Phase> CurrentPhase = new();
    // 쓰기 권한은 서버만 (NetworkVariableWritePermission.Server)
}

public class PaletteNet : NetworkBehaviour
{
    // 팀별 10슬롯. NetworkList<SignalSlot> 2개(팀A/팀B) 또는 팀당 1컴포넌트
    public NetworkList<SignalSlot> TeamASlots;
    public NetworkList<SignalSlot> TeamBSlots;
}

[System.Serializable]
public struct SignalSlot : INetworkSerializable, System.IEquatable<SignalSlot>
{
    public SignalType Type;   // Emoji / Audio (Phase0 = Emoji만)
    public FixedString64Bytes Value; // 이모지 코드
    // INetworkSerializable 구현 필요
}
```

---

## 4. 역할 시스템

```csharp
public enum PlayerRole { Expresser, Guesser, Opponent }

public class PlayerRole_Net : NetworkBehaviour
{
    public NetworkVariable<PlayerRole> Role = new();
    public NetworkVariable<int> TeamId = new();
    // 서버가 PlayingState 진입 시 차례 팀 1명=Expresser, 나머지=Guesser, 반대팀=Opponent
}
```
- 클라는 자기 `Role`을 보고 **해당 UI만 활성화**(Expresser면 F1~F10 버튼, Guesser면 채팅창...).

---

## 5. 핵심 서버 로직

```csharp
public class WordManager : NetworkBehaviour   // 서버 전용 권위
{
    WordDatabaseSO _db;
    string _answer;                 // ★서버에만 존재 (클라에 절대 전송 ❌)
    string[] _allowed;

    // 단어 시작: 표현자/상대팀엔 단어 보냄, 정답자엔 마스킹
    void StartWord(int wordIndex);

    [ServerRpc(RequireOwnership=false)]
    void SubmitGuessServerRpc(string guess, ServerRpcParams p = default);
    //  → Normalize 후 _allowed와 대조 → GuessResultClientRpc(correct)

    // 힌트: 정답에서 파생만 (글자수/초성/첫글자), 원본 노출 ❌
    string DeriveHint(int hintLevel); // HintLevel 변화 시 호출 → HintChangedChannel
}

public class SignalRelay : NetworkBehaviour
{
    [ServerRpc(RequireOwnership=false)]
    void FireSignalServerRpc(int slotIndex); // 표현자만 허용(서버가 역할 검증)
    [ClientRpc]
    void BroadcastSignalClientRpc(int slotIndex); // → SignalReceivedChannel → 정답자 화면 재생
}

public class ScoreManager : NetworkBehaviour
{
    void AddScore(int teamId, int amount); // 정답 시. GameStateNet 점수 갱신
}
```
> **보안 철칙:** `SubmitGuess`/`FireSignal`은 서버가 **역할·차례를 검증**하고 처리. 클라 입력을 신뢰하지 않음. 정답 문자열은 서버 메모리에만.

---

## 6. SO 데이터 & 이벤트 채널

```csharp
[CreateAssetMenu] public class WordDatabaseSO : ScriptableObject {
    public WordEntry[] Words;       // words_proto.json에서 이식
    public WordEntry[] FilterBy(Difficulty d);
}
[System.Serializable] public class WordEntry {
    public string Id; public string Word; public string[] Allowed; public Difficulty Difficulty;
}

[CreateAssetMenu] public class GameConfigSO : ScriptableObject {
    public float MeetingSeconds = 30;
    public float PlaySeconds    = 300;   // 5분
    public int   WordsPerRound  = 5;
    public Vector3Int HintTimings = new(25, 40, 55); // 글자수/초성/첫글자 (초)
}

// SO 이벤트 채널 (LevelUpYourCode 패턴) — 로직이 UI를 모르게
[CreateAssetMenu] public class IntEventChannelSO : ScriptableObject {
    public event System.Action<int> OnRaised;
    public void Raise(int v) => OnRaised?.Invoke(v);
}
// 구체 채널: PhaseChanged, SignalReceived(slotIdx), GuessResult(correct),
//            ScoreChanged, HintChanged(level)
```

---

## 7. UI 레이어 (구독만, 로직 없음)

```csharp
public class GuesserUI : MonoBehaviour {
    // SignalReceivedChannel 구독 → 이모지 팝 표시
    // HintChangedChannel 구독 → 글자수/초성 표시
    // 입력 → SubmitGuessServerRpc 호출
}
public class ExpresserUI : MonoBehaviour {
    // 정답 단어 표시 + F1~F10 버튼 → FireSignalServerRpc(idx)
}
public class PaletteEditorUI : MonoBehaviour { /* 회의: 10슬롯 이모지 선택 → 등록 */ }
public class ScoreboardUI : MonoBehaviour { /* ScoreChanged 구독 */ }
```

---

## 8. 뷰 방향 & 이모지 처리

**뷰 = 정적 UI (캐릭터 없음).**
- 캐릭터/아바타 ❌. 화면은 팀 패널·텍스트·이모지·점수·타이머로 구성.
- 이유: 이 게임의 정보는 추상(이모지·텍스트)이라 캐릭터가 물리적으로 할 *행동*이 없다. 재미는 캐릭터 동작이 아니라 **플레이어 간 오해**에서 나온다. 풀 애니메이션 캐릭터(메차메르치st)는 제작 부담만 크고 핵심 재미를 못 키움 → 안 감.

**"정적 = 심심"이 아니라 "반응 없음 = 심심".**
생동감은 캐릭터 유무가 아니라 **반응성**에서 나온다. 우리 화면엔 반응할 이벤트가 넘침: 이모지 등장 / 정답·오답 / 타이머 감소 / 힌트 발동 / 훼방 / 점수 변동. 여기에 게임필을 입히면 캐릭터 0개로도 화면이 살아 움직임.
- 이모지는 "뜨게"가 아니라 **"터지게"**: DOTween 바운스 등장(작게→뻥→출렁) + Feel 임팩트.
- 화면 전체가 상태에 반응: 정답→플래시+스크린셰이크+점수 튀어오름 / 오답→입력창 부르르 / 시간촉박→가장자리 빨간 펄스+타이머 떨림 / 힌트→글자 쾅.
- 미세 모션(패널 idle float, 버튼 호버 스케일) + **사운드**(뽁/딩동댕/똑똑/삑)가 심심함 해결의 절반. 무음이면 다 심심, 소리 넣으면 같은 화면이 살아남.

> ⚠️ **Phase 0에선 게임필을 입히지 않는다.** 못생기고 심심한 채로 코어 검증("못생겨도 웃긴가"). 못생겼는데 웃기면 진짜 재밌는 것 → 재미 확정 후 **Phase 1**에서 Feel·DOTween·사운드로 화면 전체 생동감. (지금 심심할까봐 비주얼 손대면 스매시 아트 함정 재방문)

**이모지 = 텍스트 ❌, 스프라이트 ✅ (중요).**
- 윈도우+`.` 컬러 이모지(🥹)는 OS 폰트(Segoe/Apple/Android별 모양 다름). TextMeshPro 기본으론 안 뜨거나 □로 깨짐.
- 게다가 표현자·정답자가 **정확히 같은 이모지**를 봐야 소통됨. OS마다 모양이 다르면 *의도치 않은* 오해 발생(우리가 원하는 건 제약 때문의 오해지 플랫폼 때문의 깨짐이 아님).
- **해법:** 쓸 이모지 세트(40~50개)를 **이미지로 게임에 포함**(Twemoji 등 무료 오픈소스) → TMP **Sprite Asset** 또는 Image로 표시. 모든 플레이어 동일 모양 + 안 깨짐 + 네트워크는 **인덱스만 전송**(§9 `SignalSlot`과 일치).

**에셋(서랍):** 보유 56개(3계정). 게임필용 **Feel·DOTween Pro(C계정)**, UI·**Text Animator(A/B)** 등이 있어 *필요 시 임포트*. 의존 대상이 아니라 서랍 — Phase 0은 기본 도형·UI로 0원, 게임필 입힐 때 C계정 Feel/DOTween부터 가져옴.

---

## 폴더 구조 (제안)

```
Assets/_TenSignals/
  Scripts/
    Network/      ConnectionManager, PlayerSpawner
    Flow/         GameFlowServer, States/(Meeting/Playing/Result)
    NetData/      GameStateNet, PaletteNet, PlayerRole_Net, SignalSlot
    Server/       WordManager, SignalRelay, ScoreManager
    Data/         WordDatabaseSO, GameConfigSO, WordEntry
    Events/       *EventChannelSO
    UI/           ExpresserUI, GuesserUI, OpponentUI, PaletteEditorUI, ScoreboardUI
  Data/           WordDatabase.asset, GameConfig.asset, *Channel.asset
  Scenes/         Bootstrap, Game
```

---

## Phase 0 구현 순서 (체크리스트)

> 각 단계가 **돌아가는 걸 확인하고** 다음으로. 한 번에 다 짜지 말 것.

- [ ] **0. 접속** — ConnectionManager로 Host/Client 2개 붙기 (Relay 코드 수동). 빈 씬에 "둘이 연결됨" 확인.
- [ ] **1. 상태머신 뼈대** — GameFlowServer + 4개 State 전환만(로직 비워두고 phase만 바뀜). UI에 현재 phase 표시.
- [ ] **2. 역할 배정** — PlayingState 진입 시 Expresser/Guesser/Opponent 배정 → 각자 다른 라벨 표시.
- [ ] **3. 단어 출제** — WordManager가 단어 1개 출제. 표현자에게만 단어 보임(정답자엔 ❌) 검증.
- [ ] **4. 신호 릴레이** — 표현자 F키 → 정답자 화면에 이모지 팝(SignalRelay). 동기화 확인.
- [ ] **5. 팔레트** — 회의에서 10슬롯 이모지 등록 → 그 팔레트로만 표현되게.
- [ ] **6. 채점** — 정답자 채팅 → SubmitGuess → 서버 대조 → 정답/오답 broadcast + 점수.
- [ ] **7. 루프 완성** — 5단어/5분 타이머, 선후공 교대, 결과 화면.
- [ ] **8. 플레이테스트** — 친구와 10판. "웃긴가?" 데이터 수집. → Phase 1 결정.

> 힌트 시스템(§8-1)·음성격리(§12)·녹음 팔레트는 **여기 없음**. 위 8단계가 "재밌다"로 나온 *뒤에* 얹는다.
