namespace CncMaintenance.Web.Models.Schedules;

public class MaintenanceScheduleViewModel
{
    public long Id { get; set; }
    public long MachineId { get; set; }
    public string MachineCode { get; set; } = "";
    public string MachineName { get; set; } = "";
    public string TaskName { get; set; } = "";
    public int FrequencyDays { get; set; }
    public DateTime? LastMaintenanceDate { get; set; }
    public DateTime NextDueDate { get; set; } = DateTime.Today;
    public int Status { get; set; } = 1;
    public string StatusName { get; set; } = "";
}
