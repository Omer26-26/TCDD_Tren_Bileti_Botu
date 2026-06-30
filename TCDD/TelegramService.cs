using System.Text;

namespace TCDDBiletBot.Services
{
    public class TelegramService
    {
        private readonly string _token;
        private readonly string _chatId;
        private readonly HttpClient _client;

        public TelegramService(string token, string chatId)
        {
            _token = token;
            _chatId = chatId;
            _client = new HttpClient();
            _client.Timeout = TimeSpan.FromSeconds(15);
        }

        /// <summary>
        /// Telegram üzerinden Markdown formatında mesaj gönderir
        /// </summary>
        public async Task<bool> Send(string message)
        {
            try
            {
                string url = $"https://api.telegram.org/bot{_token}/sendMessage";

                var data = new Dictionary<string, string>
                {
                    { "chat_id", _chatId },
                    { "text", message },
                    { "parse_mode", "Markdown" }
                };

                var content = new FormUrlEncodedContent(data);
                var response = await _client.PostAsync(url, content);

                if (response.IsSuccessStatusCode)
                {
                    Console.WriteLine("  📨 Telegram bildirimi gönderildi!");
                    return true;
                }
                else
                {
                    var body = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"  ⚠️ Telegram hatası: {response.StatusCode} - {body[..Math.Min(100, body.Length)]}");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  ❌ Telegram gönderim hatası: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Boş koltuk bulunduğunda formatlanmış bildirim gönderir
        /// </summary>
        public async Task BiletBildirimGonder(List<BosKoltukBilgisi> koltuklar, string binisIst, string inisIst)
        {
            if (koltuklar.Count == 0) return;

            var sb = new StringBuilder();
            sb.AppendLine("🚄 *TCDD BOŞ KOLTUK BULUNDU!*");
            sb.AppendLine($"🚉 {binisIst} → {inisIst}");
            sb.AppendLine();

            // Grup: tren adı ve saate göre
            var gruplar = koltuklar.GroupBy(k => new { k.TrenAdi, k.BinisTarih });
            foreach (var grup in gruplar)
            {
                sb.AppendLine($"🚂 *{grup.Key.TrenAdi}*");
                sb.AppendLine($"⏰ {grup.Key.BinisTarih}");

                foreach (var bilgi in grup)
                {
                    sb.AppendLine($"📍 *Koltuk:* {bilgi.KoltukNo}");
                }
                sb.AppendLine();
            }

            sb.AppendLine($"💺 Toplam: *{koltuklar.Count} boş koltuk*");
            sb.AppendLine("👉 [e-Bilet'e git](https://ebilet.tcddtasimacilik.gov.tr)");

            await Send(sb.ToString());
        }
    }
}
