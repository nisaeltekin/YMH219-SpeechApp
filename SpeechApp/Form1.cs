namespace SpeechApp
{
    public partial class Form1 : Form
    {
        // Renkler
        private static readonly Color HeaderColor = Color.FromArgb(40, 44, 72);
        private static readonly Color BackgroundColor = Color.FromArgb(245, 246, 250);
        private static readonly Color GreenColor = Color.FromArgb(39, 174, 96);
        private static readonly Color RedColor = Color.FromArgb(231, 76, 60);
        private static readonly Color BlueColor = Color.FromArgb(41, 128, 185);
        private static readonly Color OrangeColor = Color.FromArgb(230, 126, 34);
        private static readonly Color GrayColor = Color.FromArgb(127, 140, 141);
        private static readonly Color DisabledColor = Color.FromArgb(205, 210, 214);

        private const string ModelFolderName = "vosk-model-small-tr-0.3";

        private readonly TextToSpeechService? _tts;       // Okuma servisi kullanılamıyorsa null
        private readonly string? _ttsError;               // Okuma servisi neden kullanılamıyor
        private readonly SpeechToTextService _stt;
        private readonly System.Windows.Forms.Timer progressTimer = new System.Windows.Forms.Timer();

        // Üst bölüm
        private readonly Panel pnlHeader = new Panel();
        private readonly Label lblActive = new Label();

        // Text-to-Speech bölümü
        private readonly GroupBox grpTts = new GroupBox();
        private readonly ComboBox cmbVoice = new ComboBox();
        private readonly TrackBar trkRate = new TrackBar();
        private readonly Label lblRateValue = new Label();
        private readonly TrackBar trkVolume = new TrackBar();
        private readonly RichTextBox rtbInput = new RichTextBox();
        private readonly Button btnSpeak = new Button();
        private readonly Button btnPause = new Button();
        private readonly Button btnStopSpeak = new Button();
        private readonly Button btnClearInput = new Button();
        private readonly Button btnSaveWav = new Button();
        private readonly ProgressBar prgSpeak = new ProgressBar();
        private readonly Label lblTtsStatus = new Label();

        // Speech-to-Text bölümü
        private readonly GroupBox grpStt = new GroupBox();
        private readonly Button btnListen = new Button();
        private readonly Button btnStopListen = new Button();
        private readonly Button btnClearResult = new Button();
        private readonly Button btnSaveText = new Button();
        private readonly ProgressBar prgMicLevel = new ProgressBar();
        private readonly Label lblPartial = new Label();
        private readonly RichTextBox rtbResult = new RichTextBox();
        private readonly ListBox lstEntries = new ListBox();
        private readonly Label lblSttStatus = new Label();

        public Form1()
        {
            InitializeComponent();
            Font = new Font("Segoe UI", 10);
            Text = "Speech App - Metin ve Ses Dönüştürücü";
            ClientSize = new Size(1160, 700);
            MinimumSize = new Size(1100, 680);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = BackgroundColor;

            // Servisleri oluştur
            try
            {
                _tts = new TextToSpeechService();
            }
            catch (SpeechServiceException ex)
            {
                _ttsError = ex.Message;
            }
            _stt = new SpeechToTextService(Path.Combine(AppContext.BaseDirectory, "Models", ModelFolderName));

            // Arayüzü oluştur
            CreateHeader();
            CreateTtsSection();
            CreateSttSection();

            TableLayoutPanel body = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(10)
            };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            body.Controls.Add(grpTts, 0, 0);
            body.Controls.Add(grpStt, 1, 0);

            Controls.Add(body);
            Controls.Add(pnlHeader);

            ConnectEvents();
            UpdateTtsUi();
            UpdateSttUi();
        }

        // ---------------- ARAYÜZ ----------------

        private void CreateHeader()
        {
            pnlHeader.Dock = DockStyle.Top;
            pnlHeader.Height = 64;
            pnlHeader.BackColor = HeaderColor;

            Label lblTitle = new Label
            {
                Text = "Speech App",
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 18),
                AutoSize = true,
                Location = new Point(16, 6)
            };
            Label lblSubtitle = new Label
            {
                Text = "Metni sesli okut (Text-to-Speech) veya konuşmanı yazıya çevir (Speech-to-Text)",
                ForeColor = Color.Silver,
                Font = new Font("Segoe UI", 9),
                AutoSize = true,
                Location = new Point(19, 40)
            };

            // Sağ üstte: o an hangi işlemin aktif olduğu
            lblActive.Dock = DockStyle.Right;
            lblActive.Width = 420;
            lblActive.TextAlign = ContentAlignment.MiddleRight;
            lblActive.Padding = new Padding(0, 0, 18, 0);
            lblActive.Font = new Font("Segoe UI", 13, FontStyle.Bold);

            pnlHeader.Controls.Add(lblTitle);
            pnlHeader.Controls.Add(lblSubtitle);
            pnlHeader.Controls.Add(lblActive);
        }

        private void CreateTtsSection()
        {
            grpTts.Text = "Metni Sese Dönüştür (Text-to-Speech)";
            grpTts.Dock = DockStyle.Fill;
            grpTts.Padding = new Padding(10, 8, 10, 10);
            grpTts.Font = new Font("Segoe UI Semibold", 10.5f);

            // Ayarlar: ses, hız, ses düzeyi
            Panel pnlSettings = new Panel { Dock = DockStyle.Top, Height = 80, Font = Font };
            pnlSettings.Controls.Add(new Label { Text = "Ses:", AutoSize = true, Location = new Point(0, 8) });
            cmbVoice.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbVoice.Bounds = new Rectangle(90, 4, 300, 28);

            pnlSettings.Controls.Add(new Label { Text = "Hız:", AutoSize = true, Location = new Point(0, 46) });
            SetupTrackBar(trkRate, new Rectangle(86, 42, 150, 30), 5, 30, 10); // 0.5x - 3.0x
            lblRateValue.AutoSize = true;
            lblRateValue.Location = new Point(240, 46);

            pnlSettings.Controls.Add(new Label { Text = "Ses düzeyi:", AutoSize = true, Location = new Point(300, 46) });
            SetupTrackBar(trkVolume, new Rectangle(380, 42, 130, 30), 0, 100, 100);

            pnlSettings.Controls.Add(cmbVoice);
            pnlSettings.Controls.Add(trkRate);
            pnlSettings.Controls.Add(lblRateValue);
            pnlSettings.Controls.Add(trkVolume);

            // Metin alanı
            rtbInput.Dock = DockStyle.Fill;
            rtbInput.Font = new Font("Segoe UI", 11);
            rtbInput.BorderStyle = BorderStyle.FixedSingle;
            rtbInput.DetectUrls = false;
            rtbInput.Text = "Merhaba! Bu uygulama yazdığınız metni sesli olarak okuyabilir. " +
                            "Okumayı istediğiniz an duraklatabilir veya durdurabilirsiniz.";

            // Düğmeler
            FlowLayoutPanel pnlButtons = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 50,
                Padding = new Padding(0, 8, 0, 0),
                WrapContents = false,
                Font = Font
            };
            StyleButton(btnSpeak, "Oku", GreenColor, 95);
            StyleButton(btnPause, "Duraklat", OrangeColor, 105);
            StyleButton(btnStopSpeak, "Durdur", RedColor, 90);
            StyleButton(btnClearInput, "Temizle", GrayColor, 90);
            StyleButton(btnSaveWav, "WAV Kaydet", BlueColor, 110);
            pnlButtons.Controls.AddRange(new Control[] { btnSpeak, btnPause, btnStopSpeak, btnClearInput, btnSaveWav });

            // İlerleme ve durum
            prgSpeak.Dock = DockStyle.Bottom;
            prgSpeak.Height = 14;
            lblTtsStatus.Dock = DockStyle.Bottom;
            lblTtsStatus.Height = 28;
            lblTtsStatus.TextAlign = ContentAlignment.MiddleLeft;
            lblTtsStatus.Font = new Font("Segoe UI", 10, FontStyle.Bold);

            grpTts.Controls.Add(rtbInput);
            grpTts.Controls.Add(prgSpeak);
            grpTts.Controls.Add(lblTtsStatus);
            grpTts.Controls.Add(pnlButtons);
            grpTts.Controls.Add(pnlSettings);
        }

        private void CreateSttSection()
        {
            grpStt.Text = "Sesi Metne Dönüştür (Speech-to-Text)";
            grpStt.Dock = DockStyle.Fill;
            grpStt.Padding = new Padding(10, 8, 10, 10);
            grpStt.Font = new Font("Segoe UI Semibold", 10.5f);

            // Düğmeler
            FlowLayoutPanel pnlButtons = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 46,
                Padding = new Padding(0, 4, 0, 0),
                WrapContents = false,
                Font = Font
            };
            StyleButton(btnListen, "Dinlemeyi Başlat", GreenColor, 150);
            StyleButton(btnStopListen, "Durdur", RedColor, 90);
            StyleButton(btnClearResult, "Temizle", GrayColor, 90);
            StyleButton(btnSaveText, "Kaydet (.txt)", BlueColor, 120);
            pnlButtons.Controls.AddRange(new Control[] { btnListen, btnStopListen, btnClearResult, btnSaveText });

            // Mikrofon seviyesi
            Panel pnlMic = new Panel { Dock = DockStyle.Top, Height = 34, Font = Font };
            pnlMic.Controls.Add(new Label { Text = "Mikrofon seviyesi:", AutoSize = true, Location = new Point(0, 8) });
            prgMicLevel.Bounds = new Rectangle(135, 9, 240, 16);
            pnlMic.Controls.Add(prgMicLevel);

            // Konuşma sürerken anlık tahmin
            lblPartial.Dock = DockStyle.Top;
            lblPartial.Height = 28;
            lblPartial.ForeColor = GrayColor;
            lblPartial.Font = new Font("Segoe UI", 10, FontStyle.Italic);
            lblPartial.TextAlign = ContentAlignment.MiddleLeft;

            // Tanınan metin
            rtbResult.Dock = DockStyle.Fill;
            rtbResult.Font = new Font("Segoe UI", 11);
            rtbResult.BorderStyle = BorderStyle.FixedSingle;
            rtbResult.DetectUrls = false;

            // Zaman damgalı sonuçlar
            Panel pnlEntries = new Panel { Dock = DockStyle.Bottom, Height = 150, Font = Font, Padding = new Padding(0, 6, 0, 0) };
            Label lblEntries = new Label { Text = "Zaman damgalı sonuçlar:", Dock = DockStyle.Top, Height = 22 };
            lstEntries.Dock = DockStyle.Fill;
            lstEntries.IntegralHeight = false;
            lstEntries.BorderStyle = BorderStyle.FixedSingle;
            pnlEntries.Controls.Add(lstEntries);
            pnlEntries.Controls.Add(lblEntries);

            lblSttStatus.Dock = DockStyle.Bottom;
            lblSttStatus.Height = 28;
            lblSttStatus.TextAlign = ContentAlignment.MiddleLeft;
            lblSttStatus.Font = new Font("Segoe UI", 10, FontStyle.Bold);

            grpStt.Controls.Add(rtbResult);
            grpStt.Controls.Add(pnlEntries);
            grpStt.Controls.Add(lblSttStatus);
            grpStt.Controls.Add(lblPartial);
            grpStt.Controls.Add(pnlMic);
            grpStt.Controls.Add(pnlButtons);
        }

        private static void SetupTrackBar(TrackBar trackBar, Rectangle bounds, int min, int max, int value)
        {
            trackBar.AutoSize = false;
            trackBar.Bounds = bounds;
            trackBar.Minimum = min;
            trackBar.Maximum = max;
            trackBar.Value = value;
            trackBar.TickStyle = TickStyle.None;
        }

        private static void StyleButton(Button button, string text, Color color, int width)
        {
            button.Text = text;
            button.Size = new Size(width, 36);
            button.Margin = new Padding(0, 0, 8, 0);
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.BackColor = color;
            button.Tag = color; // Asıl renk (pasif olunca griye dönüp geri gelebilsin)
            button.ForeColor = Color.White;
            button.Font = new Font("Segoe UI Semibold", 10);
            button.Cursor = Cursors.Hand;
        }

        // ---------------- OLAYLAR ----------------

        private void ConnectEvents()
        {
            // Okuma servisi
            if (_tts != null)
            {
                cmbVoice.Items.AddRange(_tts.VoiceNames.ToArray<object>());
                cmbVoice.SelectedIndex = Math.Max(0, _tts.SelectedVoiceIndex);
                cmbVoice.SelectedIndexChanged += (s, e) => _tts.SelectedVoiceIndex = cmbVoice.SelectedIndex;
                trkVolume.ValueChanged += (s, e) => _tts.Volume = trkVolume.Value / 100.0;
                _tts.StateChanged += () => RunOnUi(UpdateTtsUi);
            }
            trkRate.ValueChanged += (s, e) => lblRateValue.Text = $"{trkRate.Value / 10.0:0.0}x";
            lblRateValue.Text = "1.0x";

            btnSpeak.Click += BtnSpeak_Click;
            btnPause.Click += BtnPause_Click;
            btnStopSpeak.Click += (s, e) => _tts?.Stop();
            btnClearInput.Click += (s, e) =>
            {
                _tts?.Stop();
                rtbInput.Clear();
                rtbInput.Focus();
            };
            btnSaveWav.Click += BtnSaveWav_Click;

            progressTimer.Interval = 200;
            progressTimer.Tick += (s, e) => UpdateSpeakProgress();

            // Konuşma tanıma servisi (olaylar arka plan iş parçacığından gelir)
            _stt.PartialResult += text => RunOnUi(() => lblPartial.Text = text.Length > 0 ? "Duyulan: " + text + " ..." : "");
            _stt.FinalResult += text => RunOnUi(() => AddRecognizedText(text));
            _stt.LevelChanged += level => RunOnUi(() => prgMicLevel.Value = (int)(Math.Min(1f, level * 2f) * 100));
            _stt.Stopped += error => RunOnUi(() =>
            {
                UpdateSttUi();
                if (error != null)
                {
                    ShowError(error, "Mikrofon Hatası");
                }
            });

            btnListen.Click += BtnListen_Click;
            btnStopListen.Click += (s, e) => _stt.Stop();
            btnClearResult.Click += (s, e) =>
            {
                rtbResult.Clear();
                lstEntries.Items.Clear();
                lblPartial.Text = "";
                UpdateSttUi();
            };
            btnSaveText.Click += BtnSaveText_Click;
            rtbResult.TextChanged += (s, e) => UpdateSttUi();

            Shown += (s, e) =>
            {
                if (_ttsError != null)
                {
                    ShowError("Metni sese dönüştürme bölümü kullanılamıyor:\n\n" + _ttsError, "Okuma Servisi");
                }
            };
            FormClosing += (s, e) =>
            {
                _tts?.Dispose();
                _stt.Dispose();
            };
        }

        private async void BtnSpeak_Click(object? sender, EventArgs e)
        {
            if (_tts == null)
            {
                return;
            }

            string text = rtbInput.Text.Trim();
            if (text.Length == 0)
            {
                MessageBox.Show(this, "Önce okunacak bir metin yazın.", "Metin Yok",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            btnSpeak.Enabled = false;
            SetStatus(lblTtsStatus, "Ses hazırlanıyor...", GrayColor);
            try
            {
                _tts.Rate = trkRate.Value / 10.0;
                _tts.Volume = trkVolume.Value / 100.0;
                await _tts.SpeakAsync(text);
            }
            catch (SpeechServiceException ex)
            {
                ShowError(ex.Message, "Okuma Hatası");
            }
            finally
            {
                UpdateTtsUi();
            }
        }

        // Duraklat / Devam Et
        private void BtnPause_Click(object? sender, EventArgs e)
        {
            if (_tts?.State == SpeechState.Speaking)
            {
                _tts.Pause();
            }
            else if (_tts?.State == SpeechState.Paused)
            {
                _tts.Resume();
            }
        }

        private async void BtnSaveWav_Click(object? sender, EventArgs e)
        {
            string text = rtbInput.Text.Trim();
            if (_tts == null || text.Length == 0)
            {
                return;
            }

            using SaveFileDialog dialog = new SaveFileDialog
            {
                Title = "Sesi Kaydet",
                Filter = "WAV ses dosyası (*.wav)|*.wav",
                FileName = $"okunan_metin_{DateTime.Now:yyyyMMdd_HHmmss}.wav"
            };
            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            try
            {
                _tts.Rate = trkRate.Value / 10.0;
                await _tts.SaveToWaveFileAsync(text, dialog.FileName);
                SetStatus(lblTtsStatus, "Ses dosyası kaydedildi: " + Path.GetFileName(dialog.FileName), GreenColor);
            }
            catch (Exception ex) when (ex is SpeechServiceException || ex is IOException || ex is UnauthorizedAccessException)
            {
                ShowError("Ses dosyası kaydedilemedi.\n\n" + ex.Message, "Kaydetme Hatası");
            }
        }

        private async void BtnListen_Click(object? sender, EventArgs e)
        {
            btnListen.Enabled = false;
            RefreshButtonColors(btnListen);
            SetStatus(lblSttStatus, "Model yükleniyor, lütfen bekleyin...", GrayColor);

            try
            {
                await _stt.LoadModelAsync(); // İlk seferde birkaç saniye sürebilir
                _stt.Start();
            }
            catch (SpeechServiceException ex)
            {
                ShowError(ex.Message, "Konuşma Tanıma Hatası");
            }
            finally
            {
                UpdateSttUi();
            }
        }

        private void BtnSaveText_Click(object? sender, EventArgs e)
        {
            using SaveFileDialog dialog = new SaveFileDialog
            {
                Title = "Metni Kaydet",
                Filter = "Metin dosyası (*.txt)|*.txt",
                FileName = $"donusturulen_metin_{DateTime.Now:yyyyMMdd_HHmmss}.txt"
            };
            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            try
            {
                TranscriptFile.Save(dialog.FileName, rtbResult.Text, lstEntries.Items.Cast<RecognitionEntry>());
                SetStatus(lblSttStatus, "Metin kaydedildi: " + Path.GetFileName(dialog.FileName), GreenColor);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                ShowError("Dosya kaydedilemedi.\n\n" + ex.Message, "Kaydetme Hatası");
            }
        }

        // ---------------- YARDIMCI METOTLAR ----------------

        // Tanınan cümleyi metin alanına ve zaman damgalı listeye ekler
        private void AddRecognizedText(string text)
        {
            string sentence = char.ToUpper(text[0], new System.Globalization.CultureInfo("tr-TR")) + text.Substring(1) + ".";
            if (rtbResult.TextLength > 0)
            {
                rtbResult.AppendText(" ");
            }
            rtbResult.AppendText(sentence);
            rtbResult.ScrollToCaret();

            lstEntries.Items.Add(new RecognitionEntry(DateTime.Now, sentence));
            lstEntries.TopIndex = lstEntries.Items.Count - 1;
        }

        private void UpdateSpeakProgress()
        {
            if (_tts != null)
            {
                prgSpeak.Value = (int)(_tts.Progress * 100);
            }
        }

        private void UpdateTtsUi()
        {
            bool available = _tts != null;
            SpeechState state = _tts?.State ?? SpeechState.Idle;

            btnSpeak.Enabled = available && state == SpeechState.Idle;
            btnPause.Enabled = available && state != SpeechState.Idle;
            btnPause.Text = state == SpeechState.Paused ? "Devam Et" : "Duraklat";
            btnStopSpeak.Enabled = available && state != SpeechState.Idle;
            btnClearInput.Enabled = available;
            btnSaveWav.Enabled = available && state == SpeechState.Idle;
            cmbVoice.Enabled = available && state == SpeechState.Idle;
            trkRate.Enabled = available && state == SpeechState.Idle;
            trkVolume.Enabled = available;
            RefreshButtonColors(btnSpeak, btnPause, btnStopSpeak, btnClearInput, btnSaveWav);

            progressTimer.Enabled = state == SpeechState.Speaking;
            if (state == SpeechState.Idle)
            {
                prgSpeak.Value = 0;
            }

            if (!available)
            {
                SetStatus(lblTtsStatus, "Okuma servisi kullanılamıyor", RedColor);
            }
            else if (state == SpeechState.Speaking)
            {
                SetStatus(lblTtsStatus, "● Okunuyor...", GreenColor);
            }
            else if (state == SpeechState.Paused)
            {
                SetStatus(lblTtsStatus, "Duraklatıldı", OrangeColor);
            }
            else
            {
                SetStatus(lblTtsStatus, "Hazır", GrayColor);
            }

            UpdateActiveIndicator();
        }

        private void UpdateSttUi()
        {
            bool listening = _stt.IsListening;

            btnListen.Enabled = !listening;
            btnStopListen.Enabled = listening;
            btnClearResult.Enabled = rtbResult.TextLength > 0 || lstEntries.Items.Count > 0;
            btnSaveText.Enabled = !listening && rtbResult.TextLength > 0;
            RefreshButtonColors(btnListen, btnStopListen, btnClearResult, btnSaveText);

            if (listening)
            {
                SetStatus(lblSttStatus, "● Dinleniyor... Konuşmaya başlayın", RedColor);
            }
            else if (!_stt.IsModelAvailable)
            {
                SetStatus(lblSttStatus, "Türkçe konuşma modeli bulunamadı (Models klasörü)", RedColor);
            }
            else
            {
                SetStatus(lblSttStatus, "Hazır", GrayColor);
            }

            UpdateActiveIndicator();
        }

        // Başlıkta o an hangi işlemin aktif olduğunu gösterir
        private void UpdateActiveIndicator()
        {
            bool speaking = _tts?.State == SpeechState.Speaking;
            bool paused = _tts?.State == SpeechState.Paused;
            bool listening = _stt.IsListening;

            if (listening && speaking)
            {
                SetStatus(lblActive, "● OKUNUYOR + DİNLENİYOR", RedColor);
            }
            else if (listening)
            {
                SetStatus(lblActive, "● DİNLENİYOR", Color.FromArgb(255, 107, 107));
            }
            else if (speaking)
            {
                SetStatus(lblActive, "● OKUNUYOR", Color.FromArgb(46, 204, 113));
            }
            else if (paused)
            {
                SetStatus(lblActive, "OKUMA DURAKLATILDI", OrangeColor);
            }
            else
            {
                SetStatus(lblActive, "● HAZIR", Color.Gainsboro);
            }
        }

        private static void SetStatus(Label label, string text, Color color)
        {
            label.Text = text;
            label.ForeColor = color;
        }

        private static void RefreshButtonColors(params Button[] buttons)
        {
            foreach (Button button in buttons)
            {
                button.BackColor = button.Enabled ? (Color)button.Tag! : DisabledColor;
            }
        }

        // Servis olayları arka plan iş parçacığından gelebilir; arayüzü ana iş parçacığında güncelle
        private void RunOnUi(Action action)
        {
            if (IsDisposed || !IsHandleCreated)
            {
                return;
            }

            if (InvokeRequired)
            {
                BeginInvoke(action);
            }
            else
            {
                action();
            }
        }

        private void ShowError(string message, string title)
        {
            MessageBox.Show(this, message, title, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}