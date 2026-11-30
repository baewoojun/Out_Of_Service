# 서비스종료 (OUT OF SERVICE) — 플레이어 / 아이템 / QA 파트

담당: 김승현 (플레이어 컨트롤러, 아이템·인벤토리 시스템, 생사 처리, QA)

Unity 2021.3 이상 (2022.3 LTS / Unity 6 권장), 기본 Input Manager 사용.

---

## 1. 폴더 구조

```
Assets/
├─ Scripts/
│  ├─ OutOfService.asmdef        ← 이 파트 전체 어셈블리
│  ├─ Core/                      ← 순수 C# 로직 (Unity 없이 테스트 가능)
│  │   HealthModel, StaminaModel, BatteryModel, InventoryModel, TimedActionModel
│  ├─ Common/                    ← 팀 공용 연동 지점
│  │   Interfaces.cs (IInteractable, IDamageable, NoiseEvents), HudMessage.cs
│  ├─ Player/
│  │   PlayerInputReader, PlayerController, PlayerDeath, PlayerStamina,
│  │   PlayerInteractor, PlayerHiding
│  ├─ Items/
│  │   ItemData, ConsumableData, PlayerInventory, ItemUser, ItemPickup, Flashlight, Radio
│  ├─ Interactables/
│  │   HideSpot, KeyLock
│  └─ QA/
│      DebugHUD                  ← 디버그 HUD + 치트키
└─ Tests/EditMode/               ← 자동 테스트 30개 (NUnit)
Docs/QA_테스트계획.md            ← 수동 테스트 체크리스트, 버그 리포트 양식, 플레이테스트 설문
```

## 2. 조작키

| 키 | 동작 |
|---|---|
| WASD / 마우스 | 이동 / 시점 |
| Left Shift | 달리기 (앞으로 갈 때만, 스태미나 소모) |
| Left Ctrl | 앉기 (느리지만 발소리 없음) |
| Space | 점프 (높이 0.9m, 스태미나 12 소모, 착지 소리가 괴물에게 들림) |
| E | 상호작용 (줍기, 숨기/나오기, 문 열기) |
| F | 손전등 켜기/끄기 |
| R | 건전지 교체 |
| 1~6 / 휠 | 인벤토리 슬롯 선택 |
| Q | 선택한 소모품 사용 (박카스 = 스태미나 회복) |

키는 `PlayerInputReader` 인스펙터에서 바꿀 수 있습니다.

## 3. 플레이어 프리팹 만들기

1. 빈 오브젝트 `Player` 생성 (위치 = 발바닥). 아래 컴포넌트 추가:
   `CharacterController`, `PlayerInputReader`, `PlayerController`, `PlayerStamina`, `PlayerDeath`,
   `PlayerHiding`, `PlayerInventory`, `ItemUser`, `Radio`, `DebugHUD`(QA용)
2. 자식 `CameraPivot` 생성 (localPosition y = 1.6) → `Camera`(Tag: MainCamera), `AudioListener`, `PlayerInteractor` 추가.
3. `CameraPivot` 자식으로 `Spot Light` 생성 → `Flashlight` 추가.
4. `PlayerController.cameraPivot` 에 `CameraPivot` 연결.
5. 발소리용 `AudioSource` 를 Player 에 추가하고 `PlayerController.footstepSource` 에 연결 (선택).
6. Player 의 Layer 를 `Player` 로 지정하고, `PlayerInteractor.interactMask` 에서 Player 레이어는 빼 주세요 (자기 콜라이더에 레이가 막힘 방지).

## 4. 아이템 에셋 만들기

Project 창 우클릭 → **Create > OutOfService > Item / Consumable**

| 아이템 | 에셋 종류 | id 예시 | 설정 |
|---|---|---|---|
| 박카스 | Consumable | `drink_bacchus` | stamina 100, useTime 0.8, maxStack 2 |
| 건전지 | Item (Battery) | `battery_aa` | maxStack 5 → `Flashlight.batteryItem` 에 연결 |
| 손전등 | Item (Tool) | `tool_flashlight` | `Flashlight.flashlightItem` 에 연결 (비우면 처음부터 소지) |
| 무전기 | Item (Tool) | `tool_radio` | `Radio.radioItem` 에 연결. 갖고 있으면 괴물이 가까울 때 지지직 |
| 계산대 마감키 | Item (Key) | `key_emart_register` | maxStack 3 |
| 셔터 퓨즈 | Item (Key) | `key_homeplus_fuse` | |

