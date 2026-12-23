using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text;
using System.Threading.Tasks;
using PinkMode.Models;
using Windows.Media.Control;
using Windows.Storage.Streams;

namespace PinkMode.Services
{
    public class MediaSnapshot
    {
        public bool HasSession { get; set; }
        public bool IsPlaying { get; set; }
        public string SourceApp { get; set; } = string.Empty;
        public string Title { get; set; } = "No song playing";
        public string Artist { get; set; } = "Play Spotify or media to start";
        public double PositionSeconds { get; set; }
        public double DurationSeconds { get; set; }
        public int ProgressPercent { get; set; }
        public bool HasCoverArt { get; set; }
        public string CoverPath { get; set; } = string.Empty;
    }

    /// <summary>
    /// Reads real Windows 11 SMTC (GlobalSystemMediaTransportControls) metadata — supports Spotify Desktop,
    /// Spotify Store, Chrome, YouTube Music, Edge, and VLC with zero third-party downloads and zero fake data.
    /// </summary>
    public class MediaBridgeService
    {
        private const byte VK_MEDIA_NEXT_TRACK = 0xB0;
        private const byte VK_MEDIA_PREV_TRACK = 0xB1;
        private const byte VK_MEDIA_PLAY_PAUSE = 0xB3;
        private const uint KEYEVENTF_KEYUP = 0x0002;

        private readonly ILogger _logger;
        private string _lastTrackKey = string.Empty;

        [DllImport("user32.dll")]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        public MediaBridgeService(ILogger logger = null)
        {
            _logger = logger;
        }

        public MediaSnapshot QueryAndSync(AppConfig config)
        {
            var snap = new MediaSnapshot();
            try
            {
                snap = QueryCurrentSessionAsync(config).GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                _logger?.Warn("Media", "SMTC query failed: " + ex.Message);
            }

            try
            {
                WriteRainmeterMediaFiles(config, snap);
            }
            catch (Exception ex)
            {
                _logger?.Warn("Media", "Could not write media.txt for Rainmeter: " + ex.Message);
            }

            return snap;
        }

