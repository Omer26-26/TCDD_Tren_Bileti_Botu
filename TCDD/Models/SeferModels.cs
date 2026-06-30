using System.Text.Json.Serialization;

namespace TCDDBiletBot.Models
{
    // === YENİ API RESPONSE MODELLERİ ===
    // web-api-prod-ytp.tcddtasimacilik.gov.tr/tms/train/train-availability

    public class TrainAvailabilityResponse
    {
        [JsonPropertyName("trainLegs")]
        public List<TrainLeg>? TrainLegs { get; set; }
    }

    public class TrainLeg
    {
        [JsonPropertyName("trainAvailabilities")]
        public List<TrainAvailability>? TrainAvailabilities { get; set; }
    }

    public class TrainAvailability
    {
        [JsonPropertyName("trains")]
        public List<Train>? Trains { get; set; }
    }

    public class Train
    {
        [JsonPropertyName("segments")]
        public List<Segment>? Segments { get; set; }

        [JsonPropertyName("availableFareInfo")]
        public List<FareInfo>? AvailableFareInfo { get; set; }
    }

    public class Segment
    {
        [JsonPropertyName("departureTime")]
        public long DepartureTime { get; set; }

        [JsonPropertyName("arrivalTime")]
        public long ArrivalTime { get; set; }

        [JsonPropertyName("departureStationName")]
        public string? DepartureStationName { get; set; }

        [JsonPropertyName("arrivalStationName")]
        public string? ArrivalStationName { get; set; }
    }

    public class FareInfo
    {
        [JsonPropertyName("cabinClasses")]
        public List<CabinClassInfo>? CabinClasses { get; set; }
    }

    public class CabinClassInfo
    {
        [JsonPropertyName("cabinClass")]
        public CabinClass? CabinClass { get; set; }

        [JsonPropertyName("availabilityCount")]
        public int AvailabilityCount { get; set; }
    }

    public class CabinClass
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("code")]
        public string? Code { get; set; }
    }
}