수치는 4주차 플레이테스트 결과에 따라 조정합니다.

## 5. 팀원 연동 가이드

### 괴물 AI / 소음 (배우준)
```csharp
// 소음 듣기 — 달리기 발소리(12m), 걷기(4m), 착지 등에서 발생
void OnEnable()  { NoiseEvents.OnNoise += OnHeardNoise; }
void OnDisable() { NoiseEvents.OnNoise -= OnHeardNoise; }
void OnHeardNoise(Vector3 pos, float radius, GameObject src) {
    if (Vector3.Distance(transform.position, pos) <= radius) { /* 조사 상태로 */ }
}

// 카트 충돌·물건 낙하 소음도 같은 버스로 내보내면 됨
NoiseEvents.Emit(transform.position, 8f, gameObject);

// 공격
player.GetComponent<IDamageable>().TakeDamage(25f, gameObject);  // 0.8초 무적 내장

// 숨기 판정 (시야 감지·출석 교수 등)
bool hidden = player.GetComponent<PlayerHiding>().IsHidden;
```
- `Radio` 는 `monsterMask` 레이어에 있는 콜라이더 거리로 노이즈를 냅니다 → 괴물 오브젝트를 `Monster` 레이어로 맞춰 주세요.
- 진열대 직원(볼 때 멈춤) 구현 시 플레이어 카메라는 `Camera.main` 입니다.

### UI / HUD / 연출 (이재문, 이성민)
| 표시할 것 | 읽을 곳 |
|---|---|
| 스태미나 바 | `PlayerStamina.onStaminaChanged`, 탈진은 `onExhaustedChanged` |
| 게임오버 | `PlayerDeath.onDied` / 누가 죽였는지 `onKilledBy(괴물)`·`Killer` / 다시 시작 `Respawn()` |
| 인벤토리 | `PlayerInventory.onChanged`, `Model.GetSlot(i)`, `SelectedIndex` |
| 획득 알림 | `PlayerInventory.onItemAdded(item, count)` |
| 섭취 진행바 | `ItemUser.IsUsing`, `Progress` (0~1) |
| 손전등 배터리 | `Flashlight.onChargeChanged(0~1)` |
| 상호작용 문구 | `PlayerInteractor.CurrentPrompt` (null 이면 숨김) |
| 안내 메시지 | `HudMessage.OnMessage += ...` |
| 메뉴/컷신 중 입력 막기 | `PlayerInputReader.InputEnabled = false` |

### 맵 (이재문, 이성민)
- 아이템 배치: 오브젝트에 콜라이더 + `ItemPickup` → `item` 연결 후 프리팹으로.
- 숨는 곳: 콜라이더 + `HideSpot`, 자식 빈 오브젝트 `HidePoint`(숨었을 때 발 위치·방향), `ExitPoint` 연결.
- 출구: `KeyLock` (requiredKey, requiredCount) → `onUnlocked` 에 문 애니메이션/다음 씬 로드 연결.
- 옷 갈아입는 곳: 콜라이더 + `OutfitLocker` → `outfit` 에 OutfitData 연결. `displayObject` 에 사물함 안에 걸린 옷 모델을 넣으면 옷이 있을 때만 보임.

### 복장(외형) 시스템
- 시작 복장: `PlayerOutfit.startingOutfit` (캐주얼). 특정 장소의 `OutfitLocker` 에서 E → 2초간 갈아입기(이동 불가, 죽으면 취소) → 외형 교체.
- 옷 만들기: Create > OutOfService > Outfit → `armsPrefab`(1인칭 팔·손, 화면에 보이는 부분), `bodyPrefab`(전신, 그림자 전용) 연결.
  실제 모델이 생기면 테스트 씬의 임시 프리팹(`Assets/QA_TestScene/Outfits`) 대신 연결만 바꾸면 됨.
