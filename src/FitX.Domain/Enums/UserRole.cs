namespace FitX.Domain.Enums;

public static class UserRole
{
    public const string SuperAdmin = "SuperAdmin";
    public const string Admin = "Admin";
    public const string Coach = "Coach";
    public const string Trainee = "Trainee";

    public static readonly string[] All = { SuperAdmin, Admin, Coach, Trainee };

    public static string ToName(int role) => role switch
    {
        1 => SuperAdmin,
        2 => Admin,
        3 => Coach,
        4 => Trainee,
        _ => Trainee
    };

    public static int ToInt(string role) => role switch
    {
        SuperAdmin => 1,
        Admin => 2,
        Coach => 3,
        Trainee => 4,
        _ => 4
    };
}

public enum SubscriptionStatusValue
{
    Pending = 0,
    Active = 1,
    Expired = 2,
    Cancelled = 3
}

public enum DifficultyLevelValue
{
    Beginner = 1,
    Intermediate = 2,
    Advanced = 3,
    Pro = 4,
    Elite = 5
}

public enum PaymentMethodValue
{
    Cash = 0,
    Card = 1,
    BankTransfer = 2,
    Online = 3
}
