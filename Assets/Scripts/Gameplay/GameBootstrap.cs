using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Shanhai
{
    /// <summary>
    /// 主界面总控（挂在 Main 场景的 GameBootstrap 上）：
    /// 标题页（多存档槽位：新建 / 读取 / 删除）→ 按状态依次播放 登场动画 → 录师名帖 → 序章 → 进入第一张地图（Village 场景）。
    /// 三个界面都已烘焙在 Main 场景的 UI Canvas 下（IntroScreen / CreationScreen / StoryScreen），
    /// 可以在编辑器里直接选中修改；想跳过某一步，在 Game State 物体上勾选对应 bool 即可。
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        [Header("主界面流程")]
        [Tooltip("勾选 = 运行主界面流程（标题页 → 登场动画 → 名帖 → 序章 → 进入地图）。")]
        public bool runMainFlow = true;
        [Tooltip("序章播完后进入的地图场景名（需在 Build Settings 里）")]
        public string firstMapScene = "Village";
        [Tooltip("序章剧本在 Resources 下的路径（不带扩展名）")]
        public string storyResource = "Story/prologue";

        [Header("场景引用（烘焙时已接好）")]
        public Canvas uiCanvas;
        public IntroScreen introScreen;
        public CreationScreen creationScreen;
        public StoryScreen storyScreen;

        TitleScreenUI titleScreen;

        public Font UIFont => AppFonts.UI;
        public Font StoryFont => AppFonts.Story;

        void Awake()
        {
            FontResolver.ApplyScene(AppFonts.UI, AppFonts.Story);
            GameSettings.Load();
        }

        IEnumerator Start()
        {
            if (!runMainFlow) yield break;

            var state = GameStateManager.EnsureInstance();
            if (uiCanvas == null) uiCanvas = FindObjectOfType<Canvas>();
            if (uiCanvas != null) FontResolver.Apply(uiCanvas.transform, AppFonts.UI, AppFonts.Story);

            if (introScreen == null) introScreen = FindScreen<IntroScreen>("IntroScreen");
            if (creationScreen == null) creationScreen = FindScreen<CreationScreen>("CreationScreen");
            if (storyScreen == null) storyScreen = FindScreen<StoryScreen>("StoryScreen");

            // 先全部隐藏，避免跳过某些步骤时旧界面残留
            if (introScreen != null) introScreen.gameObject.SetActive(false);
            if (creationScreen != null) creationScreen.gameObject.SetActive(false);
            if (storyScreen != null) storyScreen.gameObject.SetActive(false);

            // 0. 标题页：选择存档槽（新建 / 读取 / 删除）
            if (uiCanvas != null)
            {
                Transform oldTitle = uiCanvas.transform.Find("TitleScreenUI");
                if (oldTitle != null) Destroy(oldTitle.gameObject);
                var ts = TitleScreenUI.Create(uiCanvas.transform);
                titleScreen = ts;
                yield return ts.Run();
                int slot = ts.ChosenSlot;
                bool isNew = ts.ChosenNew;
                if (isNew)
                {
                    state.StartNewSlot(slot);
                }
                else
                {
                    state.LoadSlot(slot);
                }
                ChatUI.ResetCache();
                Destroy(ts.gameObject);
                titleScreen = null;
            }
            MapSession.ReturnToTitle = false;

            // 读取已完成序章的存档：直接进村
            if (state.isRegistered && state.hasCompletedPrologue)
            {
                state.Save();
                MapSession.PendingSpawnId = null;
                SceneManager.LoadScene(firstMapScene);
                yield break;
            }

            // 1. 开场登场动画
            if (!state.hasSeenIntro)
            {
                if (introScreen != null) yield return introScreen.Run();
                state.hasSeenIntro = true;
                state.Save();
            }

            // 2. 录师名帖（角色创建 / 登记）
            if (!state.isRegistered)
            {
                if (creationScreen != null) yield return creationScreen.Run();
                state.isRegistered = true;
                state.Save();
            }

            // 3. 序章剧情
            if (!state.hasCompletedPrologue)
            {
                if (storyScreen != null) yield return storyScreen.Run(storyResource);
                state.hasCompletedPrologue = true;
            }

            // 序章过后赠送一只狌狌（已录名，可在异兽栏助战）；仅当尚未拥有任何异兽时赠送
            bool anyBeast = false;
            if (state.flags != null)
                for (int i = 0; i < state.flags.Length; i++)
                    if (state.flags[i] != null && state.flags[i].StartsWith("beast_")) { anyBeast = true; break; }
            if (!anyBeast) InventoryManager.SetFlag("beast_shixing");

            // 4. 进入第一张地图（招摇村）
            state.hasSeenIntro = true;
            state.isRegistered = true;
            state.hasCompletedPrologue = true;
            state.Save();
            MapSession.PendingSpawnId = null;
            SceneManager.LoadScene(firstMapScene);
        }

        T FindScreen<T>(string name) where T : MonoBehaviour
        {
            if (uiCanvas == null) return null;
            foreach (var s in uiCanvas.GetComponentsInChildren<T>(true))
                if (s.name == name) return s;
            return null;
        }
    }
}
