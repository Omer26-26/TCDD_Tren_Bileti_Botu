using TCDDBiletBot.Models;
using TCDDBiletBot.Services;
using Xunit;

namespace TCDD.Tests;

public class SeatAvailabilityParserTests
{
    [Fact]
    public void FindEconomySeats_ReturnsOnlyAvailableEconomyClasses()
    {
        var response = CreateResponse(
            departureHour: 18,
            ("EKONOMİ", 3),
            ("BUSINESS", 5),
            ("EKONOMI", 0));

        var result = SeatAvailabilityParser.FindEconomySeats(response);

        var seat = Assert.Single(result);
        Assert.Equal("Kalkış 18:30", seat.TrenAdi);
        Assert.Equal("EKONOMİ (3 koltuk)", seat.KoltukNo);
    }

    [Fact]
    public void FindEconomySeats_AppliesAnExactHourFilter()
    {
        var oneOClock = CreateResponse(1, ("EKONOMİ", 1));
        var tenOClock = CreateResponse(10, ("EKONOMİ", 1));

        Assert.Single(SeatAvailabilityParser.FindEconomySeats(oneOClock, true, "1"));
        Assert.Empty(SeatAvailabilityParser.FindEconomySeats(tenOClock, true, "1"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("24")]
    [InlineData("invalid")]
    public void FindEconomySeats_RejectsInvalidHourFilters(string? hour)
    {
        var response = CreateResponse(12, ("EKONOMİ", 1));

        Assert.Throws<ArgumentException>(() =>
            SeatAvailabilityParser.FindEconomySeats(response, true, hour));
    }

    [Fact]
    public void FindEconomySeats_HandlesAnEmptyResponse()
    {
        var result = SeatAvailabilityParser.FindEconomySeats(new TrainAvailabilityResponse());

        Assert.Empty(result);
    }

    private static TrainAvailabilityResponse CreateResponse(
        int departureHour,
        params (string Name, int Count)[] cabins)
    {
        var departure = new DateTimeOffset(2026, 9, 10, departureHour, 30, 0, TimeSpan.FromHours(3));

        return new TrainAvailabilityResponse
        {
            TrainLegs =
            [
                new TrainLeg
                {
                    TrainAvailabilities =
                    [
                        new TrainAvailability
                        {
                            Trains =
                            [
                                new Train
                                {
                                    Segments = [new Segment { DepartureTime = departure.ToUnixTimeMilliseconds() }],
                                    AvailableFareInfo =
                                    [
                                        new FareInfo
                                        {
                                            CabinClasses = cabins.Select(cabin => new CabinClassInfo
                                            {
                                                CabinClass = new CabinClass { Name = cabin.Name },
                                                AvailabilityCount = cabin.Count
                                            }).ToList()
                                        }
                                    ]
                                }
                            ]
                        }
                    ]
                }
            ]
        };
    }
}
