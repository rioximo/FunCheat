using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using UnityEngine;

namespace OpenCodeCheats
{
    // Обновление через публичный репозиторий GitHub. Никаких токенов и
    // сторонних зависимостей: читаем обычный текстовый manifest по HTTPS.
    public static class CheatUpdate
    {
        public const string Owner = "rioximo";
        public const string Repo = "FunCheat";
        public const string Branch = "main";
        public const string ManifestUrl = "https://raw.githubusercontent.com/rioximo/FunCheat/main/update.txt";
        public const string PageUrl = "https://github.com/rioximo/FunCheat";
        public const string DllName = "FunCheat.dll";
        public const string PendingName = "FunCheat.dll.new";
        public const string ScriptName = "apply_update.cmd";

        private const int TimeoutMs = 12000;
        private const long MaxDllBytes = 64L * 1024L * 1024L;

        static CheatUpdate()
        {
            try
            {
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; // TLS 1.2
                ServicePointManager.Expect100Continue = false;
            }
            catch (Exception)
            {
            }
        }

        public static void Startup()
        {
            try
            {
                string dir = PluginDir();
                string pending = Path.Combine(dir, PendingName);
                if (File.Exists(pending))
                {
                    if (ScheduleApply(dir, pending))
                    {
                        CheatState.UpdateScheduled = true;
                        CheatState.UpdateStatus = "Ожидает перезапуска";
                    }
                }
            }
            catch (Exception ex)
            {
                CheatState.UpdateStatus = "Ошибка обновления: " + Short(ex.Message);
            }
        }

        public static void Check()
        {
            if (CheatState.UpdateBusy) return;
            CheatState.UpdateBusy = true;
            CheatState.UpdateStatus = "Проверка обновлений...";
            Thread thread = new Thread(CheckThread);
            thread.IsBackground = true;
            thread.Start();
        }

        public static void Install()
        {
            if (CheatState.UpdateBusy || CheatState.UpdateScheduled) return;
            if (!CheatState.UpdateAvailable || string.IsNullOrEmpty(CheatState.DownloadUrl))
            {
                CheatState.UpdateStatus = "Сначала проверьте обновления";
                return;
            }
            if (!IsAllowedUrl(CheatState.DownloadUrl))
            {
                CheatState.UpdateStatus = "Ссылка на DLL не доверена";
                return;
            }

            CheatState.UpdateBusy = true;
            CheatState.UpdateStatus = "Скачивание обновления...";
            Thread thread = new Thread(InstallThread);
            thread.IsBackground = true;
            thread.Start();
        }