- 맵이 지날수록 낡아지는 연출: 근무복 OutfitData 를 깨끗함/더러움/찢어짐으로 여러 개 만들고, 맵 시작 시 `PlayerOutfit.Equip(...)` 호출.
- 다른 시스템 연동: `PlayerOutfit.Current`, `onOutfitChanged` (예: 근무복이면 셀프계산대 괴물이 덜 반응).

### 무전기 (괴물 탐지)
- 인벤토리에 무전기가 있으면 자동 동작 (손에 들 필요 없음, 키 없음 — 힌트 기능은 삭제).
- 괴물이 20m(`detectRadius`) 안이면 지지직 잡음 시작 → 가까울수록 커지고 빨리 일렁이며 살짝 높아짐 → 4m(`maxNoiseDistance`) 안이면 최대. 감지 범위 끝에서도 들리게 최소 볼륨 0.08.
- 거리 = 괴물 콜라이더 표면까지. **괴물은 `Monster` 레이어(`monsterMask`)에 콜라이더가 있어야 함** (배우준).
- 소리: `staticSource` 의 clip 이 비어 있으면 코드로 만든 무전기 잡음(3초 반복, 대역 좁힌 잡음 + 탁탁 튀는 소리 + 웅웅거림)을 씀. 들어 보기: `Logs/Radio_Static.wav` (Play 모드 테스트가 저장). **사운드 담당이 진짜 음원을 clip 에 넣으면 그걸 사용.**
- HUD 연동: `NoiseLevel`(0~1) — 무전기 아이콘 흔들기 등, `NearestMonsterDistance`.

### 생사 (체력 없음 — 한 방에 사망)
- **체력·상태이상(식중독)·회복 아이템·소화제는 삭제됨.** 괴물에게 한 번이라도 맞으면 즉사.
- `PlayerDeath` (Player, `IDamageable`): 괴물 AI(배우준)는 **지금처럼 `TakeDamage(데미지, gameObject)` 만 호출**하면 됨 (데미지 값은 무시). 함정·추락 등은 `Kill(원인)`.
- `onDied` → 게임오버 화면(UI 담당), `onKilledBy(괴물)` / `Killer` → 괴물별 사망 연출. 다시 시작은 `Respawn()` (+ `PlayerController.Teleport`).
- `invulnerable` 켜면 맞아도 안 죽음 (QA·컷신). 죽으면 이동·섭취·옷 갈아입기 취소, 손이 펴지고 몸은 쓰러지는 동작.
- 삭제 전 상태 백업: 바탕 화면 `OutOfService_백업_20261120_체력삭제전.zip`

### 임시 모델 (절차적 로우폴리)
- `Assets/Editor/ProceduralKit.cs` (메시·텍스처 생성 도구) + `ProceduralModels.cs` (모델 정의). **QA 테스트 씬 만들기** 를 누르면 `Assets/QA_TestScene/Models` 에 자동 생성.
- 아이템 모델 (손전등, 박카스, 건전지, 무전기, 열쇠 — 바나나우유·삼각김밥·컵라면·소화제 모델도 생성기엔 남아 있지만 아이템은 삭제): 실제 크기, 라벨 텍스처, 원점 = 쥐는 위치.
- 1인칭 팔 2벌: 캐주얼(청재킷 소매 + 맨손), 근무복(남색 플리스 + 반코팅 목장갑 + 23:00 에 멈춘 손목시계). 손가락 관절 형태, 손 소켓 포함.
- 전신 2벌 (그림자·유리 반사용): 캐주얼(청재킷·청바지), 근무복(후드 + 남색 조끼 + 이름표).
- 바닥/진열대에 놓인 아이템도 같은 모델 + 작은 불빛으로 표시.
- **실사 텍스처 (Poly Haven, CC0)**: `Assets/QA_TestScene/Textures_PolyHaven` 에 8종 (바닥 타일, 벽 페인트, 천장 텍스, 셔터, 금속판, 데님, 플리스, 면 저지) 1K 색·노멀·거칠기.
  `Assets/Editor/RealisticMaterials.cs` 가 URP Lit 머티리얼로 변환 (거칠기 → 매끈함 맵, 천은 흑백으로 바꿔 원하는 색으로 물들임). 폴더가 없으면 자동으로 예전 절차적 재질 사용.
  - 옷: 청재킷 소매·청바지 = 데님, 근무복 소매·조끼 = 남색 플리스, 목장갑·후드 = 면 저지.
  - 테스트 방: 마트 바닥 타일, 페인트 벽, 사무실 천장 텍스, 금속 진열대, 셔터 출구문·사물함.
