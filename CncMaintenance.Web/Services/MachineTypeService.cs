namespace CncMaintenance.Web.Services;

using CncMaintenance.Web.Models.Machine;
using Microsoft.Data.SqlClient;

public class MachineTypeService
{
    private readonly string _connectionString;
    private readonly AuditService _auditService;

    public MachineTypeService(IConfiguration configuration, AuditService auditService)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
        _auditService = auditService;
    }

    public List<MachineTypeViewModel> GetTypes()
    {
        var list = new List<MachineTypeViewModel>();
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("SELECT * FROM ADMIN_MACHINE_TYPES ORDER BY id", connection);

        connection.Open();
        using var reader = command.ExecuteReader();
        while (reader.Read()) list.Add(ReadType(reader));

        return list;
    }

    public MachineTypeViewModel? GetById(long id)
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("SELECT * FROM ADMIN_MACHINE_TYPES WHERE id = @id", connection);
        command.Parameters.AddWithValue("@id", id);

        connection.Open();
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadType(reader) : null;
    }

    public void Create(MachineTypeViewModel model)
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("INSERT INTO ADMIN_MACHINE_TYPES(type_name, description) VALUES(@type_name, @description)", connection);
        AddParameters(command, model);

        connection.Open();
        command.ExecuteNonQuery();

        _auditService.Log(
            "CREATE",
            "ADMIN_MACHINE_TYPES",
            model.TypeName,
            "type_name,description",
            newValues: $"Loại máy: {model.TypeName}; Mô tả: {model.Description}",
            description: "Thêm loại máy");
    }

    public void Update(MachineTypeViewModel model)
    {
        var oldType = GetById(model.Id);
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("UPDATE ADMIN_MACHINE_TYPES SET type_name = @type_name, description = @description WHERE id = @id", connection);
        command.Parameters.AddWithValue("@id", model.Id);
        AddParameters(command, model);

        connection.Open();
        command.ExecuteNonQuery();

        _auditService.Log(
            "UPDATE",
            "ADMIN_MACHINE_TYPES",
            model.Id.ToString(),
            "type_name,description",
            oldValues: oldType == null ? null : $"Loại máy: {oldType.TypeName}; Mô tả: {oldType.Description}",
            newValues: $"Loại máy: {model.TypeName}; Mô tả: {model.Description}",
            description: "Cập nhật loại máy");
    }

    public void Delete(long id)
    {
        var oldType = GetById(id);
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("DELETE FROM ADMIN_MACHINE_TYPES WHERE id = @id", connection);
        command.Parameters.AddWithValue("@id", id);

        connection.Open();
        command.ExecuteNonQuery();

        _auditService.Log(
            "DELETE",
            "ADMIN_MACHINE_TYPES",
            id.ToString(),
            oldValues: oldType == null ? null : $"Loại máy: {oldType.TypeName}",
            description: "Xóa loại máy");
    }

    private static void AddParameters(SqlCommand command, MachineTypeViewModel model)
    {
        command.Parameters.AddWithValue("@type_name", model.TypeName);
        command.Parameters.AddWithValue("@description", (object?)model.Description ?? DBNull.Value);
    }

    private static MachineTypeViewModel ReadType(SqlDataReader reader)
    {
        return new MachineTypeViewModel
        {
            Id = Convert.ToInt64(reader["id"]),
            TypeName = reader["type_name"].ToString() ?? "",
            Description = reader["description"]?.ToString()
        };
    }
}
