namespace CncMaintenance.Web.Services;

using CncMaintenance.Web.Models.Common;
using Microsoft.Data.SqlClient;

public class LookupService
{
    private readonly string _connectionString;

    public LookupService(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
    }

    public List<SelectOptionViewModel> GetMachines()
    {
        return GetOptions("SELECT id, machine_code + N' - ' + machine_name AS name FROM ADMIN_MACHINES ORDER BY machine_code");
    }

    public List<SelectOptionViewModel> GetTechnicians()
    {
        return GetOptions("""
            SELECT u.id, u.full_name AS name
            FROM ADMIN_USERS u
            JOIN ADMIN_ROLES r ON u.role_id = r.id
            WHERE u.is_active = 1
            ORDER BY u.full_name
            """);
    }

    public List<SelectOptionViewModel> GetSpareParts()
    {
        return GetOptions("SELECT id, part_code + N' - ' + part_name AS name FROM ADMIN_SPARE_PARTS ORDER BY part_code");
    }

    public List<SelectOptionViewModel> GetRoles()
    {
        return GetOptions("SELECT id, role_name AS name FROM ADMIN_ROLES ORDER BY role_name");
    }

    private List<SelectOptionViewModel> GetOptions(string sql)
    {
        var list = new List<SelectOptionViewModel>();

        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand(sql, connection);

        connection.Open();
        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            list.Add(new SelectOptionViewModel
            {
                Id = Convert.ToInt64(reader["id"]),
                Name = reader["name"].ToString() ?? ""
            });
        }

        return list;
    }
}