- **테스트 방 조명·연출 (QA_TestScene 전용, 프로젝트 설정은 건드리지 않음)**: 천장 형광등 9개 중 6개 켜짐·1개 깜빡임(`FlickerLight`), 비상구 표시등, 안개, 후처리 볼륨(ACES 톤매핑·블룸·비네트·필름 그레인·채도↓·색수차) — `Assets/QA_TestScene/QA_PostProcess.asset`.
  - 맵 담당이 같은 느낌을 원하면 `QA_PostProcess` 와 `FlickerLight` 를 가져다 쓰면 됨.
- **손가락 움직임**: 손가락마다 관절 3개(엄지 포함) 구조, `ProceduralHand` 가 코드로 굽힘 (애니메이션 파일 없음).
  - 자세 4종: Open(편 손) / Relaxed(빈손) / Grip(쥔 손) / Fist(주먹) + 꼼지락·떨림·쥐었다 풀기.
  - `HandPoseDriver` (Player): 아이템 들면 Grip, 빈손이면 Relaxed, 아이템 바꿀 때 폈다가 다시 쥠, 먹는 중 쥐었다 풀었다, 숨는 중 주먹, 사망 시 펴짐, 탈진하면 떨림.
  - 진짜 FPS Arms 에셋에는 `ProceduralHand` 가 없으므로 자동으로 무시됨 (그 에셋의 애니메이션 사용).
- 손 모양: 끝으로 갈수록 가늘어지는 손가락 마디, 손가락별 길이·굵기 차이, 손톱, 너클, 엄지 두덩, 부드러운 피부 얼룩 텍스처.
- **팔 움직임** `ArmMotion` (Player): 서 있기·걷기·앉기 = 손전등 든 왼손은 항상, 오른손은 고른 슬롯에 아이템이 있을 때만, 달리기 = 양팔이 번갈아 앞(위)·뒤(아래)로 펌핑 (좌우 흔들림 없음), 숨기 = 양손, 먹는 중 = 먹는 손 유지. 팔 모델에 `RightArm`/`LeftArm` 이 없으면 무시.
- 왼손 손전등 그립: 손목을 50° 꺾고 손전등을 주먹 속에 비스듬히(45°) 쥠, 손가락은 가는 손잡이용 `TightGrip` 자세.
- 바닥·진열대 아이템은 실제의 2배 크기로 표시 (위의 작은 불빛은 은은하게: 밝기 0.12, 범위 0.45m) (`QATestSceneBuilder.PickupModelScale`). 손에 든 모델은 실제 크기.
- **진짜 에셋으로 교체해도 안전**: 다시 생성할 때 `QA_TestScene` 폴더 밖의 모델이 연결돼 있으면 덮어쓰지 않음.
- 모양 확인: 메뉴 **OutOfService > 모델 미리보기 이미지 저장** → 프로젝트의 `Logs/Preview_*.png`.

### 1인칭 팔 · 손에 든 아이템 (뷰모델)
- `FirstPersonView` (CameraPivot): 팔·손 아이템을 **FirstPerson 레이어 + 전용 카메라**로 그려 벽에 붙어도 파묻히지 않음. URP 는 카메라 스택(Overlay), Built-in 은 깊이만 지우는 2번째 카메라를 자동 생성. 걷기 흔들림·마우스 흔들림 포함.
  - 프로젝트에 `FirstPerson` 레이어가 필요 (QA 테스트 씬 메뉴가 자동 추가).
