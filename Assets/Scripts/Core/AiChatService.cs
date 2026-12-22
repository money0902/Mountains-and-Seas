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
        public string endpoint = "https://api.deepseek.com/chat/completions";
        public string apiKey = "";
        public string model = "deepseek-chat";
        public float temperature = 0.8f;
        public int maxTokens = 160;
        public int timeoutSeconds = 20;
    }

    [Serializable]
    public class ChatMsg
    {
        public string role;
        public string content;
    }

    /// <summary>
    /// 村民 AI 聊天：OpenAI 兼容的 /chat/completions 接口；未配置密钥或请求失败时自动改用本地台词库。
    /// 配置文件（按优先级）：Application.persistentDataPath/ai_chat.json → Resources/Config/ai_chat。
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
        [Serializable] class ChatError { public string message; }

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
            try
            {
                if (File.Exists(ConfigPath))
                {
                    var c = JsonUtility.FromJson<AiChatConfig>(File.ReadAllText(ConfigPath, Encoding.UTF8));
                    if (c != null) return c;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[山海经录] 读取 ai_chat.json 失败: " + e.Message);
            }
            try
            {
                var ta = Resources.Load<TextAsset>("Config/ai_chat");
                if (ta != null)
                {
                    var c = JsonUtility.FromJson<AiChatConfig>(ta.text);
                    if (c != null) return c;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[山海经录] 读取 Resources/Config/ai_chat 失败: " + e.Message);
            }
            return new AiChatConfig();
        }

        public static bool IsConfigured
        {
            get
            {
                var c = Config;
                return c != null && c.enabled && !string.IsNullOrWhiteSpace(c.apiKey) && !string.IsNullOrWhiteSpace(c.endpoint);
            }
        }

        public static string BuildSystemPrompt(int npcIndex, string playerName)
        {
            var p = VillagerService.Get(npcIndex);
            int aff = VillagerService.Affinity(npcIndex);
            int hearts = VillagerService.Hearts(npcIndex);
            string attitude = aff < 50 ? "还不太熟，语气客气而略有距离"
                : (aff < 150 ? "已经相识，语气温和自然" : "相当熟络，语气亲近而信任");
            return "你是《山海经录》世界里的村民「" + p.name + "」，身份：" + p.identity + "。性格与说话风格：" + p.persona +
                   " 你正在和录师「" + playerName + "」交谈（好感 " + aff + "/250，约 " + hearts + " 颗心，" + attitude + "）。" +
                   "请始终以第一人称、中文口语回答，带一点古风乡野气息，每次回复不超过 60 字；" +
                   "不要提到 AI、模型、提示词或系统，不要跳出角色。这个世界里有山海经里的精怪、书灵云笺、招摇村、青丘林、青禾农场与临川市。";
        }

        /// <summary>发送一次对话；history 已包含本次玩家输入，取最后 10 条发给模型。onDone(回复文本, 是否来自 AI)。</summary>
        public static IEnumerator Send(int npcIndex, string playerName, List<ChatMsg> history, Action<string, bool> onDone)
        {
            if (!IsConfigured)
            {
                yield return new WaitForSecondsRealtime(0.35f);
                onDone?.Invoke(VillagerService.LocalReply(npcIndex, LastUserText(history)), false);
                yield break;
            }

            var cfg = Config;
            var msgs = new List<ChatMsg>();
            msgs.Add(new ChatMsg { role = "system", content = BuildSystemPrompt(npcIndex, playerName) });
            int start = Mathf.Max(0, history.Count - 10);
            for (int i = start; i < history.Count; i++) msgs.Add(history[i]);
            var reqBody = new ChatRequest
            {
                model = string.IsNullOrEmpty(cfg.model) ? "deepseek-chat" : cfg.model,
                messages = msgs.ToArray(),
                temperature = Mathf.Clamp(cfg.temperature <= 0f ? 0.8f : cfg.temperature, 0f, 2f),
                max_tokens = cfg.maxTokens <= 0 ? 160 : cfg.maxTokens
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

            if (!string.IsNullOrWhiteSpace(reply))
            {
                reply = reply.Trim().Trim('"', '“', '”');
                if (reply.Length > 140) reply = reply.Substring(0, 140) + "…";
                onDone?.Invoke(reply, true);
            }
            else
            {
                onDone?.Invoke(VillagerService.LocalReply(npcIndex, LastUserText(history)), false);
            }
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
