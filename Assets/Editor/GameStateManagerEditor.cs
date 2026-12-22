using System.IO;
using UnityEditor;
using UnityEngine;

namespace Shanhai.EditorTools
{
    /// <summary>
    /// GameStateManager 的中文 Inspector：
    ///   · 「游戏状态」直接打钩就能跳过对应步骤（已看过开场动画 / 已登记已登录 / 已看完序章）。
    ///   · 「角色设定」用下拉框选性别、发型、发色、衣色、肤色，不用记数字。
    ///   · 在 Inspector 里改动任意状态或角色设定时，自动勾上「以 Inspector 为准」，下次 Play 立刻生效。
    ///   · 取消「以 Inspector 为准」时，自动把本地存档读进来显示，并展示存档里的状态摘要。
    /// </summary>
    [CustomEditor(typeof(GameStateManager))]
    public class GameStateManagerEditor : Editor
    {
        static readonly string[] GenderNames = { "男", "女" };
        static readonly string[] HairStyleNames = { "0 · 短发", "1 · 波波头", "2 · 马尾", "3 · 长发" };
        static readonly string[] HairColorNames = { "0 · 墨黑", "1 · 栗棕", "2 · 麦金", "3 · 朱红", "4 · 霜蓝", "5 · 紫藤", "6 · 青苔", "7 · 雪白" };
        static readonly string[] OutfitColorNames = { "0 · 靛青", "1 · 朱砂", "2 · 竹青", "3 · 梅紫", "4 · 秋香", "5 · 松绿", "6 · 素白", "7 · 玄墨" };
        static readonly string[] SkinColorNames = { "0 · 白皙", "1 · 小麦", "2 · 蜜色" };

        SerializedProperty useInspectorState, loadSaveOnStart, devQuestBoardUnlock;
        SerializedProperty hasSeenIntro, isRegistered, hasCompletedPrologue;
        SerializedProperty nickname, gender, skin, hairStyle, hairColor, outfitColor;

        void OnEnable()
        {
            useInspectorState = serializedObject.FindProperty("useInspectorState");
            loadSaveOnStart = serializedObject.FindProperty("loadSaveOnStart");
            devQuestBoardUnlock = serializedObject.FindProperty("devQuestBoardUnlock");
            hasSeenIntro = serializedObject.FindProperty("hasSeenIntro");
            isRegistered = serializedObject.FindProperty("isRegistered");
            hasCompletedPrologue = serializedObject.FindProperty("hasCompletedPrologue");
            nickname = serializedObject.FindProperty("nickname");
            gender = serializedObject.FindProperty("gender");
            skin = serializedObject.FindProperty("skin");
            hairStyle = serializedObject.FindProperty("hairStyle");
            hairColor = serializedObject.FindProperty("hairColor");
            outfitColor = serializedObject.FindProperty("outfitColor");
        }

