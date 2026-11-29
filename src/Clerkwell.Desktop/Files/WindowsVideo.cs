using System.Runtime.Versioning;
using Clerkwell.Desktop.ViewModels;
using Clerkwell.Tools.Recording;

namespace Clerkwell.Desktop.Files;

/// <summary>The recording screen's video work, done by Windows' Media Foundation through Clerkwell.Tools.</summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsVideo : IVideoTools
{
    public TimeSpan Length(string path) => VideoFile.Length(path);

    public RecordingFrame? FrameAt(string path, TimeSpan at) =>
        VideoFile.FrameAt(path, at) is { } frame ? new RecordingFrame(frame.Pixels, frame.Width, frame.Height) : null;

    public void Trim(string path, string output, TimeSpan start, TimeSpan end) =>
        VideoFile.Trim(path, output, start, end, Clerkwell.Core.Tools.Recordings.FramesPerSecond);
}
