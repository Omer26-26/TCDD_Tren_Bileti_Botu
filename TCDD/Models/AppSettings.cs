namespace TCDDBiletBot.Models
{
    public class AppSettings
    {
        public TelegramSettings Telegram { get; set; } = new();
        public TCDDSettings TCDD { get; set; } = new();
    }

    public class TelegramSettings
    {
        public string BotToken { get; set; } = "";
        public string ChatId { get; set; } = "";
    }

    public class TCDDSettings
    {
        public string BinisIstasyonAdi { get; set; } = "";
        public string InisIstasyonAdi { get; set; } = "";
        public List<string> Tarihler { get; set; } = new();
        public int KontrolAraligi { get; set; } = 60;
        public bool BelirliSaat { get; set; } = false;
        public string Saat { get; set; } = "";
        public string BearerToken { get; set; } = "";
        public string HeartbeatUrl { get; set; } = "";
    }
}
