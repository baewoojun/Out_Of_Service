# Out Of Service — 에일리언 스타일 이중 AI & 적응형 학습 가이드

## 1. 기존 AI 오류 원인 및 해결 내역

| 기존 문제 | 원인 | 해결 방법 |
|---|---|---|
| **계속 같은 지점만 배회** | `BunnyMonster`가 스폰 지점(`home`) 반경 6m 안에서만 무작위 좌표를 뽑고, 벽에 막혀도 우회/탈출이 없었음. `MarketThreat`는 시작점 기준 Z축 ±8m 1차원 왕복만 수행. | `PatrolMemoryModel`(방문 이력 기반 전역 순찰) + `ObserverDirectorAI`의 맵 거점 자동 수집 + 하이브리드 이동(NavMesh 자동 감지 + 벽 회피 스티어링 & 막힘 자동 탈출). |
| **쫓아오다가 다시 돌아가는 오류** | ① `BunnyMonster`가 발견 시 2초 비명으로 굳어 있는 동안 플레이어(달리기 5.5m/s)가 `loseRange(16m)` 밖으로 벗어나 추격이 즉시 해제되고 `home`으로 복귀. ② `MarketThreat`는 감지/이탈 거리가 모두 7m로 고정되어 있고 추격 속도(2.1m/s)가 플레이어 걷기(2.2m/s)보다 느려 한 걸음만 벌어져도 즉시 순찰로 복귀. | ① 비명 정지 시간 단축(`0.75s`) + 근거리 비명 생략 + 비명 중 마지막 위치 갱신 + 재사용 대기시간(`14s`). ② 추격 속도 보정(`4.0m/s` / `3.7m/s`), 이탈 거리 히스테리시스(`26~28m`), 시야 이탈 후에도 `5.5초` 동안 마지막 목격 지점+도주 예측 방향으로 끝까지 추격 후 반드시 `Search(수색)` 상태로 전환. |

---

## 2. 이중 AI 구조 (Alien: Isolation 방식)

```text
[플레이어 행동] (달리기 소음, 착지, 문, 퓨즈 확보, 장시간 손전등, 기믹 사용, 반복 은신)
        │
        ▼
[1. 관찰자 AI: ObserverDirectorAI]  ← 맵 전체를 내려다보며 MapZone 기준으로 감시
  - 위협도(Menace 0~100)로 긴장 고조(BuildUp) → 절정(Peak) → 이완(Relief) 완급 조절
  - 괴물에게 "정확한 좌표"를 주지 않고 "열차 주변에서 큰 소음 감지됨" 수준의 대략적 구역 + 수색 반경만 전달
  - 기믹/은신처 사용 기록을 MonsterLearningMemory에 누적
        │
        ▼  DirectorHint / TacticEvaluation
[2. 괴물 AI: BunnyMonster / BunnyTwin / TurtleMonster / MarketThreat]
  - Patrol(전역 순찰) ↔ InvestigateHint(힌트 구역 수색) ↔ InvestigateNoise(청각 조사)
    ↔ Chase(끈질긴 추격) ↔ Search(마지막 위치 집중 수색)
    ↔ Distracted(유인) / CounterSearch(역추적) / Repelled(퇴치)
```

---

## 3. 기믹 적응형 학습 단계 (`MonsterLearningMemory`)

플레이어가 괴물을 쫓아내거나 시선을 돌리는 기믹(또는 같은 유형의 은신처)을 반복할수록 4단계로 진화합니다.

1. **미학습 (`Unlearned`, 효과 100%)**: 초반에는 유인/퇴치 기믹과 은신처가 확실하게 통함.
2. **의심 (`Suspicious`, 효과 45~75%)**: 유인·퇴치 지속 시간이 줄고, 추격 도중 던진 미끼에는 잘 속지 않음.
3. **적응 (`Adapted`, 효과 12~35%)**: 유인 기믹을 던진 **발신 방향(플레이어 추정 방향)으로 역추적(`CounterSearch`)** 시작. 자주 쓰는 은신처 근처를 수색하면 의심 후 끌어낼 수 있음.
4. **면역 (`Immune`, 효과 0%)**: 후반부 완전 무효화. 유인 기믹 무시·즉각 역추적, 퇴치 기믹은 짧은 포효 후 그대로 돌파. (퓨즈 진행도가 높을수록 학습 속도도 최대 1.8배 가속)

---

## 4. 씬 적용 및 테스트 방법

1. **기본 씬(마트 / 롯데월드)**: `MarketGame`이 있는 씬에서는 `ObserverDirectorAI`가 플레이 시 자동 생성됩니다. 별도 배치 없이도 바로 동작합니다.
2. **열차 맵 등 구역 이름 지정**:
   - 메뉴 `Tools > Out Of Service > AI > 1. 씬에 관찰자 AI 배치`
   - 메뉴 `Tools > Out Of Service > AI > 2. 맵 구역 (MapZone) 생성` 후 `zoneName`을 `"열차 주변"`, `"승강장"`, `"기관실"` 등으로 설정