        public override void OnInspectorGUI()
        {
            var mgr = (GameStateManager)target;

            serializedObject.Update();

            // ---------- 调试开关（不参与「改动即自动切换」） ----------
            EditorGUILayout.LabelField("调试开关", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(useInspectorState,
                new GUIContent("以 Inspector 为准", "勾选后：启动时忽略本地存档，直接以本页的勾选/设定为准。\n改动下面任意状态或角色设定时会自动帮你勾上。"));
            EditorGUILayout.PropertyField(loadSaveOnStart,
                new GUIContent("启动时读取存档", "未勾选「以 Inspector 为准」时，每次 Play 先读取本地存档（若存在）。"));
            EditorGUILayout.PropertyField(devQuestBoardUnlock,
                new GUIContent("【调试】临时解锁公告栏每日委托", "勾选后本次运行直接开放临川街心广场的公告栏委托。\n正式进度里默认锁定，需剧情标记 story_questboard（QuestBoardService.UnlockByStory）。"));

            bool overrideBefore = useInspectorState.boolValue;
            serializedObject.ApplyModifiedProperties();
            if (overrideBefore && !useInspectorState.boolValue)
            {
                // 刚取消「以 Inspector 为准」→ 把存档读进来，让面板显示的就是下次运行会用的状态
                mgr.Load();
                serializedObject.Update();
                EditorUtility.SetDirty(target);
            }

            // ---------- 游戏状态 / 角色设定（改动即切换为以 Inspector 为准） ----------
            EditorGUI.BeginChangeCheck();

            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("游戏状态（打钩 = 已完成该步骤，Play 时直接跳过）", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(hasSeenIntro, new GUIContent("已看过开场动画", "勾选 = 跳过登场动画。"));
            EditorGUILayout.PropertyField(isRegistered, new GUIContent("已登记 / 已登录", "勾选 = 已有名帖，跳过填写名帖页（不用再注册登记）。"));
            EditorGUILayout.PropertyField(hasCompletedPrologue, new GUIContent("已看完序章剧情", "勾选 = 跳过序章，直接进入第一张地图「招摇村」。"));

            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("角色设定（名帖上的样貌）", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(nickname, new GUIContent("名号", "名帖与对话里显示的名字（最多 12 字，留空按「拾遗」处理）。"));
            PopupField(gender, "性别", GenderNames, "0 = 男，1 = 女");
            PopupField(hairStyle, "发型", HairStyleNames, "小人发型：短发 / 波波头 / 马尾 / 长发");
            PopupField(hairColor, "发色", HairColorNames, "小人发色");
            PopupField(outfitColor, "衣色", OutfitColorNames, "小人衣服颜色");
            PopupField(skin, "肤色", SkinColorNames, "小人肤色");

            bool changed = EditorGUI.EndChangeCheck();
            serializedObject.ApplyModifiedProperties();
            if (changed && !useInspectorState.boolValue)
            {
                useInspectorState.boolValue = true;
                serializedObject.ApplyModifiedProperties();
                EditorUtility.SetDirty(target);
            }

            // ---------- 状态说明 ----------
            EditorGUILayout.Space(10f);

            bool hasSave = File.Exists(mgr.SavePath);
            string mode = mgr.useInspectorState
                ? "本次运行：以 Inspector 里的勾选/设定为准（忽略本地存档）。"
                : "本次运行：先读取本地存档（若存在），接着上次的进度。";
            string saveLine;
            if (hasSave)
            {
                saveLine = "存档：" + mgr.SavePath + "\n" + DescribeSave(mgr.SavePath);
            }
            else
            {
                saveLine = "存档：暂无（首次 Play 会从登场动画开始）。";
            }
            EditorGUILayout.HelpBox(mode + "\n" + saveLine + "\n改动上面的勾选或角色设定会自动切换为「以 Inspector 为准」。",
                MessageType.Info);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("读取存档到 Inspector", GUILayout.Height(26f)))
                {
                    mgr.Load();
                    serializedObject.Update();
                    EditorUtility.SetDirty(target);
                    EditorGUIUtility.ExitGUI();
                }
                if (GUILayout.Button("删除存档并重置", GUILayout.Height(26f)))
                {
                    mgr.ResetProgress();
                    serializedObject.Update();
                    EditorUtility.SetDirty(target);
                    EditorGUIUtility.ExitGUI();
                }
            }
        }

        static void PopupField(SerializedProperty prop, string label, string[] names, string tooltip)
        {
            int cur = Mathf.Clamp(prop.intValue, 0, names.Length - 1);
            int next = EditorGUILayout.Popup(new GUIContent(label, tooltip), cur, names);
            if (next != cur)
            {
                prop.intValue = next;
                GUI.changed = true;
            }
        }

        static string DescribeSave(string path)
        {
            try
            {
                var data = JsonUtility.FromJson<GameStateData>(File.ReadAllText(path));
                if (data == null) return "存档内容：（空）";
                string g = data.gender == 0 ? "男" : "女";
                string v2 = "";
                if (data.saveVersion >= 2)
                {
                    int used = 0;
                    if (data.slots != null) foreach (var sl in data.slots) if (sl != null && !string.IsNullOrEmpty(sl.id) && sl.count > 0) used++;
                    string[] tier = { "木", "铜", "铁", "玉" };
                    string axe = tier[Mathf.Clamp(data.axeTier, 0, 3)] + "斧";
                    string pick = tier[Mathf.Clamp(data.pickTier, 0, 3)] + "镐";
                    int stock = 0;
                    if (data.curioStock != null) foreach (var id in data.curioStock) if (!string.IsNullOrEmpty(id)) stock++;
                    v2 = "\nv2：铜钱 " + data.coins + " 文 · 体力 " + data.energy + "/" + data.maxEnergy +
                         " · 背包 " + used + "/" + data.backpackSlots + " 格 · " + axe + " / " + pick +
                         " · 休息 " + data.restCount + " 次 · 回流柜 " + stock + " 件";
                }
                return "存档内容：开场 " + Mark(data.hasSeenIntro) + " · 已登记 " + Mark(data.isRegistered) +
                       " · 序章 " + Mark(data.hasCompletedPrologue) +
                       "\n名号「" + data.nickname + "」 · " + g +
                       " · 发型 " + data.hairStyle + " · 发色 " + data.hairColor + " · 衣色 " + data.outfitColor + " · 肤色 " + data.skin + v2;
            }
            catch
            {
                return "存档内容：读取失败（文件可能损坏，可点「删除存档并重置」）。";
            }
        }

        static string Mark(bool done) => done ? "✓" : "—";
    }
}
