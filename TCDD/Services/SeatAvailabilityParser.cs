using TCDDBiletBot.Models;

namespace TCDDBiletBot.Services;

public static class SeatAvailabilityParser
{
    private static readonly TimeSpan TurkeyUtcOffset = TimeSpan.FromHours(3);

    public static List<BosKoltukBilgisi> FindEconomySeats(
        TrainAvailabilityResponse response,
        bool filterByHour = false,
        string? hour = null)
    {
        var seats = new List<BosKoltukBilgisi>();
        int? requestedHour = ParseHourFilter(filterByHour, hour);

        foreach (var leg in response.TrainLegs ?? [])
        foreach (var availability in leg.TrainAvailabilities ?? [])
        foreach (var train in availability.Trains ?? [])
        {
            var segment = train.Segments?.FirstOrDefault();
            if (segment is null)
            {
                continue;
            }

            var departureTime = DateTimeOffset
                .FromUnixTimeMilliseconds(segment.DepartureTime)
                .ToOffset(TurkeyUtcOffset);

            if (requestedHour.HasValue && departureTime.Hour != requestedHour.Value)
            {
                continue;
            }

            foreach (var fareInfo in train.AvailableFareInfo ?? [])
            foreach (var cabin in fareInfo.CabinClasses ?? [])
            {
                var className = cabin.CabinClass?.Name ?? "Bilinmeyen";
                if (cabin.AvailabilityCount <= 0 || !IsEconomyClass(className))
                {
                    continue;
                }

                seats.Add(new BosKoltukBilgisi
                {
                    TrenAdi = $"Kalkış {departureTime:HH:mm}",
                    BinisTarih = departureTime.ToString("dd.MM.yyyy HH:mm"),
                    KoltukNo = $"{className} ({cabin.AvailabilityCount} koltuk)"
                });
            }
        }

        return seats;
    }

    private static int? ParseHourFilter(bool filterByHour, string? hour)
    {
        if (!filterByHour)
        {
            return null;
        }

        if (!int.TryParse(hour, out var parsedHour) || parsedHour is < 0 or > 23)
        {
            throw new ArgumentException("Hour must be an integer between 0 and 23.", nameof(hour));
        }

        return parsedHour;
    }

    private static bool IsEconomyClass(string className) =>
        className.Contains("EKONOMİ", StringComparison.OrdinalIgnoreCase) ||
        className.Contains("EKONOMI", StringComparison.OrdinalIgnoreCase);
}
