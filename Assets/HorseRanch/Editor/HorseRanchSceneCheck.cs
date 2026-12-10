using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HorseRanch.EditorTools
{
    /// <summary>
    /// 코드를 바꾼 뒤 컴파일이 끝나면, 열린 HorseRanch 씬이 코드보다 오래됐는지 확인해서
    /// "전체 자동 생성"을 할지 물어본다. (씬을 안 다시 만들면 새 창 · 테이블이 연결되지 않음)
    /// </summary>
    [InitializeOnLoad]
    public static class HorseRanchSceneCheck
    {
        private const string SkipKey = "HorseRanch.SkipSceneCheckVersion";

        static HorseRanchSceneCheck()
        {
            EditorApplication.delayCall += Check;
        }

        private static void Check()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            if (System.IO.File.Exists(HorseRanchBuild.RequestPath)) return;   // 빌드 요청이 있으면 빌드 스크립트가 알아서 생성
            var ui = Object.FindFirstObjectByType<GameUI>();
            if (ui == null || ui.SceneVersion >= GameUI.RequiredSceneVersion) return;
            if (EditorPrefs.GetInt(SkipKey, 0) == GameUI.RequiredSceneVersion) return;   // 이 버전은 "나중에"를 고름
            int pick = EditorUtility.DisplayDialogComplex("질주마 목장 - 씬 업데이트 필요",
                "코드가 새 버전(" + GameUI.RequiredSceneVersion + ")으로 바뀌었는데 씬은 예전 버전(" + ui.SceneVersion + ")입니다.\n" +
                "지금 '전체 자동 생성'을 실행해야 새 기능(도박 테이블 창, 새 건물 등)이 연결됩니다.\n\n지금 실행할까요?",
                "지금 실행", "나중에", "이 버전은 묻지 않기");
            if (pick == 0)
            {
                EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
                HorseRanchMenu.BuildAll();
            }
            else if (pick == 2) EditorPrefs.SetInt(SkipKey, GameUI.RequiredSceneVersion);
        }
    }
}
