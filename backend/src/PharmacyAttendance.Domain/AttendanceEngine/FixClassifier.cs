using PharmacyAttendance.Domain.Entities;

namespace PharmacyAttendance.Domain.AttendanceEngine;

/// <summary>Fix classification shared by device and server (SRS §6.2, BR-1..BR-3).</summary>
public static class FixClassifier
{
    public static FixClassification Classify(LocationFix fix, Branch branch, OrganizationSettings settings)
    {
        if (fix.IsMock)
        {
            return FixClassification.IgnoredMock;
        }

        if (fix.AccuracyMeters > settings.MaxFixAccuracyM)
        {
            return FixClassification.IgnoredLowAccuracy;
        }

        var distance = GeoCalculator.HaversineMeters(fix.Latitude, fix.Longitude, (double)branch.Lat, (double)branch.Lng);

        if (distance <= branch.RadiusM)
        {
            return FixClassification.Inside;
        }

        if (distance > branch.RadiusM + settings.HysteresisM)
        {
            return FixClassification.Outside;
        }

        return FixClassification.Buffer;
    }
}
