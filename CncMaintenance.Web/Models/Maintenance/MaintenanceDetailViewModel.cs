namespace CncMaintenance.Web.Models.Maintenance;

public class MaintenanceDetailViewModel
{
    public long Id { get; set; }
    public long MaintenanceLogId { get; set; }
    public long PartId { get; set; }
    public string PartCode { get; set; } = "";
    public string PartName { get; set; } = "";
    public int Quantity { get; set; }
    public decimal PriceAtTime { get; set; }
    public decimal LineTotal => Quantity * PriceAtTime;
}