        public bool ExecuteMediaCommand(string action)
        {
            string normalized = (action ?? string.Empty).Trim().ToLowerInvariant();
            try
            {
                bool handled = ExecuteSmtcCommandAsync(normalized).GetAwaiter().GetResult();
                if (handled)
                {
                    return true;
                }
            }
            catch { }

            // Honest native Windows media key fallback (works even if SMTC session doesn't expose TryTogglePlayPause)
            byte vk = 0;
            if (normalized == "playpause") vk = VK_MEDIA_PLAY_PAUSE;
            else if (normalized == "next") vk = VK_MEDIA_NEXT_TRACK;
            else if (normalized == "prev" || normalized == "previous") vk = VK_MEDIA_PREV_TRACK;

            if (vk != 0)
            {
                keybd_event(vk, 0, 0, UIntPtr.Zero);
                keybd_event(vk, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
                return true;
            }
            return false;
        }

        private async Task<GlobalSystemMediaTransportControlsSession> PickPreferredSessionAsync()
        {
            var mgr = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            if (mgr == null) return null;

            var sessions = mgr.GetSessions();
            if (sessions != null && sessions.Count > 0)
            {
                // Prefer active Spotify session when available, otherwise currently playing session, otherwise Windows default
                var spotify = sessions.FirstOrDefault(s =>
                    s.SourceAppUserModelId != null &&
                    s.SourceAppUserModelId.IndexOf("spotify", StringComparison.OrdinalIgnoreCase) >= 0);
                if (spotify != null)
                {
                    var pb = spotify.GetPlaybackInfo();
                    if (pb != null && pb.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing)
                    {
                        return spotify;
                    }
                }

                var playing = sessions.FirstOrDefault(s =>
                {
                    var pb = s.GetPlaybackInfo();
                    return pb != null && pb.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
                });
                if (playing != null) return playing;

                if (spotify != null) return spotify;
            }

            return mgr.GetCurrentSession();
        }

        private async Task<bool> ExecuteSmtcCommandAsync(string action)
        {
            var session = await PickPreferredSessionAsync();
            if (session == null) return false;

            if (action == "playpause") return await session.TryTogglePlayPauseAsync();
            if (action == "next") return await session.TrySkipNextAsync();
            if (action == "prev" || action == "previous") return await session.TrySkipPreviousAsync();
            return false;
        }

        private async Task<MediaSnapshot> QueryCurrentSessionAsync(AppConfig config)
        {
            var snap = new MediaSnapshot();
            var session = await PickPreferredSessionAsync();
            if (session == null)
            {
                return snap;
            }

            var props = await session.TryGetMediaPropertiesAsync();
            if (props == null)
            {
                return snap;
            }

            snap.HasSession = true;
            snap.SourceApp = session.SourceAppUserModelId ?? string.Empty;
            snap.Title = string.IsNullOrWhiteSpace(props.Title) ? "Unknown track" : props.Title.Trim();
            snap.Artist = string.IsNullOrWhiteSpace(props.Artist) ? (string.IsNullOrWhiteSpace(props.AlbumArtist) ? FriendlySourceName(snap.SourceApp) : props.AlbumArtist.Trim()) : props.Artist.Trim();

            var playback = session.GetPlaybackInfo();
            snap.IsPlaying = playback != null && playback.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;

            var timeline = session.GetTimelineProperties();
            if (timeline != null)
            {
                double total = (timeline.EndTime - timeline.StartTime).TotalSeconds;
                double pos = (timeline.Position - timeline.StartTime).TotalSeconds;
                if (total > 0)
                {
                    snap.DurationSeconds = total;
                    snap.PositionSeconds = Math.Max(0, Math.Min(total, pos));
                    snap.ProgressPercent = (int)Math.Round((snap.PositionSeconds / total) * 100.0);
                }
            }

            // Extract real album art ONLY when the track actually changes (minimal disk/CPU overhead!)
            string resourcesDir = GetResourcesDir(config);
            string coverPath = Path.Combine(resourcesDir, "cover.png");
            string trackKey = snap.Title + "|" + snap.Artist;

            if (props.Thumbnail != null && (!string.Equals(trackKey, _lastTrackKey, StringComparison.Ordinal) || !File.Exists(coverPath)))
            {
                try
                {
                    if (!Directory.Exists(resourcesDir)) Directory.CreateDirectory(resourcesDir);
                    using (IRandomAccessStreamWithContentType stream = await props.Thumbnail.OpenReadAsync())
                    using (var netStream = stream.AsStreamForRead())
                    {
                        string tempPath = coverPath + ".tmp";
                        using (var fs = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
                        {
                            await netStream.CopyToAsync(fs);
                        }
                        if (File.Exists(coverPath)) File.Delete(coverPath);
                        File.Move(tempPath, coverPath);
                    }
                    _lastTrackKey = trackKey;
                    snap.HasCoverArt = true;
                    snap.CoverPath = coverPath;
                }
                catch
                {
                    snap.HasCoverArt = false;
                }
            }
            else if (props.Thumbnail != null && File.Exists(coverPath))
            {
                snap.HasCoverArt = true;
                snap.CoverPath = coverPath;
            }
            else if (props.Thumbnail == null && !string.Equals(trackKey, _lastTrackKey, StringComparison.Ordinal))
            {
                _lastTrackKey = trackKey;
                try { if (File.Exists(coverPath)) File.Delete(coverPath); } catch { }
            }

            return snap;
        }

        private static string GetResourcesDir(AppConfig config)
        {
            string skinsDir = config?.RainmeterSkinsDirectory;
            if (string.IsNullOrWhiteSpace(skinsDir))
            {
                skinsDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Rainmeter", "Skins");
            }
            return Path.Combine(skinsDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar), "PinkPrincess", "@Resources");
        }

        private static void WriteRainmeterMediaFiles(AppConfig config, MediaSnapshot snap)
        {
            string resDir = GetResourcesDir(config);
            if (!Directory.Exists(resDir)) return;

            string mediaPath = Path.Combine(resDir, "media.txt");
            var lines = new[]
            {
                "active=" + (snap.HasSession ? "1" : "0"),
                "playing=" + (snap.IsPlaying ? "1" : "0"),
                "title=" + SanitizeLine(snap.Title),
                "artist=" + SanitizeLine(snap.Artist),
                "source=" + SanitizeLine(FriendlySourceName(snap.SourceApp)),
                "pos=" + FormatTime(snap.PositionSeconds),
                "dur=" + FormatTime(snap.DurationSeconds),
                "pct=" + snap.ProgressPercent,
                "cover=" + (snap.HasCoverArt ? "1" : "0")
            };

            string temp = mediaPath + ".tmp";
            File.WriteAllText(temp, string.Join("\n", lines) + "\n", new UTF8Encoding(false));
            if (File.Exists(mediaPath))
            {
                try { File.Replace(temp, mediaPath, null); }
                catch { File.Copy(temp, mediaPath, true); File.Delete(temp); }
            }
            else
            {
                File.Move(temp, mediaPath);
            }
        }

        private static string SanitizeLine(string text)
        {
            return (text ?? string.Empty).Replace("\r", " ").Replace("\n", " ").Trim();
        }

        private static string FormatTime(double seconds)
        {
            if (seconds <= 0) return "0:00";
            var ts = TimeSpan.FromSeconds(seconds);
            return ts.TotalHours >= 1
                ? string.Format("{0}:{1:00}:{2:00}", (int)ts.TotalHours, ts.Minutes, ts.Seconds)
                : string.Format("{0}:{1:00}", ts.Minutes, ts.Seconds);
        }

        private static string FriendlySourceName(string appId)
        {
            if (string.IsNullOrWhiteSpace(appId)) return "Windows Media";
            if (appId.IndexOf("spotify", StringComparison.OrdinalIgnoreCase) >= 0) return "Spotify";
            if (appId.IndexOf("chrome", StringComparison.OrdinalIgnoreCase) >= 0) return "Chrome";
            if (appId.IndexOf("msedge", StringComparison.OrdinalIgnoreCase) >= 0) return "Edge";
            if (appId.IndexOf("vlc", StringComparison.OrdinalIgnoreCase) >= 0) return "VLC";
            return "Media";
        }
    }
}
