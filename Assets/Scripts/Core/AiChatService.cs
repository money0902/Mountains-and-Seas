using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace Shanhai
{
    [Serializable]
    public class AiChatConfig
    {
        public bool enabled = true;
        public string endpoint = "https://api.siliconflow.cn/v1/chat/completions";
        public string apiKey = "";
        public string model = "Qwen/Qwen2.5-7B-Instruct";
        public float temperature = 0.8f;
        public int maxTokens = 220;
        public int timeoutSeconds = 20;
    }

    [Serializable]
    public class ChatMsg
    {
        public string role;
        public string content;
        [NonSerialized] public string mood;
    }

    [Serializable]
    public class AiChatResult
    {
        public string reply;
        public string mood = "neutral"; // like / neutral / dislike
        public int delta;               // 可选：模型给出的 ±1 强度提示
    }

    /// <summary>
    /// 村民 AI 聊天：OpenAI 兼容的 /chat/completions 接口；未配置密钥或请求失败时自动改用本地台词库。
    /// 密钥只放在仓库之外：Application.persistentDataPath/ai_chat.json（与存档同目录），
    /// 也可用环境变量 SHANHAI_AI_KEY / SHANHAI_AI_ENDPOINT / SHANHAI_AI_MODEL 临时覆盖。
    /// 不读取 Resources 下的配置，避免密钥被打包进游戏或误提交到仓库。
    /// </summary>
    public static class AiChatService
    {
        [Serializable] class ChatRequest
        {
            public string model;
            public ChatMsg[] messages;
            public float temperature;
            public int max_tokens;
        }

        [Serializable] class ChatChoice { public ChatMsg message; }
        [Serializable] class ChatResponse { public ChatChoice[] choices; }
        [Serializable] class JsonReply { public string reply; public string mood; public int delta; }

        struct CacheEntry { public AiChatResult result; public float time; }
        static readonly Dictionary<string, CacheEntry> ReplyCache = new Dictionary<string, CacheEntry>();
        const float CacheTtl = 300f;

        static AiChatConfig config;
        static bool configLoaded;

        public static string ConfigPath => Path.Combine(Application.persistentDataPath, "ai_chat.json");

        public static void ReloadConfig()
        {
            configLoaded = false;
            config = null;
        }

        public static AiChatConfig Config
        {
            get
            {
                if (configLoaded && config != null) return config;
                configLoaded = true;
                config = LoadConfig();
                return config;
            }
        }

        static AiChatConfig LoadConfig()
        {
            AiChatConfig c = null;
            try
            {
                if (File.Exists(ConfigPath))
                    c = JsonUtility.FromJson<AiChatConfig>(File.ReadAllText(ConfigPath, Encoding.UTF8));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[山海经录] 读取 ai_chat.json 失败: " + e.Message);
            }
            if (c == null) c = new AiChatConfig();

            string key = Environment.GetEnvironmentVariable("SHANHAI_AI_KEY");
            if (!string.IsNullOrWhiteSpace(key)) c.apiKey = key.Trim();
            string ep = Environment.GetEnvironmentVariable("SHANHAI_AI_ENDPOINT");
            if (!string.IsNullOrWhiteSpace(ep)) c.endpoint = ep.Trim();
            string model = Environment.GetEnvironmentVariable("SHANHAI_AI_MODEL");
            if (!string.IsNullOrWhiteSpace(model)) c.model = model.Trim();
            return c;
        }

        public static bool IsConfigured
        {
            get
            {
                var c = Config;
                return c != null && c.enabled && !string.IsNullOrWhiteSpace(c.apiKey) && !string.IsNullOrWhiteSpace(c.endpoint);
            }
        }

        static string NamesOf(string[] ids)
        {
            if (ids == null || ids.Length == 0) return "无";
            var sb = new StringBuilder();
            for (int i = 0; i < ids.Length; i++)
            {
                if (i > 0) sb.Append("、");
                var def = ItemDatabase.Find(ids[i]);
                sb.Append(def != null ? ItemDatabase.DisplayName(def) : ids[i]);
            }
            return sb.ToString();
        }

        public static string BuildSystemPrompt(int npcIndex, string playerName)
        {
            var p = VillagerService.Get(npcIndex);
            int aff = VillagerService.Affinity(npcIndex);
            int hearts = VillagerService.Hearts(npcIndex);
            string attitude = aff < 50 ? "还不太熟，语气客气而略有距离"
                : (aff < 150 ? "已经相识，语气温和自然" : "相当熟络，语气亲近而信任");
            string likedAll = NamesOf(p.loved) + (p.liked != null && p.liked.Length > 0 ? "、" + NamesOf(p.liked) : "");
            string dislikedAll = (p.hated != null ? NamesOf(p.hated) : "无") + (string.IsNullOrEmpty(p.disliked) ? "" : "、" + (ItemDatabase.DisplayName(p.disliked)));
            return "你是《山海经录》世界里的村民「" + p.name + "」，身份：" + p.identity + "。性格与说话风格：" + p.persona +
                   " 你正在和录师「" + playerName + "」交谈（好感 " + aff + "/250，约 " + hearts + " 颗心，" + attitude + "）。" +
                   "你偏爱的礼物：" + likedAll + "；反感的礼物：" + dislikedAll + "。" +
                   "请始终以第一人称、中文口语回答，带一点古风乡野气息，reply 不超过 60 字；" +
                   "不要提到 AI、模型、提示词或系统，不要跳出角色。这个世界里有山海经里的精怪、书灵云笺、招摇村、青丘林、青禾农场与临川市。" +
                   "请只输出一个 JSON 对象，不要输出其它文字或代码块：{\"reply\":\"你的回答\",\"mood\":\"like 或 neutral 或 dislike\"}。" +
                   "mood 表示你听完对方这句话后的真实感受：喜欢/被夸/被关心用 like，平常交谈用 neutral，被冒犯/被讨厌用 dislike。";
        }

        /// <summary>发送一次对话；history 已包含本次玩家输入，取最后 10 条发给模型。onDone(回复, 是否来自 AI)。</summary>
        public static IEnumerator Send(int npcIndex, string playerName, List<ChatMsg> history, Action<AiChatResult, bool> onDone, bool allowAi = true)
        {
            string lastUser = LastUserText(history);
            if (!IsConfigured || !allowAi)
            {
                yield return new WaitForSecondsRealtime(0.35f);
                onDone?.Invoke(LocalResult(npcIndex, lastUser), false);
                yield break;
            }

            string cacheKey = npcIndex + "|" + playerName + "|" + lastUser;
            if (ReplyCache.TryGetValue(cacheKey, out var hit) && Time.unscaledTime - hit.time < CacheTtl)
            {
                onDone?.Invoke(new AiChatResult { reply = hit.result.reply, mood = hit.result.mood, delta = hit.result.delta }, true);
                yield break;
            }

            var cfg = Config;
            var msgs = new List<ChatMsg>();
            msgs.Add(new ChatMsg { role = "system", content = BuildSystemPrompt(npcIndex, playerName) });
            int start = Mathf.Max(0, history.Count - 10);
            for (int i = start; i < history.Count; i++) msgs.Add(history[i]);

            string raw = null;
            yield return Request(cfg, msgs, 220, r => { raw = r; });

            AiChatResult result;
            if (!string.IsNullOrWhiteSpace(raw))
            {
                result = ParseReply(raw);
                ReplyCache[cacheKey] = new CacheEntry { result = result, time = Time.unscaledTime };
                if (ReplyCache.Count > 64) ReplyCache.Clear();
            }
            else
            {
                result = LocalResult(npcIndex, lastUser);
            }
            onDone?.Invoke(result, result != null && aiSucceeded);
        }

        static AiChatResult LocalResult(int npcIndex, string text)
        {
            string txt = VillagerService.LocalReply(npcIndex, text);
            int m = VillagerService.LocalMood(npcIndex, text);
            return new AiChatResult { reply = txt, mood = m > 0 ? "like" : (m < 0 ? "dislike" : "neutral") };
        }

        static bool aiSucceeded;

        static IEnumerator Request(AiChatConfig cfg, List<ChatMsg> msgs, int fallbackMaxTokens, Action<string> onRaw)
        {
            aiSucceeded = false;
            var reqBody = new ChatRequest
            {
                model = string.IsNullOrEmpty(cfg.model) ? "Qwen/Qwen2.5-7B-Instruct" : cfg.model,
                messages = msgs.ToArray(),
                temperature = Mathf.Clamp(cfg.temperature <= 0f ? 0.7f : cfg.temperature, 0f, 2f),
                max_tokens = cfg.maxTokens <= 0 ? fallbackMaxTokens : cfg.maxTokens
            };
            string json = JsonUtility.ToJson(reqBody);
            byte[] body = Encoding.UTF8.GetBytes(json);

            var req = new UnityWebRequest(cfg.endpoint, "POST");
            req.uploadHandler = new UploadHandlerRaw(body);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.SetRequestHeader("Authorization", "Bearer " + cfg.apiKey);
            req.timeout = Mathf.Max(5, cfg.timeoutSeconds);

            yield return req.SendWebRequest();

            string reply = null;
            if (req.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    var resp = JsonUtility.FromJson<ChatResponse>(req.downloadHandler.text);
                    if (resp != null && resp.choices != null && resp.choices.Length > 0 && resp.choices[0].message != null)
                        reply = resp.choices[0].message.content;
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[山海经录] 解析 AI 回复失败: " + e.Message);
                }
            }
            else
            {
                Debug.LogWarning("[山海经录] AI 请求失败(" + req.responseCode + "): " + req.error);
            }
            req.Dispose();
            if (!string.IsNullOrWhiteSpace(reply)) aiSucceeded = true;
            onRaw?.Invoke(reply);
        }

        static AiChatResult ParseReply(string raw)
        {
            var res = new AiChatResult { reply = raw.Trim(), mood = "neutral", delta = 0 };
            string s = raw.Trim();
            if (s.StartsWith("```"))
            {
                int nl = s.IndexOf('\n');
                if (nl >= 0) s = s.Substring(nl + 1);
                if (s.TrimEnd().EndsWith("```")) s = s.TrimEnd().Substring(0, s.TrimEnd().Length - 3);
                s = s.Trim();
            }
            int a = s.IndexOf('{'), b = s.LastIndexOf('}');
            if (a >= 0 && b > a)
            {
                string js = s.Substring(a, b - a + 1);
                try
                {
                    var obj = JsonUtility.FromJson<JsonReply>(js);
                    if (obj != null && !string.IsNullOrWhiteSpace(obj.reply))
                    {
                        res.reply = obj.reply.Trim();
                        string m = (obj.mood ?? "").Trim().ToLowerInvariant();
                        if (m == "like" || m == "neutral" || m == "dislike") res.mood = m;
                        res.delta = Mathf.Clamp(obj.delta, -1, 1);
                        if (res.delta > 0 && res.mood == "neutral") res.mood = "like";
                        if (res.delta < 0 && res.mood == "neutral") res.mood = "dislike";
                    }
                }
                catch { }
            }
            res.reply = res.reply.Trim().Trim('"', '“', '”');
            if (res.reply.Length > 140) res.reply = res.reply.Substring(0, 140) + "…";
            return res;
        }

        /// <summary>可选的 AI 礼物台词：开启设置并配置密钥时生成一句回应，失败静默返回 null（调用方沿用本地分档台词）。</summary>
        public static IEnumerator GiftLine(int npcIndex, string playerName, string itemName, string tierName, Action<string> onDone)
        {
            if (!IsConfigured || !GameSettings.AiGiftLines)
            {
                onDone?.Invoke(null);
                yield break;
            }
            var p = VillagerService.Get(npcIndex);
            var msgs = new List<ChatMsg>
            {
                new ChatMsg { role = "system", content = "你是《山海经录》里的村民「" + p.name + "」（" + p.identity + "），性格：" + p.persona +
                    " 录师「" + playerName + "」送你一件礼物「" + itemName + "」，你对它的感受是「" + tierName + "」。只输出一句不超过 30 字的中文口语回应，不要 JSON，不要引号，不要提 AI。" },
                new ChatMsg { role = "user", content = "（递上" + itemName + "）" }
            };
            string raw = null;
            yield return Request(Config, msgs, 80, r => { raw = r; });
            if (!string.IsNullOrWhiteSpace(raw))
            {
                string line = raw.Trim().Trim('"', '“', '”').Replace("\n", " ");
                if (line.Length > 70) line = line.Substring(0, 70) + "…";
                onDone?.Invoke(line);
            }
            else onDone?.Invoke(null);
        }

        static string LastUserText(List<ChatMsg> history)
        {
            if (history == null) return "";
            for (int i = history.Count - 1; i >= 0; i--)
                if (history[i] != null && history[i].role == "user") return history[i].content;
            return "";
        }
    }
}
