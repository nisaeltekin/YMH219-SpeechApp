using System.Text;

namespace SpeechApp
{
    // Dönüştürülen metni ve zaman damgalı sonuçları .txt dosyasına kaydeder
    public static class TranscriptFile
    {
        // Hata olursa istisna fırlatır; Form yakalayıp kullanıcıya gösterir
        public static void Save(string path, string text, IEnumerable<RecognitionEntry> entries)
        {
            using StreamWriter writer = new StreamWriter(path, false, Encoding.UTF8);
            writer.WriteLine("KONUŞMADAN METNE DÖNÜŞTÜRÜLEN METİN");
            writer.WriteLine($"Kayıt zamanı: {DateTime.Now:dd.MM.yyyy HH:mm:ss}");
            writer.WriteLine(new string('-', 60));
            writer.WriteLine(text.Trim());
            writer.WriteLine();
            writer.WriteLine("ZAMAN DAMGALI SONUÇLAR");
            writer.WriteLine(new string('-', 60));

            foreach (RecognitionEntry entry in entries)
            {
                writer.WriteLine(entry.ToString());
            }
        }
    }
}