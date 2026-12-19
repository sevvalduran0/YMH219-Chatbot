namespace YMH219_Chatbot;

public class AnaForm : Form
{
    private readonly ChatServisi _servis = new();

    private readonly RichTextBox _sohbetKutusu = new();
    private readonly TextBox _mesajKutusu = new();
    private readonly Button _gonderButonu = new();
    private readonly Button _temizleButonu = new();
    private readonly Label _durumEtiketi = new();

    public AnaForm()
    {
        ArayuzuOlustur();
    }

    private void ArayuzuOlustur()
    {
        Text = "YMH219 - LLM ile Sohbet Botu";
        Size = new Size(760, 620);
        MinimumSize = new Size(560, 420);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10F);

        // Üst panel: yardımcı butonlar
        var ust = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 44,
            Padding = new Padding(8, 8, 8, 0),
            WrapContents = false
        };
        _temizleButonu.Text = "Geçmişi Temizle";
        _temizleButonu.AutoSize = true;
        _temizleButonu.Click += (_, _) => GecmisiTemizle();

        ust.Controls.AddRange(new Control[] { _temizleButonu });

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
    }

    private void Durum(string metin) => _durumEtiketi.Text = metin;
}
