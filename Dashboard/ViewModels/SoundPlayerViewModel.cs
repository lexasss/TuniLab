using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;

namespace Dashboard;

public enum PlaybackType
{
    File,
    Tone
}

public class ChannelViewModel : INotifyPropertyChanged
{
    public int ChannelIndex { get; }

    public bool IsChecked
    {
        get => field;
        set
        {
            if (field == value)
                return;

            field = value;
            PropertyChanged?.Invoke(this, 
                new PropertyChangedEventArgs(nameof(IsChecked)));
            IsCheckedChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public event EventHandler? IsCheckedChanged;
    public event PropertyChangedEventHandler? PropertyChanged;

    public ChannelViewModel(int channelIndex, bool isChecked)
    {
        ChannelIndex = channelIndex;
        IsChecked = isChecked;
    }
}

public partial class SoundPlayerViewModel : ObservableObject
{
    public bool IsAvailable => _client.IsAvailable;
    [ObservableProperty]
    public partial SoundPlayer.Device[] Devices { get; set; } = [];
    [ObservableProperty]
    public partial SoundPlayer.Device? Device { get; set; }
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanTogglePlayback))]
    [NotifyPropertyChangedFor(nameof(CanUploadFile))]
    [NotifyPropertyChangedFor(nameof(CanToggleTonePlayback))]
    [NotifyPropertyChangedFor(nameof(PlayButtonText))]
    [NotifyPropertyChangedFor(nameof(PlayEachChannelButtonText))]
    public partial PlaybackType PlaybackType { get; set; }
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanTogglePlayback))]
    [NotifyPropertyChangedFor(nameof(CanUploadFile))]
    public partial string Filename { get; set; } = string.Empty;
    [ObservableProperty]
    public partial SoundPlayer.ToneType ToneType { get; set; } = 
        SoundPlayer.ToneType.Sine;
    [ObservableProperty]
    public partial double ToneFrequency { get; set; } = 440;
    [ObservableProperty]
    public partial int ToneDuration { get; set; } = 100;
    [ObservableProperty]
    public partial double ToneGain { get; set; } = 1;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanTogglePlayback))]
    [NotifyPropertyChangedFor(nameof(CanToggleTonePlayback))]
    [NotifyPropertyChangedFor(nameof(PlayButtonText))]
    public partial bool IsPlaying { get; set; } = false;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanTogglePlayback))]
    [NotifyPropertyChangedFor(nameof(CanToggleTonePlayback))]
    [NotifyPropertyChangedFor(nameof(PlayEachChannelButtonText))]
    public partial bool IsPlayingEachChannel { get; set; } = false;
    public bool CanTogglePlayback => IsAvailable && !IsPlayingEachChannel &&
        (IsPlaying || PlaybackType == PlaybackType.Tone || Filename.Length > 0) && 
        (Channels.Any(c => c.IsChecked) || PlaybackType == PlaybackType.File);
    public bool CanToggleTonePlayback => IsAvailable && !IsPlaying &&
        (IsPlayingEachChannel || PlaybackType == PlaybackType.Tone) &&
        Channels.Any(c => c.IsChecked);
    public bool CanUploadFile => IsAvailable && Filename.Length > 0;
    public string PlayButtonText => IsPlaying
        ? STOP_PLAYBACK
            : (PlaybackType == PlaybackType.File
                ? PLAY
                : PLAY_ALL_AT_ONCE);
    public string PlayEachChannelButtonText => IsPlayingEachChannel
        ? STOP_PLAYBACK
        : PLAY_EACH_SPERATELY;
    [ObservableProperty]
    public partial string Data { get; set; } = string.Empty;
    
    public ObservableCollection<ChannelViewModel> Channels { get; } = [];
    public ObservableCollection<string> Files { get; } = [];

    public SoundPlayerViewModel(
        GrpcClients.SoundPlayerClient soundPlayerClient)
    {
        _client = soundPlayerClient;
        _client.AvailabilityChanged += async (s, e) =>
        {
            Devices = _client.GetDevices().Items.ToArray();
            Device = Devices.FirstOrDefault();

            foreach (var file in await _client.GetFiles())
                Files.Add(file);

            OnPropertyChanged(nameof(IsAvailable));
            OnPropertyChanged(nameof(CanTogglePlayback));
            OnPropertyChanged(nameof(CanToggleTonePlayback));
            OnPropertyChanged(nameof(CanUploadFile));
        };
        _client.PlaybackFinished += (s, e) =>
        {
            IsPlaying = false;

            if (!IsPlayingEachChannel)
                Data = string.Empty;
        };
    }

    #region Internal

    const string PLAY = "Play";
    const string PLAY_ALL_AT_ONCE = "Play all at once";
    const string PLAY_EACH_SPERATELY = "Play each separately";
    const string STOP_PLAYBACK = "Stop";

    readonly GrpcClients.SoundPlayerClient _client;

    CancellationTokenSource? _playbackCts;

    [RelayCommand]
    private async Task Play()
    {
        if (IsPlayingEachChannel)
            return;

        if (IsPlaying)
        {
            _client.Clear();
            return;
        }

        _client.DeviceId = Device?.Id ?? string.Empty;

        if (PlaybackType == PlaybackType.File)
        {
            var file = new SoundPlayer.FileDescription
            {
                Filename = Filename
            };

            if (Channels.Any(c => c.IsChecked))
                foreach (var channel in Channels)
                    file.ChannelEnablingMap.Add(channel.IsChecked);

            IsPlaying = await _client.PlayFile(file) != null;
        }
        else
        {
            var tone = new SoundPlayer.ToneDescription {
                ToneType = ToneType,
                Frequency = ToneFrequency,
                PulseDuration = 0,
                Gain = ToneGain,
                TotalDuration = ToneDuration,
            };

            foreach (var channel in Channels)
                tone.ChannelEnablingMap.Add(channel.IsChecked);

            IsPlaying = true;
            await _client.PlayTone(tone);
        }

        Data = IsPlaying ? "playing" : "failed to start the playback";
    }


    [RelayCommand]
    private void PlayEachChannel()
    {
        if (IsPlaying)
            return;

        if (IsPlayingEachChannel)
        {
            _client.Clear();

            _playbackCts?.Cancel();
            _playbackCts = null;

            return;
        }

        _client.DeviceId = Device?.Id ?? string.Empty;

        var tone = new SoundPlayer.ToneDescription
        {
            ToneType = ToneType,
            Frequency = ToneFrequency,
            PulseDuration = 0,
            Gain = ToneGain,
            TotalDuration = ToneDuration,
        };
        
        _playbackCts = new CancellationTokenSource();
        Task.Run(async () =>
        {
            IsPlayingEachChannel = true;

            try
            {
                for (int i = 0; i < Device?.ChannelCount; i++)
                {
                    tone.ChannelEnablingMap.Clear();
                    for (int j = 0; j < Device?.ChannelCount; j++)
                    {
                        tone.ChannelEnablingMap.Add(i == j && Channels[j].IsChecked);
                    }

                    if (!tone.ChannelEnablingMap.Any(c => c))
                        continue;

                    await _client.PlayTone(tone);
                    await Task.Delay(ToneDuration + 500, _playbackCts.Token);
                }
            }
            finally
            {
                Data = string.Empty;
                IsPlayingEachChannel = false;
            }

        }, _playbackCts.Token);

        Data = "playing each channel";
    }

    [RelayCommand]
    private async Task UploadFile()
    {
        if (!System.IO.File.Exists(Filename))
        {
            MessageBox.Show("The file does not exist", App.Name, MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }
        if (Files.Contains(Filename))
        {
            MessageBox.Show("The file already uploaded", App.Name, MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        Data = "Uploading file ...";
        try
        {
            var result = await _client.UploadFile(Filename);
            if (result.Size > 0)
            {
                Filename = result.FileName;
                Files.Add(Filename);
                Data = "File uploaded successfully.";
            }
            else
            {
                throw new Exception();
            }
        }
        catch
        {
            MessageBox.Show("Failed to upload the file.", App.Name, MessageBoxButton.OK, MessageBoxImage.Error);
            Data = "Failed to upload the file.";
        }
    }

    partial void OnDeviceChanged(SoundPlayer.Device? value)
    {
        Channels.Clear();

        if (value != null)
        {
            for (int i = 0; i < value.ChannelCount; i++)
            {
                var channel = new ChannelViewModel(i, i < 2);
                channel.IsCheckedChanged += (s, e) =>
                {
                    OnPropertyChanged(nameof(CanTogglePlayback));
                };
                Channels.Add(channel);
            }

            OnPropertyChanged(nameof(CanTogglePlayback));
        }
    }

    #endregion
}
