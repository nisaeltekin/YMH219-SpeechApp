namespace SpeechApp
{
    // Zaman damgalı tek bir konuşma tanıma sonucu
    public class RecognitionEntry
    {
        public DateTime Time { get; }
        public string Text { get; }

        public RecognitionEntry(DateTime time, string text)
        {
            Time = time;
            Text = text;
        }

        public override string ToString()
        {
            return $"[{Time:HH:mm:ss}] {Text}";
        }
    }
}