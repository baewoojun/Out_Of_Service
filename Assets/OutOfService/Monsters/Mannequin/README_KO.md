# 마네킹 괴물

보고 있으면 진열 마네킹처럼 굳어 있고, 시선이 떨어지면 빠르게 달려오는 괴물.
플레이어가 다시 보는 **그 프레임에** 달리던 자세 그대로 멈춘다.

## 쓰는 법

1. Unity 를 열면 `Mannequin.prefab` 이 없을 때 셋업이 한 번 자동으로 돈다
   (다시 만들 때: 메뉴 **Out Of Service ▸ Monsters ▸ Mannequin ▸ 1. 셋업**).
2. 씬 뷰에서 놓을 자리를 보고
   - **2. 마네킹 괴물을 씬에 배치 (살아 있음)** — `Mannequin.prefab`
   - **3. 진열 마네킹을 씬에 배치 (안 움직임)** — `MannequinDisplay.prefab`

   둘은 겉모습이 똑같다. 진열 마네킹을 여러 개 세우고 그중 몇 개만 살아 있게 하면
   어느 것이 움직일지 알 수 없다. (`MannequinMonster.alive` 체크로도 바꿀 수 있다.)
3. 셋업이 만든 `Materials/`, `Mannequin.controller`, `Mannequin.prefab`, `MannequinDisplay.prefab` 을 한 번 커밋한다.

씬에 따로 연결할 것은 없다. 플레이어(`MarketPlayer`)와 카메라는 자동으로 찾는다.
NavMesh 가 구워진 씬이면 그 길로 다니고, 없으면 장애물을 피해 직선으로 온다.

## 동작

| 상태 | 설명 |
|---|---|
| Dormant | 진열 자세로 서 있다. 플레이어가 `wakeRange`(10m) 안에 들어오고 사이에 벽이 없으면 깨어난다. |
| Hunting | **안 볼 때만** `chaseSpeed`(6.5m/s, 플레이어 달리기 5.5)로 달려온다. `attackRange`(1.25m) 안에서 안 보고 있으면 잡힌다 → 잡힘 컷신. |
| Searching | 플레이어가 들키지 않고 숨었거나 놓쳤을 때. 마지막으로 본 자리 근처를 (안 볼 때만) 옮겨 다니며 매번 다른 자세로 선다. `searchSeconds`(10초) 뒤 돌아간다. |
| Returning | 원래 자리 · 원래 방향 · 원래 자세로 돌아가 다시 진열 마네킹이 된다. |

- **보고 있다** = 몸의 점(얼굴 · 목 · 몸통 · 골반 · 손 · 팔꿈치 · 무릎 · 발) 중 하나라도 화면 안에 있고,
  카메라에서 그 점까지 가리는 것이 없다. 화면 가장자리 바깥 5%(`viewportMargin`)부터 본 것으로 쳐서
  화면에 들어올 때는 이미 멈춰 있다. 어두워서 안 보여도 화면 안이면 본 것이다.
- 시선이 떨어지고 `resumeDelay`(0.12초) 뒤에 다시 움직인다. 0 으로 하면 눈을 떼는 즉시 움직인다.
- 유리 너머로 보일 때도 멈추게 하려면 유리 레이어를 `sightBlockers` 에서 뺀다.
- 숨는 모습을 `catchHideDistance`(3.5m) 안에서 봤으면 숨어도 끌어낸다.
- 달릴 때 속 빈 플라스틱 발소리가 난다 (코드로 합성, 3D). 돌아보면 소리도 같이 끊긴다.
- 추격 BGM · 조우 효과음은 `Audio/Resources/MonsterBgm/` 에 `chase_mannequin`, `encounter_mannequin` 을 넣으면
  자동으로 나온다. 지금은 파일이 없어서 발소리만 난다.

## 모델 · 애니메이션

- `Model/mannequin.fbx` — 흰 광택 플라스틱 마네킹 (1.80m), 관절마다 구슬이 든 15조각. 텍스처 없음.
  - `Mannequin` 70,038 삼각형 / `Mannequin_LOD1` 13,306 삼각형 (LODGroup 으로 약 9m 밖에서 바뀐다)
  - 뼈 15개, 조각마다 뼈 하나 (가중치 1): Hips, Spine, Head, Left/Right Arm · ForeArm · Hand · UpLeg · Leg · Foot
- 클립 (30fps, 제자리)

| 클립 | 프레임 | 용도 |
|---|---|---|
| Idle / Idle2 / Idle3 / Wrong | 2 | 진열 자세 4종 (서기 · 허리 손 · 손짓 · 머리가 뒤로 돌아감). `MannequinMonster.pose` 로 고른다 |
| Run | 16 (반복) | 달리기. 멈출 때는 애니메이터 속도를 0 으로 해서 달리던 자세로 굳는다 |
| Scream | 28 | 잡힘 컷신: 머리가 옆으로 툭 꺾인다 |
| Attack | 24 | 잡힘 컷신: 팔을 벌렸다가 얼굴을 움켜쥔다 |

## 모델을 고칠 때 (Blender)

원본은 따로 전달한 `Mannequin.blend` (리그 + 클립 포함). 고친 뒤 같은 이름(`mannequin.fbx`)으로 다시 내보내면 프리팹 연결이 유지된다.
FBX 내보내기 설정: Forward `-Z`, Up `Y`, Apply Scalings `FBX All`, Add Leaf Bones 끔, Bake Animation ▸ All Actions 켬 · NLA Strips 끔.