- `HeldItemView` (Player): 왼손 = 손전등, 오른손 = 인벤토리에서 고른 아이템의 `ItemData.heldPrefab`. 소모품을 먹고 마시는 동안 입 쪽으로 올라감.
- **진짜 팔 모델로 바꾸기 (Asset Store 무료 "FPS Arms" 등)**
  1. 팔 모델을 프리팹으로 만들고 콜라이더는 빼기 (남아 있어도 자동으로 꺼짐).
  2. 손 뼈(hand bone) 아래에 빈 오브젝트 `RightHandSocket`, `LeftHandSocket` 을 만들면 들고 있는 아이템이 손을 따라다님.
  3. 소매 텍스처를 캐주얼/근무복 버전으로 만들어 각 Outfit 의 `armsPrefab` 에 연결.
  4. 손에 드는 아이템 모델은 프리팹 루트를 손 위치 기준(0,0,0)으로 맞추고 `ItemData.heldPrefab` 에 연결.

### 전신 모델 — Mixamo 진짜 몸 (1인칭 전신)
- `Assets/Characters/Player/` 에 Mixamo 캐릭터(`Ch01_nonPBR.fbx`)와 애니메이션 32개(`Animations/`)가 있으면, **QA 테스트 씬 만들기** 가 자동으로 연결함. 따로 하려면 메뉴 **OutOfService > 플레이어 캐릭터 설정 (Mixamo)**.
  - 캐릭터 → Humanoid 리그, 애니메이션 → 캐릭터 아바타 복사, 제자리(루트 이동 버림), 반복 클립 Loop.
  - `Generated/Player_Body.controller` 자동 생성 (매번 새로 만들어짐 — 고치려면 복사본을 만들어 쓰기).
  - `Generated/Body_Player_Casual` (흰 폴로 + 청바지), `Body_Player_MartUniform` (셔츠만 남색으로 바꾼 텍스처).
- **1인칭에서 보이는 방식** (`FirstPersonBody`, 몸 프리팹에 붙어 있음)
  - 화면용 몸: 머리·팔을 접어 숨김 → 고개를 숙이면 내 가슴·다리·운동화가 보임. 팔·손은 기존 1인칭 팔 모델(손가락 관절·아이템 소켓)이 담당.
  - 그림자용 몸: 같은 몸을 하나 더 만들어 그림자만 드리움 (머리·팔까지 있는 그림자). 유리 반사(`HideReflection`)도 이 몸을 씀.
  - 매 프레임 몸을 카메라 바로 뒤(`backOffset` 0.14m)·아래에 맞춤 → 달리며 몸이 기울거나 앉아도 카메라가 몸 속에 들어가지 않음.
- **애니메이션** (`PlayerBodyAnimator` 가 자동으로 값 전달, 화면용·그림자용 몸 동기화)

  | 상태 | 애니메이션 | 조건 |
  |---|---|---|
  | 서기·걷기·달리기 (8방향) | Breathing_Idle, Walking(앞·뒤·좌·우), Running(앞·뒤·좌·우) | `MoveX`/`MoveY` (몸 기준 속도) |
  | 앉기 (8방향) | Crouch_Idle, Crouched_Walking(앞·뒤), Crouch_Walk_Left/Right | `Crouch` |
  | 숨기 | Terrified (웅크려 떨기) | `Hidden` |
  | 점프 | Jump | Space (`Jump` 트리거) |
  | 떨어지기 | Falling_Idle | 공중 0.6초 이상 (`AirTime`) |
  | 죽음 | Dying | 맞아서 사망 |
  | 먹기·마시기 / 줍기 / 옷 갈아입기 | Drinking / Picking_Up / Opening_Door | 아이템 사용 / 인벤토리에 추가 / 사물함 |

  - 다른 팀원 스크립트에서 동작 넣기: `player.GetComponent<PlayerBodyAnimator>().PlayAction("Interact")` (문 열기 등).
  - 받았지만 아직 안 쓰는 클립: Sneak_Walk, Stand_To_Crouch, Crouch_To_Stand, Left/Right_Turn, Looking_Around, Kneeling_Idle, Button_Pushing, Falling_To_Landing(발이 바닥 아래로 꺼져서 제외).
