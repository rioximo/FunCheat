using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using UnityEngine;

namespace OpenCodeCheats
{
    public static class CheatAiServer
    {
        private static readonly object Sync = new object();
        private static Process process;
        private static int port = 8799;
        private static bool ready;
        private static bool starting;
        private static string status = "Выключен";
        private static string lastError = "";
        private static string modelPath = "";
        private static string runtimeExe = "";
        private static readonly List<string> logLines = new List<string>();
        private static float nextHealthCheck;

        // API mode (remote OpenAI-compatible endpoint)
        private static string apiUrl = "";
        private static string apiKey = "";
        private static string apiModel = "gpt-4o-mini";

        public static int Port { get { lock (Sync) return port; } }
        public static bool Ready
        {
            get
            {
                lock (Sync)
                {
                    if (IsApiMode()) return !string.IsNullOrEmpty(apiUrl);
                    return ready && process != null && !process.HasExited;
                }
            }
        }
        public static string Status { get { lock (Sync) return status; } }
        public static string LastError { get { lock (Sync) return lastError; } }
        public static string ModelPath { get { lock (Sync) return modelPath; } }
        public static string RuntimeExe { get { lock (Sync) return runtimeExe; } }
        public static bool HasRuntime { get { return !string.IsNullOrEmpty(FindRuntimeExe()); } }
        public static bool ApiMode { get { lock (Sync) return IsApiMode(); } }
        public static string ApiUrl { get { lock (Sync) return apiUrl; } }
        public static string ApiKey { get { lock (Sync) return apiKey; } }
        public static string ApiModel { get { lock (Sync) return apiModel; } }

        public static void SyncPort() { CheatState.AiPort = Port; }
        public static void SetModelPath(string path) { lock (Sync) { modelPath = path == null ? "" : path.Trim().Trim('"'); } }
        public static void SetApiConfig(string url, string key, string model)
        {
            lock (Sync)
            {
                apiUrl = (url ?? "").Trim();
                apiKey = (key ?? "").Trim();
                apiModel = string.IsNullOrEmpty((model ?? "").Trim()) ? "gpt-4o-mini" : model.Trim();
                if (IsApiMode()) { ready = true; starting = false; status = "API режим: " + SafeHost(apiUrl); lastError = ""; }
            }
        }
        public static string[] GetLogSnapshot() { lock (Sync) return logLines.ToArray(); }

        private static bool IsApiMode() { return !string.IsNullOrEmpty(apiUrl); }

        public static List<string> ListModels()
        {
            List<string> result = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string[] dirs = GetModelDirs();
            for (int i = 0; i < dirs.Length; i++)
            {
                string dir = dirs[i];
                if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) continue;
                try
                {
                    string[] files = Directory.GetFiles(dir, "*.gguf", SearchOption.TopDirectoryOnly);
                    Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                    for (int f = 0; f < files.Length; f++)
                    {
                        string full = Path.GetFullPath(files[f]);
                        if (seen.Add(full)) result.Add(full);
                    }
                }
                catch { }
            }
            return result;
        }

        public static void Start()
        {
            LoadApiConfig();
            lock (Sync)
            {
                if (IsApiMode())
                {
                    ready = true; starting = false; status = "API режим: " + SafeHost(apiUrl); lastError = "";
                    return;
                }
                if (starting) return;
                if (process != null && !process.HasExited)
                {
                    if (ready) { status = "Сервер уже готов"; return; }
                    status = "Сервер запускается...";
                    return;
                }
                starting = true; ready = false; lastError = ""; status = "Запуск llama-server...";
            }
            try
            {
                string exe = FindRuntimeExe();
                string model = ResolveModelPath();
                if (string.IsNullOrEmpty(exe) || !File.Exists(exe)) { Fail("llama-server.exe не найден. Положи runtime в BepInEx/plugins/FunCheat/ai/ или укажи API URL."); return; }
                if (string.IsNullOrEmpty(model) || !File.Exists(model)) { Fail("GGUF модель не найдена. Выбери .gguf или укажи API URL."); return; }
                int p = FindFreePort(8799);
                string args = "-m " + Quote(model) + " --host 127.0.0.1 --port " + p + " -c 4096 -t " + Mathf.Max(1, Environment.ProcessorCount / 2) + " -ngl 0 --jinja --log-disable";
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = exe; psi.Arguments = args; psi.WorkingDirectory = Path.GetDirectoryName(exe);
                psi.UseShellExecute = false; psi.CreateNoWindow = true; psi.RedirectStandardOutput = true; psi.RedirectStandardError = true;
                psi.StandardOutputEncoding = Encoding.UTF8; psi.StandardErrorEncoding = Encoding.UTF8;
                Process proc = new Process(); proc.StartInfo = psi; proc.EnableRaisingEvents = true;
                proc.OutputDataReceived += OnData; proc.ErrorDataReceived += OnData;
                if (!proc.Start()) { Fail("Не удалось запустить llama-server.exe"); return; }
                try { proc.BeginOutputReadLine(); } catch { }
                try { proc.BeginErrorReadLine(); } catch { }
                lock (Sync) { process = proc; port = p; runtimeExe = exe; modelPath = model; ready = false; starting = true; status = "Запуск модели на порту " + p + "..."; CheatState.AiPort = p; }
                AddLog("[ai] start: " + exe);
                AddLog("[ai] model: " + model);
                Thread t = new Thread(HealthLoop); t.IsBackground = true; t.Name = "FunCheat.AiHealth"; t.Start(proc);
            }
            catch (Exception ex) { Fail("Ошибка запуска: " + ex.Message); }
        }

