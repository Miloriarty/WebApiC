namespace WebApi.Auth;

public static class Roles
{
    public const string Admin = "Admin";
    public const string Customer = "Customer";
}

public static class Policies
{
    public const string AdminOnly = "AdminOnly";

    public const string OwnerOrAdmin = "OwnerOrAdmin";
}

public static class RateLimitPolicies
{
    public const string Login = "login";
}
