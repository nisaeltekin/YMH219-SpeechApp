namespace SpeechApp
{
    // Ses servislerinde oluşan ve kullanıcıya anlaşılır mesajla gösterilecek hatalar
    public class SpeechServiceException : Exception
    {
        public SpeechServiceException(string message) : base(message)
        {
        }

        public SpeechServiceException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }
}