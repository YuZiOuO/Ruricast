using System;
using System.Threading.Tasks;
using Ruricast.Models;
using Windows.ApplicationModel.Core;
using Windows.Foundation;
using Windows.Graphics;
using Windows.Media.Core;
using Windows.Media.Miracast;
using Windows.UI.Core;

namespace Ruricast.Services
{
    public sealed class MiracastReceiverService
    {
        private readonly CoreDispatcher _dispatcher;
        private MiracastReceiver? _receiver;
        private MiracastReceiverSession? _session;
        private MiracastReceiverConnection? _connection;
        private QualityProfile _profile = QualityProfile.Defaults[0];

        public MiracastReceiverService(CoreDispatcher dispatcher)
        {
            _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
        }

        public event EventHandler<ReceiverStatusChangedEventArgs>? StatusChanged;

        public event EventHandler<MediaSourceReceivedEventArgs>? MediaSourceReceived;

        public bool IsRunning => _session is not null;

        public async Task StartAsync(QualityProfile profile)
        {
            if (_session is not null)
            {
                return;
            }

            _profile = profile ?? throw new ArgumentNullException(nameof(profile));
            Emit(ReceiverState.Starting, "Starting receiver...");

            try
            {
                _receiver = new MiracastReceiver();
                _session = _receiver.CreateSession(CoreApplication.MainView);
                _session.ConnectionCreated += OnConnectionCreated;
                _session.MediaSourceCreated += OnMediaSourceCreated;
                _session.Disconnected += OnDisconnected;

                MiracastReceiverSessionStartResult result = await _session.StartAsync();
                if (result.Status == MiracastReceiverSessionStartStatus.Success)
                {
                    Emit(ReceiverState.Listening, "Listening for Miracast connections.");
                }
                else
                {
                    Stop();
                    Emit(ReceiverState.Error, $"Start failed: {result.Status}");
                }
            }
            catch (Exception ex)
            {
                Stop();
                Emit(ReceiverState.Error, "Failed to start Miracast receiver.", error: ex.Message);
            }
        }

        public void Stop()
        {
            if (_session is not null)
            {
                _session.ConnectionCreated -= OnConnectionCreated;
                _session.MediaSourceCreated -= OnMediaSourceCreated;
                _session.Disconnected -= OnDisconnected;
                _session.Dispose();
            }

            _connection = null;
            _session = null;
            _receiver = null;
            Emit(ReceiverState.Idle, "Stopped listening.");
        }

        public async Task SetProfileAsync(QualityProfile profile)
        {
            _profile = profile ?? throw new ArgumentNullException(nameof(profile));

            if (_connection is null)
            {
                Emit(IsRunning ? ReceiverState.Listening : ReceiverState.Idle, $"Selected {profile.Name}.");
                return;
            }

            await SuggestProfileAsync();
        }

        private void OnConnectionCreated(MiracastReceiverSession sender, MiracastReceiverConnectionCreatedEventArgs args)
        {
            try
            {
                _connection = args.Connection;
                Emit(ReceiverState.Connected, "Sender connected. Waiting for media source...");
            }
            catch (Exception ex)
            {
                Emit(ReceiverState.Error, "Failed to handle connection.", error: ex.Message);
            }
        }

        private void OnMediaSourceCreated(MiracastReceiverSession sender, MiracastReceiverMediaSourceCreatedEventArgs args)
        {
            Emit(ReceiverState.Streaming, "Media source created.");
            MediaSourceReceived?.Invoke(this, new MediaSourceReceivedEventArgs(args.MediaSource));
            _ = SuggestProfileAsync();
        }

        private void OnDisconnected(MiracastReceiverSession sender, MiracastReceiverDisconnectedEventArgs args)
        {
            _connection = null;
            Emit(ReceiverState.Listening, "Sender disconnected. Listening continues.");
        }

        private async Task SuggestProfileAsync()
        {
            MiracastReceiverConnection? connection = _connection;
            if (connection is null)
            {
                return;
            }

            QualityProfile profile = _profile;

            try
            {
                await RunOnUiThreadAsync(async () =>
                {
                    MiracastReceiverStreamControl? streamControl = connection.StreamControl;
                    if (streamControl is null)
                    {
                        Emit(ReceiverState.Streaming, "Stream control is not available yet.");
                        return;
                    }

                    MiracastReceiverVideoStreamSettings? settings = await streamControl.GetVideoStreamSettingsAsync();
                    if (settings is null)
                    {
                        Emit(ReceiverState.Streaming, "Video stream settings are not available yet.");
                        return;
                    }

                    settings.Size = new SizeInt32
                    {
                        Width = profile.Width,
                        Height = profile.Height
                    };
                    settings.Bitrate = profile.Bitrate;

                    await streamControl.SuggestVideoStreamSettingsAsync(settings);
                    await ReadNegotiatedSettingsOnCurrentThreadAsync(connection, ReceiverState.Connected, $"Suggested {profile.Description}.");
                });
            }
            catch (Exception ex)
            {
                Emit(ReceiverState.Streaming, $"Failed to suggest {profile.Description}.", error: ex.ToString());
            }
        }

        private async Task ReadNegotiatedSettingsOnCurrentThreadAsync(
            MiracastReceiverConnection connection,
            ReceiverState state,
            string message)
        {
            try
            {
                MiracastReceiverStreamControl? streamControl = connection.StreamControl;
                if (streamControl is null)
                {
                    Emit(state, message, error: "Stream control is not available.");
                    return;
                }

                MiracastReceiverVideoStreamSettings? negotiated = await streamControl.GetVideoStreamSettingsAsync();
                if (negotiated is null)
                {
                    Emit(state, message, error: "Video stream settings are not available.");
                    return;
                }

                Emit(state, message, negotiated.Size.Width, negotiated.Size.Height, negotiated.Bitrate);
            }
            catch (Exception ex)
            {
                Emit(state, message, error: $"Failed to read negotiated stream settings: {ex.Message}");
            }
        }

        private Task RunOnUiThreadAsync(Func<Task> action)
        {
            TaskCompletionSource<object?> completion = new TaskCompletionSource<object?>();

            _ = _dispatcher.RunAsync(CoreDispatcherPriority.Normal, async () =>
            {
                try
                {
                    await action();
                    completion.SetResult(null);
                }
                catch (Exception ex)
                {
                    completion.SetException(ex);
                }
            });

            return completion.Task;
        }

        private void Emit(
            ReceiverState state,
            string message,
            int? negotiatedWidth = null,
            int? negotiatedHeight = null,
            int? negotiatedBitrate = null,
            string? error = null)
        {
            ReceiverStatusSnapshot status = new ReceiverStatusSnapshot(
                state,
                _profile,
                negotiatedWidth,
                negotiatedHeight,
                negotiatedBitrate,
                message,
                error);

            StatusChanged?.Invoke(this, new ReceiverStatusChangedEventArgs(status));
        }
    }
}
