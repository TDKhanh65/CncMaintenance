namespace CncMaintenance.Web.Services;

using CncMaintenance.Web.Models.Users;
using Microsoft.Data.SqlClient;
using System.Data;

public class RoleService
{
    private readonly string _connectionString;
    private readonly AuditService _auditService;

    public RoleService(IConfiguration configuration, AuditService auditService)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
        _auditService = auditService;
    }

    public List<RoleViewModel> GetRoles()
    {
        var list = new List<RoleViewModel>();
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("SELECT * FROM ADMIN_ROLES ORDER BY id", connection);

        connection.Open();
        using var reader = command.ExecuteReader();
        while (reader.Read()) list.Add(ReadRole(reader));

        return list;
    }

    public RoleViewModel? GetById(long id)
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("SELECT * FROM ADMIN_ROLES WHERE id = @id", connection);
        command.Parameters.AddWithValue("@id", id);

        connection.Open();
        using var reader = command.ExecuteReader();
        if (!reader.Read()) return null;

        var role = ReadRole(reader);
        reader.Close();

        role.SelectedPermissionIds = GetRolePermissionIds(id, connection);
        return role;
    }

    public void Create(RoleViewModel model)
    {
        using var connection = new SqlConnection(_connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();

        try
        {
            using var command = new SqlCommand("""
                INSERT INTO ADMIN_ROLES(role_name, is_active)
                OUTPUT INSERTED.id
                VALUES(@role_name, @is_active)
                """, connection, transaction);
            AddParameters(command, model);

            var roleId = Convert.ToInt64(command.ExecuteScalar());
            SaveRolePermissions(roleId, model.SelectedPermissionIds, connection, transaction);

            transaction.Commit();

            _auditService.Log(
                "CREATE",
                "ADMIN_ROLES",
                roleId.ToString(),
                "role_name,is_active,permissions",
                newValues: $"Vai trò: {model.RoleName}; Quyền: {string.Join(",", model.SelectedPermissionIds)}",
                description: "Thêm vai trò và gán quyền");
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public void Update(RoleViewModel model)
    {
        using var connection = new SqlConnection(_connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();

        try
        {
            using var command = new SqlCommand("UPDATE ADMIN_ROLES SET role_name = @role_name, is_active = @is_active WHERE id = @id", connection, transaction);
            command.Parameters.Add("@id", SqlDbType.BigInt).Value = model.Id;
            AddParameters(command, model);
            command.ExecuteNonQuery();

            SaveRolePermissions(model.Id, model.SelectedPermissionIds, connection, transaction);

            transaction.Commit();

            _auditService.Log(
                "UPDATE",
                "ADMIN_ROLES",
                model.Id.ToString(),
                "role_name,is_active,permissions",
                newValues: $"Vai trò: {model.RoleName}; Quyền: {string.Join(",", model.SelectedPermissionIds)}",
                description: "Cập nhật vai trò và quyền");
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public void Delete(long id)
    {
        var oldRole = GetById(id);
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("DELETE FROM ADMIN_ROLES WHERE id = @id", connection);
        command.Parameters.AddWithValue("@id", id);

        connection.Open();
        command.ExecuteNonQuery();

        _auditService.Log(
            "DELETE",
            "ADMIN_ROLES",
            id.ToString(),
            oldValues: oldRole == null ? null : $"Vai trò: {oldRole.RoleName}",
            description: "Xóa vai trò");
    }

    private static void AddParameters(SqlCommand command, RoleViewModel model)
    {
        command.Parameters.Add("@role_name", SqlDbType.NVarChar, 100).Value = model.RoleName;
        command.Parameters.Add("@is_active", SqlDbType.Bit).Value = model.IsActive;
    }

    private static RoleViewModel ReadRole(SqlDataReader reader)
    {
        return new RoleViewModel
        {
            Id = Convert.ToInt64(reader["id"]),
            RoleName = reader["role_name"].ToString() ?? "",
            IsActive = Convert.ToBoolean(reader["is_active"])
        };
    }

    public List<PermissionViewModel> GetPermissions()
    {
        var list = new List<PermissionViewModel>();
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("SELECT id, permission_code, permission_name FROM ADMIN_PERMISSIONS ORDER BY permission_code", connection);

        connection.Open();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new PermissionViewModel
            {
                Id = Convert.ToInt64(reader["id"]),
                PermissionCode = reader["permission_code"].ToString() ?? "",
                PermissionName = reader["permission_name"].ToString() ?? ""
            });
        }

        return list;
    }

    private static List<long> GetRolePermissionIds(long roleId, SqlConnection connection)
    {
        var ids = new List<long>();
        using var command = new SqlCommand("SELECT permission_id FROM ADMIN_ROLE_PERMISSIONS WHERE role_id = @role_id", connection);
        command.Parameters.Add("@role_id", SqlDbType.BigInt).Value = roleId;

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            ids.Add(Convert.ToInt64(reader["permission_id"]));
        }

        return ids;
    }

    private static void SaveRolePermissions(long roleId, List<long> permissionIds, SqlConnection connection, SqlTransaction transaction)
    {
        using var deleteCommand = new SqlCommand("DELETE FROM ADMIN_ROLE_PERMISSIONS WHERE role_id = @role_id", connection, transaction);
        deleteCommand.Parameters.Add("@role_id", SqlDbType.BigInt).Value = roleId;
        deleteCommand.ExecuteNonQuery();

        foreach (var permissionId in permissionIds.Distinct())
        {
            using var insertCommand = new SqlCommand("""
                INSERT INTO ADMIN_ROLE_PERMISSIONS(role_id, permission_id)
                VALUES(@role_id, @permission_id)
                """, connection, transaction);
            insertCommand.Parameters.Add("@role_id", SqlDbType.BigInt).Value = roleId;
            insertCommand.Parameters.Add("@permission_id", SqlDbType.BigInt).Value = permissionId;
            insertCommand.ExecuteNonQuery();
        }
    }
}
