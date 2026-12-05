# 시식 코너 아줌마 (실사 버전)

시식을 권하다가, 거절당하면 눈앞에서 변신해서 쫓아오는 괴물이에요. 모델은 하나이고, 사람 모습과 괴물 모습이 같은 뼈대를 써요.

## 바로 쓰기
1. 프로젝트를 열면 `Ajumma.prefab` 과 `AjummaSamplingBooth.prefab` 이 자동으로 만들어져요 (프리팹이 없을 때 한 번만). 다시 만들려면 메뉴 **Out Of Service ▸ Monsters ▸ Ajumma ▸ 1. 셋업**.
2. 씬 뷰에서 놓을 자리를 바라본 다음 **Out Of Service ▸ Monsters ▸ Ajumma ▸ 2. 시식 코너를 씬에 배치**. 테이블 앞쪽이 씬 뷰 카메라를 향하게 놓여요. 프리팹을 직접 끌어다 놓아도 돼요.
3. 플레이. 따로 연결할 것은 없어요. 플레이어(`MarketPlayer.Instance`)는 알아서 찾아요.

자동으로 만들어진 `Materials/`, `Ajumma.controller`, 프리팹 두 개는 한 번 커밋해 두면 팀원 쪽에서는 다시 만들어지지 않아요.

## 게임에서의 흐름
| 단계 | 조건 | 동작 |
|---|---|---|
| 부르기 | 7m 안에 들어옴 | 손짓하며 부른다 (Beckon) |
| 권하기 | 2.6m 안 | 이쑤시개 시식을 내민다 (Offer). 말풍선 아래에 `[E] 받는다 [X] 거절한다` |
| 받기 | 아줌마를 보고 `E` | 웃고 넘어간다. 25초 뒤 다시 부른다 |
| 거절 | `X`, 또는 권하는 중에 4.2m 밖으로 걸어 나감 | 대사 3줄 뒤 변신 (4초) |
| 변신 | | 쟁반을 떨어뜨리고, 목이 늘어나고, 입이 귀까지 찢어지고(마스크가 튕겨 나감), 손톱이 자라고, 긴 팔다리로 엎드린다. 테이블이 앞으로 엎어진다 |
| 추격 | 변신 끝 | 팀의 괴물 AI(`BunnyMonster`)가 켜진다: 추격 · 놓치면 수색 · 순찰 · 관찰자 AI · 숨은 곳 학습 |
| 잡힘 | 발톱이 닿음 | `MarketGame.LoseCaught` → 잡힘 컷신에 아줌마 본인이 나온다 → 사망 화면 |

거절 키가 `Q` 가 아니라 `X` 인 이유: `Q` 는 게임에서 아이템 사용 키예요. `AjummaSampler` 의 Refuse Key 에서 바꿀 수 있어요.

## 들어 있는 파일
- `Model/ajumma.fbx` : 뼈 56개, 스킨 메시 5개, 소품 3개, 클립 10개. 삼각형 약 21만 개.
  - 메시(머티리얼 1개씩): `Ajumma_Skin`(피부), `Ajumma_Eyes`, `Ajumma_Mouth`(이·잇몸·혀·손톱), `Ajumma_Hair`(머리카락·속눈썹·눈썹), `Ajumma_Outfit`(블라우스·토시·바지·앞치마·명찰·위생모·신발)
  - 소품(뼈에 붙음): `HeldTray`, `HeldSample`, `MouthGuard`
  - 클립: `Idle` `Offer` `Beckon` `Transform`(121프레임) / `M_Idle` `M_Walk` `M_Run` `M_Attack` `M_Scream` `M_Search`
  - 블렌드셰이프: `Neck` `Mouth` `Body` `Claws`(변신), `Blink` `Smile` `Talk`(표정). 클립 안에도 값이 들어 있어요 (Transform 에서 0→1, M_ 클립은 1).
- `Model/sampling_booth.fbx` : 시식대 테이블.
- `Textures/`
  - 피부 (4096): `ajumma_skin_albedo` `_normal` `_mask`(2048), 괴물용 `ajumma_skin_m_albedo` `_m_normal` `_m_mask` (핏줄·찢어진 입가)
  - 옷 (4096 / 2048): `ajumma_outfit_albedo` `_normal` `_mask` — Blender 의 절차적 셰이더를 한 장으로 구운 것
  - 입안 (1024): `ajumma_mouth_albedo` `ajumma_mouth_m_albedo` `ajumma_mouth_mask`
  - 눈 (1024): `ajumma_eye_albedo` `ajumma_eye_m_albedo`
  - 머리카락: `ajumma_hair_albedo` (64×64 팔레트, 가닥마다 한 칸을 읽어요. 밉맵·보간 없음)
  - 마스크맵은 R 금속성 0, G 오클루전, A 매끄러움이에요.
- `Scripts/AjummaSampler.cs` : 시식 → 거절 → 변신 → 추격 연결. `ResetToNormal()` 로 사람 모습·제자리로 되돌릴 수 있어요 (체크포인트 복구용).
- `Editor/AjummaSetup.cs` : 임포트 설정 · 머티리얼 · 애니메이터 · 프리팹 생성.

## 조절할 만한 값
- `AjummaSampler` : Notice / Offer / Leave Range, 대사, Refuse Key, Flip Table.
- 잡힘 컷신 거리 : `AjummaSampler` 의 Cutscene Distance 1.55 / Cutscene Lunge Distance 1.15. 기는 자세는 머리가 몸보다 0.8m쯤 앞에 있어서 공용 컷신 기본값(1.25 / 0.8)을 쓰면 얼굴이 카메라를 지나쳐요.
- `BunnyMonster`(같은 오브젝트) : Chase Speed 4.0, Patrol Speed 0.6, Attack Range 1.7. 기는 클립의 보폭이 Walk 0.46m/s, Run 4.37m/s라서 애니메이터에서 재생 속도를 이 값에 맞춰 놨어요. 속도를 크게 바꾸면 `AjummaSetup.cs` 의 `WalkSpeed` / `RunSpeed` 도 같이 바꾸고 셋업을 다시 돌려 주세요.

## 다른 코드에서 바뀐 것
- `Cutscene/CaughtCutscene.cs` : `ICaughtCutsceneActor` 를 단 괴물이 잡으면 공용 `CaughtMonster` 프리팹 대신 그 괴물 본인이 컷신에 나와요 (아줌마가 잡았는데 토끼가 나오지 않도록).
