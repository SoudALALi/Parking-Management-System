namespace ParkingManagement.Domain.Constants;

/// <summary>
/// Business constants defined by the parking requirements.
/// </summary>
public static class ParkingConstants
{
    public const int ParkingPlaceCount = 6;

    public const int SpotsPerPlace = 50;

    public const int TotalSpots = ParkingPlaceCount * SpotsPerPlace;

    public const decimal MonthlyFeePerCar = 20m;

    public const int CompanyCount = 8;
}
