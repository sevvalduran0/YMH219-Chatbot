using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace YMH219_Chatbot;

/// <summary>
/// Sohbet mantığını kapsülleyen servis sınıfı.
/// Yerel Ollama sunucusuna HttpClient ile POST isteği gönderir,
/// konuşma geçmişini tutarak botun bağlamı korumasını sağlar.
/// </summary>
public class ChatServisi
{
    // HttpClient her istekte yeniden oluşturulmamalı; tek örnek paylaşılır.
    private static readonly HttpClient _http = new() { Timeout = TimeSpan.FromMinutes(3) };

    private readonly List<Mesaj> _gecmis = new();

    public string AdresTemel { get; set; } = "http://localhost:11434";
    public string Model { get; set; } = "llama3.2";

    private string _sistemTalimati = "";

    /// <summary>Bota rol veren sistem talimatı (ör. ders asistanı).</summary>
    public string SistemTalimati
    {
        get => _sistemTalimati;
        set
        {
            _sistemTalimati = value ?? "";
            // Geçmişin başındaki sistem mesajını güncelle
            _gecmis.RemoveAll(m => m.Rol == "system");
            if (_sistemTalimati.Length > 0)
                _gecmis.Insert(0, new Mesaj("system", _sistemTalimati));
        }
    }

    /// <summary>Dışarıya salt okunur görünüm verilir (kapsülleme).</summary>
    public IReadOnlyList<Mesaj> Gecmis => _gecmis;

    public ChatServisi()
    {
        SistemTalimati = "Sen yardımsever bir ders asistanısın. Kısa ve anlaşılır, Türkçe cevap ver.";
    }

    /// <summary>Kullanıcı mesajını gönderir, botun yanıtını döndürür ve geçmişe ekler.</summary>
    public async Task<string> GonderAsync(string kullaniciMesaji, CancellationToken iptal = default)
    {
        if (string.IsNullOrWhiteSpace(kullaniciMesaji))
            throw new ChatHatasi("Boş mesaj gönderilemez.");

        var kullanici = new Mesaj("user", kullaniciMesaji.Trim());
        _gecmis.Add(kullanici);

        try
        {
            var istek = new IstekGovdesi
            {
                Model = Model,
                Mesajlar = _gecmis,
                Akis = false
            };

            using var yanit = await _http.PostAsJsonAsync($"{AdresTemel}/api/chat", istek, iptal);

            if (!yanit.IsSuccessStatusCode)
            {
                string detay = await yanit.Content.ReadAsStringAsync(iptal);
                if ((int)yanit.StatusCode == 404)
                    throw new ChatHatasi($"'{Model}' modeli bulunamadı. Terminalde şunu çalıştırın: ollama pull {Model}");
                throw new ChatHatasi($"Sunucu hata döndürdü ({(int)yanit.StatusCode}): {detay}");
            }

            var sonuc = await yanit.Content.ReadFromJsonAsync<YanitGovdesi>(cancellationToken: iptal);
            string cevap = sonuc?.Mesaj?.Icerik?.Trim() ?? "";

            if (cevap.Length == 0)
                throw new ChatHatasi("Modelden boş yanıt geldi.");

            _gecmis.Add(new Mesaj("assistant", cevap));
            return cevap;
        }
        catch (Exception ex)
        {
            // Başarısız istekte kullanıcı mesajını geçmişten çıkar; bağlam bozulmasın.
            _gecmis.Remove(kullanici);

            throw ex switch
            {
                ChatHatasi => ex,
                HttpRequestException => new ChatHatasi(
                    "Ollama sunucusuna ulaşılamadı. Ollama'nın çalıştığından emin olun (ollama serve) " +
                    $"ve adresi kontrol edin: {AdresTemel}", ex),
                TaskCanceledException => new ChatHatasi("İstek zaman aşımına uğradı veya iptal edildi.", ex),
                JsonException => new ChatHatasi("Sunucudan gelen yanıt okunamadı (geçersiz JSON).", ex),
                _ => new ChatHatasi("Beklenmeyen bir hata oluştu: " + ex.Message, ex)
            };
        }
    }

    /// <summary>Sunucudaki yüklü modellerin adlarını getirir.</summary>
    public async Task<List<string>> ModelleriGetirAsync()
    {
        try
        {
            var sonuc = await _http.GetFromJsonAsync<ModelListesi>($"{AdresTemel}/api/tags");
            return sonuc?.Modeller?.Select(m => m.Ad).ToList() ?? new List<string>();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            throw new ChatHatasi(
                $"Model listesi alınamadı. Ollama çalışıyor mu? ({AdresTemel})", ex);
        }
    }

    /// <summary>Geçmişi temizler (sistem talimatı korunur).</summary>
    public void GecmisiTemizle()
    {
        _gecmis.Clear();
        if (_sistemTalimati.Length > 0)
            _gecmis.Add(new Mesaj("system", _sistemTalimati));
    }

    /// <summary>Konuşma geçmişini JSON dosyasına kaydeder.</summary>
    public async Task KaydetAsync(string dosyaYolu)
    {
        var secenek = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };
        string json = JsonSerializer.Serialize(_gecmis, secenek);
        await File.WriteAllTextAsync(dosyaYolu, json, Encoding.UTF8);
    }

    /// <summary>Daha önce kaydedilen geçmişi dosyadan yükler.</summary>
    public async Task<bool> YukleAsync(string dosyaYolu)
    {
        if (!File.Exists(dosyaYolu)) return false;

        try
        {
            string json = await File.ReadAllTextAsync(dosyaYolu, Encoding.UTF8);
            var liste = JsonSerializer.Deserialize<List<Mesaj>>(json);
            if (liste == null) return false;

            _gecmis.Clear();
            _gecmis.AddRange(liste);
            _sistemTalimati = liste.FirstOrDefault(m => m.Rol == "system")?.Icerik ?? "";
            return true;
        }
        catch (JsonException)
        {
            throw new ChatHatasi("Geçmiş dosyası bozuk, okunamadı.");
        }
    }

    // ---- Ollama JSON sözleşmesi için yardımcı sınıflar ----

    private class IstekGovdesi
    {
        [JsonPropertyName("model")] public string Model { get; set; } = "";
        [JsonPropertyName("messages")] public List<Mesaj> Mesajlar { get; set; } = new();
        [JsonPropertyName("stream")] public bool Akis { get; set; }
    }

    private class YanitGovdesi
    {
        [JsonPropertyName("message")] public Mesaj? Mesaj { get; set; }
    }

    private class ModelListesi
    {
        [JsonPropertyName("models")] public List<ModelBilgisi>? Modeller { get; set; }
    }

    private class ModelBilgisi
    {
        [JsonPropertyName("name")] public string Ad { get; set; } = "";
    }
}
