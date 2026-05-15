namespace CncMaintenance.Web.Models.Dashboard;

public class DashboardOverviewViewModel
{
    public int TotalMachines { get; set; }
    public int ActiveMachines { get; set; }
    public int MaintenanceMachines { get; set; }
    public int BrokenMachines { get; set; }
    public int OpenAlerts { get; set; }
    public int CriticalAlerts { get; set; }
    public decimal TotalMaintenanceCost { get; set; }

    public int InactiveMachines => TotalMachines - ActiveMachines - MaintenanceMachines - BrokenMachines;
    public decimal ActiveMachineRate => TotalMachines == 0 ? 0 : (decimal)ActiveMachines / TotalMachines * 100;
}