3. **NavMesh 연동 (권장)**:
   - 메뉴 `Tools > Out Of Service > AI > 3. 선택한 괴물에 NavMeshAgent + Monster 레이어 설정`
   - 씬의 바닥/통로에 Unity NavMesh를 구우면 벽·선반을 돌아서 경로 탐색합니다 (NavMesh가 아직 없어도 자동 폴백 스티어링으로 동작).
4. **기믹 연결**:
   - 오브젝트에 `DistractionGimmick` 컴포넌트를 붙이거나 코드에서 `GimmickEvents.EmitSoundDecoy(...)` / `GimmickEvents.EmitRepel(...)` 호출.
   - 마트 상품(`MarketProduct`)을 집었다가 던지면 자동으로 소음 유인 기믹(`ThrownProduct`)으로 동작합니다.
5. **실시간 확인 (`F10`)**:
   - Play 모드에서 **`F10`** 키를 누르면 관찰자 AI 위협도, 최신 힌트 문구, 괴물 FSM 상태, 기믹 학습 단계를 실시간으로 보고 버튼으로 바로 시뮬레이션할 수 있습니다.

---

## 5. 2026-12 수정 내역

### 순찰 기억이 매 프레임 지워지던 오류
괴물이 매 프레임 관찰자 AI에 자신을 등록할 때마다 순찰 거점을 다시 받아 `PatrolMemoryModel`의 방문 기록이 초기화되고 있었습니다. 그래서 "오래 안 간 곳 우선"과 "직전 지점 피하기"가 실제로는 동작하지 않고, 두 지점을 왕복하는 일이 생겼습니다.
- `ObserverDirectorAI.RegisterMonster`: 처음 등록할 때만 순찰 거점을 보냄
- `PatrolMemoryModel.SetPoints`: 같은 지점(0.5m 이내)이 다시 들어오면 방문 시각·횟수·직전 선택을 그대로 이어받음

### 관찰자 목줄 (Leash)
플레이어가 조용히 다녀서 아무 힌트가 없어도 괴물이 너무 오래 멀리 있지 않게 합니다. (Alien: Isolation의 핵심 압박)
- 가장 가까운 괴물이 `leashDistance`(30m) 밖에 있고, 추격·근처 수색도 없이 `leashIdleSeconds`(40초, 퓨즈를 다 모으면 24초)가 지나면, 플레이어가 있는 구역 쪽으로 넓은 반경의 흐린 힌트("○○ 주변에서 움직임 감지됨")를 보냄
- 긴급도가 낮은 힌트라 괴물은 순찰 걸음으로 천천히 걸어옴 (큰 소음 힌트는 예전처럼 빠르게)
- 긴장 고조(BuildUp) 단계에서만 당기고, 이완(Relief) 중에는 쌓이지 않음
- `F10` 디버그 창에 "목줄: 압박 없음 n초 / 기준" 표시. 끄려면 `leashIdleSeconds = 0`

### 숨으면 잠깐 뒤지다가 떠나기 (2026-12-06)
예전에는 플레이어가 숨으면 추격 BGM은 꺼지는데 괴물이 은신처 앞에 계속 서 있었습니다. 수색 첫 지점이 은신처 바로 앞이었고, 수색이 끝나도 근처 순찰로 돌아왔으며, 관찰자 AI의 "은신처 부근 인기척" 힌트와 목줄이 괴물을 다시 불러왔기 때문입니다.
- 들키지 않고 숨으면 `hiddenSearchSeconds`(토끼·거북이·아줌마 9초, 마트 마네킹 8초) 동안 놓친 자리 주변을 뒤집니다. 은신처에서 `hiddenStandOffDistance`(3m) 안에는 서 있지 않습니다.
- 시간이 끝나면 은신처에서 `hiddenLeaveDistance`(16m / 14m) 이상 떨어진 쪽으로 떠나고, `hiddenIgnoreSeconds`(30초) 동안 그 은신처 근처의 힌트·소음에 끌려오지 않습니다.
- 관찰자 AI: 숨어 있는 동안은 목줄이 쌓이지 않고, 은신처 캠핑 힌트는 `hiddenCampingThresholdSeconds`(60초) 이상 버틸 때만 보냅니다.
- 보는 앞에서 숨은 경우(들킴)는 예전처럼 끌어냅니다. 은신처 문·벽 때문에 못 다가가 멈추지 않도록 사거리를 `hiddenReachBonus`(1m)만큼 늘렸습니다.
- 같은 은신처를 반복해서 쓰면 학습(적응·면역) 단계에서 끌어내는 규칙은 그대로입니다.
- 규칙은 `AI/Core/HiddenSearchModel.cs`(순수 C#)에 모아 두어 토끼·거북이·아줌마(`BunnyMonster`)와 마트 마네킹(`MarketThreat`)이 같이 씁니다.
