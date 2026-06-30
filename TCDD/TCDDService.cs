using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Playwright;
using TCDDBiletBot.Models;

namespace TCDDBiletBot.Services
{
    public class TCDDService
    {
        private readonly IPage _page;
        private string _bearerToken;
        private string _apiUrl;
        private Dictionary<string, string> _capturedHeaders;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        public TCDDService(string apiUrl, string bearerToken, Dictionary<string, string>? capturedHeaders, IPage page)
        {
            _apiUrl = apiUrl;
            _bearerToken = bearerToken;
            _capturedHeaders = capturedHeaders ?? new Dictionary<string, string>();
            _page = page;
        }

        public void UpdateToken(string newToken)
        {
            _bearerToken = newToken;
        }

        public async Task<TrainAvailabilityResponse?> SeferSorgula(TCDDRequest req)
        {
            var dt = DateTime.ParseExact(req.Tarih, "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture);
            
            // TCDD API'si Türkiye saatine göre UTC-3 bekliyor olabilir
            var formattedDate = dt.ToString("dd-MM-yyyy 00:00:00");

            var body = new
            {
                searchRoutes = new[]
                {
                    new
                    {
                        departureStationId = req.BinisIstasyonId,
                        departureStationName = req.BinisIstasyonAdi,
                        arrivalStationId = req.InisIstasyonId,
                        arrivalStationName = req.InisIstasyonAdi,
                        departureDate = formattedDate
                    }
                },
                passengerTypeCounts = new[] { new { id = 0, count = 1 } },
                searchReservation = false
            };

            var json = JsonSerializer.Serialize(body);
            
            // Eğer authorization _capturedHeaders içinde varsa güncelle
            if (_capturedHeaders.ContainsKey("authorization"))
            {
                _capturedHeaders["authorization"] = "Bearer " + _bearerToken;
            }
            else
            {
                _capturedHeaders.Add("authorization", "Bearer " + _bearerToken);
            }
            
            var headersJson = JsonSerializer.Serialize(_capturedHeaders);

            // JS tarafında fetch isteği at
            string fetchScript = $$"""
                async () => {
                    try {
                        const response = await fetch('{{_apiUrl}}', {
                            method: 'POST',
                            headers: {{headersJson}},
                            body: JSON.stringify({{json}})
                        });
                        
                        if (!response.ok) {
                            return { error: true, status: response.status };
                        }
                        return await response.json();
                    } catch (e) {
                        return { error: true, status: -1, message: e.message };
                    }
                }
            """;

            try 
            {
                var result = await _page.EvaluateAsync<JsonElement>(fetchScript);

                if (result.TryGetProperty("error", out var errorElement) && errorElement.GetBoolean())
                {
                    int status = result.TryGetProperty("status", out var statusElement) ? statusElement.GetInt32() : -1;
                    Console.WriteLine($"  ❌ API Hatası (Tarayıcı Üzerinden): {status}");
                    if (status == 403 || status == 401)
                    {
                        Console.WriteLine("  ⚠️ Erişim Reddedildi. Token süresi dolmuş olabilir.");
                        throw new HttpRequestException("403");
                    }
                    return null;
                }

                return JsonSerializer.Deserialize<TrainAvailabilityResponse>(result.GetRawText(), JsonOptions);
            }
            catch (Exception ex) when (!(ex is HttpRequestException))
            {
                Console.WriteLine($"  ❌ Tarayıcı üzerinden fetch hatası: {ex.Message}");
                return null;
            }
        }

        public async Task<List<BosKoltukBilgisi>> BiletKontrol(TCDDRequest req, bool belirliSaat = false, string? saat = null)
        {
            var bulunanKoltuklar = new List<BosKoltukBilgisi>();
            Console.WriteLine($"  🔍 Sefer sorgulanıyor: {req.BinisIstasyonAdi} → {req.InisIstasyonAdi} | {req.Tarih}");

            var response = await SeferSorgula(req);
            if (response == null) return bulunanKoltuklar;

            var trainLegs = response.TrainLegs;
            if (trainLegs == null || trainLegs.Count == 0) return bulunanKoltuklar;

            foreach (var leg in trainLegs)
            {
                var availabilities = leg.TrainAvailabilities;
                if (availabilities == null) continue;

                foreach (var availability in availabilities)
                {
                    var trains = availability.Trains;
                    if (trains == null || trains.Count == 0) continue;

                    var train = trains[0];
                    var segments = train.Segments;
                    if (segments == null || segments.Count == 0) continue;

                    var segment = segments[0];
                    var departureTime = DateTimeOffset.FromUnixTimeMilliseconds(segment.DepartureTime).ToOffset(TimeSpan.FromHours(3));
                    var departureStr = departureTime.ToString("HH:mm");

                    if (belirliSaat && !string.IsNullOrEmpty(saat) && !departureStr.StartsWith(saat)) continue;

                    Console.WriteLine($"\n  🚄 Tren | Kalkış: {departureStr}");

                    var fareInfos = train.AvailableFareInfo;
                    if (fareInfos == null) continue;

                    foreach (var fareInfo in fareInfos)
                    {
                        var cabinClasses = fareInfo.CabinClasses;
                        if (cabinClasses == null) continue;

                        foreach (var cabin in cabinClasses)
                        {
                            var className = cabin.CabinClass?.Name ?? "Bilinmeyen";
                            var seatCount = cabin.AvailabilityCount;

                            if (seatCount > 0)
                            {
                                Console.WriteLine($"    ✅ {className}: {seatCount} boş koltuk");

                                if (className.Contains("EKONOMİ", StringComparison.OrdinalIgnoreCase) ||
                                    className.Contains("EKONOMI", StringComparison.OrdinalIgnoreCase))
                                {
                                    bulunanKoltuklar.Add(new BosKoltukBilgisi
                                    {
                                        TrenAdi = $"Kalkış {departureStr}",
                                        BinisTarih = departureTime.ToString("dd.MM.yyyy HH:mm"),
                                        KoltukNo = $"{className} ({seatCount} koltuk)"
                                    });
                                }
                            }
                        }
                    }
                }
            }

            return bulunanKoltuklar;
        }
    }

    public class BosKoltukBilgisi
    {
        public string TrenAdi { get; set; } = "";
        public string BinisTarih { get; set; } = "";
        public string KoltukNo { get; set; } = "";
    }
}
