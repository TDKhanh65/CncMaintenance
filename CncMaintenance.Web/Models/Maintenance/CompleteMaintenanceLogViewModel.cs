namespace CncMaintenance.Web.Models.Maintenance;

public class CompleteMaintenanceLogViewModel
{
    public long MaintenanceLogId { get; set; }
    public string SolutionDescription { get; set; } = "";
    public decimal LaborCost { get; set; }
}
