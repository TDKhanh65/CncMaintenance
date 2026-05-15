namespace CncMaintenance.Web.Services;

using CncMaintenance.Web.Models.Alerts;
using Microsoft.Data.SqlClient;
using System.Data;

public class AlertService
{
    private readonly string _connectionString;
    private readonly AuditService _auditService;

    public AlertService(IConfiguration configuration, AuditService auditService)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
        _auditService = auditService;
    }

    public List<MachineAlertViewModel> GetAlerts()
    {
        var list = new List<MachineAlertViewModel>();

        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("sp_GetMachineAlerts", connection);
        command.CommandType = CommandType.StoredProcedure;

        connection.Open();
        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            list.Add(ReadAlert(reader));
        }

        return list;
    }

    public void ReportBreakdown(ReportBreakdownViewModel model)
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("sp_ReportMachineBreakdown", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.AddWithValue("@machine_id", model.MachineId);
        command.Parameters.AddWithValue("@issue_description", model.IssueDescription);

        connection.Open();
        command.ExecuteNonQuery();

        _auditService.Log(
            "CREATE",
            "ADMIN_MACHINE_ALERTS",
            model.MachineId.ToString(),
            "machine_id,alert_type,severity_level,title,description,status",
            newValues: model.IssueDescription,
            description: "Báo máy hỏng và tạo cảnh báo");
    }

    public void CreateRepairLogFromAlert(long alertId, long technicianId)
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("sp_CreateRepairLogFromAlert", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.AddWithValue("@alert_id", alertId);
        command.Parameters.AddWithValue("@technician_id", technicianId);

        connection.Open();
        command.ExecuteNonQuery();

        _auditService.Log(
            "CREATE",
            "ADMIN_MAINTENANCE_LOGS",
            alertId.ToString(),
            "alert_id,technician_id,status",
            newValues: $"AlertId: {alertId}; TechnicianId: {technicianId}",
            description: "Tạo phiếu sửa chữa từ cảnh báo");
    }

    public void GenerateOverdueMaintenanceAlerts()
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("sp_GenerateOverdueMaintenanceAlerts", connection);
        command.CommandType = CommandType.StoredProcedure;

        connection.Open();
        command.ExecuteNonQuery();

        _auditService.Log(
            "CREATE",
            "ADMIN_MACHINE_ALERTS",
            changedColumns: "alert_code,machine_id,alert_type,severity_level,title,description,status",
            description: "Tạo cảnh báo bảo trì quá hạn");
    }

    private static MachineAlertViewModel ReadAlert(SqlDataReader reader)
    {
        return new MachineAlertViewModel
        {
            Id = Convert.ToInt64(reader["id"]),
            AlertCode = reader["alert_code"].ToString() ?? "",
            MachineCode = reader["machine_code"].ToString() ?? "",
            MachineName = reader["machine_name"].ToString() ?? "",
            AlertType = Convert.ToInt32(reader["alert_type"]),
            AlertTypeName = reader["alert_type_name"].ToString() ?? "",
            SeverityLevel = Convert.ToInt32(reader["severity_level"]),
            SeverityName = reader["severity_name"].ToString() ?? "",
            Title = reader["title"].ToString() ?? "",
            Description = reader["description"]?.ToString(),
            DetectedAt = Convert.ToDateTime(reader["detected_at"]),
            Status = Convert.ToInt32(reader["status"]),
            StatusName = reader["status_name"].ToString() ?? ""
        };
    }
}
