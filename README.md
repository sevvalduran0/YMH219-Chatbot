# YMH219-Chatbot

Nesne Tabanlı Programlama (YMH 219) ek uygulama ödevi: Büyük bir dil modeli (LLM) ile sohbet eden Windows Forms uygulaması.

**Öğrenci:** Şevval Duran – **Öğrenci No:** 240541088

## Kullanılan Teknolojiler
- C# / .NET 8, Windows Forms (Visual Studio)
- `HttpClient` ile POST isteği, `async/await`
- `System.Text.Json` (serileştirme / çözümleme) – ek NuGet paketi gerekmez
- **Model:** Yerel çalışan [Ollama](https://ollama.com) (ücretsiz, API anahtarı gerekmez). Varsayılan model: `llama3.2`

## Kurulum ve Çalıştırma
1. [Ollama](https://ollama.com/download) kurun ve çalıştığından emin olun.
2. Terminalde modeli indirin: `ollama pull llama3.2`
3. Bu depoyu klonlayın: `git clone https://github.com/sevvalduran0/YMH219-Chatbot.git`
4. `YMH219-Chatbot.csproj` dosyasını Visual Studio ile açın ve **F5** ile çalıştırın.

## Temel Özellikler
- Mesaj yazıp gönderme (Enter: gönder, Shift+Enter: yeni satır); bot yanıtı sohbet alanında görünür
- Konuşma geçmişi `List<Mesaj>` içinde tutulur, her istekte modele gönderilir (bağlam korunur)
- Sohbet mantığı `ChatServisi` sınıfında kapsüllenmiştir
- Servise erişilemezse / model yoksa / zaman aşımı olursa anlaşılır hata mesajı gösterilir, uygulama çökmez
- İsteğe bağlı geliştirmeler: sistem talimatı (ders asistanı rolü), model seçme, geçmişi temizleme, geçmişi JSON dosyasına kaydetme/yükleme

## Proje Yapısı
| Dosya | Görevi |
|---|---|
| `ChatServisi.cs` | Ollama'ya istek, geçmiş yönetimi, kaydet/yükle, hata yönetimi |
| `Mesaj.cs` | Tek bir mesaj (rol + içerik) |
| `ChatHatasi.cs` | Kullanıcıya gösterilecek özel hata sınıfı |
| `AnaForm.cs` | Arayüz |
| `Program.cs` | Giriş noktası |

## Ekran Görüntüleri


<img width="746" height="613" alt="chatbot2" src="https://github.com/user-attachments/assets/088f201e-d528-4b80-b37f-f44e5d09cd85" />
<img width="746" height="613" alt="chatbot" src="https://github.com/user-attachments/assets/6ef41cff-9570-4259-8a58-d9b65b7c0322" />


## Bilinen Sınırlamalar / Geliştirme Notları
- Yanıt, model tamamlandıktan sonra bir bütün olarak gelir (akış / streaming yok)
- Geçmiş sınırsız büyür; çok uzun sohbetlerde model bağlam sınırına ulaşabilir
- Ollama'nın bilgisayarda çalışıyor olması gerekir
