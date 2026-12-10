using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HorseRanch.EditorTools
{
    /// <summary>
    /// Windows 실행 파일 빌드.
    /// - 메뉴: Tools > HorseRanch > Windows 빌드 (바탕화면 Build 폴더)
    /// - 자동: Assets/HorseRanch/Editor/BUILD_REQUEST.txt 가 있으면 컴파일이 끝난 뒤 한 번 빌드하고 그 파일을 지운다
    /// 빌드 전에 씬이 코드보다 오래됐으면 '전체 자동 생성'부터 한다.
    /// 결과는 Assets/HorseRanch/BuildReport.txt 와 빌드 폴더의 build_report.txt 에 남긴다.
    /// </summary>
    [InitializeOnLoad]
    public static class HorseRanchBuild
    {
        public const string RequestPath = "Assets/HorseRanch/Editor/BUILD_REQUEST.txt";
        private const string ReportPath = "Assets/HorseRanch/BuildReport.txt";
        private const string ExeName = "HorseRanch.exe";

        /// <summary>빌드 폴더: 바탕화면\Build</summary>
        public static string OutputDir
        {
            get
            {
                // 보통 C:\Users\(이름)\Desktop\Build. 바탕화면이 OneDrive 등으로 옮겨져 있으면 실제 바탕화면 쪽
                string desk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Desktop");
                if (!Directory.Exists(desk)) desk = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                return Path.Combine(desk, "Build");
            }
        }

        static HorseRanchBuild()
        {
            EditorApplication.delayCall += CheckRequest;
        }

        private static void CheckRequest()
        {
            if (!File.Exists(RequestPath)) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += CheckRequest;   // 준비될 때까지 기다림
                return;
            }
            AssetDatabase.DeleteAsset(RequestPath);   // 한 번만
            Debug.Log("[HorseRanch] 빌드 요청 파일을 찾아 Windows 빌드를 시작합니다: " + OutputDir);
            BuildWindows(false);
        }

        [MenuItem("Tools/HorseRanch/Windows 빌드 (바탕화면 Build 폴더)", false, 80)]
        public static void BuildFromMenu() { BuildWindows(true); }

        public static void BuildWindows(bool interactive)
        {
            var log = new StringBuilder();
            log.AppendLine("질주마 목장 Windows 빌드 " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            try
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) { Finish(log, false, "플레이 중에는 빌드할 수 없습니다. 플레이를 멈추고 다시 실행하세요.", interactive); return; }
                if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
                {
                    Finish(log, false, "Windows 빌드 모듈이 설치돼 있지 않습니다.\nUnity Hub > 설치 > (이 Unity 버전) 톱니바퀴 > 모듈 추가 > 'Windows Build Support (Mono 또는 IL2CPP)'를 설치하세요.", interactive);
                    return;
                }

                // 1. 씬 준비: 없거나 코드보다 오래됐으면 전체 자동 생성
                EditorSceneManager.SaveOpenScenes();
                if (!File.Exists(HorseRanchPaths.ScenePath) || SceneIsStale())
                {
                    log.AppendLine("- 씬이 오래되어 전체 자동 생성부터 실행");
                    UnityEngine.Object font;
                    if (!HorseRanchMenu.BuildAllCore(out font)) { Finish(log, false, "전체 자동 생성에 실패했습니다 (TMP 리소스를 가져온 뒤 다시 빌드하세요).", interactive); return; }
                    if (font == null) log.AppendLine("  주의: 한글 폰트가 없어 글자가 네모로 보일 수 있음");
                }
                EditorSceneManager.SaveOpenScenes();
                log.AppendLine("- 씬: " + HorseRanchPaths.ScenePath + " (버전 " + GameUI.RequiredSceneVersion + ")");

                // 2. 빌드
                Directory.CreateDirectory(OutputDir);
                var options = new BuildPlayerOptions
                {
                    scenes = new[] { HorseRanchPaths.ScenePath },
                    locationPathName = Path.Combine(OutputDir, ExeName),
                    target = BuildTarget.StandaloneWindows64,
                    targetGroup = BuildTargetGroup.Standalone,
                    options = BuildOptions.None,
                };
                log.AppendLine("- 출력: " + options.locationPathName);
                var report = BuildPipeline.BuildPlayer(options);
                var sum = report.summary;
                log.AppendLine("- 결과: " + sum.result + ", 크기 " + (sum.totalSize / (1024f * 1024f)).ToString("0.0") + "MB, 시간 " + sum.totalTime.TotalSeconds.ToString("0") + "초, 오류 " + sum.totalErrors + ", 경고 " + sum.totalWarnings);
                foreach (var step in report.steps)
                    foreach (var m in step.messages)
                        if (m.type == LogType.Error || m.type == LogType.Exception) log.AppendLine("  [오류] " + m.content);

                bool ok = sum.result == BuildResult.Succeeded;
                Finish(log, ok, ok ? "빌드 완료!\n" + options.locationPathName + "\n\n폴더 전체를 압축해서 나눠 주면 됩니다 (exe만 따로 옮기면 실행 안 됨)." : "빌드에 실패했습니다. 콘솔 창의 빨간 오류를 확인하세요.", interactive);
                if (ok) EditorUtility.RevealInFinder(options.locationPathName);
            }
            catch (Exception e)
            {
                log.AppendLine("[예외] " + e);
                Finish(log, false, "빌드 중 오류: " + e.Message, interactive);
            }
        }

        private static bool SceneIsStale()
        {
            var active = EditorSceneManager.GetActiveScene();
            if (active.path != HorseRanchPaths.ScenePath) EditorSceneManager.OpenScene(HorseRanchPaths.ScenePath);
            var ui = UnityEngine.Object.FindFirstObjectByType<GameUI>();
            return ui == null || ui.SceneVersion < GameUI.RequiredSceneVersion;
        }

        private static void Finish(StringBuilder log, bool ok, string message, bool interactive)
        {
            log.AppendLine(ok ? "성공" : "실패: " + message);
            string text = log.ToString();
            try { File.WriteAllText(ReportPath, text, Encoding.UTF8); } catch { }
            try { if (Directory.Exists(OutputDir)) File.WriteAllText(Path.Combine(OutputDir, "build_report.txt"), text, Encoding.UTF8); } catch { }
            if (ok) Debug.Log("[HorseRanch] " + text); else Debug.LogError("[HorseRanch] " + text);
            EditorUtility.DisplayDialog("질주마 목장 - Windows 빌드", message, "확인");
        }
    }
}
