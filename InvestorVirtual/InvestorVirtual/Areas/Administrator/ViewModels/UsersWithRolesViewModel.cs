namespace InvestorVirtual.Web.Areas.Administrator.ViewModels;

public class UsersWithRolesViewModel
{
    public string CurrentAdminId { get; set; } = null!;

    public string UserId { get; set; } = null!;

    public string UserEmail { get; set; } = null!;

    public string UserRole { get; set; } = null!;

    public IEnumerable<string> AvailableRoles { get; set; } = null!;
}