using System.Runtime.InteropServices;
using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.Media.SpeechSynthesis;

namespace SpeechApp
{
    // Okuma durumu
    public enum SpeechState
    {
        Idle,     // Boşta
        Speaking, // Okunuyor
        Paused    // Duraklatıldı
    }

    // Windows'un konuşma sentezleyicisiyle metni sesli okuyan sınıf (Text-to-Speech)
    public class TextToSpeechService : IDisposable
    {
        private readonly SpeechSynthesizer _synthesizer;
        private readonly MediaPlayer _player = new MediaPlayer();
        private readonly List<VoiceInformation> _voices;

        public SpeechState State { get; private set; } = SpeechState.Idle;

        public event Action? StateChanged; // Okuma durumu değişti (arka plan iş parçacığından gelebilir)

        // Kurulu ses yoksa veya Windows ses servisi kullanılamıyorsa SpeechServiceException fırlatır
        public TextToSpeechService()
        {
            try
            {
                _synthesizer = new SpeechSynthesizer();
                _voices = SpeechSynthesizer.AllVoices.ToList();
            }
            catch (Exception ex) when (ex is COMException || ex is FileNotFoundException || ex is UnauthorizedAccessException)
            {
                throw new SpeechServiceException("Windows konuşma sentezi servisi başlatılamadı.", ex);
            }

            if (_voices.Count == 0)
            {
                throw new SpeechServiceException("Bilgisayarda kurulu bir okuma sesi bulunamadı.\n" +
                    "Ayarlar > Zaman ve dil > Konuşma bölümünden bir ses ekleyebilirsiniz.");
            }

            // Varsa Türkçe sesi varsayılan yap
            VoiceInformation? turkish = _voices.FirstOrDefault(v => v.Language.StartsWith("tr", StringComparison.OrdinalIgnoreCase));
            if (turkish != null)
            {
                _synthesizer.Voice = turkish;
            }

            _player.MediaEnded += (s, e) => SetState(SpeechState.Idle);
            _player.MediaFailed += (s, e) => SetState(SpeechState.Idle);
        }

        // Ses listesi: "Microsoft Tolga (tr-TR)" gibi
        public List<string> VoiceNames => _voices.Select(v => $"{v.DisplayName} ({v.Language})").ToList();

        public int SelectedVoiceIndex
        {
            get => _voices.FindIndex(v => v.Id == _synthesizer.Voice.Id);
            set
            {
                if (value >= 0 && value < _voices.Count)
                {
                    _synthesizer.Voice = _voices[value];
                }
            }
        }

        // Okuma hızı: 0.5 (yavaş) - 3.0 (hızlı), 1.0 normal
        public double Rate
        {
            get => _synthesizer.Options.SpeakingRate;
            set => _synthesizer.Options.SpeakingRate = Math.Clamp(value, 0.5, 3.0);
        }

        // Ses düzeyi: 0.0 - 1.0
        public double Volume
        {
            get => _player.Volume;
            set => _player.Volume = Math.Clamp(value, 0.0, 1.0);
        }

        // Okumanın ne kadarının tamamlandığı (0.0 - 1.0)
        public double Progress
        {
            get
            {
                MediaPlaybackSession session = _player.PlaybackSession;
                double total = session.NaturalDuration.TotalSeconds;
                return total > 0 ? Math.Clamp(session.Position.TotalSeconds / total, 0, 1) : 0;
            }
        }

        // Metni sese çevirip okumaya başlar
        public async Task SpeakAsync(string text)
        {
            Stop();
            SpeechSynthesisStream stream = await SynthesizeAsync(text);
            _player.Source = MediaSource.CreateFromStream(stream, stream.ContentType);
            _player.Play();
            SetState(SpeechState.Speaking);
        }

        public void Pause()
        {
            if (State == SpeechState.Speaking)
            {
                _player.Pause();
                SetState(SpeechState.Paused);
            }
        }

        public void Resume()
        {
            if (State == SpeechState.Paused)
            {
                _player.Play();
                SetState(SpeechState.Speaking);
            }
        }

        public void Stop()
        {
            if (State == SpeechState.Idle)
            {
                return;
            }

            _player.Pause();
            _player.Source = null;
            SetState(SpeechState.Idle);
        }

        // Metni okumadan doğrudan .wav ses dosyasına kaydeder
        public async Task SaveToWaveFileAsync(string text, string path)
        {
            SpeechSynthesisStream stream = await SynthesizeAsync(text);
            using Stream input = stream.AsStreamForRead();
            using FileStream output = File.Create(path);
            await input.CopyToAsync(output);
        }

        public void Dispose()
        {
            _player.Dispose();
            _synthesizer.Dispose();
        }

        private async Task<SpeechSynthesisStream> SynthesizeAsync(string text)
        {
            try
            {
                return await _synthesizer.SynthesizeTextToStreamAsync(text);
            }
            catch (Exception ex) when (ex is COMException || ex is ArgumentException || ex is UnauthorizedAccessException)
            {
                throw new SpeechServiceException("Metin sese dönüştürülemedi.\n\nAyrıntı: " + ex.Message, ex);
            }
        }

        private void SetState(SpeechState state)
        {
            State = state;
            StateChanged?.Invoke();
        }
    }
}