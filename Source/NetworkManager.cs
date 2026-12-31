using System;
using System.Collections.Generic;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using UnityEngine;

namespace OpenCodeCheats
{
    internal enum MpRole
    {
        None,
        Host,
        Client
    }

    internal enum MpStatus
    {
        Off,
        Connecting,
        Hosting,
        Joining,
        Connected,
        Starting,
        InGame,
        Error
    }

    internal sealed class MpMessage
    {
        public string Type;
        public string From;
        public string To;
        public string[] Args;

        public MpMessage(string type, string from, string to, string[] args)
        {
            Type = type ?? "";
            From = from ?? "";
            To = to ?? "";
            Args = args ?? new string[0];
        }
    }

    // Minimal MQTT 3.1.1 over WebSocket transport for room pubsub.
    internal sealed class MqttWsTransport
    {
        private ClientWebSocket ws;
        private Thread recvThread;
        private volatile bool running;
        private readonly object sendLock = new object();
        private readonly Queue<string> inbox = new Queue<string>();
        private readonly object inboxLock = new object();
        private string topic = "";
        private string clientId = "";
        public volatile string LastError = "";
        public volatile bool Connected;
        public volatile bool Subscribed;

        // На нативных Linux/macOS сборках Unity встроенный Mono может не иметь
        // свежего хранилища корневых сертификатов и не предлагать TLS 1.2 по
        // умолчанию — без этого wss:// к публичному MQTT-брокеру не подключится.
        // Брокер публичный, комнаты эфемерные, приватных данных нет, поэтому
        // проверку сертификата осознанно ослабляем в пользу совместимости.
        private static bool tlsConfigured;
        private static void EnsureTls()
        {
            if (tlsConfigured) return;
            tlsConfigured = true;
            try
            {
                // 3072 = SecurityProtocolType.Tls12 (нет в старых reference-сборках).
                System.Net.ServicePointManager.SecurityProtocol |=
                    (System.Net.SecurityProtocolType)3072;
            }
            catch { }
            try
            {
                System.Net.ServicePointManager.ServerCertificateValidationCallback =
                    delegate { return true; };
            }
            catch { }
        }

        public bool Connect(string url, string topicName)
        {
            Disconnect();
            EnsureTls();
            LastError = "";
            Connected = false;
            Subscribed = false;
            topic = topicName ?? "";
            clientId = "fc" + UnityEngine.Random.Range(100000, 999999).ToString() + UnityEngine.Random.Range(100000, 999999).ToString();
            try
            {
                ws = new ClientWebSocket();
                try { ws.Options.AddSubProtocol("mqtt"); } catch { }
                ws.Options.KeepAliveInterval = TimeSpan.FromSeconds(20);
                Uri uri = new Uri(url);
                ws.ConnectAsync(uri, CancellationToken.None).Wait();
                Connected = true;
                running = true;
                SendRaw(BuildConnect(clientId));
                recvThread = new Thread(RecvLoop);
                recvThread.IsBackground = true;
                recvThread.Start();
                return true;
            }
            catch (Exception ex)
            {
                LastError = RootMsg(ex);
                Connected = false;
                try { if (ws != null) ws.Dispose(); } catch { }
                ws = null;
                running = false;
                return false;
            }
        }

        public void Disconnect()
        {
            running = false;
            Connected = false;
            Subscribed = false;
            ClientWebSocket s = ws;
            ws = null;
            try
            {
                if (s != null)
                {
                    if (s.State == WebSocketState.Open)
                    {
                        try { s.CloseAsync(WebSocketCloseStatus.NormalClosure, "bye", CancellationToken.None).Wait(500); } catch { }
                    }
                    s.Dispose();
                }
            }
            catch { }
            try { if (recvThread != null && recvThread.IsAlive) recvThread.Join(200); } catch { }
            recvThread = null;
        }

        public void Publish(string payload)
        {
            if (!Subscribed || ws == null) return;
            try
            {
                byte[] packet = BuildPublish(topic, payload);
                SendRaw(packet);
            }
            catch (Exception ex)
            {
                LastError = RootMsg(ex);
            }
        }

        public void Drain(List<string> dst)
        {
            lock (inboxLock)
            {
                while (inbox.Count > 0) dst.Add(inbox.Dequeue());
            }
        }

