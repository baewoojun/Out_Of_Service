using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace OutOfService.EditorTools
{
    // 글꼴 파일이 플레이할 때마다 바뀌지 않게 한다.
    //
    // 우리 글꼴(TextMeshPro 의 Dynamic 글꼴)은 화면에 나온 글자를 그때그때 그려서 모아 둔다. 그 상태로 프로젝트를 저장하면
    // 모아 둔 그림까지 파일에 적혀 6KB 가 8MB 로 커지고, 깃에 늘 "바뀐 파일"로 잡혀 팀원끼리 부딪힌다.
    // 게임에는 필요 없는 내용이다(글자는 다시 그려지고, 빌드할 때는 유니티가 비운다).
    //   · 글자만 모였으면 그 파일은 저장하지 않는다.
    //   · 글꼴 설정이나 재질도 고쳤으면 모아 둔 글자를 비우고 저장한다.
    //     플레이 중에 비우면 화면 글자가 깨지므로, 그때는 미뤘다가 플레이를 끝낸 뒤 저장할 때 한다.
    // 'Clear Dynamic Data On Build' 를 끈 글꼴은 일부러 글자를 채워 둔 것이므로 건드리지 않는다.
    sealed class FontCacheGuard : UnityEditor.AssetModificationProcessor
    {
        static string[] OnWillSaveAssets(string[] paths)
        {
            var save = new List<string>(paths);
            foreach (var path in paths)
            {
                if (!path.EndsWith(".asset", StringComparison.OrdinalIgnoreCase)) continue;
                if (AssetDatabase.GetMainAssetTypeAtPath(path) != typeof(TMP_FontAsset)) continue;
                var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
                if (!HasCache(font)) continue;
                if (!EditorApplication.isPlaying && SettingsEdited(path)) font.ClearFontAssetData(true);
                else save.Remove(path);
            }
            return save.Count == paths.Length ? paths : save.ToArray();
        }

        // 글자를 모아 둔 Dynamic 글꼴인지
        static bool HasCache(TMP_FontAsset font)
        {
            if (!font || (font.atlasPopulationMode != AtlasPopulationMode.Dynamic && font.atlasPopulationMode != AtlasPopulationMode.DynamicOS)) return false;
            var pictures = font.atlasTextures;
            if (pictures == null || pictures.Length == 0 || !pictures[0]) return false;
            if (font.characterTable.Count == 0 && font.glyphTable.Count == 0 && pictures[0].width <= 1) return false;
            var clearable = new SerializedObject(font).FindProperty("m_ClearDynamicDataOnBuild");
            return clearable != null && clearable.boolValue;
        }

        // 모아 둔 그림 말고 다른 것(글꼴 설정, 재질)을 고쳤는지
        static bool SettingsEdited(string path)
        {
            foreach (var part in AssetDatabase.LoadAllAssetsAtPath(path))
                if (part && part is not Texture && EditorUtility.IsDirty(part)) return true;
            return false;
        }
    }
}
