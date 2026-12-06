# 괴물 BGM · 조우 효과음

`MonsterMusic.cs` 가 게임을 시작하면 자동으로 붙어서, 괴물이 플레이어를 발견한 순간과 쫓는 동안 소리를 틀어요. 씬에 따로 놓을 것은 없어요.

## 파일을 바꾸거나 더하려면
`Resources/MonsterBgm/` 에 아래 이름으로 넣고 깃에 올리면 바로 반영돼요. wav / ogg / mp3 모두 되고, 확장자는 상관없어요.

| 이름 | 언제 | 지금 들어 있는 것 |
|---|---|---|
| `chase_mascot` | 토끼·거북이가 쫓는 동안 반복 | Danger on the doorstep (6.1초로 잘라 끊김 없이 반복되게 한 것) |
| `encounter_mascot` | 토끼·거북이가 플레이어를 발견한 순간 한 번 | Aggressive monster roar |
| `chase_ajumma` | 시식 아줌마가 변신을 시작할 때부터 쫓는 동안 반복 | 마트 CM송 한 구간(8마디, 100BPM)을 한 옥타브 낮추고 역재생·판 튐·되감기·치지직을 넣은 추격 BGM (19.2초) |
| `encounter_ajumma` | 시식 아줌마가 변신을 시작하는 순간 한 번 | Horror witch laugh |

- 토끼와 거북이를 따로 주고 싶으면 `chase_bunny`, `chase_turtle`, `encounter_bunny`, `encounter_turtle` 을 넣으면 그쪽이 먼저 쓰여요.
- 찾는 순서: `chase_<괴물>` → `chase_mascot`(토끼·거북이만) → `chase`. 없으면 조용히 넘어가요.
- **반복되는 곡은 ogg 나 wav 로** 넣어 주세요. mp3 는 앞뒤에 짧은 무음이 붙어서 반복 지점이 끊겨 들려요.
- 크기는 추격 곡 -18 LUFS, 조우 효과음 -13 LUFS 쯤으로 맞춰 놨어요. 전체 크기는 `MonsterMusic` 의 Chase Volume / Encounter Volume.

## 동작
- 발견(추격 시작) 순간 조우 효과음이 한 번 나고, 추격 곡이 0.6초에 걸쳐 올라와요.
- 놓쳐도 4초는 유지하다가 3.5초에 걸쳐 사라져요. 같은 괴물이 10초 안에 다시 발견하면 조우 효과음은 다시 안 나요.
- 잡힘 컷신이 시작되거나 게임이 끝나면 0.5초 만에 꺼져요.
- 끄기: 씬이 열리기 전에 `MonsterMusic.Enabled = false`. 직접 틀기: `MonsterMusic.PlayEncounter("ajumma")`.

## 다시 만들기
- 지금 들어 있는 마트 추격 곡은 이렇게 만들었어요 (원곡 구간은 저장소에 없음):
  `python -I Tools/PrepareMonsterBgm.py cut 원곡.wav loop.wav --start 0.785 --seconds 19.2`
  `python -I Tools/MakeMartChaseBgm.py out --src loop.wav --bpm 100 --semitones -12 --thick 1 --drums 0.7 --glitch 2`
  `python -I Tools/PrepareMonsterBgm.py level out/mart_bgm_chase.wav chase_ajumma.wav --lufs -18`
- `--src` 없이 돌리면 스크립트가 직접 지은 밝은 마트 곡으로 만들어요. 그 판은 `Source/chase_ajumma_original_tune.ogg` 에 있어요 (남의 곡이 들어가지 않은 판. 공개 빌드에서 곡 권리가 문제가 되면 이걸 `Resources/MonsterBgm/chase_ajumma.ogg` 로 되돌리면 돼요).
- 옵션: `--semitones` 내릴 반음, `--thick 1` 굵은 목소리, `--drums` 추격 북 크기, `--glitch 0|1|2` 고장 효과.
- 받은 파일 다듬기: `python -I Tools/PrepareMonsterBgm.py loop|shot|level <입력.wav> <출력.wav>` (반복 자르기 / 앞 무음 자르기 / 크기 맞추기).
- `Source/` 에는 원본(받은 mp3 3개)과 직접 지은 마트 곡의 밝은 판·낮춘 판·추격 판·테이프 멈춤이 있어요. 게임에서는 쓰지 않아요.
