using System;
using Ruricast.Models;
using Ruricast.Services;
using Windows.Media.Playback;
using Windows.UI.Core;
using Windows.UI.ViewManagement;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace Ruricast
{
    /// <summary>
    /// Main receiver surface. UI code stays here; Miracast session handling lives in the service.
    /// </summary>
    public sealed partial class MainPage : Page
    {
        private readonly MiracastReceiverService _receiverService;
        private readonly MediaPlayer _mediaPlayer = new MediaPlayer();

        public MainPage()
        {
            InitializeComponent();

            _mediaPlayer.AutoPlay = true;
            _mediaPlayer.RealTimePlayback = true;
            _mediaPlayer.MediaOpened += OnMediaOpened;
            _mediaPlayer.MediaFailed += OnMediaFailed;

            _receiverService = new MiracastReceiverService(Dispatcher);
            _receiverService.StatusChanged += OnReceiverStatusChanged;
            _receiverService.MediaSourceReceived += OnMediaSourceReceived;

            ReceiverPlayer.SetMediaPlayer(_mediaPlayer);
            InitializeProfileSelector();
        }

        private void InitializeProfileSelector()
        {
            ProfileSelector.SelectedIndex = 0;
        }

        private async void OnListenButtonClick(object sender, RoutedEventArgs e)
        {
            ListenButton.IsEnabled = false;

            try
            {
                if (_receiverService.IsRunning)
                {
                    _receiverService.Stop();
                    _mediaPlayer.Source = null;
                }
                else
                {
                    await _receiverService.StartAsync(GetSelectedProfile());
                }
            }
            finally
            {
                ListenButton.IsEnabled = true;
            }
        }

        private async void OnProfileSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_receiverService is null)
            {
                return;
            }

            await _receiverService.SetProfileAsync(GetSelectedProfile());
        }

        private void OnFullscreenButtonClick(object sender, RoutedEventArgs e)
        {
            ApplicationView view = ApplicationView.GetForCurrentView();
            if (view.IsFullScreenMode)
            {
                view.ExitFullScreenMode();
                FullscreenButton.Content = "Fullscreen";
            }
            else if (view.TryEnterFullScreenMode())
            {
                FullscreenButton.Content = "Exit Fullscreen";
            }
        }

        private async void OnRefreshButtonClick(object sender, RoutedEventArgs e)
        {
            await _receiverService.SetProfileAsync(GetSelectedProfile());
        }

        private async void OnReceiverStatusChanged(object? sender, ReceiverStatusChangedEventArgs e)
        {
            await Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () => ApplyStatus(e.Status));
        }

        private async void OnMediaSourceReceived(object? sender, MediaSourceReceivedEventArgs e)
        {
            await Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
            {
                _mediaPlayer.Source = new MediaPlaybackItem(e.MediaSource);
                _mediaPlayer.Play();
                StatusText.Text = "Streaming    Media source received. Opening player...";
            });
        }

        private async void OnMediaOpened(MediaPlayer sender, object args)
        {
            await Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
            {
                StatusText.Text = "Streaming    Player opened Miracast media source.";
            });
        }

        private async void OnMediaFailed(MediaPlayer sender, MediaPlayerFailedEventArgs args)
        {
            await Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
            {
                StatusText.Text = $"Error    Player failed: {args.Error}    {args.ErrorMessage}";
            });
        }

        private void ApplyStatus(ReceiverStatusSnapshot status)
        {
            ListenButton.Content = _receiverService.IsRunning ? "Stop Listening" : "Start Listening";

            string stateText = status.State switch
            {
                ReceiverState.Idle => "Idle",
                ReceiverState.Starting => "Starting",
                ReceiverState.Listening => "Listening",
                ReceiverState.Connected => "Connected",
                ReceiverState.Streaming => "Streaming",
                ReceiverState.Error => "Error",
                _ => status.State.ToString()
            };

            StatusText.Text = string.IsNullOrWhiteSpace(status.Error)
                ? $"{stateText}    {status.Message}"
                : $"{stateText}    {status.Message}    {status.Error}";

            string negotiated = status.NegotiatedWidth.HasValue && status.NegotiatedHeight.HasValue
                ? $"{status.NegotiatedWidth}x{status.NegotiatedHeight} @ {FormatNegotiatedBitrate(status.NegotiatedBitrate)}"
                : "-";

            MetricsText.Text = $"Requested: {status.Profile.Description}    Negotiated: {negotiated}";
        }

        private static string FormatNegotiatedBitrate(int? bitrate)
        {
            return bitrate.HasValue && bitrate.Value > 0
                ? $"{bitrate.Value / 1_000_000.0:F1} Mbps"
                : "unknown bitrate";
        }

        private QualityProfile GetSelectedProfile()
        {
            int selectedIndex = ProfileSelector.SelectedIndex;
            if (selectedIndex >= 0 && selectedIndex < QualityProfile.Defaults.Count)
            {
                return QualityProfile.Defaults[selectedIndex];
            }

            return QualityProfile.Defaults[0];
        }
    }
}
