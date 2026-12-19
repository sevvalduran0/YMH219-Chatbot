namespace YMH219_Chatbot;

public class AnaForm : Form
{
    private const string GecmisDosyasi = "sohbet_gecmisi.json";

    private readonly ChatServisi _servis = new();

    private readonly RichTextBox _sohbetKutusu = new();
    private readonly TextBox _mesajKutusu = new();
    private readonly Button _gonderButonu = new();
    private readonly Button _temizleButonu = new();
    private readonly Button _kaydetButonu = new();
    private readonly Button _yukleButonu = new();
    private readonly ComboBox _modelSecici = new();
    private readonly Label _durumEtiketi = new();

    public AnaForm()
    {
        ArayuzuOlustur();
        Load += async (_, _) => await ModelleriYenileAsync();
    }

    private void ArayuzuOlustur()
    {
        Text = "YMH219 - LLM ile Sohbet Botu";
        Size = new Size(760, 620);
        MinimumSize = new Size(560, 420);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10F);

        // Üst panel: model seçimi + yardımcı butonlar
        var ust = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 44,
            Padding = new Padding(8, 8, 8, 0),
            WrapContents = false
        };
        var modelEtiket = new Label { Text = "Model:", AutoSize = true, Margin = new Padding(0, 6, 4, 0) };
        _modelSecici.DropDownStyle = ComboBoxStyle.DropDown; // elle de yazılabilsin
        _modelSecici.Width = 180;
        _modelSecici.Text = _servis.Model;
        _modelSecici.TextChanged += (_, _) =>
        {
            if (!string.IsNullOrWhiteSpace(_modelSecici.Text))
                _servis.Model = _modelSecici.Text.Trim();
        };

        _temizleButonu.Text = "Geçmişi Temizle";
        _temizleButonu.AutoSize = true;
        _temizleButonu.Click += (_, _) => GecmisiTemizle();

        _kaydetButonu.Text = "Kaydet";
        _kaydetButonu.AutoSize = true;
        _kaydetButonu.Click += async (_, _) => await GecmisiKaydetAsync();

        _yukleButonu.Text = "Yükle";
        _yukleButonu.AutoSize = true;
        _yukleButonu.Click += async (_, _) => await GecmisiYukleAsync();

        ust.Controls.AddRange(new Control[] { modelEtiket, _modelSecici, _temizleButonu, _kaydetButonu, _yukleButonu });

        // Alt panel: mesaj kutusu + gönder
        var alt = new Panel { Dock = DockStyle.Bottom, Height = 90, Padding = new Padding(8) };
        _gonderButonu.Text = "Gönder";
        _gonderButonu.Dock = DockStyle.Right;
        _gonderButonu.Width = 110;
        _gonderButonu.Click += async (_, _) => await MesajGonderAsync();

        _mesajKutusu.Multiline = true;
        _mesajKutusu.Dock = DockStyle.Fill;
        _mesajKutusu.ScrollBars = ScrollBars.Vertical;
        _mesajKutusu.PlaceholderText = "Mesajınızı yazın... (Enter: gönder, Shift+Enter: yeni satır)";
        _mesajKutusu.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter && !e.Shift)
            {
                e.SuppressKeyPress = true;
                await MesajGonderAsync();
            }
        };

        var bosluk = new Panel { Dock = DockStyle.Right, Width = 8 };
        alt.Controls.Add(_mesajKutusu);
        alt.Controls.Add(bosluk);
        alt.Controls.Add(_gonderButonu);

        // Durum çubuğu
        _durumEtiketi.Dock = DockStyle.Bottom;
        _durumEtiketi.Height = 24;
        _durumEtiketi.Padding = new Padding(8, 3, 0, 0);
        _durumEtiketi.Text = "Hazır.";

        // Sohbet alanı
        _sohbetKutusu.Dock = DockStyle.Fill;
        _sohbetKutusu.ReadOnly = true;
        _sohbetKutusu.BackColor = Color.White;
        _sohbetKutusu.BorderStyle = BorderStyle.None;

        Controls.Add(_sohbetKutusu);
        Controls.Add(alt);
        Controls.Add(_durumEtiketi);
        Controls.Add(ust);
    }

    private async Task ModelleriYenileAsync()
    {
        try
        {
            var modeller = await _servis.ModelleriGetirAsync();
            if (modeller.Count > 0)
            {
                _modelSecici.Items.Clear();
                _modelSecici.Items.AddRange(modeller.ToArray());
                // Yüklü modeller arasında varsayılan yoksa ilkini seç
                if (!modeller.Contains(_servis.Model))
                    _modelSecici.SelectedIndex = 0;
                else
                    _modelSecici.SelectedItem = _servis.Model;
                Durum($"{modeller.Count} model bulundu.");
            }
            else
            {
                Durum("Hiç model yüklü değil. Terminalde: ollama pull llama3.2");
            }
        }
        catch (ChatHatasi ex)
        {
            Durum(ex.Message);
        }
    }

    private async Task MesajGonderAsync()
    {
        string metin = _mesajKutusu.Text.Trim();
        if (metin.Length == 0) return;

        _mesajKutusu.Clear();
        MesajEkle("Sen", metin, Color.DarkBlue);
        ArayuzuKilitle(true);
        Durum("Bot yazıyor...");

        try
        {
            string cevap = await _servis.GonderAsync(metin);
            MesajEkle("Bot", cevap, Color.DarkGreen);
            Durum("Hazır.");
        }
        catch (ChatHatasi ex)
        {
            MesajEkle("Hata", ex.Message, Color.Firebrick);
            Durum("Hata oluştu.");
        }
        finally
        {
            ArayuzuKilitle(false);
            _mesajKutusu.Focus();
        }
    }

    private void GecmisiTemizle()
    {
        _servis.GecmisiTemizle();
        _sohbetKutusu.Clear();
        Durum("Sohbet geçmişi temizlendi.");
    }

    private async Task GecmisiKaydetAsync()
    {
        try
        {
            await _servis.KaydetAsync(GecmisDosyasi);
            Durum($"Geçmiş kaydedildi: {GecmisDosyasi}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show("Dosya kaydedilemedi: " + ex.Message, "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task GecmisiYukleAsync()
    {
        try
        {
            if (!await _servis.YukleAsync(GecmisDosyasi))
            {
                Durum("Kayıtlı geçmiş bulunamadı.");
                return;
            }

            _sohbetKutusu.Clear();
            foreach (var m in _servis.Gecmis)
            {
                if (m.Rol == "user") MesajEkle("Sen", m.Icerik, Color.DarkBlue);
                else if (m.Rol == "assistant") MesajEkle("Bot", m.Icerik, Color.DarkGreen);
            }
            Durum("Geçmiş yüklendi.");
        }
        catch (Exception ex) when (ex is ChatHatasi or IOException)
        {
            MessageBox.Show(ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void MesajEkle(string kim, string metin, Color renk)
    {
        _sohbetKutusu.SelectionStart = _sohbetKutusu.TextLength;
        _sohbetKutusu.SelectionColor = renk;
        _sohbetKutusu.SelectionFont = new Font(Font, FontStyle.Bold);
        _sohbetKutusu.AppendText($"{kim}: ");
        _sohbetKutusu.SelectionColor = Color.Black;
        _sohbetKutusu.SelectionFont = new Font(Font, FontStyle.Regular);
        _sohbetKutusu.AppendText(metin + Environment.NewLine + Environment.NewLine);
        _sohbetKutusu.ScrollToCaret();
    }

    private void ArayuzuKilitle(bool kilitli)
    {
        _gonderButonu.Enabled = !kilitli;
        _mesajKutusu.Enabled = !kilitli;
        _temizleButonu.Enabled = !kilitli;
        _modelSecici.Enabled = !kilitli;
    }

    private void Durum(string metin) => _durumEtiketi.Text = metin;
}