- **점프** (`PlayerController` 의 점프 항목): 높이 `jumpHeight` 0.9m, 스태미나 `jumpStaminaCost` 12 (모자라거나 탈진이면 "숨이 차서 뛸 수 없다..."), 앉아 있거나 이동이 잠겨 있으면 불가.
  - 발판 끝에서 0.12초 늦게 눌러도, 착지 0.15초 전에 미리 눌러도 점프됨. 공중에선 방향 전환이 둔함 (`airControl` 0.3). 천장에 머리를 박으면 바로 떨어짐.
  - **착지 소음**: `NoiseEvents` 반경 7m (높이 떨어질수록 최대 2배, Ctrl 누르고 착지하면 40%). 소리는 `landClip` (없으면 발소리).
  - 연출: 착지할 때 카메라가 살짝 내려갔다 올라오고 1인칭 팔이 출렁임.
  - 이벤트 `Jumped`, `Landed(낙하속도)` / 값 `IsJumping`, `AirTime`, `VerticalVelocity` — 사운드·괴물 담당이 쓰면 됨.
  - 몸 애니메이션: Mixamo 제자리 점프(`Animations/Jump.fbx`). 준비 동작(앉았다 밀기)은 건너뛰고 공중·착지 부분만 게임 체공 시간에 맞춰 재생, 클립의 위아래 움직임은 버림(높이는 CharacterController). 1초 넘게 떨어지면 낙하 자세로 바뀜.
- 앉은 자세 눈높이에 맞춰 `PlayerController.crouchCameraY` 를 0.85 → **0.95** 로 올림 (앉기 높이 1.0m 는 그대로).
- **1인칭 진짜 팔** (`FirstPersonArmsRig`, `Generated/Arms_Player_*.prefab`): Mixamo 캐릭터의 팔·손 메시(위팔 아래만 잘라 냄)를 1인칭 팔로 사용.
  - 손 소켓(아이템 위치)을 목표로 어깨-팔꿈치-손목을 IK 로 계산 → ArmMotion(걷기 한 손·달리기 앞뒤 흔들기·숨기)과 HeldItemView 그대로 동작.
  - 손가락은 진짜 손가락 뼈를 `ProceduralHand` 가 굽힘 (쥐기·꽉 쥐기·먹을 때 쥐었다 펴기·떨림·꼼지락 그대로).
  - 근무복: 남색 반팔 + **흰 면장갑**(텍스처) + 왼손목 시계(23:00). 캐주얼: 흰 폴로 반팔 + 맨손.
  - 손전등 쥔 왼손목 꺾임은 20° (`LeftWristEuler`). 캐릭터가 없으면 예전 절차적 팔로 자동 대체.
- **자연스러움 보정**
  - **걷기 속도 3 → 2.2 m/s** (`PlayerController.walkSpeed`): 걷기 애니메이션 보폭에 맞춤 (발 미끄러짐 약 33% → 10%). 달리기 5.5, 앉아 걷기 1.5 는 그대로. ⚠️ 괴물 추격 밸런스 확인 필요 (배우준).
  - 이동 클립마다 원래 보폭 속도를 재서 재생 속도를 자동으로 맞춤 (최대 1.5배, 로그에 "재생 속도 자동 맞춤" 출력).
  - 발소리·소음·화면 흔들림이 몸 애니메이션의 **발이 땅에 닿는 순간**에 맞춰 남 (`PlayerController.NotifyFootContact`). 몸 모델이 없으면 예전 타이머 방식.
  - 오래(12~20초) 가만히 서 있으면 가끔 두리번거림 (`Fidget`).
