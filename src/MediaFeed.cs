using System;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.Media.Control;
using Windows.Storage.Streams;

internal sealed class MediaFeed
{
    GlobalSystemMediaTransportControlsSessionManager manager;
    string lastTrack;

    static Task<T> Read<T>(IAsyncOperation<T> operation)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        operation.Completed = (op, status) => {
            try { completion.TrySetResult(op.GetResults()); }
            catch (Exception error) { completion.TrySetException(error); }
        };
        return completion.Task;
    }

    internal async Task Update(Action<string, object> send)
    {
        if (manager == null) manager = await Read(GlobalSystemMediaTransportControlsSessionManager.RequestAsync());
        var session = manager.GetCurrentSession();
        if (session == null) {
            lastTrack = null;
            send("Playback", new { state = 2 });
            return;
        }
        var track = await Read(session.TryGetMediaPropertiesAsync());
        var key = string.Join("\n", session.SourceAppUserModelId, track.Title, track.Artist, track.AlbumTitle);
        bool changed = key != lastTrack;
        if (changed) {
            send("Properties", new { title = track.Title, artist = track.Artist, albumTitle = track.AlbumTitle });
            lastTrack = key;
        }
        var playback = session.GetPlaybackInfo();
        bool playing = playback.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
        var time = session.GetTimelineProperties();
        var seconds = Math.Max(0, (time.Position - time.StartTime).TotalSeconds);
        var duration = (time.EndTime - time.StartTime).TotalSeconds;
        if (playing && duration > 0 && time.LastUpdatedTime.Year > 2000)
            seconds += Math.Max(0, (DateTimeOffset.UtcNow - time.LastUpdatedTime).TotalSeconds) * (playback.PlaybackRate ?? 1);
        send("Playback", new { state = playing ? 1 : 2 });
        if (duration > 0)
            send("Timeline", new { position = Math.Min(duration, seconds), duration = duration });
        if (changed)
        {
            // A missing cover must not leave the previous track's artwork on screen.
            string cover = "data:image/gif;base64,R0lGODlhAQABAIAAAAAAAP///ywAAAAAAQABAAACAUwAOw==";
            if (track.Thumbnail != null)
            {
                using (var stream = await Read(track.Thumbnail.OpenReadAsync()))
                {
                    if (stream.Size > 0 && stream.Size <= 3000000)
                    using (var reader = new DataReader(stream.GetInputStreamAt(0)))
                    {
                        uint count = await Read<uint>(reader.LoadAsync((uint)stream.Size));
                        var bytes = new byte[count];
                        reader.ReadBytes(bytes);
                        cover = "data:" + stream.ContentType + ";base64," + Convert.ToBase64String(bytes);
                    }
                }
            }
            send("Thumbnail", new { thumbnail = cover });
        }
    }
}
