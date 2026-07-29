namespace ParkingManagement.Domain.Constants;

/// <summary>
/// Application role names used for authorization.
/// </summary>
public static class AppRoles
{
    public const string Admin = "Admin";

    public const string Manager = "Manager";

    public const string CompanyUser = "CompanyUser";

    public static readonly string[] All = [Admin, Manager, CompanyUser];

    /// <summary>Roles allowed to manage operational data (employees, cars, parking, payments).</summary>
    public const string AdminOrManager = Admin + "," + Manager;

    /// <summary>All authenticated application roles.</summary>
    public const string AnyRole = Admin + "," + Manager + "," + CompanyUser;
}
