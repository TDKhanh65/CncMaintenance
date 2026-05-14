namespace CncMaintenance.Web.Services;

using CncMaintenance.Web.Models.Machine;
using Microsoft.Data.SqlClient;
using System.Data;

public class MachineService
{
    private readonly string _connectionString;

    public MachineService(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
    }

    public List<MachineViewModel> GetMachines()
    {
        var list = new List<MachineViewModel>();

        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("sp_GetMachines", connection);
        command.CommandType = CommandType.StoredProcedure;

        connection.Open();
        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            list.Add(new MachineViewModel
            {
                Id = Convert.ToInt64(reader["id"]),
                MachineCode = reader["machine_code"].ToString() ?? "",
                MachineName = reader["machine_name"].ToString() ?? "",
                TypeName = reader["type_name"].ToString() ?? "",
                Manufacturer = reader["manufacturer"]?.ToString(),
                YearOfInstall = reader["year_of_install"] == DBNull.Value ? null : Convert.ToInt32(reader["year_of_install"]),
                Location = reader["location"]?.ToString(),
                Status = Convert.ToInt32(reader["status"]),
                StatusName = reader["status_name"].ToString() ?? ""
            });
        }

        return list;
    }

    public MachineViewModel? GetMachineById(long id)
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("""
            SELECT m.*, t.type_name
            FROM ADMIN_MACHINES m
            JOIN ADMIN_MACHINE_TYPES t ON m.type_id = t.id
            WHERE m.id = @id
            """, connection);

        command.Parameters.AddWithValue("@id", id);

        connection.Open();
        using var reader = command.ExecuteReader();

        if (!reader.Read()) return null;

        return new MachineViewModel
        {
            Id = Convert.ToInt64(reader["id"]),
            MachineCode = reader["machine_code"].ToString() ?? "",
            MachineName = reader["machine_name"].ToString() ?? "",
            TypeId = Convert.ToInt64(reader["type_id"]),
            TypeName = reader["type_name"].ToString() ?? "",
            Manufacturer = reader["manufacturer"]?.ToString(),
            YearOfInstall = reader["year_of_install"] == DBNull.Value ? null : Convert.ToInt32(reader["year_of_install"]),
            Location = reader["location"]?.ToString(),
            Status = Convert.ToInt32(reader["status"])
        };
    }

    public List<MachineTypeViewModel> GetMachineTypes()
    {
        var list = new List<MachineTypeViewModel>();

        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("SELECT id, type_name FROM ADMIN_MACHINE_TYPES ORDER BY id", connection);

        connection.Open();
        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            list.Add(new MachineTypeViewModel
            {
                Id = Convert.ToInt64(reader["id"]),
                TypeName = reader["type_name"].ToString() ?? ""
            });
        }

        return list;
    }

    public void CreateMachine(MachineViewModel model)
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("sp_CreateMachine", connection);
        command.CommandType = CommandType.StoredProcedure;

        command.Parameters.AddWithValue("@machine_code", model.MachineCode);
        command.Parameters.AddWithValue("@machine_name", model.MachineName);
        command.Parameters.AddWithValue("@type_id", model.TypeId);
        command.Parameters.AddWithValue("@manufacturer", model.Manufacturer ?? "");
        command.Parameters.AddWithValue("@year_of_install", model.YearOfInstall ?? 0);
        command.Parameters.AddWithValue("@location", model.Location ?? "");

        connection.Open();
        command.ExecuteNonQuery();
    }

    public void UpdateMachine(MachineViewModel model)
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("sp_UpdateMachine", connection);
        command.CommandType = CommandType.StoredProcedure;

        command.Parameters.AddWithValue("@id", model.Id);
        command.Parameters.AddWithValue("@machine_name", model.MachineName);
        command.Parameters.AddWithValue("@type_id", model.TypeId);
        command.Parameters.AddWithValue("@manufacturer", model.Manufacturer ?? "");
        command.Parameters.AddWithValue("@year_of_install", model.YearOfInstall ?? 0);
        command.Parameters.AddWithValue("@location", model.Location ?? "");
        command.Parameters.AddWithValue("@status", model.Status);

        connection.Open();
        command.ExecuteNonQuery();
    }

    public void DeleteMachine(long id)
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("sp_DeleteMachine", connection);
        command.CommandType = CommandType.StoredProcedure;

        command.Parameters.AddWithValue("@id", id);

        connection.Open();
        command.ExecuteNonQuery();
    }
}
