using UnityEngine;

namespace OutOfService
{
    public class MarketInteractable : MonoBehaviour, IInteractable
    {
        public enum Kind { Fuse, Exit, Note, Battery, Storage, Record, Install, PuzzleNotice, PuzzleInspection }
        public Kind kind;
        public string note;

        [SerializeField] string checkpointId;
        [SerializeField] int floor, document;
        bool used;

        public string CheckpointId => checkpointId;
        public bool Collected => kind == Kind.Fuse && used;

        public void SetCheckpointId(string id) => checkpointId = id;
        public void SetPuzzleRecord(int level, int entry) { floor = level; document = entry; }

        public bool CanInteract(PlayerInteractor interactor) => !used && isActiveAndEnabled &&
            MarketGame.Instance && !MarketGame.Instance.failed && !MarketGame.Instance.finished;

        public string GetPrompt(PlayerInteractor interactor) => kind switch
        {
            Kind.Fuse => "[E] 전원 퓨즈 줍기",
            Kind.Exit => "[E] 출구 확인",
            Kind.Note => "[E] 메모 읽기",
            Kind.Battery => "[E] 건전지 줍기",
            Kind.Storage => "[E] 보관함 확인  " + note,
            Kind.Record => "[E] " + note + " 읽기",
            Kind.PuzzleNotice => MarketFusePuzzle.Instance ? MarketFusePuzzle.Instance.NoticePrompt(floor) : "",
            Kind.PuzzleInspection => "[E] " + note + " 조사",
            Kind.Install => "[E] 정문 배전반",
            _ => ""
        };

        public void Interact(PlayerInteractor interactor) => Use();

        internal void RestoreCollected()
        {
            used = true;
            gameObject.SetActive(false);
        }

        public void Use()
        {
            var game = MarketGame.Instance;
            if (!game || game.failed || game.finished || used) return;
            var puzzle = MarketFusePuzzle.Instance;
            switch (kind)
            {
                case Kind.Fuse:
                    if (!gameObject.activeInHierarchy) return;
                    RestoreCollected();
                    game.CollectFuse();
                    if (puzzle) HudMessage.Show($"전원 퓨즈 {game.fuses}/{game.fusesNeeded} 확보");
                    break;
                case Kind.Exit:
                    if (!game.HasAllFuses)
                        HudMessage.Show($"출구 전원 부족. 퓨즈가 {game.fusesNeeded - game.fuses}개 더 필요하다.");
                    else if (puzzle && !puzzle.Installed)
                        HudMessage.Show("정문 옆 배전반에 퓨즈를 장착해야 한다.");
                    else game.Finish();
                    break;
                case Kind.Battery:
                    if (!MarketPlayer.Instance) return;
                    used = true;
                    MarketPlayer.Instance.Recharge(.6f);
                    gameObject.SetActive(false);
                    break;
                case Kind.Storage:
                    if (puzzle) puzzle.OpenStorage(checkpointId, transform.position);
                    break;
                case Kind.Record:
                    if (puzzle) puzzle.Read(floor, document);
                    break;
                case Kind.PuzzleNotice:
                    if (puzzle) puzzle.InspectNotice(floor);
                    break;
                case Kind.PuzzleInspection:
                    if (puzzle) puzzle.InspectSite(checkpointId);
                    break;
                case Kind.Install:
                    if (puzzle) puzzle.Install(transform.position);
                    break;
                case Kind.Note:
                    game.Show(note, 6f);
                    HudMessage.Show(note);
                    break;
            }
        }
    }
}
