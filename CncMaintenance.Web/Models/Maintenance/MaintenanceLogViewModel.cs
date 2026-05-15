namespace CncMaintenance.Web.Models.Maintenance;

public class MaintenanceLogViewModel
{
    public long Id { get; set; }
    public string LogCode { get; set; } = "";
    public long MachineId { get; set; }
    public string MachineCode { get; set; } = "";
    public string MachineName { get; set; } = "";
    public long TechnicianId { get; set; }
    public string TechnicianName { get; set; } = "";
    public int LogType { get; set; }
    public string LogTypeName { get; set; } = "";
    public DateTime EntryDate { get; set; }
    public DateTime? CompletionDate { get; set; }
    public string? IssueDescription { get; set; }
    public string? SolutionDescription { get; set; }
    public decimal LaborCost { get; set; }
    public decimal TotalCost { get; set; }
    public int Status { get; set; }
    public string StatusName { get; set; } = "";
}