        public static void Stop()
        {
            Process proc;
            lock (Sync)
            {
                proc = process; process = null; ready = false; starting = false;
                status = IsApiMode() ? "API режим: " + SafeHost(apiUrl) : "Выключен";
                CheatState.AiPort = port;
            }
            try { if (proc != null && !proc.HasExited) proc.Kill(); } catch { }
            try { if (proc != null) proc.Dispose(); } catch { }
            AddLog("[ai] server stopped");
        }

        public static void Check()
        {
            lock (Sync) { if (IsApiMode()) { ready = true; starting = false; status = "API режим: " + SafeHost(apiUrl); return; } }
            Process proc; int p;
            lock (Sync)
            {
                proc = process; p = port;
                if (proc == null) { if (!starting && string.IsNullOrEmpty(lastError)) status = "Выключен"; ready = false; return; }
                if (proc.HasExited) { ready = false; starting = false; status = "Сервер завершился (код " + SafeExitCode(proc) + ")"; process = null; return; }
            }
            bool ok = PingHealth(p, 700);
            lock (Sync)
            {
                if (IsApiMode()) { ready = true; starting = false; status = "API режим: " + SafeHost(apiUrl); return; }
                if (process == null || process != proc) return;
                if (proc.HasExited) { ready = false; starting = false; status = "Сервер завершился"; process = null; return; }
                if (ok) { ready = true; starting = false; status = "Готов (порт " + p + ")"; lastError = ""; CheatState.AiPort = p; }
                else if (!ready) { status = "Ожидание модели..."; }
            }
        }

        public static string ChatCompletion(string systemPrompt, string userPrompt, int maxTokens, float temperature)
        {
            string url; string key; string model; int p; bool api;
            lock (Sync) { api = IsApiMode(); url = apiUrl; key = apiKey; model = apiModel; p = port; }
            if (!api)
            {
                lock (Sync) { if (process == null || process.HasExited) return ""; }
                url = "http://127.0.0.1:" + p + "/v1/chat/completions";
                model = "local";
                key = "";
            }
            else
            {
                url = NormalizeApiUrl(url);
            }

            string body = "{\"model\":" + JsonString(model) + ",\"stream\":false,\"temperature\":" + F(temperature) + ",\"top_p\":0.9,\"max_tokens\":" + maxTokens + ",\"messages\":[" +
                "{\"role\":\"system\",\"content\":" + JsonString(systemPrompt) + "}," +
                "{\"role\":\"user\",\"content\":" + JsonString(userPrompt) + "}]}";
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "POST"; req.ContentType = "application/json"; req.Timeout = 120000; req.ReadWriteTimeout = 120000; req.Proxy = null;
            if (!string.IsNullOrEmpty(key)) req.Headers["Authorization"] = "Bearer " + key;
            byte[] bytes = Encoding.UTF8.GetBytes(body); req.ContentLength = bytes.Length;
            using (Stream s = req.GetRequestStream()) s.Write(bytes, 0, bytes.Length);
            using (WebResponse resp = req.GetResponse())
            using (Stream rs = resp.GetResponseStream())
            using (StreamReader sr = new StreamReader(rs, Encoding.UTF8))
                return ExtractContent(sr.ReadToEnd());
        }