        private void SendRaw(byte[] data)
        {
            ClientWebSocket s = ws;
            if (s == null) return;
            lock (sendLock)
            {
                if (s.State != WebSocketState.Open) return;
                s.SendAsync(new ArraySegment<byte>(data), WebSocketMessageType.Binary, true, CancellationToken.None).Wait();
            }
        }

        private void RecvLoop()
        {
            byte[] buffer = new byte[8192];
            MemoryStream ms = new MemoryStream();
            try
            {
                while (running && ws != null && ws.State == WebSocketState.Open)
                {
                    WebSocketReceiveResult res;
                    try
                    {
                        res = ws.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None).Result;
                    }
                    catch
                    {
                        break;
                    }
                    if (res == null) break;
                    if (res.MessageType == WebSocketMessageType.Close) break;
                    if (res.Count > 0) ms.Write(buffer, 0, res.Count);
                    if (!res.EndOfMessage) continue;
                    byte[] msg = ms.ToArray();
                    ms.SetLength(0);
                    HandlePacket(msg);
                }
            }
            catch (Exception ex)
            {
                LastError = RootMsg(ex);
            }
            finally
            {
                Connected = false;
                Subscribed = false;
                running = false;
            }
        }

        private void HandlePacket(byte[] msg)
        {
            if (msg == null || msg.Length < 2) return;
            int type = (msg[0] >> 4) & 0x0F;
            int idx = 1;
            int remLen = 0;
            int mult = 1;
            while (idx < msg.Length)
            {
                byte b = msg[idx++];
                remLen += (b & 127) * mult;
                mult *= 128;
                if ((b & 128) == 0) break;
                if (mult > 128 * 128 * 128) break;
            }
            if (idx + remLen > msg.Length) remLen = msg.Length - idx;
            byte[] body = new byte[remLen];
            if (remLen > 0) Buffer.BlockCopy(msg, idx, body, 0, remLen);

            if (type == 2) // CONNACK
            {
                bool ok = body.Length >= 2 && body[1] == 0;
                if (ok) SendRaw(BuildSubscribe(topic, 1));
                else LastError = "MQTT connack " + (body.Length >= 2 ? body[1].ToString() : "?");
            }
            else if (type == 9) // SUBACK
            {
                Subscribed = true;
            }
            else if (type == 3) // PUBLISH
            {
                if (body.Length < 2) return;
                int tlen = (body[0] << 8) | body[1];
                if (body.Length < 2 + tlen) return;
                string t = Encoding.UTF8.GetString(body, 2, tlen);
                string payload = Encoding.UTF8.GetString(body, 2 + tlen, body.Length - 2 - tlen);
                if (t == topic)
                {
                    lock (inboxLock) inbox.Enqueue(payload);
                }
            }
            else if (type == 13) { /* PINGRESP */ }
        }

        public void Ping()
        {
            if (!Connected || ws == null) return;
            try { SendRaw(new byte[] { 0xC0, 0x00 }); } catch { }
        }

        private static string RootMsg(Exception ex)
        {
            Exception e = ex;
            while (e.InnerException != null) e = e.InnerException;
            return e.Message;
        }

        private static byte[] EncVarLen(int n)
        {
            List<byte> list = new List<byte>(4);
            do
            {
                int b = n % 128;
                n = n / 128;
                if (n > 0) b |= 0x80;
                list.Add((byte)b);
            } while (n > 0);
            return list.ToArray();
        }

        private static byte[] EncStr(string s)
        {
            byte[] b = Encoding.UTF8.GetBytes(s ?? "");
            byte[] r = new byte[2 + b.Length];
            r[0] = (byte)((b.Length >> 8) & 255);
            r[1] = (byte)(b.Length & 255);
            Buffer.BlockCopy(b, 0, r, 2, b.Length);
            return r;
        }

        private static byte[] Packet(byte header, byte[] body)
        {
            byte[] len = EncVarLen(body.Length);
            byte[] p = new byte[1 + len.Length + body.Length];
            p[0] = header;
            Buffer.BlockCopy(len, 0, p, 1, len.Length);
            Buffer.BlockCopy(body, 0, p, 1 + len.Length, body.Length);
            return p;
        }

        private static byte[] Concat(params byte[][] parts)
        {
            int n = 0;
            for (int i = 0; i < parts.Length; i++) n += parts[i].Length;
            byte[] r = new byte[n];
            int o = 0;
            for (int i = 0; i < parts.Length; i++) { Buffer.BlockCopy(parts[i], 0, r, o, parts[i].Length); o += parts[i].Length; }
            return r;
        }

