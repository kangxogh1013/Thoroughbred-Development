using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HorseRanch.EditorTools
{
    /// <summary>
    /// 상단 메뉴 Tools > HorseRanch.
    /// [전체 자동 생성] 한 번이면 데이터 에셋 → 스프라이트 → 한글 폰트 → 씬/UI 순서로 모두 만든다.
    /// </summary>
    public static class HorseRanchMenu
    {
        private const string Menu = "Tools/HorseRanch/";

        /// <summary>플레이 중에는 씬/에셋 생성 불가 (EditorSceneManager 예외 방지)</summary>
        private static bool NotPlaying()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode) return true;
            EditorUtility.DisplayDialog("질주마 목장", "플레이 중에는 생성할 수 없습니다.\n플레이 버튼을 눌러 플레이를 멈춘 뒤 다시 실행하세요.", "확인");
            return false;
        }

        [MenuItem(Menu + "전체 자동 생성 (Build All)", false, 0)]
        public static void BuildAll()
        {
            if (!NotPlaying()) return;
            UnityEngine.Object font;
            if (!BuildAllCore(out font)) return;

            EditorUtility.DisplayDialog("질주마 목장",
                "자동 생성이 끝났습니다.\n\n" +
                "· 씬: " + HorseRanchPaths.ScenePath + "\n" +
                "· 데이터: " + HorseRanchPaths.Data + "\n" +
                (font == null ? "\n주의: 한글 폰트가 없어 글자가 네모로 보일 수 있습니다.\n  Tools > HorseRanch > 3. 한글 폰트 설정 후 다시 생성하세요.\n" : "") +
                "\nPlay > 타이틀 화면에서 새 게임/이어하기. 게임 중 Esc = 메뉴(설정·타이틀로).", "확인");
        }

        /// <summary>전체 자동 생성 (완료 창 없이). 빌드 스크립트에서도 쓴다. 성공 여부</summary>
        public static bool BuildAllCore(out UnityEngine.Object font)
        {
            font = null;
            HorseRanchPaths.EnsureFolders();
            if (!HorseRanchSceneBuilder.EnsureTmpEssentials()) return false; // TMP 리소스 가져온 뒤 다시 실행
            var db = HorseRanchDataBuilder.Build(false);
            var art = HorseRanchArtBuilder.BuildSprites();
            var f = HorseRanchArtBuilder.EnsureKoreanFont(true);
            font = f;
            HorseRanchSoundBuilder.Build();   // 배경음 + 효과음 (WAV)
            HorseRanchTitleArt.Build();       // 타이틀 배경 그림
            HorseRanchSceneBuilder.Build(db, art, f);
            return true;
        }

        [MenuItem(Menu + "1. 데이터 에셋 생성 (ScriptableObject)", false, 20)]
        public static void BuildData()
        {
            if (!NotPlaying()) return;
            HorseRanchPaths.EnsureFolders();
            var db = HorseRanchDataBuilder.Build(false);
            Selection.activeObject = db;
            EditorGUIUtility.PingObject(db);
        }

        [MenuItem(Menu + "2. 스프라이트 생성", false, 21)]
        public static void BuildSprites()
        {
            if (!NotPlaying()) return;
            HorseRanchPaths.EnsureFolders();
            HorseRanchArtBuilder.BuildSprites();
        }

        [MenuItem(Menu + "2-1. 사운드 · 타이틀 그림 생성", false, 23)]
        public static void BuildSoundAndTitle()
        {
            if (!NotPlaying()) return;
            HorseRanchPaths.EnsureFolders();
            HorseRanchSoundBuilder.Build();
            var t = HorseRanchTitleArt.Build();
            if (t != null) { Selection.activeObject = t; EditorGUIUtility.PingObject(t); }
        }

        [MenuItem(Menu + "3. 한글 폰트 설정", false, 22)]
        public static void BuildFont()
        {
            if (!NotPlaying()) return;
            HorseRanchPaths.EnsureFolders();
            if (!HorseRanchSceneBuilder.EnsureTmpEssentials()) return;
            var f = HorseRanchArtBuilder.EnsureKoreanFont(true);
            if (f != null) { Selection.activeObject = f; EditorGUIUtility.PingObject(f); }
        }

        [MenuItem(Menu + "3-1. 한글 폰트 교체 (다시 만들기)", false, 24)]
        public static void RebuildFont()
        {
            if (!NotPlaying()) return;
            HorseRanchPaths.EnsureFolders();
            if (!HorseRanchSceneBuilder.EnsureTmpEssentials()) return;
            var f = HorseRanchArtBuilder.RebuildKoreanFont();
            if (f == null) return;
            int n = HorseRanchArtBuilder.ApplyFontToOpenScene(f);
            if (n > 0) EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorUtility.DisplayDialog("한글 폰트", "폰트를 새로 만들고 열린 씬의 텍스트 " + n + "개에 적용했습니다.\n씬을 저장(Ctrl+S)하세요.", "확인");
        }

        [MenuItem(Menu + "3-2. 열린 씬에 한글 폰트 적용", false, 25)]
        public static void ApplyFont()
        {
            if (!NotPlaying()) return;
            if (!HorseRanchSceneBuilder.EnsureTmpEssentials()) return;
            var f = HorseRanchArtBuilder.EnsureKoreanFont(true);
            if (f == null) return;
            int n = HorseRanchArtBuilder.ApplyFontToOpenScene(f);
            if (n > 0) EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[HorseRanch] 열린 씬의 TMP 텍스트 " + n + "개에 한글 폰트 적용");
        }

        [MenuItem(Menu + "4. 씬 다시 생성 (UI 포함)", false, 26)]
        public static void BuildScene()
        {
            if (!NotPlaying()) return;
            HorseRanchPaths.EnsureFolders();
            if (!HorseRanchSceneBuilder.EnsureTmpEssentials()) return;
            var db = HorseRanchDataBuilder.Build(false);
            var art = HorseRanchArtBuilder.BuildSprites();
            var font = HorseRanchArtBuilder.EnsureKoreanFont(false);
            HorseRanchSceneBuilder.Build(db, art, font);
        }

        [MenuItem(Menu + "씬 열고 플레이", false, 40)]
        public static void OpenAndPlay()
        {
            if (!File.Exists(HorseRanchPaths.ScenePath))
            {
                EditorUtility.DisplayDialog("질주마 목장", "씬이 없습니다. 먼저 [전체 자동 생성]을 실행하세요.", "확인");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(HorseRanchPaths.ScenePath);
            EditorApplication.isPlaying = true;
        }

        [MenuItem(Menu + "데이터 값 초기화 (기본 밸런스로 덮어쓰기)", false, 60)]
        public static void ResetData()
        {
            if (!NotPlaying()) return;
            if (!EditorUtility.DisplayDialog("데이터 초기화", "인스펙터에서 조정한 밸런스·이름·보상 값이 기본값으로 돌아갑니다.", "초기화", "취소")) return;
            HorseRanchPaths.EnsureFolders();
            Selection.activeObject = HorseRanchDataBuilder.Build(true);
        }

        [MenuItem(Menu + "세이브 데이터 삭제", false, 61)]
        public static void DeleteSave()
        {
            string path = Path.Combine(Application.persistentDataPath, "horse_ranch_save.json");
            if (File.Exists(path)) File.Delete(path);
            Debug.Log("[HorseRanch] 세이브 삭제: " + path);
        }
    }

    public static class HorseRanchPaths
    {
        public const string Root = "Assets/HorseRanch";
        public const string Data = Root + "/Data";
        public const string Art = Root + "/Art";
        public const string Fonts = Root + "/Fonts";
        public const string Scenes = Root + "/Scenes";
        public const string ScenePath = Scenes + "/HorseRanch.unity";
        public const string FontAssetPath = Fonts + "/HorseRanchKR SDF.asset";

        public static void EnsureFolders()
        {
            Ensure("Assets", "HorseRanch");
            Ensure(Root, "Data");
            Ensure(Data, "Races");
            Ensure(Data, "Items");
            Ensure(Data, "Achievements");
            Ensure(Root, "Art");
            Ensure(Root, "Fonts");
            Ensure(Root, "Scenes");
            Ensure(Root, "Audio");
        }

        private static void Ensure(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
        }
    }
}