        public static void LoadApiConfig()
        {
            try
            {
                string plugin = GetPluginDir();
                if (string.IsNullOrEmpty(plugin)) return;
                string cfg = Path.Combine(plugin, "ai_api.txt");
                if (!File.Exists(cfg)) return;
                string url = ""; string key = ""; string model = "gpt-4o-mini";
                string[] lines = File.ReadAllLines(cfg);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = (lines[i] ?? "").Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim().ToLowerInvariant();
                    string v = line.Substring(eq + 1).Trim();
                    if (k == "url" || k == "api_url" || k == "base_url") url = v;
                    else if (k == "key" || k == "api_key" || k == "token") key = v;
                    else if (k == "model" || k == "api_model") model = v;
                }
                if (!string.IsNullOrEmpty(url)) SetApiConfig(url, key, model);
            }
            catch { }
        }

        public static void Update()
        {
            LoadApiConfig();
            if (Time.unscaledTime < nextHealthCheck) return;
            nextHealthCheck = Time.unscaledTime + 2f;
            lock (Sync) { if (IsApiMode()) { ready = true; status = "API режим: " + SafeHost(apiUrl); return; } }
            Process proc; lock (Sync) { proc = process; }
            if (proc == null) return;
            if (proc.HasExited)
            {
                lock (Sync) { if (process == proc) { ready = false; starting = false; status = "Сервер завершился (код " + SafeExitCode(proc) + ")"; process = null; } }
                return;
            }
            bool needCheck; lock (Sync) { needCheck = !ready; }
            if (needCheck) Check();
        }

        private static void HealthLoop(object arg)
        {
            Process proc = arg as Process;
            for (int i = 0; i < 600; i++)
            {
                if (proc == null) return;
                bool exited; try { exited = proc.HasExited; } catch { exited = true; }
                if (exited) break;
                int p; lock (Sync) { if (process != proc) return; p = port; if (ready || IsApiMode()) return; }
                if (PingHealth(p, 800))
                {
                    lock (Sync) { if (process == proc && !proc.HasExited) { ready = true; starting = false; status = "Готов (порт " + p + ")"; lastError = ""; CheatState.AiPort = p; } }
                    AddLog("[ai] ready on port " + p);
                    return;
                }
                Thread.Sleep(500);
            }
            lock (Sync) { if (process == proc && !ready && !proc.HasExited) { starting = false; status = "Сервер запущен, но /health не отвечает"; } }
        }

        private static bool PingHealth(int p, int timeoutMs)
        {
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + p + "/health");
                req.Method = "GET"; req.Timeout = timeoutMs; req.ReadWriteTimeout = timeoutMs; req.Proxy = null;
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                {
                    if (resp.StatusCode != HttpStatusCode.OK) return false;
                    using (Stream rs = resp.GetResponseStream())
                    using (StreamReader sr = new StreamReader(rs, Encoding.UTF8))
                    {
                        string body = sr.ReadToEnd();
                        return body != null && body.IndexOf("\"status\"", StringComparison.OrdinalIgnoreCase) >= 0 && body.IndexOf("ok", StringComparison.OrdinalIgnoreCase) >= 0;
                    }
                }
            }
            catch { return false; }
        }

        private static string NormalizeApiUrl(string url)
        {
            if (string.IsNullOrEmpty(url)) return url;
            string u = url.Trim().TrimEnd('/');
            if (u.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase)) return u;
            if (u.EndsWith("/v1", StringComparison.OrdinalIgnoreCase)) return u + "/chat/completions";
            // if user gave base like https://api.openai.com
            return u + "/v1/chat/completions";
        }

        private static string SafeHost(string url)
        {
            try { Uri uri = new Uri(url); return uri.Host; } catch { return "API"; }
        }

        private static void OnData(object sender, DataReceivedEventArgs e) { if (e == null || string.IsNullOrEmpty(e.Data)) return; AddLog(e.Data); }
        private static void AddLog(string line)
        {
            if (line == null) return;
            if (line.Length > 500) line = line.Substring(0, 500) + "...";
            lock (Sync) { logLines.Add(line); if (logLines.Count > 200) logLines.RemoveRange(0, logLines.Count - 200); }
        }
        private static void Fail(string message) { lock (Sync) { starting = false; ready = false; status = message; lastError = message; } AddLog("[ai] " + message); }
        private static string SafeExitCode(Process proc) { try { return proc.ExitCode.ToString(); } catch { return "?"; } }
        private static int FindFreePort(int preferred)
        {
            for (int i = 0; i < 20; i++) { int p = preferred + i; try { System.Net.Sockets.TcpListener l = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, p); l.Start(); l.Stop(); return p; } catch { } }
            return preferred;
        }

        private static string ResolveModelPath()
        {
            string selected; lock (Sync) selected = modelPath;
            if (!string.IsNullOrEmpty(selected) && File.Exists(selected)) return Path.GetFullPath(selected);
            List<string> models = ListModels();
            string best = ""; long bestSize = long.MaxValue;
            for (int i = 0; i < models.Count; i++)
            {
                try { FileInfo fi = new FileInfo(models[i]); if (!fi.Exists) continue; string name = Path.GetFileName(models[i]).ToLowerInvariant(); if (name.Contains("qwen2.5-3b") || name.Contains("3b")) return models[i]; if (best == "" || fi.Length < bestSize) { best = models[i]; bestSize = fi.Length; } } catch { }
            }
            return best;
        }

        private static string[] GetModelDirs()
        {
            List<string> dirs = new List<string>();
            string plugin = GetPluginDir();
            if (!string.IsNullOrEmpty(plugin)) { dirs.Add(Path.Combine(plugin, "ai", "models")); dirs.Add(Path.Combine(plugin, "ai")); }
            string dev = GetDevAiDir();
            if (!string.IsNullOrEmpty(dev)) { dirs.Add(Path.Combine(dev, "models")); dirs.Add(dev); }
            return dirs.ToArray();
        }

        private static string FindRuntimeExe()
        {
            string plugin = GetPluginDir();
            if (!string.IsNullOrEmpty(plugin)) { string p = Path.Combine(plugin, "ai", "llama-server.exe"); if (File.Exists(p)) return p; }
            string dev = GetDevAiDir();
            if (!string.IsNullOrEmpty(dev)) { string p = Path.Combine(dev, "llama-server.exe"); if (File.Exists(p)) return p; }
            try { string asm = typeof(CheatAiServer).Assembly.Location; if (!string.IsNullOrEmpty(asm)) { string p = Path.Combine(Path.GetDirectoryName(asm), "ai", "llama-server.exe"); if (File.Exists(p)) return p; } } catch { }
            return "";
        }

        private static string GetPluginDir()
        {
            try { string asm = typeof(CheatAiServer).Assembly.Location; if (!string.IsNullOrEmpty(asm)) { string dir = Path.GetDirectoryName(asm); if (!string.IsNullOrEmpty(dir)) return dir; } } catch { }
            try { string baseDir = AppDomain.CurrentDomain.BaseDirectory; string p = Path.Combine(baseDir, "BepInEx", "plugins", "FunCheat"); if (Directory.Exists(p)) return p; } catch { }
            return "";
        }
        private static string GetDevAiDir() { string p = @"C:\Users\sererererererererer\Desktop\OCDev_v200\ai"; if (Directory.Exists(p)) return p; return ""; }
        private static string Quote(string s) { if (s == null) return "\"\""; return "\"" + s.Replace("\"", "\\\"") + "\""; }
        private static string F(float v) { return v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture); }
        private static string JsonString(string s)
        {
            if (s == null) s = "";
            StringBuilder sb = new StringBuilder(s.Length + 16); sb.Append('"');
            for (int i = 0; i < s.Length; i++) { char c = s[i]; switch (c) { case '\\': sb.Append("\\\\"); break; case '"': sb.Append("\\\""); break; case '\n': sb.Append("\\n"); break; case '\r': sb.Append("\\r"); break; case '\t': sb.Append("\\t"); break; default: if (c < 32) sb.Append("\\u" + ((int)c).ToString("x4")); else sb.Append(c); break; } }
            sb.Append('"'); return sb.ToString();
        }
        private static string ExtractContent(string json)
        {
            if (string.IsNullOrEmpty(json)) return "";
            string marker = "\"content\""; int idx = json.IndexOf(marker, StringComparison.Ordinal);
            if (idx < 0) return ""; idx = json.IndexOf(':', idx); if (idx < 0) return ""; idx++;
            while (idx < json.Length && char.IsWhiteSpace(json[idx])) idx++;
            if (idx >= json.Length) return ""; if (json[idx] == 'n') return ""; if (json[idx] != '"') return ""; idx++;
            StringBuilder sb = new StringBuilder();
            while (idx < json.Length)
            {
                char c = json[idx++]; if (c == '"') break;
                if (c == '\\' && idx < json.Length)
                {
                    char e = json[idx++]; switch (e) { case '"': sb.Append('"'); break; case '\\': sb.Append('\\'); break; case '/': sb.Append('/'); break; case 'n': sb.Append('\n'); break; case 'r': sb.Append('\r'); break; case 't': sb.Append('\t'); break; case 'u': if (idx + 4 <= json.Length) { int code; if (int.TryParse(json.Substring(idx, 4), System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out code)) sb.Append((char)code); idx += 4; } break; default: sb.Append(e); break; }
                }
                else sb.Append(c);
            }
            return sb.ToString();
        }
    }
}
