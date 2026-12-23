using System.IO;
using UnityEngine;

namespace Shanhai
{
    /// <summary>
    /// 多存档槽位（星露谷式，互相独立）：
    /// 槽 0 沿用 shanhai_save.json（兼容旧档），槽 1–3 为 shanhai_save_&lt;n&gt;.json；
    /// 聊天记录分别存在 chat_history.json / chat_history_&lt;n&gt;.json。
    /// </summary>
    public static class SaveSlots
    {
        public const int SlotCount = 4;

        /// <summary>当前正在玩的槽位（0–3）。</summary>
        public static int CurrentSlot { get; set; } = 0;

        public static readonly string[] SlotNames = { "壹", "贰", "叁", "肆" };

        public static string PathOf(int slot)
        {
            string dir = Application.persistentDataPath;
            return slot <= 0 ? Path.Combine(dir, "shanhai_save.json") : Path.Combine(dir, "shanhai_save_" + slot + ".json");
        }

        public static string ChatPathOf(int slot)
        {
            string dir = Application.persistentDataPath;
            return slot <= 0 ? Path.Combine(dir, "chat_history.json") : Path.Combine(dir, "chat_history_" + slot + ".json");
        }

        public static bool Exists(int slot)
        {
            try { return File.Exists(PathOf(slot)); }
            catch { return false; }
        }

        public static GameStateData Peek(int slot)
        {
            try
            {
                string p = PathOf(slot);
                if (!File.Exists(p)) return null;
                var data = JsonUtility.FromJson<GameStateData>(File.ReadAllText(p));
                return data;
            }
            catch
            {
                return null;
            }
        }

        public static string SavedTimeText(int slot)
        {
            try
            {
                string p = PathOf(slot);
                if (!File.Exists(p)) return "";
                return File.GetLastWriteTime(p).ToString("yyyy-MM-dd HH:mm");
            }
            catch { return ""; }
        }

        public static bool DeleteSlot(int slot)
        {
            bool ok = true;
            try
            {
                string p = PathOf(slot);
                if (File.Exists(p)) File.Delete(p);
            }
            catch { ok = false; }
            try
            {
                string c = ChatPathOf(slot);
                if (File.Exists(c)) File.Delete(c);
            }
            catch { }
            return ok;
        }
    }
}
