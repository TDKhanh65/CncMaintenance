namespace CncMaintenance.Web.Services;

using CncMaintenance.Web.Models.Audit;
using Microsoft.Data.SqlClient;
using System.Data;

public class AuditService
{
    private readonly string _connectionString;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public AuditService(IConfiguration configuration, IHttpContextAccessor httpContextAccessor)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
        _httpContextAccessor = httpContextAccessor;
    }

    public void Log(
        string actionName,
        string tableName,
        string? recordId = null,
        string? changedColumns = null,
        string? oldValues = null,
        string? newValues = null,
        string? description = null)
    {
        using var connection = new SqlConnection(_connectionString);
        connection.Open();
        EnsureAuditTable(connection);

        var session = _httpContextAccessor.HttpContext?.Session;
        var userName = session?.GetString("Username");
        var fullName = session?.GetString("FullName");
        var roleName = session?.GetString("RoleName");

        using var command = new SqlCommand("""
            INSERT INTO ADMIN_AUDIT_LOGS
            (action_name, table_name, record_id, changed_columns, old_values, new_values, description, user_name, full_name, role_name, created_at)
            VALUES
            (@action_name, @table_name, @record_id, @changed_columns, @old_values, @new_values, @description, @user_name, @full_name, @role_name, GETDATE())
            """, connection);

        command.Parameters.Add("@action_name", SqlDbType.NVarChar, 50).Value = actionName;
        command.Parameters.Add("@table_name", SqlDbType.NVarChar, 128).Value = tableName;
        command.Parameters.Add("@record_id", SqlDbType.NVarChar, 100).Value = (object?)recordId ?? DBNull.Value;
        command.Parameters.Add("@changed_columns", SqlDbType.NVarChar, -1).Value = (object?)changedColumns ?? DBNull.Value;
        command.Parameters.Add("@old_values", SqlDbType.NVarChar, -1).Value = (object?)oldValues ?? DBNull.Value;
        command.Parameters.Add("@new_values", SqlDbType.NVarChar, -1).Value = (object?)newValues ?? DBNull.Value;
        command.Parameters.Add("@description", SqlDbType.NVarChar, -1).Value = (object?)description ?? DBNull.Value;
        command.Parameters.Add("@user_name", SqlDbType.NVarChar, 100).Value = (object?)userName ?? DBNull.Value;
        command.Parameters.Add("@full_name", SqlDbType.NVarChar, 255).Value = (object?)fullName ?? DBNull.Value;
        command.Parameters.Add("@role_name", SqlDbType.NVarChar, 100).Value = (object?)roleName ?? DBNull.Value;

        command.ExecuteNonQuery();
    }

    public List<AuditLogViewModel> GetLogs()
    {
        var list = new List<AuditLogViewModel>();

        using var connection = new SqlConnection(_connectionString);
        connection.Open();
        EnsureAuditTable(connection);

        using var command = new SqlCommand("""
            SELECT TOP 300 *
            FROM ADMIN_AUDIT_LOGS
            ORDER BY id DESC
            """, connection);

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new AuditLogViewModel
            {
                Id = Convert.ToInt64(reader["id"]),
                ActionName = reader["action_name"].ToString() ?? "",
                TableName = reader["table_name"].ToString() ?? "",
                RecordId = reader["record_id"]?.ToString(),
                ChangedColumns = reader["changed_columns"]?.ToString(),
                OldValues = reader["old_values"]?.ToString(),
                NewValues = reader["new_values"]?.ToString(),
                Description = reader["description"]?.ToString(),
                UserName = reader["user_name"]?.ToString(),
                FullName = reader["full_name"]?.ToString(),
                RoleName = reader["role_name"]?.ToString(),
                CreatedAt = Convert.ToDateTime(reader["created_at"])
            });
        }

        return list;
    }

    private static void EnsureAuditTable(SqlConnection connection)
    {
        using var command = new SqlCommand("""
            IF OBJECT_ID('dbo.ADMIN_AUDIT_LOGS', 'U') IS NULL
            BEGIN
                CREATE TABLE dbo.ADMIN_AUDIT_LOGS
                (
                    id BIGINT IDENTITY(1,1) PRIMARY KEY,
                    action_name NVARCHAR(50) NOT NULL,
                    table_name NVARCHAR(128) NOT NULL,
                    record_id NVARCHAR(100) NULL,
                    changed_columns NVARCHAR(MAX) NULL,
                    old_values NVARCHAR(MAX) NULL,
                    new_values NVARCHAR(MAX) NULL,
                    description NVARCHAR(MAX) NULL,
                    user_name NVARCHAR(100) NULL,
                    full_name NVARCHAR(255) NULL,
                    role_name NVARCHAR(100) NULL,
                    created_at DATETIME NOT NULL DEFAULT GETDATE()
                );
            END
            """, connection);
        command.ExecuteNonQuery();
    }
}
