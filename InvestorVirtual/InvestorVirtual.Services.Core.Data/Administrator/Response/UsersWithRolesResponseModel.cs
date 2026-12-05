namespace InvestorVirtual.Services.Core.Data.Administrator.Response;

public class UsersWithRolesResponseModel
{
    public string UserId { get; set; } = null!;

    public string UserEmail { get; set; } = null!;

    public string UserRole { get; set; } = null!;
}