- ⚠️ **라이선스**: Mixamo 원본 파일(`Characters/Player` 폴더 전체, 추출 텍스처 포함)은 게임에 넣어 출시하는 건 되지만 **공개 저장소에 올리면 안 됨**. GitHub 은 비공개 저장소로 쓰거나 이 폴더를 `.gitignore` 에 넣고 팀원끼리 따로 공유.
- **전신거울** `Mirror` (+ 셰이더 `OutOfService/Mirror`, `Assets/Shaders`): 진짜 평면 반사. 거울 면 오브젝트에 붙이고 `transform.forward` 를 방 쪽으로.
  - 반사 카메라가 그리는 동안만 머리·팔 있는 몸을 보여 줌 (`PlayerOutfit.SetMirrorView`).
  - 거울이 반사를 그리는 동안(`Mirror.AnyActive`) 거울 속 팔은 1인칭 팔 자세를 따라 하고 (고개 숙임은 35%만 — `FirstPersonBody.armPitchFollow`),
    **손에 든 아이템(손전등·음식 등)도 복제해서 같은 위치·방향으로 쥠** (먹는 동작도 따라감). 복제본은 거울에만 보이고 평소 화면·그림자엔 안 나옴.
  - **서 있는 자세**: 물건을 든 손만 1인칭 자세를 따라 하고 어깨 기준 28° 내려서 허리 높이에 편하게 듦 (`mirrorArmDrop`, 달릴 땐 덜 내림). 빈손은 원래 애니메이션처럼 옆으로 내린 팔.
  - 거울을 안 볼 때 그림자는 원래 걷기 애니메이션 팔 (들어 올린 팔·손전등 복제본이 손전등 빛을 가리지 않게).
  - 14m 안에서 거울 쪽을 볼 때만 그림 (`maxDistance`). 해상도 `resolutionScale` 0.6.
  - 맵 담당: 탈의실·화장실 거울에 그대로 쓰면 됨. 여러 개를 동시에 보면 그만큼 무거워지니 한 화면에 1~2개 권장.
- **1인칭 숨쉬기** (`FirstPersonView` 숨쉬기 항목): 가만히 서 있으면 팔이 4초에 한 번 숨 쉬듯 오르내리고(들숨 짧게·날숨 길게), 손이 아주 천천히 떠돎. 스태미나가 60% 아래로 내려가거나 탈진하면 숨이 크고 빨라졌다가 회복하며 차분해짐. 걸을 땐 작게.
- **달리기 팔**: 양팔을 몸 옆으로 7.5cm씩 벌리고 팔꿈치를 10° 바깥으로, 앞으로 올 때 손이 가슴 쪽으로 살짝 들어오는 대각선 스윙 (`ArmMotion.runSpread / runSpreadYaw / swingInward`).
- **숨기 중 유리 반사** `HideReflection` (HideSpot 에 추가): 유리 표면 빈 오브젝트를 `glass` 에 연결하면, 숨어 있는 동안 유리에 자기 모습이 희미하게 비침. 반사 카메라가 그릴 때만 전신 모델이 보이게 처리됨.

## 6. 테스트 실행

- **QA 테스트 씬 자동 생성**: 상단 메뉴 **OutOfService > QA 테스트 씬 만들기** →
  `Assets/QA_TestScene` 에 아이템 에셋, 플레이어, 테스트 방(①아이템 ②앉기 터널 ③계단 ④숨기 ⑤더미 괴물 ⑥마감키 3개 출구 ⑦직원 사물함 옷 갈아입기 ⑨전신거울)이 만들어짐.
  입력 설정이 새 Input System 전용이면 Both 로 바꾸고 재시작할지 먼저 물어봄.
- 같은 메뉴의 **Test Framework 패키지 설치** 로 자동 테스트용 패키지를 설치할 수 있음.

- **자동 테스트**: Window > General > Test Runner > EditMode > Run All (Test Framework 패키지 필요, 기본 포함).
- **디버그 HUD 치트** (에디터 / Development Build 전용):
  F1 즉사 · F2 부활(+스태미나) · F3 테스트 아이템 지급 · F4 무적 · F5 배터리 5% · F12 HUD 토글
- 수동 체크리스트는 `Docs/QA_테스트계획.md` 참고.


### Play 모드 자동 테스트 (실제 실행 화면 확인)
- `Assets/Tests/PlayMode/MirrorPlayTests.cs`: QA 테스트 씬을 실제로 실행 → 아이템 지급·손전등 켜기 → 거울 앞에 서서 화면 저장.
  - 확인: 거울이 반사를 그림, 양손에 아이템이 보임, 거울 속 손에 복제 아이템 2개.
  - 화면: `Logs/Play_Mirror.png`, `Play_Mirror_Close.png`, `Play_LookDown.png`
- Test Runner 창의 PlayMode 탭에서 실행, 또는 배치: `Unity.exe -batchmode -projectPath ... -runTests -testPlatform PlayMode`