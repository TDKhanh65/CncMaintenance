namespace CncMaintenance.Web.Services;

using CncMaintenance.Web.Models.Dashboard;
using Microsoft.Data.SqlClient;
using System.Data;

public class DashboardService
{
    private readonly string _connectionString;

    public DashboardService(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
    }

    public DashboardOverviewViewModel GetOverview()
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("sp_GetDashboardOverview", connection);
        command.CommandType = CommandType.StoredProcedure;

        connection.Open();
        using var reader = command.ExecuteReader();

        if (!reader.Read())
        {
            return new DashboardOverviewViewModel();
        }

        return new DashboardOverviewViewModel
        {
            TotalMachines = Convert.ToInt32(reader["total_machines"]),
            ActiveMachines = Convert.ToInt32(reader["active_machines"]),
            MaintenanceMachines = Convert.ToInt32(reader["maintenance_machines"]),
            BrokenMachines = Convert.ToInt32(reader["broken_machines"]),
            OpenAlerts = Convert.ToInt32(reader["open_alerts"]),
            CriticalAlerts = Convert.ToInt32(reader["critical_alerts"]),
            TotalMaintenanceCost = Convert.ToDecimal(reader["total_maintenance_cost"])
        };
    }
}
