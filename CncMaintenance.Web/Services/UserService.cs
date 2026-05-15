namespace CncMaintenance.Web.Services;

using CncMaintenance.Web.Models.Users;
using Microsoft.Data.SqlClient;
using System.Data;

public class UserService
{
    private readonly string _connectionString;
    private readonly AuditService? _auditService;

    public UserService(IConfiguration configuration, AuditService? auditService = null)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
        _auditService = auditService;
    }

    public UserViewModel? Login(string username, string password)
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("""
            SELECT u.*, r.role_name
            FROM ADMIN_USERS u
            JOIN ADMIN_ROLES r ON u.role_id = r.id
            WHERE u.username = @username
              AND u.password_hash = @password
              AND u.is_active = 1
            """, connection);
        command.Parameters.AddWithValue("@username", username);
        command.Parameters.AddWithValue("@password", password);

        connection.Open();
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadUser(reader) : null;
    }

    public List<string> GetPermissionCodes(long roleId)
    {
        var permissions = new List<string>();

        try
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand("""
                SELECT p.permission_code
                FROM ADMIN_ROLE_PERMISSIONS rp
                JOIN ADMIN_PERMISSIONS p ON rp.permission_id = p.id
                WHERE rp.role_id = @role_id
                ORDER BY p.permission_code
                """, connection);
            command.Parameters.Add("@role_id", SqlDbType.BigInt).Value = roleId;

            connection.Open();
            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                permissions.Add(reader["permission_code"].ToString() ?? "");
            }
        }
        catch (SqlException)
        {
            permissions = GetFallbackPermissions(roleId);
        }

        return permissions.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();
    }

    public List<UserViewModel> GetUsers()
    {
        var list = new List<UserViewModel>();
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("""
            SELECT u.*, r.role_name
            FROM ADMIN_USERS u
            JOIN ADMIN_ROLES r ON u.role_id = r.id
            ORDER BY u.id DESC
            """, connection);

        connection.Open();
        using var reader = command.ExecuteReader();
        while (reader.Read()) list.Add(ReadUser(reader));

        return list;
    }

    public UserViewModel? GetById(long id)
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("""
            SELECT u.*, r.role_name
            FROM ADMIN_USERS u
            JOIN ADMIN_ROLES r ON u.role_id = r.id
            WHERE u.id = @id
            """, connection);
        command.Parameters.AddWithValue("@id", id);

        connection.Open();
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadUser(reader) : null;
    }

    public void Create(UserViewModel model)
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("""
            INSERT INTO ADMIN_USERS(username, password_hash, full_name, role_id, is_active, phone, email, address)
            VALUES(@username, @password_hash, @full_name, @role_id, @is_active, @phone, @email, @address)
            """, connection);
        AddParameters(command, model, includePassword: true);

        connection.Open();
        command.ExecuteNonQuery();

        _auditService?.Log(
            "CREATE",
            "ADMIN_USERS",
            model.Username,
            "username,password_hash,full_name,role_id,is_active,phone,email,address",
            newValues: $"Tài khoản: {model.Username}; Họ tên: {model.FullName}; RoleId: {model.RoleId}",
            description: "Thêm người dùng");
    }

    public void Update(UserViewModel model)
    {
        var oldUser = GetById(model.Id);
        using var connection = new SqlConnection(_connectionString);
        var passwordSql = string.IsNullOrWhiteSpace(model.PasswordHash) ? "" : "password_hash = @password_hash,";
        using var command = new SqlCommand($"""
            UPDATE ADMIN_USERS
            SET full_name = @full_name,
                {passwordSql}
                role_id = @role_id,
                is_active = @is_active,
                phone = @phone,
                email = @email,
                address = @address
            WHERE id = @id
            """, connection);
        command.Parameters.AddWithValue("@id", model.Id);
        AddParameters(command, model, includePassword: !string.IsNullOrWhiteSpace(model.PasswordHash));

        connection.Open();
        command.ExecuteNonQuery();

        _auditService?.Log(
            "UPDATE",
            "ADMIN_USERS",
            model.Id.ToString(),
            string.IsNullOrWhiteSpace(model.PasswordHash)
                ? "full_name,role_id,is_active,phone,email,address"
                : "password_hash,full_name,role_id,is_active,phone,email,address",
            oldValues: oldUser == null ? null : $"Tên: {oldUser.FullName}; RoleId: {oldUser.RoleId}; Active: {oldUser.IsActive}",
            newValues: $"Tên: {model.FullName}; RoleId: {model.RoleId}; Active: {model.IsActive}",
            description: "Cập nhật người dùng");
    }

    public void Delete(long id)
    {
        var oldUser = GetById(id);
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("DELETE FROM ADMIN_USERS WHERE id = @id", connection);
        command.Parameters.AddWithValue("@id", id);

        connection.Open();
        command.ExecuteNonQuery();

        _auditService?.Log(
            "DELETE",
            "ADMIN_USERS",
            id.ToString(),
            oldValues: oldUser == null ? null : $"Tài khoản: {oldUser.Username}; Họ tên: {oldUser.FullName}",
            description: "Xóa người dùng");
    }

    private static void AddParameters(SqlCommand command, UserViewModel model, bool includePassword)
    {
        command.Parameters.AddWithValue("@username", model.Username);
        if (includePassword) command.Parameters.AddWithValue("@password_hash", model.PasswordHash);
        command.Parameters.AddWithValue("@full_name", model.FullName);
        command.Parameters.AddWithValue("@role_id", model.RoleId);
        command.Parameters.AddWithValue("@is_active", model.IsActive);
        command.Parameters.AddWithValue("@phone", (object?)model.Phone ?? DBNull.Value);
        command.Parameters.AddWithValue("@email", (object?)model.Email ?? DBNull.Value);
        command.Parameters.AddWithValue("@address", (object?)model.Address ?? DBNull.Value);
    }

    private static UserViewModel ReadUser(SqlDataReader reader)
    {
        return new UserViewModel
        {
            Id = Convert.ToInt64(reader["id"]),
            Username = reader["username"].ToString() ?? "",
            PasswordHash = reader["password_hash"].ToString() ?? "",
            FullName = reader["full_name"].ToString() ?? "",
            RoleId = Convert.ToInt64(reader["role_id"]),
            RoleName = reader["role_name"].ToString() ?? "",
            IsActive = Convert.ToBoolean(reader["is_active"]),
            Phone = reader["phone"]?.ToString(),
            Email = reader["email"]?.ToString(),
            Address = reader["address"]?.ToString()
        };
    }

    private static List<string> GetFallbackPermissions(long roleId)
    {
        var adminPermissions = new List<string>
        {
            "DASHBOARD_VIEW",
            "MACHINE_VIEW",
            "MACHINE_MANAGE",
            "ALERT_VIEW",
            "ALERT_MANAGE",
            "MAINTENANCE_VIEW",
            "MAINTENANCE_MANAGE",
            "SCHEDULE_VIEW",
            "SCHEDULE_MANAGE",
            "SPAREPART_VIEW",
            "SPAREPART_MANAGE",
            "USER_MANAGE",
            "ROLE_MANAGE"
        };

        return roleId switch
        {
            1 => adminPermissions,
            2 => new List<string>
            {
                "MACHINE_VIEW",
                "ALERT_VIEW",
                "ALERT_MANAGE",
                "MAINTENANCE_VIEW",
                "MAINTENANCE_MANAGE",
                "SCHEDULE_VIEW",
                "SPAREPART_VIEW",
                "SPAREPART_MANAGE"
            },
            3 => new List<string>
            {
                "DASHBOARD_VIEW",
                "MACHINE_VIEW",
                "ALERT_VIEW",
                "MAINTENANCE_VIEW",
                "SCHEDULE_VIEW",
                "SPAREPART_VIEW"
            },
            _ => new List<string> { "DASHBOARD_VIEW" }
        };
    }
}
