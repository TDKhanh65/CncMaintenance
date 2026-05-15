namespace CncMaintenance.Web.Models.Maintenance;

public class AddPartToLogViewModel
{
    public long MaintenanceLogId { get; set; }
    public long PartId { get; set; }
    public int Quantity { get; set; } = 1;
}
