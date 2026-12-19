using PharmacyAttendance.Domain.AttendanceEngine;

namespace PharmacyAttendance.Domain.Tests.AttendanceEngine;

public class GeoCalculatorTests
{
    [Fact]
    public void HaversineMeters_SamePoint_ReturnsZero()
    {
        var distance = GeoCalculator.HaversineMeters(30.0444, 31.2357, 30.0444, 31.2357);

        Assert.Equal(0, distance, precision: 6);
    }

    [Fact]
    public void HaversineMeters_OneDegreeLatitude_IsApproximately111Km()
    {
        var distance = GeoCalculator.HaversineMeters(30.0, 31.0, 31.0, 31.0);

        Assert.InRange(distance, 110_000, 112_000);
    }
}
