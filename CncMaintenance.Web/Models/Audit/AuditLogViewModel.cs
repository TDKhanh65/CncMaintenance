namespace CncMaintenance.Web.Models.Audit;

public class AuditLogViewModel
{
    public long Id { get; set; }
    public string ActionName { get; set; } = "";
    public string TableName { get; set; } = "";
    public string? RecordId { get; set; }
    public string? ChangedColumns { get; set; }
    public string? OldValues { get; set; }
    public string? NewValues { get; set; }
    public string? Description { get; set; }
    public string? UserName { get; set; }
    public string? FullName { get; set; }
    public string? RoleName { get; set; }
    public DateTime CreatedAt { get; set; }
}
