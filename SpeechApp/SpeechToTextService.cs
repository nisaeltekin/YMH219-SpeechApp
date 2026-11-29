using System.Text.Json;
using NAudio.Wave;
using Vosk;

namespace SpeechApp
{
    // Mikrofondan alınan konuşmayı Vosk kütüphanesiyle metne çeviren sınıf (Speech-to-Text)
    public class SpeechToTextService : IDisposable
    {
        private const int SampleRate = 16000; // Vosk modeli 16 kHz ses bekler

        private Model? _model;
        private VoskRecognizer? _recognizer;
        private WaveInEvent? _waveIn;

        public string ModelPath { get; }
        public bool IsListening { get; private set; }

        public event Action<string>? PartialResult; // Konuşma sürerken anlık tahmin
        public event Action<string>? FinalResult;   // Tamamlanan cümle
        public event Action<float>? LevelChanged;   // Mikrofon ses seviyesi (0.0 - 1.0)
        public event Action<string?>? Stopped;      // Dinleme bitti (hata varsa mesajı)

        public SpeechToTextService(string modelPath)
        {
            ModelPath = modelPath;
            Vosk.Vosk.SetLogLevel(-1); // Kütüphanenin konsol çıktısını kapat
        }

        public bool IsModelAvailable => File.Exists(Path.Combine(ModelPath, "final.mdl"));

        // Modeli arka planda yükler (ilk seferde birkaç saniye sürer, arayüz donmasın diye)
        public Task LoadModelAsync()
        {
            if (!IsModelAvailable)
            {
                throw new SpeechServiceException("Türkçe konuşma modeli bulunamadı.\n\nBeklenen klasör:\n" + ModelPath +
                    "\n\nModel klasörünün projedeki Models klasöründe olduğundan emin olun.");
            }
            return Task.Run(LoadModel);
        }

        // Dinlemeyi başlatır. Model veya mikrofon sorunu varsa SpeechServiceException fırlatır.
        public void Start()
        {
            if (IsListening)
            {
                return;
            }

            if (!IsModelAvailable)
            {
                throw new SpeechServiceException("Türkçe konuşma modeli bulunamadı.\n\nBeklenen klasör:\n" + ModelPath +
                    "\n\nModel klasörünün projedeki Models klasöründe olduğundan emin olun.");
            }

            if (WaveInEvent.DeviceCount == 0)
            {
                throw new SpeechServiceException("Bilgisayarda mikrofon bulunamadı.\nBir mikrofon bağlayıp tekrar deneyin.");
            }

            LoadModel();
            _recognizer!.Reset();

            _waveIn = new WaveInEvent
            {
                WaveFormat = new WaveFormat(SampleRate, 16, 1), // 16 kHz, 16 bit, mono
                BufferMilliseconds = 100
            };
            _waveIn.DataAvailable += WaveIn_DataAvailable;
            _waveIn.RecordingStopped += WaveIn_RecordingStopped;

            try
            {
                _waveIn.StartRecording();
            }
            catch (NAudio.MmException ex)
            {
                _waveIn.Dispose();
                _waveIn = null;
                throw new SpeechServiceException("Mikrofona erişilemedi.\n\nWindows Ayarlar > Gizlilik ve güvenlik > Mikrofon " +
                    "bölümünden \"Masaüstü uygulamalarının mikrofonunuza erişmesine izin verin\" seçeneğini açın " +
                    "ve mikrofonun başka bir programda kullanılmadığından emin olun.\n\nAyrıntı: " + ex.Message, ex);
            }

            IsListening = true;
        }

        // Dinlemeyi durdurur; asıl temizlik RecordingStopped olayında yapılır
        public void Stop()
        {
            if (IsListening)
            {
                _waveIn?.StopRecording();
            }
        }

        public void Dispose()
        {
            if (_waveIn != null)
            {
                _waveIn.DataAvailable -= WaveIn_DataAvailable;
                _waveIn.RecordingStopped -= WaveIn_RecordingStopped;
                _waveIn.Dispose();
                _waveIn = null;
            }
            _recognizer?.Dispose();
            _model?.Dispose();
        }

        // Model ilk kullanımda bir kez yüklenir (birkaç saniye sürebilir)
        private void LoadModel()
        {
            if (_model != null)
            {
                return;
            }

            try
            {
                _model = new Model(ModelPath);
                _recognizer = new VoskRecognizer(_model, SampleRate);
            }
            catch (Exception ex)
            {
                _model = null;
                throw new SpeechServiceException("Konuşma modeli yüklenemedi. Model dosyaları eksik veya bozuk olabilir.\n\nAyrıntı: " + ex.Message, ex);
            }
        }

        // Mikrofondan her 100 ms'lik ses parçası geldiğinde çalışır (arka plan iş parçacığı)
        private void WaveIn_DataAvailable(object? sender, WaveInEventArgs e)
        {
            if (_recognizer == null)
            {
                return;
            }

            LevelChanged?.Invoke(CalculateLevel(e.Buffer, e.BytesRecorded));

            if (_recognizer.AcceptWaveform(e.Buffer, e.BytesRecorded))
            {
                string text = ReadField(_recognizer.Result(), "text");
                if (text.Length > 0)
                {
                    FinalResult?.Invoke(text);
                }
                PartialResult?.Invoke("");
            }
            else
            {
                PartialResult?.Invoke(ReadField(_recognizer.PartialResult(), "partial"));
            }
        }

        private void WaveIn_RecordingStopped(object? sender, StoppedEventArgs e)
        {
            IsListening = false;

            // Yarım kalan son cümleyi de al
            if (_recognizer != null)
            {
                string text = ReadField(_recognizer.FinalResult(), "text");
                if (text.Length > 0)
                {
                    FinalResult?.Invoke(text);
                }
            }

            if (_waveIn != null)
            {
                _waveIn.DataAvailable -= WaveIn_DataAvailable;
                _waveIn.RecordingStopped -= WaveIn_RecordingStopped;
                _waveIn.Dispose();
                _waveIn = null;
            }

            PartialResult?.Invoke("");
            LevelChanged?.Invoke(0);
            Stopped?.Invoke(e.Exception == null ? null : "Mikrofon kaydı beklenmedik şekilde durdu.\n\nAyrıntı: " + e.Exception.Message);
        }

        // Vosk sonuçları JSON gelir: {"text": "merhaba dünya"} veya {"partial": "merhaba"}
        private static string ReadField(string json, string fieldName)
        {
            try
            {
                using JsonDocument document = JsonDocument.Parse(json);
                return document.RootElement.TryGetProperty(fieldName, out JsonElement value)
                    ? (value.GetString() ?? "").Trim()
                    : "";
            }
            catch (JsonException)
            {
                return "";
            }
        }

        // 16 bitlik ses örneklerinin en yüksek değerine göre seviye (0.0 - 1.0)
        private static float CalculateLevel(byte[] buffer, int length)
        {
            int peak = 0;
            for (int i = 0; i + 1 < length; i += 2)
            {
                int sample = Math.Abs((int)BitConverter.ToInt16(buffer, i));
                if (sample > peak)
                {
                    peak = sample;
                }
            }
            return peak / 32768f;
        }
    }
}