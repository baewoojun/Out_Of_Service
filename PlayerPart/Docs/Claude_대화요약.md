# 서비스종료 (OUT OF SERVICE) — 플레이어 파트 작업 요약 (Claude 대화 정리)

> Claude 프로젝트 "out of service" 지식(Knowledge)에 올리는 용도. 자세한 사용법은 `README.md`, 테스트 항목은 `Docs/QA_테스트계획.md`.
> 마지막 정리: 2026-11-30

## 프로젝트 기본
- Unity 6 (6000.6.9f1), URP, 한국형 공포 탈출 게임 "서비스종료". 프로젝트 폴더: 바탕 화면 `OutOfService`
- 팀: 김승현(플레이어 컨트롤러·아이템·인벤토리·생사 처리·QA), 배우준(팀장, 괴물 AI·소음), 이재문·이성민(맵·UI·사운드·조명)
- 테스트 씬: 메뉴 **OutOfService > QA 테스트 씬 만들기** → `Assets/QA_TestScene/QA_TestScene.unity`
  (①아이템 ②앉기 터널 ③계단 ④숨기 ⑤더미 괴물 ⑥마감키 3개 출구 ⑦직원 사물함 ⑨전신거울)
- 코드 구조: 순수 C# 모델(`Scripts/Core`) + MonoBehaviour. 테스트: EditMode 27개, PlayMode 3개(실제 실행 후 화면 저장 `Logs/Play_*.png`) — 모두 통과

## 조작
WASD 이동 · Shift 달리기(앞으로만) · Ctrl 앉기 · Space 점프 · E 상호작용 · F 손전등 · R 건전지 · 1~6/휠 슬롯 · Q 소모품 사용
디버그(에디터): F1 즉사 · F2 부활 · F3 아이템 지급 · F4 무적 · F5 배터리 5% · F12 HUD

## 지금 시스템 상태 (최종 결정 사항)
- **체력·상태이상 없음 → 괴물에게 한 번 맞으면 즉사** (`PlayerDeath`). 괴물 AI 는 그대로 `IDamageable.TakeDamage(값, gameObject)` 호출. `onDied`, `onKilledBy(괴물)`, `Killer`, `Respawn()`, `invulnerable`
  - 삭제됨: PlayerHealth, 식중독/상태이상, 바나나우유·삼각김밥·컵라면·소화제, 독 괴물(⑧). 삭제 전 백업: 바탕 화면 `OutOfService_백업_20261120_체력삭제전.zip`
- 이동: 걷기 **2.2 m/s**(애니메이션 보폭에 맞춰 3→2.2), 달리기 5.5, 앉기 1.5, 점프 0.9m(스태미나 12, 착지 소음). 앉은 카메라 0.95m
- 스태미나: 달리기·점프 소모, 탈진 시 손 떨림·숨 헐떡임. 박카스 = 스태미나 100 회복
- 손전등(왼손, 배터리), 인벤토리, 숨기(쇼케이스·유리 반사), 열쇠 잠금, 옷 갈아입기(캐주얼 → 마트 근무복, 사물함 2초)
- **무전기 = 괴물 탐지기만** (힌트·V 키 삭제): 갖고 있으면 괴물 20m 안에서 지지직, 4m 안 최대. 잡음 소리는 코드로 생성(`Logs/Radio_Static.wav`), 사운드 담당이 음원 넣으면 교체
- 발소리·소음·화면 흔들림은 몸 애니메이션의 발 디딤에 맞춰 남

## 캐릭터·그래픽
- Mixamo 캐릭터 `Ch01_nonPBR` + 애니메이션 33개(`Assets/Characters/Player`, Jump 포함). Humanoid 자동 설정: 메뉴 **OutOfService > 플레이어 캐릭터 설정**
  - ⚠️ Mixamo 원본·추출 텍스처는 **공개 저장소 금지** (게임 출시에 포함은 가능)
- 1인칭 전신: 내려다보면 몸·다리·운동화 보임(머리·팔 숨김), 그림자용 몸 따로
- 1인칭 팔 = Mixamo 진짜 팔·손 + IK (`FirstPersonArmsRig`), 손가락은 `ProceduralHand` 가 굽힘. 걷기 = 손전등 든 왼손, 아이템 있으면 오른손도. 달리기 = 양팔 벌려 앞뒤 흔들기. 가만히 있으면 숨쉬기
- 근무복: 셔츠 남색 + 흰 면장갑 + 왼손목 시계(23:00)
- 전신거울(`Mirror` + 셰이더 `OutOfService/Mirror`): 진짜 평면 반사. 거울 속 몸이 손에 든 아이템까지 같은 자세로 듦, 든 손은 허리 높이·빈손은 내림
- 실사 CC0 텍스처(Poly Haven) — 내 파트 + 테스트 씬

## 팀원 연동 요점
- 배우준: 괴물은 `Monster` 레이어 + 콜라이더(무전기 탐지), `TakeDamage` 호출 = 즉사, `NoiseEvents.OnNoise` 구독(발소리·착지·컵라면 없음). 걷기 속도 2.2 로 바뀜 → 추격 밸런스 확인
- UI: 게임오버 `PlayerDeath.onDied`, 무전기 `Radio.NoiseLevel`, 스태미나·인벤토리·갈아입기 진행도
- 맵: 거울은 `Mirror` 컴포넌트 재사용, 숨기 장소 `HideSpot`(+`HideReflection`)
- 사운드: `PlayerController.jumpClip/landClip/footstepClips`, 무전기 `staticSource.clip`

## 남은 일 / 확인 필요
- Play 모드에서 사람이 직접: 숨 헐떡임, 거울 앞 슬롯 바꾸기·마시기, 무전기 소리 크기
- 달리기 발 미끄러짐 약 38% 남음 (Running 클립이 조깅 속도 — 더 빠른 Sprint 클립을 받으면 해결)
- 아이템 모델은 거울에 복제되지만 그림자에는 안 나옴 (손전등 빛을 가리지 않게 의도)
- 프로젝트가 git 저장소가 아님 → GitHub **비공개** 저장소로 올리는 것 추천 (`Characters/Player` 주의)
