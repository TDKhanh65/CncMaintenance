namespace CncMaintenance.Web.Models.Users;

public class RoleViewModel
{
    public long Id { get; set; }
    public string RoleName { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public List<long> SelectedPermissionIds { get; set; } = new();
    public List<PermissionViewModel> Permissions { get; set; } = new();
}
