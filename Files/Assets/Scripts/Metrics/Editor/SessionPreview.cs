using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using UnityEditor;
using UnityEngine;

namespace VRCommunityReintegration.Metrics.EditorTools
{
    // Local simulator only. No listener is included in Android builds.
    internal static class SessionPreview
    {
        private const string Url = "http://127.0.0.1:8765/";
        private static Bridge active;
        private static double nextRefresh;
        private static bool previousBackground;

        [MenuItem("Virtually Local/Open session dashboard")]
        private static void Open()
        {
            if (!EditorApplication.isPlaying || SessionMetrics.Instance == null)
            {
                Debug.LogWarning("Enter Play Mode in Main Hub before opening the dashboard.");
                return;
            }
            if (active == null)
            {
                try
                {
                    string page = File.ReadAllText(Path.Combine(Application.dataPath,
                        "Scripts/Metrics/Editor/Dashboard.html"));
                    active = new Bridge(page);
                }
                catch (Exception e)
                {
                    Debug.LogError("Cannot start local preview. " + e.Message);
                    return;
                }
                previousBackground = Application.runInBackground;
                Application.runInBackground = true;
                EditorApplication.update += Tick;
                EditorApplication.playModeStateChanged += ModeChanged;
                AssemblyReloadEvents.beforeAssemblyReload += Close;
                nextRefresh = 0;
                Tick();
            }
            Application.OpenURL(Url + "#" + active.token);
        }

        private static void ModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode) Close();
        }

        [MenuItem("Virtually Local/Stop session dashboard")]
        private static void Close()
        {
            EditorApplication.update -= Tick;
            EditorApplication.playModeStateChanged -= ModeChanged;
            AssemblyReloadEvents.beforeAssemblyReload -= Close;
            if (active != null) Application.runInBackground = previousBackground;
            active?.listener.Close();
            active = null;
        }

        [Serializable]
        private class Snapshot
        {
            public int run;
            public string state, level;
            public float elapsed, paused, turns, total;
            public string[] events, marketRows, route;
            public string wallet, spending;
            public int revisits;
            public bool overLimit;
            public Row[] attempts;
        }

        [Serializable]
        private class Row
        {
            public string traffic, outcome, score;
            public float wait, duration;
            public bool pressed, deviated;
        }

        // Only this main-thread callback can access Unity objects.
        private static void Tick()
        {
            var s = SessionMetrics.Instance;
            if (s == null || !EditorApplication.isPlaying) { Close(); return; }
            if (active.commands.TryDequeue(out string command))
            {
                var parts = command.Split('/');
                if (parts.Length == 3 && parts[0] == s.RunId.ToString() && parts[1] == s.State.ToString())
                {
                    switch (parts[2])
                    {
                        case "pause": s.PauseSession(); break;
                        case "resume": s.ResumeSession(); break;
                        case "turn": s.BeginTurn(); break;
                        case "finishTurn":
                            if (!GuidedTurnPreview.OwnsTurn) s.FinishTurn();
                            break;
                        case "end": s.EndSession(); break;
                        default:
                            if ((s.HasEnded || s.State == AssessmentState.Ready) &&
                                Enum.TryParse(parts[2], out Difficulty level) && Enum.IsDefined(typeof(Difficulty), level))
                                s.StartWithLevel(level);
                            break;
                    }
                }
                nextRefresh = 0;
            }
            if (EditorApplication.timeSinceStartup < nextRefresh) return;
            nextRefresh = EditorApplication.timeSinceStartup + 0.25;
            active.json = JsonUtility.ToJson(new Snapshot
            {
                run = s.RunId, state = s.State.ToString(), level = s.Level.ToString(),
                elapsed = s.ElapsedSeconds, paused = s.PausedSeconds, turns = s.TurnSeconds, total = s.TotalSeconds,
                marketRows = s.Market?.Review() ?? Array.Empty<string>(),
                wallet = MarketSession.Money(s.Market?.Balance ?? MarketSession.Wallet),
                spending = MarketSession.Money(s.Market?.Spent ?? 0),
                revisits = s.Market?.Revisits ?? 0, overLimit = s.Market?.OverLimit ?? false,
                route = s.Events.Where(e => e.Type == MetricType.Navigation)
                    .Select(e => e.ToString()).ToArray(),
                events = s.Events.Reverse().Take(50).Select(e => e.ToString()).ToArray(),
                attempts = s.Attempts.Reverse().Select(a => new Row
                {
                    traffic = a.traffic.ToString(), outcome = a.outcome.ToString(), pressed = a.pressed,
                    wait = a.wait, duration = a.duration, deviated = a.deviated,
                    score = a.Score?.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) ?? "—"
                }).ToArray()
            });
        }

        private sealed class Bridge
        {
            internal readonly HttpListener listener = new HttpListener();
            internal readonly string token = Guid.NewGuid().ToString("N");
            internal readonly ConcurrentQueue<string> commands = new ConcurrentQueue<string>();
            internal volatile string json = "{}";
            private readonly string page;

            internal Bridge(string html)
            {
                page = html;
                listener.Prefixes.Add(Url);
                try
                {
                    listener.Start();
                    new Thread(Serve) { IsBackground = true }.Start();
                }
                catch { listener.Close(); throw; }
            }

            private void Serve()
            {
                while (listener.IsListening)
                {
                    try
                    {
                        var context = listener.GetContext();
                        using var response = context.Response;
                        var request = context.Request;
                        string path = request.Url.AbsolutePath;
                        string body;
                        response.Headers["Cache-Control"] = "no-store";
                        response.Headers["X-Frame-Options"] = "DENY";
                        response.ContentType = "application/json; charset=utf-8";
                        if (request.Headers["Host"] != "127.0.0.1:8765")
                        { response.StatusCode = 403; continue; }
                        if (path == "/" && request.HttpMethod == "GET")
                        {
                            body = page;
                            response.ContentType = "text/html; charset=utf-8";
                        }
                        else if (request.Headers["X-Preview"] != token)
                        { response.StatusCode = 403; continue; }
                        else if (request.HttpMethod == "GET" && path == "/state") body = json;
                        else if (request.HttpMethod == "POST" && path.StartsWith("/cmd/") &&
                                 path.Length < 80 && commands.Count < 8)
                        {
                            commands.Enqueue(path.Substring(5));
                            body = "{}";
                        }
                        else { response.StatusCode = 400; continue; }
                        byte[] bytes = Encoding.UTF8.GetBytes(body);
                        response.ContentLength64 = bytes.Length;
                        response.OutputStream.Write(bytes, 0, bytes.Length);
                    }
                    catch (ObjectDisposedException) { return; }
                    catch (HttpListenerException) { if (!listener.IsListening) return; }
                    catch (IOException) { /* Browser tab closed. */ }
                }
            }
        }
    }
}
