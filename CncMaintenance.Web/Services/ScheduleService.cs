namespace CncMaintenance.Web.Services;

using CncMaintenance.Web.Models.Schedules;
using Microsoft.Data.SqlClient;
using System.Data;

public class ScheduleService
{
    private readonly string _connectionString;
    private readonly AuditService _auditService;

    public ScheduleService(IConfiguration configuration, AuditService auditService)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
        _auditService = auditService;
    }

    public List<MaintenanceScheduleViewModel> GetSchedules()
    {
        var list = new List<MaintenanceScheduleViewModel>();
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("""
            SELECT s.*, m.machine_code, m.machine_name,
                CASE s.status
                    WHEN 1 THEN N'Đang theo dõi'
                    WHEN 2 THEN N'Đã lên lịch'
                    WHEN 3 THEN N'Quá hạn'
                END AS status_name
            FROM ADMIN_MAINTENANCE_SCHEDULES s
            JOIN ADMIN_MACHINES m ON s.machine_id = m.id
            ORDER BY s.next_due_date
            """, connection);

        connection.Open();
        using var reader = command.ExecuteReader();
        while (reader.Read()) list.Add(ReadSchedule(reader));

        return list;
    }

    public MaintenanceScheduleViewModel? GetById(long id)
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("""
            SELECT s.*, m.machine_code, m.machine_name,
                CASE s.status
                    WHEN 1 THEN N'Đang theo dõi'
                    WHEN 2 THEN N'Đã lên lịch'
                    WHEN 3 THEN N'Quá hạn'
                END AS status_name
            FROM ADMIN_MAINTENANCE_SCHEDULES s
            JOIN ADMIN_MACHINES m ON s.machine_id = m.id
            WHERE s.id = @id
            """, connection);
        command.Parameters.AddWithValue("@id", id);

        connection.Open();
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadSchedule(reader) : null;
    }

    public void Create(MaintenanceScheduleViewModel model)
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("""
            INSERT INTO ADMIN_MAINTENANCE_SCHEDULES(machine_id, task_name, frequency_days, last_maintenance_date, next_due_date, status)
            VALUES(@machine_id, @task_name, @frequency_days, @last_maintenance_date, @next_due_date, @status)
            """, connection);
        AddParameters(command, model);

        connection.Open();
        command.ExecuteNonQuery();

        _auditService.Log(
            "CREATE",
            "ADMIN_MAINTENANCE_SCHEDULES",
            model.MachineId.ToString(),
            "machine_id,task_name,frequency_days,last_maintenance_date,next_due_date,status",
            newValues: $"Công việc: {model.TaskName}; Chu kỳ: {model.FrequencyDays}; Hạn: {model.NextDueDate:dd/MM/yyyy}",
            description: "Thêm lịch bảo trì");
    }

    public void Update(MaintenanceScheduleViewModel model)
    {
        var oldSchedule = GetById(model.Id);
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("""
            UPDATE ADMIN_MAINTENANCE_SCHEDULES
            SET machine_id = @machine_id,
                task_name = @task_name,
                frequency_days = @frequency_days,
                last_maintenance_date = @last_maintenance_date,
                next_due_date = @next_due_date,
                status = @status
            WHERE id = @id
            """, connection);
        command.Parameters.AddWithValue("@id", model.Id);
        AddParameters(command, model);

        connection.Open();
        command.ExecuteNonQuery();

        _auditService.Log(
            "UPDATE",
            "ADMIN_MAINTENANCE_SCHEDULES",
            model.Id.ToString(),
            "machine_id,task_name,frequency_days,last_maintenance_date,next_due_date,status",
            oldValues: oldSchedule == null ? null : $"Công việc: {oldSchedule.TaskName}; Hạn: {oldSchedule.NextDueDate:dd/MM/yyyy}; Status: {oldSchedule.Status}",
            newValues: $"Công việc: {model.TaskName}; Hạn: {model.NextDueDate:dd/MM/yyyy}; Status: {model.Status}",
            description: "Cập nhật lịch bảo trì");
    }

    public void Delete(long id)
    {
        var oldSchedule = GetById(id);
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("DELETE FROM ADMIN_MAINTENANCE_SCHEDULES WHERE id = @id", connection);
        command.Parameters.AddWithValue("@id", id);

        connection.Open();
        command.ExecuteNonQuery();

        _auditService.Log(
            "DELETE",
            "ADMIN_MAINTENANCE_SCHEDULES",
            id.ToString(),
            oldValues: oldSchedule == null ? null : $"Máy: {oldSchedule.MachineCode}; Công việc: {oldSchedule.TaskName}",
            description: "Xóa lịch bảo trì");
    }

    public void CompleteMaintenance(long id)
    {
        using var connection = new SqlConnection(_connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();

        try
        {
            long machineId;
            string taskName;

            using (var getCommand = new SqlCommand("""
                SELECT machine_id, task_name
                FROM ADMIN_MAINTENANCE_SCHEDULES
                WHERE id = @id
                """, connection, transaction))
            {
                getCommand.Parameters.Add("@id", SqlDbType.BigInt).Value = id;
                using var reader = getCommand.ExecuteReader();
                if (!reader.Read()) return;

                machineId = Convert.ToInt64(reader["machine_id"]);
                taskName = reader["task_name"].ToString() ?? "";
            }

            using (var updateCommand = new SqlCommand("""
                UPDATE ADMIN_MAINTENANCE_SCHEDULES
                SET last_maintenance_date = GETDATE(),
                    next_due_date = DATEADD(DAY, frequency_days, GETDATE()),
                    status = 1
                WHERE id = @id
                """, connection, transaction))
            {
                updateCommand.Parameters.Add("@id", SqlDbType.BigInt).Value = id;
                updateCommand.ExecuteNonQuery();
            }

            using (var closeAlertCommand = new SqlCommand("""
                UPDATE ADMIN_MACHINE_ALERTS
                SET status = 3
                WHERE machine_id = @machine_id
                  AND alert_type = 2
                  AND status IN (1, 2)
                  AND description = N'Công việc: ' + @task_name
                """, connection, transaction))
            {
                closeAlertCommand.Parameters.Add("@machine_id", SqlDbType.BigInt).Value = machineId;
                closeAlertCommand.Parameters.Add("@task_name", SqlDbType.NVarChar, 255).Value = taskName;
                closeAlertCommand.ExecuteNonQuery();
            }

            transaction.Commit();

            _auditService.Log(
                "UPDATE",
                "ADMIN_MAINTENANCE_SCHEDULES",
                id.ToString(),
                "last_maintenance_date,next_due_date,status",
                newValues: $"Công việc: {taskName}; Đã bảo trì; Hạn mới tự tính theo chu kỳ",
                description: "Kỹ thuật viên xác nhận đã bảo trì lịch");
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    private static void AddParameters(SqlCommand command, MaintenanceScheduleViewModel model)
    {
        command.Parameters.AddWithValue("@machine_id", model.MachineId);
        command.Parameters.AddWithValue("@task_name", model.TaskName);
        command.Parameters.AddWithValue("@frequency_days", model.FrequencyDays);
        command.Parameters.AddWithValue("@last_maintenance_date", (object?)model.LastMaintenanceDate ?? DBNull.Value);
        command.Parameters.AddWithValue("@next_due_date", model.NextDueDate);
        command.Parameters.AddWithValue("@status", model.Status);
    }

    private static MaintenanceScheduleViewModel ReadSchedule(SqlDataReader reader)
    {
        return new MaintenanceScheduleViewModel
        {
            Id = Convert.ToInt64(reader["id"]),
            MachineId = Convert.ToInt64(reader["machine_id"]),
            MachineCode = reader["machine_code"].ToString() ?? "",
            MachineName = reader["machine_name"].ToString() ?? "",
            TaskName = reader["task_name"].ToString() ?? "",
            FrequencyDays = Convert.ToInt32(reader["frequency_days"]),
            LastMaintenanceDate = reader["last_maintenance_date"] == DBNull.Value ? null : Convert.ToDateTime(reader["last_maintenance_date"]),
            NextDueDate = Convert.ToDateTime(reader["next_due_date"]),
            Status = Convert.ToInt32(reader["status"]),
            StatusName = reader["status_name"].ToString() ?? ""
        };
    }
}
