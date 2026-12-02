// Doble del contrato 4.1.2: estas pruebas no ejecutan un motor de audio nativo.
using System.Windows.Input;

namespace Microsoft.Maui.Controls
{
    public class Command(Action action) : ICommand
    {
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => action();
    }
    public class Command<T>(Action<T?> action) : ICommand
    {
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => action((T?)parameter);
    }
}

namespace CommunityToolkit.Maui.Core
{
    public enum MediaElementState { None, Opening, Buffering, Playing, Paused, Stopped, Failed }
}
namespace CommunityToolkit.Maui.Core.Primitives
{
    public sealed class MediaFailedEventArgs(string message) : EventArgs { public string ErrorMessage => message; }
    public sealed class MediaStateChangedEventArgs : EventArgs { }
    public sealed class MediaPositionChangedEventArgs(TimeSpan position) : EventArgs { public TimeSpan Position => position; }
}
namespace CommunityToolkit.Maui.Views
{
    using Core;
    using Core.Primitives;

    public sealed record MediaSource(string Resource)
    {
        public static MediaSource FromResource(string resource) => new(resource);
        public static MediaSource FromFile(string path) => new("file:" + path);
    }

    public sealed class MediaElement
    {
        private MediaSource? source;
        public MediaSource? Source { get => source; set { source = value; SetState(MediaElementState.Opening); } }
        public double Volume { get; set; }
        public bool ShouldMute { get; set; }
        public string MetadataTitle { get; set; } = string.Empty;
        public string MetadataArtist { get; set; } = string.Empty;
        public TimeSpan Duration { get; private set; }
        public MediaElementState CurrentState { get; private set; }
        public int PlayCalls { get; private set; }
        public int SeekCalls { get; private set; }
        public TimeSpan LastSeek { get; private set; }
        public event EventHandler? MediaOpened;
        public event EventHandler? MediaEnded;
        public event EventHandler<MediaFailedEventArgs>? MediaFailed;
        public event EventHandler<MediaStateChangedEventArgs>? StateChanged;
        public event EventHandler<MediaPositionChangedEventArgs>? PositionChanged;

        public void Play() { PlayCalls++; SetState(MediaElementState.Playing); }
        public void Pause() => SetState(MediaElementState.Paused);
        public void Stop() { StopCalls++; SetState(MediaElementState.Stopped); }
        public int StopCalls { get; private set; }
        public void Open() { Duration = TimeSpan.FromSeconds(30); MediaOpened?.Invoke(this, EventArgs.Empty); }
        public void End() { SetState(MediaElementState.Stopped); MediaEnded?.Invoke(this, EventArgs.Empty); }
        public void Fail() { SetState(MediaElementState.Failed); MediaFailed?.Invoke(this, new("Invalid MP3")); }
        public void Tick(double seconds) => PositionChanged?.Invoke(this, new(TimeSpan.FromSeconds(seconds)));
        public Task SeekTo(TimeSpan position) { SeekCalls++; LastSeek = position; return Task.CompletedTask; }
        private void SetState(MediaElementState state) { CurrentState = state; StateChanged?.Invoke(this, new()); }
    }
}
