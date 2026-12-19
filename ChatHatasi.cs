namespace YMH219_Chatbot;

/// <summary>
/// ChatServisi içinde oluşan hataları kullanıcıya anlaşılır bir mesajla iletmek için kullanılır.
/// </summary>
public class ChatHatasi : Exception
{
    public ChatHatasi(string mesaj, Exception? ic = null) : base(mesaj, ic) { }
}
