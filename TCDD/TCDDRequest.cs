namespace TCDDBiletBot.Models
{
    public class TCDDRequest
    {
        public string BinisIstasyonAdi { get; set; } = "";
        public string InisIstasyonAdi { get; set; } = "";
        public long BinisIstasyonId { get; set; }
        public long InisIstasyonId { get; set; }
        public string Tarih { get; set; } = "";
    }
}
