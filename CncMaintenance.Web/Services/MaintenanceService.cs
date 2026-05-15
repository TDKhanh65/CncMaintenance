namespace CncMaintenance.Web.Services;

using CncMaintenance.Web.Models.Maintenance;
using Microsoft.Data.SqlClient;
using System.Data;

public class MaintenanceService
{
    private readonly string _connectionString;
    private readonly AuditService _auditService;

    public MaintenanceService(IConfiguration configuration, AuditService auditService)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
        _auditService = auditService;
    }

    public List<MaintenanceLogViewModel> GetLogs()
    {
        var list = new List<MaintenanceLogViewModel>();
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand(BaseLogSql() + " ORDER BY l.id DESC", connection);

        connection.Open();
        using var reader = command.ExecuteReader();
        while (reader.Read()) list.Add(ReadLog(reader));

        return list;
    }

    public MaintenanceLogViewModel? GetLogById(long id)
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand(BaseLogSql() + " WHERE l.id = @id", connection);
        command.Parameters.AddWithValue("@id", id);

        connection.Open();
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadLog(reader) : null;
    }

    public List<MaintenanceDetailViewModel> GetDetails(long maintenanceLogId)
    {
        var list = new List<MaintenanceDetailViewModel>();
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("""
            SELECT d.*, p.part_code, p.part_name
            FROM ADMIN_MAINTENANCE_DETAILS d
            JOIN ADMIN_SPARE_PARTS p ON d.part_id = p.id
            WHERE d.maintenance_log_id = @maintenance_log_id
            ORDER BY d.id
            """, connection);
        command.Parameters.AddWithValue("@maintenance_log_id", maintenanceLogId);

        connection.Open();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new MaintenanceDetailViewModel
            {
                Id = Convert.ToInt64(reader["id"]),
                MaintenanceLogId = Convert.ToInt64(reader["maintenance_log_id"]),
                PartId = Convert.ToInt64(reader["part_id"]),
                PartCode = reader["part_code"].ToString() ?? "",
                PartName = reader["part_name"].ToString() ?? "",
                Quantity = Convert.ToInt32(reader["quantity"]),
                PriceAtTime = Convert.ToDecimal(reader["price_at_time"])
            });
        }

        return list;
    }

    public void Create(MaintenanceLogViewModel model)
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("""
            INSERT INTO ADMIN_MAINTENANCE_LOGS
            (log_code, machine_id, technician_id, log_type, entry_date, issue_description, labor_cost, total_cost, status)
            VALUES
            (@log_code, @machine_id, @technician_id, @log_type, GETDATE(), @issue_description, @labor_cost, @labor_cost, 1)
            """, connection);
        command.Parameters.AddWithValue("@log_code", "LOG" + DateTime.Now.ToString("yyyyMMddHHmmss"));
        command.Parameters.AddWithValue("@machine_id", model.MachineId);
        command.Parameters.AddWithValue("@technician_id", model.TechnicianId);
        command.Parameters.AddWithValue("@log_type", model.LogType);
        command.Parameters.AddWithValue("@issue_description", (object?)model.IssueDescription ?? DBNull.Value);
        command.Parameters.AddWithValue("@labor_cost", model.LaborCost);

        connection.Open();
        command.ExecuteNonQuery();

        _auditService.Log(
            "CREATE",
            "ADMIN_MAINTENANCE_LOGS",
            model.MachineId.ToString(),
            "log_code,machine_id,technician_id,log_type,issue_description,labor_cost,total_cost,status",
            newValues: $"Máy: {model.MachineId}; KTV: {model.TechnicianId}; Loại: {model.LogType}",
            description: "Tạo phiếu bảo trì");
    }

    public void AddPart(AddPartToLogViewModel model)
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("sp_AddPartToMaintenanceLog", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.AddWithValue("@maintenance_log_id", model.MaintenanceLogId);
        command.Parameters.AddWithValue("@part_id", model.PartId);
        command.Parameters.AddWithValue("@quantity", model.Quantity);

        connection.Open();
        command.ExecuteNonQuery();

        _auditService.Log(
            "CREATE",
            "ADMIN_MAINTENANCE_DETAILS",
            model.MaintenanceLogId.ToString(),
            "maintenance_log_id,part_id,quantity,price_at_time",
            newValues: $"Phiếu: {model.MaintenanceLogId}; Vật tư: {model.PartId}; Số lượng: {model.Quantity}",
            description: "Thêm vật tư vào phiếu bảo trì và trừ tồn kho");
    }

    public void Complete(CompleteMaintenanceLogViewModel model)
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("sp_CompleteMaintenanceLog", connection);
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.AddWithValue("@maintenance_log_id", model.MaintenanceLogId);
        command.Parameters.AddWithValue("@solution_description", model.SolutionDescription);
        command.Parameters.AddWithValue("@labor_cost", model.LaborCost);

        connection.Open();
        command.ExecuteNonQuery();

        _auditService.Log(
            "UPDATE",
            "ADMIN_MAINTENANCE_LOGS",
            model.MaintenanceLogId.ToString(),
            "completion_date,solution_description,labor_cost,total_cost,status",
            newValues: $"Chi phí nhân công: {model.LaborCost:N0}; Giải pháp: {model.SolutionDescription}",
            description: "Hoàn tất phiếu bảo trì");
    }

    public void Delete(long id)
    {
        var oldLog = GetLogById(id);
        using var connection = new SqlConnection(_connectionString);
        connection.Open();

        using var detailCommand = new SqlCommand("DELETE FROM ADMIN_MAINTENANCE_DETAILS WHERE maintenance_log_id = @id", connection);
        detailCommand.Parameters.AddWithValue("@id", id);
        detailCommand.ExecuteNonQuery();

        using var logCommand = new SqlCommand("DELETE FROM ADMIN_MAINTENANCE_LOGS WHERE id = @id", connection);
        logCommand.Parameters.AddWithValue("@id", id);
        logCommand.ExecuteNonQuery();

        _auditService.Log(
            "DELETE",
            "ADMIN_MAINTENANCE_LOGS",
            id.ToString(),
            oldValues: oldLog == null ? null : $"Mã phiếu: {oldLog.LogCode}; Máy: {oldLog.MachineCode}; Trạng thái: {oldLog.StatusName}",
            description: "Xóa phiếu bảo trì và chi tiết vật tư");
    }

    private static string BaseLogSql()
    {
        return """
            SELECT l.*, m.machine_code, m.machine_name, u.full_name AS technician_name,
                CASE l.log_type
                    WHEN 1 THEN N'Bảo trì định kỳ'
                    WHEN 2 THEN N'Sửa chữa'
                    WHEN 3 THEN N'Kiểm tra'
                END AS log_type_name,
                CASE l.status
                    WHEN 1 THEN N'Đang xử lý'
                    WHEN 2 THEN N'Hoàn tất'
                    WHEN 3 THEN N'Hủy'
                END AS status_name
            FROM ADMIN_MAINTENANCE_LOGS l
            JOIN ADMIN_MACHINES m ON l.machine_id = m.id
            JOIN ADMIN_USERS u ON l.technician_id = u.id
            """;
    }

    private static MaintenanceLogViewModel ReadLog(SqlDataReader reader)
    {
        return new MaintenanceLogViewModel
        {
            Id = Convert.ToInt64(reader["id"]),
            LogCode = reader["log_code"].ToString() ?? "",
            MachineId = Convert.ToInt64(reader["machine_id"]),
            MachineCode = reader["machine_code"].ToString() ?? "",
            MachineName = reader["machine_name"].ToString() ?? "",
            TechnicianId = Convert.ToInt64(reader["technician_id"]),
            TechnicianName = reader["technician_name"].ToString() ?? "",
            LogType = Convert.ToInt32(reader["log_type"]),
            LogTypeName = reader["log_type_name"].ToString() ?? "",
            EntryDate = Convert.ToDateTime(reader["entry_date"]),
            CompletionDate = reader["completion_date"] == DBNull.Value ? null : Convert.ToDateTime(reader["completion_date"]),
            IssueDescription = reader["issue_description"]?.ToString(),
            SolutionDescription = reader["solution_description"]?.ToString(),
            LaborCost = Convert.ToDecimal(reader["labor_cost"]),
            TotalCost = Convert.ToDecimal(reader["total_cost"]),
            Status = Convert.ToInt32(reader["status"]),
            StatusName = reader["status_name"].ToString() ?? ""
        };
    }
}