        public static void OpenPage()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(PageUrl);
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                CheatState.UpdateStatus = "Не удалось открыть страницу: " + Short(ex.Message);
            }
        }

        // Используется и сетевым кодом, и тестами: protocol version|url|notes.
        public static void ApplyCompactManifest(string compact)
        {
            if (string.IsNullOrEmpty(compact))
            {
                ResetResult();
                return;
            }
            string[] parts = compact.Split('|');
            string version = parts.Length > 0 ? parts[0] : "";
            string url = parts.Length > 1 ? parts[1] : "";
            string notes = parts.Length > 2 ? parts[2] : "";
            ApplyManifest("version=" + version + "\nurl=" + url + "\nnotes=" + notes);
        }

        public static void ApplyManifest(string text)
        {
            string version = "";
            string url = "";
            string notes = "";
            if (!string.IsNullOrEmpty(text))
            {
                if (text.Length > 0 && text[0] == '\uFEFF') text = text.Substring(1);
                string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    if (line.StartsWith("version=", StringComparison.OrdinalIgnoreCase))
                    {
                        version = line.Substring(8).Trim();
                    }
                    else if (line.StartsWith("url=", StringComparison.OrdinalIgnoreCase))
                    {
                        url = line.Substring(4).Trim();
                    }
                    else if (line.StartsWith("notes=", StringComparison.OrdinalIgnoreCase))
                    {
                        notes = line.Substring(6).Trim();
                    }
                }
            }

            CheatState.LatestVersion = version;
            CheatState.DownloadUrl = url;
            CheatState.UpdateNotes = notes;
            int cmp = CompareVersions(version, CheatState.Version);
            bool trusted = IsAllowedUrl(url);
            CheatState.UpdateAvailable = cmp > 0 && trusted;
            if (cmp > 0 && !trusted)
            {
                CheatState.UpdateStatus = "Доступна версия " + version + ", но ссылка не доверена";
            }
            else if (cmp > 0)
            {
                CheatState.UpdateStatus = "Доступна версия " + version;
            }
            else if (cmp < 0)
            {
                CheatState.UpdateStatus = "Локальная сборка новее репозитория";
            }
            else
            {
                CheatState.UpdateStatus = "Актуальная версия";
            }
        }

        public static int CompareVersions(string left, string right)
        {
            string[] a = NormalizeVersion(left).Split('.');
            string[] b = NormalizeVersion(right).Split('.');
            int count = Math.Max(a.Length, b.Length);
            for (int i = 0; i < count; i++)
            {
                int av = i < a.Length ? ParsePart(a[i]) : 0;
                int bv = i < b.Length ? ParsePart(b[i]) : 0;
                if (av != bv) return av < bv ? -1 : 1;
            }
            return 0;
        }

        public static bool IsAllowedUrl(string url)
        {
            if (string.IsNullOrEmpty(url)) return false;
            string prefix = "https://raw.githubusercontent.com/";
            if (!url.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return false;
            string rest = url.Substring(prefix.Length);
            // Репозиторий переехал с s49712165-hash на rioximo; старые ссылки
            // GitHub по-прежнему отдаёт, поэтому принимаем обоих владельцев.
            string head = Owner + "/" + Repo + "/";
            if (rest.StartsWith(head, StringComparison.OrdinalIgnoreCase)) return true;
            string legacyHead = "s49712165-hash/" + Repo + "/";
            return rest.StartsWith(legacyHead, StringComparison.OrdinalIgnoreCase);
        }

        public static string UrlStatus()
        {
            return IsAllowedUrl(CheatState.DownloadUrl) ? "1" : "0";
        }

        public static string SampleUrl()
        {
            return "https://raw.githubusercontent.com/" + Owner + "/" + Repo + "/" + Branch + "/Build/" + DllName;
        }

        private static void ResetResult()
        {
            CheatState.LatestVersion = "";
            CheatState.DownloadUrl = "";
            CheatState.UpdateNotes = "";
            CheatState.UpdateAvailable = false;
            CheatState.UpdateStatus = "не проверялось";
        }

        private static string NormalizeVersion(string value)
        {
            if (string.IsNullOrEmpty(value)) return "0";
            string s = value.Trim();
            if (s.Length > 0 && (s[0] == 'v' || s[0] == 'V')) s = s.Substring(1);
            int i = 0;
            while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.')) i++;
            return i == 0 ? "0" : s.Substring(0, i);
        }

        private static int ParsePart(string value)
        {
            int result;
            return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out result) ? result : 0;
        }

        private static void CheckThread()
        {
            try
            {
                string text = DownloadText(ManifestUrl);
                ApplyManifest(text);
            }
            catch (Exception ex)
            {
                CheatState.LatestVersion = "";
                CheatState.DownloadUrl = "";
                CheatState.UpdateNotes = "";
                CheatState.UpdateAvailable = false;
                CheatState.UpdateStatus = "Ошибка проверки: " + Short(ex.Message);
            }
            finally
            {
                CheatState.UpdateBusy = false;
            }
        }

        private static void InstallThread()
        {
            try
            {
                byte[] data = Download(CheatState.DownloadUrl);
                if (data.Length < 1024 || data.Length > MaxDllBytes)
                {
                    throw new InvalidDataException("размер DLL вне допустимого диапазона");
                }
                if (data[0] != (byte)'M' || data[1] != (byte)'Z')
                {
                    throw new InvalidDataException("файл не является DLL");
                }

                string dir = PluginDir();
                string pending = Path.Combine(dir, PendingName);
                File.WriteAllBytes(pending, data);
                if (!ScheduleApply(dir, pending))
                {
                    throw new IOException("не удалось запустить установщик");
                }
                CheatState.UpdateScheduled = true;
                CheatState.UpdateStatus = "Скачано. Применится после перезапуска игры.";
            }
            catch (Exception ex)
            {
                CheatState.UpdateStatus = "Ошибка скачивания: " + Short(ex.Message);
            }
            finally
            {
                CheatState.UpdateBusy = false;
            }
        }

        private static string DownloadText(string url)
        {
            byte[] data = Download(url);
            return new UTF8Encoding(false).GetString(data);
        }

        private static byte[] Download(string url)
        {
            if (!string.IsNullOrEmpty(url) && url.StartsWith("https://raw.githubusercontent.com/", StringComparison.OrdinalIgnoreCase))
            {
                url += (url.IndexOf('?') >= 0 ? "&" : "?") + "oc=" + DateTime.UtcNow.Ticks;
            }
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
            request.Timeout = TimeoutMs;
            request.ReadWriteTimeout = TimeoutMs;
            request.AllowAutoRedirect = true;
            request.KeepAlive = false;
            request.UserAgent = "OpenCodeCheatMenu/" + CheatState.Version;
            request.Accept = "*/*";

            using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
            {
                if (response.StatusCode != HttpStatusCode.OK)
                {
                    throw new IOException("HTTP " + (int)response.StatusCode);
                }
                using (Stream stream = response.GetResponseStream())
                {
                    if (stream == null) throw new IOException("пустой ответ сервера");
                    using (MemoryStream memory = new MemoryStream())
                    {
                        byte[] buffer = new byte[8192];
                        int read;
                        long total = 0;
                        while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
                        {
                            total += read;
                            if (total > 4L * 1024L * 1024L)
                            {
                                throw new IOException("слишком большой ответ");
                            }
                            memory.Write(buffer, 0, read);
                        }
                        return memory.ToArray();
                    }
                }
            }
        }

        private static bool ScheduleApply(string dir, string pending)
        {
            string dll = Path.Combine(dir, DllName);
            string backup = dll + ".bak";
            string script = Path.Combine(dir, ScriptName);

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("@echo off");
            sb.AppendLine("setlocal");
            sb.AppendLine("set \"dst=" + dll + "\"");
            sb.AppendLine("set \"src=" + pending + "\"");
            sb.AppendLine("set \"bak=" + backup + "\"");
            sb.AppendLine("if not exist \"%src%\" (del \"%~f0\" >nul 2>&1 & exit /b 0)");
            sb.AppendLine(":wait");
            sb.AppendLine("tasklist /FI \"IMAGENAME eq BALDI.exe\" /NH | find /I \"BALDI.exe\" >nul");
            sb.AppendLine("if not errorlevel 1 (ping -n 2 127.0.0.1 >nul & goto wait)");
            sb.AppendLine("ping -n 2 127.0.0.1 >nul");
            sb.AppendLine("copy /Y \"%dst%\" \"%bak%\" >nul 2>&1");
            sb.AppendLine("copy /Y \"%src%\" \"%dst%\" >nul 2>&1");
            sb.AppendLine("if errorlevel 1 goto rollback");
            sb.AppendLine("del \"%src%\" >nul 2>&1");
            sb.AppendLine("del \"%bak%\" >nul 2>&1");
            sb.AppendLine("del \"%~f0\" >nul 2>&1");
            sb.AppendLine("exit /b 0");
            sb.AppendLine(":rollback");
            sb.AppendLine("copy /Y \"%bak%\" \"%dst%\" >nul 2>&1");
            sb.AppendLine("del \"%~f0\" >nul 2>&1");
            sb.AppendLine("exit /b 1");

            File.WriteAllText(script, sb.ToString(), new UTF8Encoding(false));

            ProcessStartInfo psi = new ProcessStartInfo("cmd.exe");
            psi.Arguments = "/c \"" + script + "\"";
            psi.CreateNoWindow = true;
            psi.UseShellExecute = false;
            psi.WindowStyle = ProcessWindowStyle.Hidden;
            Process.Start(psi);
            return true;
        }

        private static string PluginDir()
        {
            try
            {
                string location = System.Reflection.Assembly.GetExecutingAssembly().Location;
                if (!string.IsNullOrEmpty(location))
                {
                    return Path.GetDirectoryName(Path.GetFullPath(location));
                }
            }
            catch (Exception)
            {
            }
            return BepInEx.Paths.PluginPath;
        }

        private static string Short(string message)
        {
            if (string.IsNullOrEmpty(message)) return "без деталей";
            message = message.Replace("\r", " ").Replace("\n", " ");
            return message.Length > 90 ? message.Substring(0, 90) : message;
        }
    }
}