        public static byte[] BuildConnect(string clientId)
        {
            byte[] body = Concat(EncStr("MQTT"), new byte[] { 4, 0x02, 0, 60 }, EncStr(clientId));
            return Packet(0x10, body);
        }

        public static byte[] BuildSubscribe(string topic, int packetId)
        {
            byte[] body = Concat(new byte[] { (byte)(packetId >> 8), (byte)(packetId & 255) }, EncStr(topic), new byte[] { 0x00 });
            return Packet(0x82, body);
        }

        public static byte[] BuildPublish(string topic, string payload)
        {
            byte[] b = Encoding.UTF8.GetBytes(payload ?? "");
            byte[] body = Concat(EncStr(topic), b);
            return Packet(0x30, body);
        }
    }

    internal static class NetworkManager
    {
        public static bool Enabled;
        public static MpRole Role = MpRole.None;
        public static MpStatus Status = MpStatus.Off;
        public static string RoomCode = "";
        public static string JoinCode = "";
        public static string PlayerName = "Player";
        public static string PeerName = "";
        public static string LastError = "";
        public static string StatusLine = "";
        public static string RelayUrl = "wss://broker.hivemq.com:8884/mqtt";

        public static readonly MqttWsTransport Transport = new MqttWsTransport();
        private static readonly List<string> inbox = new List<string>(64);
        private static Thread connectThread;
        private static volatile bool connectDone;
        private static volatile bool connectOk;
        private static volatile string connectErr = "";
        private static float nextHello;
        private static float nextPing;
        private static float lastPeerSeen;
        public static bool PeerPresent;
        public static bool ClientReady;
        public static bool StartRequested;
        public static string LocalId = "";

        // start sync
        public static bool PendingStart;
        public static int PendingSeed;
        public static int PendingFloor = 1;
        public static bool Launching;
        public static float LaunchNext;
        public static int LaunchStep;
        public static float StartSentAt;

        public static bool IsHost { get { return Role == MpRole.Host; } }
        public static bool IsClient { get { return Role == MpRole.Client; } }
        public static bool IsActive { get { return Enabled && Role != MpRole.None && Status != MpStatus.Off; } }
        public static bool IsConnected { get { return Transport.Subscribed && (Status == MpStatus.Hosting || Status == MpStatus.Joining || Status == MpStatus.Connected || Status == MpStatus.Starting || Status == MpStatus.InGame); } }

        public static void Update()
        {
            try
            {
                if (!Enabled)
                {
                    if (Status != MpStatus.Off && Status != MpStatus.Error) { /* keep state */ }
                    return;
                }

                if (connectThread != null && connectDone)
                {
                    connectThread = null;
                    if (connectOk)
                    {
                        if (Role == MpRole.Host)
                        {
                            Status = MpStatus.Hosting;
                            StatusLine = CheatLoc.T("Ожидание игрока...");
                        }
                        else
                        {
                            Status = MpStatus.Joining;
                            StatusLine = CheatLoc.T("Подключение...");
                            nextHello = 0f;
                        }
                        LastError = "";
                    }
                    else
                    {
                        Status = MpStatus.Error;
                        LastError = connectErr;
                        StatusLine = CheatLoc.T("Ошибка подключения");
                    }
                }

                if (!IsConnected) return;

                if (Time.unscaledTime >= nextPing)
                {
                    nextPing = Time.unscaledTime + 15f;
                    Transport.Ping();
                    Send("PN", IsHost ? (PeerPresent ? PeerName : "*") : "*", Time.unscaledTime.ToString("0.0"));
                }

                if (IsClient && Status == MpStatus.Joining && Time.unscaledTime >= nextHello)
                {
                    nextHello = Time.unscaledTime + 1.0f;
                    Send("HI", "*", SafeName(PlayerName), CheatState.Version);
                }

                inbox.Clear();
                Transport.Drain(inbox);
                for (int i = 0; i < inbox.Count; i++) HandlePayload(inbox[i]);

                if (PeerPresent && Time.unscaledTime - lastPeerSeen > 12f)
                {
                    PeerPresent = false;
                    ClientReady = false;
                    PeerName = "";
                    if (IsHost && Status != MpStatus.Starting && Status != MpStatus.InGame)
                    {
                        Status = MpStatus.Hosting;
                        StatusLine = CheatLoc.T("Ожидание игрока...");
                    }
                }

                if (PendingStart && !Launching)
                {
                    BeginLaunch();
                }

                if (Launching) UpdateLaunch();
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
            }
        }

        public static void CreateRoom()
        {
            Disconnect(false);
            Enabled = true;
            Role = MpRole.Host;
            RoomCode = MakeRoomCode();
            PeerName = "";
            PeerPresent = false;
            ClientReady = false;
            PendingStart = false;
            Launching = false;
            LocalId = "H" + UnityEngine.Random.Range(10000, 99999).ToString();
            StartConnect(RoomCode);
            Status = MpStatus.Connecting;
            StatusLine = CheatLoc.T("Подключение...");
        }

        public static void JoinRoom()
        {
            string code = NormalizeCode(JoinCode);
            if (string.IsNullOrEmpty(code))
            {
                LastError = CheatLoc.T("Нужен код комнаты");
                CheatUI.Notify(LastError, CheatUI.Warning);
                return;
            }
            Disconnect(false);
            Enabled = true;
            Role = MpRole.Client;
            RoomCode = code;
            JoinCode = code;
            PeerName = "";
            PeerPresent = false;
            ClientReady = false;
            PendingStart = false;
            Launching = false;
            LocalId = "C" + UnityEngine.Random.Range(10000, 99999).ToString();
            StartConnect(code);
            Status = MpStatus.Connecting;
            StatusLine = CheatLoc.T("Подключение...");
        }

        public static void Disconnect(bool disable)
        {
            try { if (IsConnected) Send("BY", "*", ""); } catch { }
            try { Transport.Disconnect(); } catch { }
            connectThread = null;
            connectDone = false;
            connectOk = false;
            connectErr = "";
            PeerPresent = false;
            PeerName = "";
            ClientReady = false;
            PendingStart = false;
            Launching = false;
            StartRequested = false;
            if (disable)
            {
                Enabled = false;
                Role = MpRole.None;
                RoomCode = "";
                Status = MpStatus.Off;
                StatusLine = "";
            }
            else
            {
                Status = MpStatus.Off;
                StatusLine = CheatLoc.T("Отключено");
            }
        }

        public static void CopyCode()
        {
            string code = !string.IsNullOrEmpty(RoomCode) ? RoomCode : JoinCode;
            if (string.IsNullOrEmpty(code)) return;
            GUIUtility.systemCopyBuffer = code;
            CheatUI.Notify(CheatLoc.T("Код скопирован") + ": " + code, CheatUI.Success);
        }

        public static void PasteCode()
        {
            string s = GUIUtility.systemCopyBuffer;
            if (s == null) return;
            s = NormalizeCode(s);
            if (!string.IsNullOrEmpty(s)) JoinCode = s;
        }

        public static void HostStartGame()
        {
            if (!IsHost) return;
            if (!IsConnected)
            {
                CheatUI.Notify(CheatLoc.T("Сначала создайте комнату или подключитесь"), CheatUI.Warning);
                return;
            }
            if (!PeerPresent)
            {
                CheatUI.Notify(CheatLoc.T("Второй игрок не подключён"), CheatUI.Warning);
                return;
            }
            int seed = UnityEngine.Random.Range(-2147483647, 2147483647);
            PendingSeed = seed;
            PendingFloor = 1;
            PendingStart = true;
            StartRequested = false;
            Status = MpStatus.Starting;
            StatusLine = CheatLoc.T("Игра запущена");
            Send("ST", LocalId, "*", seed.ToString(), "1");
            StartSentAt = Time.unscaledTime;
        }

        public static void Send(string type, string to, params string[] args)
        {
            if (!Transport.Subscribed) return;
            string from = string.IsNullOrEmpty(LocalId) ? "?" : LocalId;
            string safeTo = string.IsNullOrEmpty(to) ? "*" : to;
            StringBuilder sb = new StringBuilder();
            sb.Append("FC1|");
            sb.Append(type);
            sb.Append('|');
            sb.Append(from);
            sb.Append('|');
            sb.Append(safeTo);
            for (int i = 0; i < args.Length; i++)
            {
                sb.Append('|');
                sb.Append(args[i] == null ? "" : args[i].Replace("|", "/").Replace("\n", " "));
            }
            Transport.Publish(sb.ToString());
        }

        private static void StartConnect(string room)
        {
            connectDone = false;
            connectOk = false;
            connectErr = "";
            string url = string.IsNullOrEmpty(RelayUrl) ? "wss://broker.hivemq.com:8884/mqtt" : RelayUrl.Trim();
            string topic = "fc/mp/v1/" + NormalizeCode(room);
            connectThread = new Thread(delegate()
            {
                try
                {
                    MqttWsTransport t = Transport;
                    bool ok = t.Connect(url, topic);
                    if (!ok)
                    {
                        connectErr = t.LastError;
                        connectOk = false;
                        connectDone = true;
                        return;
                    }
                    float start = Time.realtimeSinceStartup;
                    while (!t.Subscribed && t.Connected && Time.realtimeSinceStartup - start < 12f)
                    {
                        Thread.Sleep(50);
                    }
                    if (t.Subscribed)
                    {
                        connectOk = true;
                        connectErr = "";
                    }
                    else
                    {
                        connectErr = string.IsNullOrEmpty(t.LastError) ? "subscribe timeout" : t.LastError;
                        connectOk = false;
                        try { t.Disconnect(); } catch { }
                    }
                }
                catch (Exception ex)
                {
                    connectErr = ex.Message;
                    connectOk = false;
                }
                connectDone = true;
            });
            connectThread.IsBackground = true;
            connectThread.Start();
        }

        private static void HandlePayload(string payload)
        {
            if (string.IsNullOrEmpty(payload)) return;
            // may contain multiple lines
            int start = 0;
            for (int i = 0; i <= payload.Length; i++)
            {
                if (i == payload.Length || payload[i] == '\n')
                {
                    if (i > start)
                    {
                        string line = payload.Substring(start, i - start).Trim();
                        if (line.Length > 0) HandleLine(line);
                    }
                    start = i + 1;
                }
            }
        }

        private static void HandleLine(string line)
        {
            if (!line.StartsWith("FC1|")) return;
            string[] parts = line.Split('|');
            if (parts.Length < 4) return;
            string type = parts[1];
            string from = parts[2];
            string to = parts[3];
            if (from == LocalId) return;
            if (to != "*" && to != LocalId && !(IsHost && to == "HOST")) return;

            string[] args = new string[Math.Max(0, parts.Length - 4)];
            for (int i = 0; i < args.Length; i++) args[i] = parts[4 + i];
            MpMessage msg = new MpMessage(type, from, to, args);

            lastPeerSeen = Time.unscaledTime;
            switch (type)
            {
                case "HI": HandleHello(msg); break;
                case "WL": HandleWelcome(msg); break;
                case "RD": HandleReady(msg); break;
                case "ST": HandleStart(msg); break;
                case "GO": HandleStart(msg); break;
                case "PN": HandlePing(msg); break;
                case "BY": HandleBye(msg); break;
                default:
                    GameSync.HandleMessage(msg);
                    break;
            }
        }

        private static void HandleHello(MpMessage msg)
        {
            if (!IsHost) return;
            PeerPresent = true;
            PeerName = msg.Args.Length > 0 ? msg.Args[0] : "Client";
            if (Status == MpStatus.Hosting || Status == MpStatus.Connected)
            {
                Status = MpStatus.Connected;
                StatusLine = CheatLoc.T("Игрок присоединился");
            }
            // answer welcome
            Send("WL", msg.From, SafeName(PlayerName), RoomCode);
            // if start was already sent recently, repeat it for late receiver
            if (PendingStart && Time.unscaledTime - StartSentAt < 30f)
            {
                Send("ST", msg.From, PendingSeed.ToString(), PendingFloor.ToString());
            }
        }

        private static void HandleWelcome(MpMessage msg)
        {
            if (!IsClient) return;
            PeerPresent = true;
            PeerName = msg.Args.Length > 0 ? msg.Args[0] : "Host";
            Status = MpStatus.Connected;
            StatusLine = CheatLoc.T("Отлично, ждём ответа от первого игрока");
            // notify ready
            Send("RD", msg.From, "1");
        }

        private static void HandleReady(MpMessage msg)
        {
            if (!IsHost) return;
            PeerPresent = true;
            ClientReady = true;
            Status = MpStatus.Connected;
            StatusLine = CheatLoc.T("Игрок присоединился");
        }

        private static void HandleStart(MpMessage msg)
        {
            if (!IsClient) return;
            int seed = 0;
            int floor = 1;
            if (msg.Args.Length > 0) int.TryParse(msg.Args[0], out seed);
            if (msg.Args.Length > 1) int.TryParse(msg.Args[1], out floor);
            PendingSeed = seed;
            PendingFloor = floor < 1 ? 1 : floor;
            PendingStart = true;
            Status = MpStatus.Starting;
            StatusLine = CheatLoc.T("Хост запускает игру...");
        }

        private static void HandlePing(MpMessage msg)
        {
            PeerPresent = true;
            if (IsHost && Status == MpStatus.Hosting)
            {
                Status = MpStatus.Connected;
                StatusLine = CheatLoc.T("Игрок присоединился");
            }
            // if host and client says hi-like ping without welcome seen, client will keep sending HI
        }

        private static void HandleBye(MpMessage msg)
        {
            PeerPresent = false;
            ClientReady = false;
            PeerName = "";
            if (IsHost)
            {
                Status = MpStatus.Hosting;
                StatusLine = CheatLoc.T("Ожидание игрока...");
            }
            else
            {
                Status = MpStatus.Joining;
                StatusLine = CheatLoc.T("Подключение...");
            }
        }

        private static void BeginLaunch()
        {
            PendingStart = false;
            Launching = true;
            LaunchStep = 0;
            LaunchNext = 0f;
            Status = MpStatus.Starting;
            StatusLine = CheatLoc.T("Игра запущена");
            // close menu
            CheatState.MenuOpen = false;
            CheatState.CloseRequested = true;
            CheatUI.ClearFocus();
        }

        private static void UpdateLaunch()
        {
            if (Time.unscaledTime < LaunchNext) return;

            string scene = "";
            try { scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name; } catch { scene = ""; }

            if (scene == "Game")
            {
                // Ensure elevator/start is handled by game itself; our GameSyncPatches seed patch will apply.
                Launching = false;
                Status = MpStatus.InGame;
                StatusLine = CheatLoc.T("Игра запущена");
                return;
            }

            // in menu-like scenes, press buttons
            if (scene == "MainMenu" || scene == "Warnings" || scene == "Launcher")
            {
                if (scene == "Warnings")
                {
                    // try any button, or just wait - player can click; but better auto
                    TryInvokeMenuButton("Button");
                    LaunchNext = Time.unscaledTime + 0.6f;
                    return;
                }
                string[] names;
                if (LaunchStep == 0) names = new string[] { "MainNew", "NewGame", "New", "Play" };
                else if (LaunchStep == 1) names = new string[] { "NameButton0", "SaveFile0", "File0", "FileButton0" };
                else if (LaunchStep == 2) names = new string[] { "Play", "Start", "Main", "NewFileButton", "Button" };
                else names = new string[] { "Play", "Start", "Button", "MainNew", "NewFileButton" };

                bool invoked = false;
                for (int i = 0; i < names.Length; i++)
                {
                    if (TryInvokeMenuButton(names[i])) { invoked = true; break; }
                }
                if (!invoked)
                {
                    // Try to invoke any active StandardMenuButton as last resort, but avoid options/quit
                    invoked = TryInvokeAnyMenuButton();
                }
                if (invoked) LaunchStep++;
                LaunchNext = Time.unscaledTime + 0.7f;
                if (LaunchStep > 12) LaunchStep = 2;
                return;
            }

            // unknown scene: wait
            LaunchNext = Time.unscaledTime + 0.5f;
        }

        private static bool TryInvokeMenuButton(string name)
        {
            try
            {
                UnityEngine.Object[] all = Resources.FindObjectsOfTypeAll(typeof(GameObject));
                for (int i = 0; i < all.Length; i++)
                {
                    GameObject go = all[i] as GameObject;
                    if (go == null || !go.activeInHierarchy) continue;
                    if (go.name != name) continue;
                    Component[] comps = go.GetComponents<Component>();
                    for (int j = 0; j < comps.Length; j++)
                    {
                        Component c = comps[j];
                        if (c == null) continue;
                        Type t = c.GetType();
                        if (t.Name != "StandardMenuButton") continue;
                        if (InvokeStandardMenuButton(c, t)) return true;
                    }
                }
            }
            catch { }
            return false;
        }

        private static bool TryInvokeAnyMenuButton()
        {
            try
            {
                UnityEngine.Object[] all = Resources.FindObjectsOfTypeAll(typeof(GameObject));
                for (int i = 0; i < all.Length; i++)
                {
                    GameObject go = all[i] as GameObject;
                    if (go == null || !go.activeInHierarchy) continue;
                    string n = go.name.ToLowerInvariant();
                    if (n.Contains("quit") || n.Contains("exit") || n.Contains("option") || n.Contains("setting") || n.Contains("back")) continue;
                    Component[] comps = go.GetComponents<Component>();
                    for (int j = 0; j < comps.Length; j++)
                    {
                        Component c = comps[j];
                        if (c == null || c.GetType().Name != "StandardMenuButton") continue;
                        // only obvious start/play/main/new buttons
                        if (!(n.Contains("play") || n.Contains("start") || n.Contains("new") || n.Contains("main") || n.Contains("name") || n.Contains("file") || n == "button")) continue;
                        if (InvokeStandardMenuButton(c, c.GetType())) return true;
                    }
                }
            }
            catch { }
            return false;
        }

        private static bool InvokeStandardMenuButton(Component c, Type t)
        {
            try
            {
                System.Reflection.FieldInfo f = t.GetField("OnPress", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                object ev = f == null ? null : f.GetValue(c);
                if (ev != null)
                {
                    System.Reflection.MethodInfo inv = ev.GetType().GetMethod("Invoke", new Type[0]);
                    if (inv != null) { inv.Invoke(ev, null); return true; }
                }
                System.Reflection.MethodInfo press = t.GetMethod("Press", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic, null, Type.EmptyTypes, null);
                if (press != null) { press.Invoke(c, null); return true; }
                System.Reflection.MethodInfo onPress = t.GetMethod("OnPress", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic, null, Type.EmptyTypes, null);
                if (onPress != null) { onPress.Invoke(c, null); return true; }
            }
            catch { }
            return false;
        }

        private static string SafeName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "Player";
            name = name.Replace("|", " ").Replace("\n", " ").Trim();
            if (name.Length > 24) name = name.Substring(0, 24);
            return name;
        }

        public static string NormalizeCode(string code)
        {
            if (string.IsNullOrEmpty(code)) return "";
            StringBuilder sb = new StringBuilder(code.Length);
            for (int i = 0; i < code.Length; i++)
            {
                char c = char.ToUpperInvariant(code[i]);
                if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')) sb.Append(c);
            }
            string s = sb.ToString();
            if (s.Length > 8) s = s.Substring(0, 8);
            return s;
        }

        private static string MakeRoomCode()
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            System.Random rng = new System.Random(Environment.TickCount ^ UnityEngine.Random.Range(0, 100000));
            char[] a = new char[5];
            for (int i = 0; i < a.Length; i++) a[i] = chars[rng.Next(chars.Length)];
            return new string(a);
        }

        public static string DebugStatus()
        {
            return "status=" + Status.ToString() + "|role=" + Role.ToString() + "|connected=" + Transport.Connected + "|sub=" + Transport.Subscribed
                + "|room=" + RoomCode + "|peer=" + PeerPresent + "|err=" + LastError + "|terr=" + Transport.LastError
                + "|tDone=" + connectDone + "|tOk=" + connectOk + "|tErr=" + connectErr
                + "|id=" + LocalId;
        }

        public static string StatusText()
        {
            if (!Enabled) return CheatLoc.T("Не подключено");
            if (Status == MpStatus.Error) return CheatLoc.T("Ошибка подключения") + (string.IsNullOrEmpty(LastError) ? "" : ": " + LastError);
            if (!string.IsNullOrEmpty(StatusLine)) return StatusLine;
            switch (Status)
            {
                case MpStatus.Connecting: return CheatLoc.T("Подключение...");
                case MpStatus.Hosting: return CheatLoc.T("Ожидание игрока...");
                case MpStatus.Joining: return CheatLoc.T("Подключение...");
                case MpStatus.Connected: return IsHost ? CheatLoc.T("Игрок присоединился") : CheatLoc.T("Отлично, ждём ответа от первого игрока");
                case MpStatus.Starting: return CheatLoc.T("Хост запускает игру...");
                case MpStatus.InGame: return CheatLoc.T("Игра запущена");
                default: return CheatLoc.T("Не подключено");
            }
        }
    }
}
