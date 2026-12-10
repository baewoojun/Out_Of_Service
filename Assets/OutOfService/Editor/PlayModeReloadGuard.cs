// PlayModeReloadGuard.cs — 플레이 중에 스크립트가 바뀌어도 그 자리에서 다시 컴파일하지 않고, 플레이를 끝낸 뒤에 컴파일한다.
//
// 왜: 플레이 중에 다시 컴파일되면 Awake 에서 만든 값(인벤토리 모델·배터리·MaterialPropertyBlock 등)이 전부 비어서
//     손전등·인벤토리·괴물 AI·HUD·퓨즈 발광이 매 프레임 NullReferenceException 을 낸다 (한 번에 2만 건 넘게 쌓인 적 있음).
//     Unity 설정(Preferences > General > Script Changes While Playing)은 사람마다 따로라서, 프로젝트 쪽에서 막는다.
using UnityEditor;

namespace OutOfService.EditorTools
{
    [InitializeOnLoad]
    static class PlayModeReloadGuard
    {
        static bool locked;

        static PlayModeReloadGuard()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            // 컴파일 직후 이미 플레이 중이라면(드문 경우) 바로 잠근다.
            if (EditorApplication.isPlaying) Lock();
        }

        static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode) Lock();
            else if (state == PlayModeStateChange.ExitingPlayMode || state == PlayModeStateChange.EnteredEditMode) Unlock();
        }

        static void Lock()
        {
            if (locked) return;
            EditorApplication.LockReloadAssemblies();
            locked = true;
        }

        static void Unlock()
        {
            if (!locked) return;
            locked = false;
            EditorApplication.UnlockReloadAssemblies();
            AssetDatabase.Refresh();   // 플레이 중에 바뀐 스크립트를 이제 컴파일
        }
    }
}
