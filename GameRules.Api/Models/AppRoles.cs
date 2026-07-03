namespace GameRules.Api.Models;

public static class AppRoles
{
    public const string Admin = "Admin";
    public const string Editor = "Editor";

    public static readonly string[] All = { Admin, Editor };
}
