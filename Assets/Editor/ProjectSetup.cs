using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shanhai.EditorTools
{
    /// <summary>
    /// 项目自动初始化（[InitializeOnLoad]）：
    ///   1. 按 PixelArtImporter 的规则强制重导一次美术资源；
    ///   2. 自动创建主场景 Assets/Scenes/Main.unity（只含 GameBootstrap）并加入 Build Settings；
    ///   3. 每个编辑器会话自动打开一次主场景。
    /// 菜单「山海经录」下还有手动打开/重建主场景、重新导入美术、删除存档等入口。
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        public const string MainScenePath = "Assets/Scenes/Main.unity";
        public const string VillageScenePath = "Assets/Scenes/Village.unity";
        public const string ForestScenePath = "Assets/Scenes/Forest.unity";
        public const string FarmScenePath = "Assets/Scenes/Farm.unity";
        public const string CityScenePath = "Assets/Scenes/City.unity";
        public const string LiliScenePath = "Assets/Scenes/Lili.unity";
        public const string TangtingScenePath = "Assets/Scenes/Tangting.unity";
        const string ArtRoot = "Assets/Resources/Art";
        const string SessionKey = "Shanhai.AutoSetupDone.v3";
        const string ArtImportKey = "Shanhai.ArtImportVersion";
        // 修改 PixelArtImporter 的规则后把这个数字 +1，下次打开工程会自动重导全部美术
        const int ArtImportVersion = 3;

        static ProjectSetup()
        {
            EditorApplication.delayCall += AutoSetup;
        }

        static void AutoSetup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SessionState.GetBool(SessionKey, false)) return;
            SessionState.SetBool(SessionKey, true);

            try
            {
                EnsureArtImported();

                bool missingMapScenes = AssetDatabase.LoadAssetAtPath<SceneAsset>(VillageScenePath) == null ||
                                        AssetDatabase.LoadAssetAtPath<SceneAsset>(ForestScenePath) == null ||
                                        AssetDatabase.LoadAssetAtPath<SceneAsset>(FarmScenePath) == null ||
                                        AssetDatabase.LoadAssetAtPath<SceneAsset>(CityScenePath) == null ||
                                        AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScenePath) == null;
                if (missingMapScenes)
                {
                    Debug.Log("[山海经录] 检测到场景文件不完整，自动重新生成全部场景…");
                    SceneBaker.BakeAll(false);
                }
                EnsureBuildSettings();
                SaveProjectSettings();

                var active = SceneManager.GetActiveScene();
                if (!string.IsNullOrEmpty(active.path) && active.path != MainScenePath && active.isDirty)
                {
                    Debug.Log("[山海经录] 当前场景有未保存的修改，未自动切换。请手动打开 " + MainScenePath);
                    return;
                }
                if (active.path != MainScenePath)
                    EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);

                Debug.Log("[山海经录] 项目初始化完成，打开 Main 场景后按 Play 即可开始游戏。");
            }
            catch (Exception e)
            {
                Debug.LogError("[山海经录] 自动初始化失败: " + e);
            }
        }

        /// <summary>按当前规则重新导入全部美术资源（版本号变化时自动触发一次）。</summary>
        public static void EnsureArtImported()
        {
            if (EditorPrefs.GetInt(ArtImportKey, 0) >= ArtImportVersion) return;
            ReimportArt();
            EditorPrefs.SetInt(ArtImportKey, ArtImportVersion);
        }

        // ------------------------------------------------------------ 主场景
        static bool EnsureMainScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScenePath) != null) return false;
            // 主场景缺失时，用烘焙器生成完整的主界面场景（含登场动画 / 名帖 / 序章界面）
            SceneBaker.BakeMainScene();
            return true;
        }

        static void EnsureBuildSettings()
        {
            var wanted = new[] { MainScenePath, VillageScenePath, ForestScenePath, FarmScenePath, CityScenePath, LiliScenePath, TangtingScenePath };
            var scenes = new List<EditorBuildSettingsScene>();
            foreach (var path in wanted)
                scenes.Add(new EditorBuildSettingsScene(path, true));
            bool same = EditorBuildSettings.scenes.Length == scenes.Count;
            if (same)
            {
                for (int i = 0; i < scenes.Count; i++)
                {
                    if (EditorBuildSettings.scenes[i].path != scenes[i].path || !EditorBuildSettings.scenes[i].enabled)
                    {
                        same = false;
                        break;
                    }
                }
            }
            if (!same) EditorBuildSettings.scenes = scenes.ToArray();
        }

        /// <summary>把工程设置写入 Build Settings（Main → Village → Forest）并保存工程。</summary>
        public static void ApplyBuildSettings()
        {
            EnsureBuildSettings();
            SaveProjectSettings();
        }

        // EditorBuildSettings 的修改需要保存工程设置才会写入 ProjectSettings/EditorBuildSettings.asset
        static void SaveProjectSettings()
        {
            AssetDatabase.SaveAssets();
            if (!EditorApplication.ExecuteMenuItem("File/Save Project"))
                Debug.LogWarning("[山海经录] 未能自动保存工程设置，请手动执行 File > Save Project。");
        }

        // ------------------------------------------------------------ 菜单
        [MenuItem("山海经录/打开主场景", false, 1)]
        public static void OpenMainScene()
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScenePath) == null)
            {
                SceneBaker.BakeMainScene();
                EnsureBuildSettings();
                SaveProjectSettings();
                return;
            }
            EnsureBuildSettings();
            SaveProjectSettings();
            if (SceneManager.GetActiveScene().path == MainScenePath) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
        }

        [MenuItem("山海经录/重建主场景", false, 2)]
        public static void RebuildMainScene()
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SceneBaker.BakeMainScene();
            EnsureBuildSettings();
            SaveProjectSettings();
            Debug.Log("[山海经录] 主场景已重建。");
        }

        [MenuItem("山海经录/重新导入全部美术资源", false, 12)]
        public static void ReimportArt()
        {
            if (!AssetDatabase.IsValidFolder(ArtRoot)) return;
            var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { ArtRoot });
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            Debug.Log("[山海经录] 已按像素/UI 规则重新导入美术资源，共 " + guids.Length + " 张。");
        }

        [MenuItem("山海经录/删除存档", false, 20)]
        public static void DeleteSave()
        {
            string path = Path.Combine(Application.persistentDataPath, "shanhai_save.json");
            if (File.Exists(path))
            {
                File.Delete(path);
                Debug.Log("[山海经录] 已删除存档: " + path);
            }
            else
            {
                Debug.Log("[山海经录] 当前没有存档文件: " + path);
            }
        }
    }
}
