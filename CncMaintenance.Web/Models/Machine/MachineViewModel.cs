namespace CncMaintenance.Web.Models.Machine;

public class MachineViewModel
{
    public long Id { get; set; }
    public string MachineCode { get; set; } = "";
    public string MachineName { get; set; } = "";
    public long TypeId { get; set; }
    public string TypeName { get; set; } = "";
    public string? Manufacturer { get; set; }
    public int? YearOfInstall { get; set; }
    public string? Location { get; set; }
    public int Status { get; set; }
    public string StatusName { get; set; } = "";
}
