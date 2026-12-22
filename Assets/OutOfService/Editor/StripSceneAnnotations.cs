using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

// Both types live inside #if UNITY_EDITOR. Remove only their serialized stubs from
// the temporary build copy. Don't touch source scenes, prefabs or editor play mode.
internal sealed class StripSceneAnnotations : IProcessSceneWithReport
{
    public int callbackOrder => 1000;
    public void OnProcessScene(Scene scene, BuildReport report)
    {
        if(report==null || (scene.name!="Map3_LotteWorld" && scene.name!="Map3_MagicIsland"))return;
        int count=0;
        foreach(var root in scene.GetRootGameObjects()){
            foreach(var label in root.GetComponentsInChildren<BlockoutLabel>(true)){
                Object.DestroyImmediate(label);count++;
            }
            foreach(var marker in root.GetComponentsInChildren<ParadeKeepOutGizmo>(true)){
                Object.DestroyImmediate(marker);count++;
            }
        }
        Debug.Log($"HOMEWAY Excluded {count} editor gizmos in build copy of {scene.name}");
    }
}
