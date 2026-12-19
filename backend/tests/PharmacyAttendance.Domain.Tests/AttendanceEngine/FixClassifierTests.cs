using PharmacyAttendance.Domain.AttendanceEngine;
using PharmacyAttendance.Domain.Entities;

namespace PharmacyAttendance.Domain.Tests.AttendanceEngine;

public class FixClassifierTests
{
    private static Branch MakeBranch(decimal lat = 30.0m, decimal lng = 31.0m, int radiusM = 100) =>
        new() { Name = "Test Branch", Lat = lat, Lng = lng, RadiusM = radiusM };

    private static OrganizationSettings MakeSettings(int maxFixAccuracyM = 75, int hysteresisM = 20) =>
        new() { MaxFixAccuracyM = maxFixAccuracyM, HysteresisM = hysteresisM };

    [Fact]
    public void Classify_MockFix_IsIgnoredMock()
    {
        var fix = new LocationFix(30.0, 31.0, 5, IsMock: true);

        var result = FixClassifier.Classify(fix, MakeBranch(), MakeSettings());

        Assert.Equal(FixClassification.IgnoredMock, result);
    }

    [Fact]
    public void Classify_LowAccuracyFix_IsIgnoredLowAccuracy()
    {
        var fix = new LocationFix(30.0, 31.0, 76, IsMock: false);

        var result = FixClassifier.Classify(fix, MakeBranch(), MakeSettings());

        Assert.Equal(FixClassification.IgnoredLowAccuracy, result);
    }

    [Fact]
    public void Classify_AtBranchCenter_IsInside()
    {
        var fix = new LocationFix(30.0, 31.0, 10, IsMock: false);

        var result = FixClassifier.Classify(fix, MakeBranch(radiusM: 100), MakeSettings());

        Assert.Equal(FixClassification.Inside, result);
    }

    [Fact]
    public void Classify_WithinHysteresisBand_IsBuffer()
    {
        // ~0.001 degrees of latitude is ~111 m, placing the fix just past the 100 m radius
        // but inside radius + hysteresis (100 + 20 = 120 m).
        var fix = new LocationFix(30.001, 31.0, 10, IsMock: false);

        var result = FixClassifier.Classify(fix, MakeBranch(radiusM: 100), MakeSettings(hysteresisM: 20));

        Assert.Equal(FixClassification.Buffer, result);
    }

    [Fact]
    public void Classify_BeyondHysteresisBand_IsOutside()
    {
        var fix = new LocationFix(30.01, 31.0, 10, IsMock: false);

        var result = FixClassifier.Classify(fix, MakeBranch(radiusM: 100), MakeSettings(hysteresisM: 20));

        Assert.Equal(FixClassification.Outside, result);
    }
}
