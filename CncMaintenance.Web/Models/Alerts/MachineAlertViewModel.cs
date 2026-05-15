namespace CncMaintenance.Web.Models.Alerts;

public class MachineAlertViewModel
{
    public long Id { get; set; }
    public string AlertCode { get; set; } = "";
    public long MachineId { get; set; }
    public string MachineCode { get; set; } = "";
    public string MachineName { get; set; } = "";
    public int AlertType { get; set; }
    public string AlertTypeName { get; set; } = "";
    public int SeverityLevel { get; set; }
    public string SeverityName { get; set; } = "";
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public DateTime DetectedAt { get; set; }
    public int Status { get; set; }
    public string StatusName { get; set; } = "";
    public long TechnicianId { get; set; }
}
