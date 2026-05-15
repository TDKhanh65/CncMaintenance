namespace CncMaintenance.Web.Services;

using CncMaintenance.Web.Models.SpareParts;
using Microsoft.Data.SqlClient;

public class SparePartService
{
    private readonly string _connectionString;
    private readonly AuditService _auditService;

    public SparePartService(IConfiguration configuration, AuditService auditService)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
        _auditService = auditService;
    }

    public List<SparePartViewModel> GetSpareParts()
    {
        var list = new List<SparePartViewModel>();
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("SELECT * FROM ADMIN_SPARE_PARTS ORDER BY id DESC", connection);

        connection.Open();
        using var reader = command.ExecuteReader();
        while (reader.Read()) list.Add(ReadPart(reader));

        return list;
    }

    public SparePartViewModel? GetById(long id)
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("SELECT * FROM ADMIN_SPARE_PARTS WHERE id = @id", connection);
        command.Parameters.AddWithValue("@id", id);

        connection.Open();
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadPart(reader) : null;
    }

    public void Create(SparePartViewModel model)
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("""
            INSERT INTO ADMIN_SPARE_PARTS(part_code, part_name, unit, unit_price, stock_quantity)
            VALUES(@part_code, @part_name, @unit, @unit_price, @stock_quantity)
            """, connection);
        AddParameters(command, model);

        connection.Open();
        command.ExecuteNonQuery();

        _auditService.Log(
            "CREATE",
            "ADMIN_SPARE_PARTS",
            model.PartCode,
            "part_code,part_name,unit,unit_price,stock_quantity",
            newValues: $"Mã: {model.PartCode}; Tên: {model.PartName}; Tồn: {model.StockQuantity}",
            description: "Thêm vật tư");
    }

    public void Update(SparePartViewModel model)
    {
        var oldPart = GetById(model.Id);
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("""
            UPDATE ADMIN_SPARE_PARTS
            SET part_name = @part_name,
                unit = @unit,
                unit_price = @unit_price,
                stock_quantity = @stock_quantity
            WHERE id = @id
            """, connection);
        command.Parameters.AddWithValue("@id", model.Id);
        AddParameters(command, model);

        connection.Open();
        command.ExecuteNonQuery();

        _auditService.Log(
            "UPDATE",
            "ADMIN_SPARE_PARTS",
            model.Id.ToString(),
            "part_name,unit,unit_price,stock_quantity",
            oldValues: oldPart == null ? null : $"Tên: {oldPart.PartName}; Giá: {oldPart.UnitPrice:N0}; Tồn: {oldPart.StockQuantity}",
            newValues: $"Tên: {model.PartName}; Giá: {model.UnitPrice:N0}; Tồn: {model.StockQuantity}",
            description: "Cập nhật vật tư");
    }

    public void Delete(long id)
    {
        var oldPart = GetById(id);
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("DELETE FROM ADMIN_SPARE_PARTS WHERE id = @id", connection);
        command.Parameters.AddWithValue("@id", id);

        connection.Open();
        command.ExecuteNonQuery();

        _auditService.Log(
            "DELETE",
            "ADMIN_SPARE_PARTS",
            id.ToString(),
            oldValues: oldPart == null ? null : $"Mã: {oldPart.PartCode}; Tên: {oldPart.PartName}",
            description: "Xóa vật tư");
    }

    private static void AddParameters(SqlCommand command, SparePartViewModel model)
    {
        command.Parameters.AddWithValue("@part_code", model.PartCode);
        command.Parameters.AddWithValue("@part_name", model.PartName);
        command.Parameters.AddWithValue("@unit", (object?)model.Unit ?? DBNull.Value);
        command.Parameters.AddWithValue("@unit_price", model.UnitPrice);
        command.Parameters.AddWithValue("@stock_quantity", model.StockQuantity);
    }

    private static SparePartViewModel ReadPart(SqlDataReader reader)
    {
        return new SparePartViewModel
        {
            Id = Convert.ToInt64(reader["id"]),
            PartCode = reader["part_code"].ToString() ?? "",
            PartName = reader["part_name"].ToString() ?? "",
            Unit = reader["unit"]?.ToString(),
            UnitPrice = Convert.ToDecimal(reader["unit_price"]),
            StockQuantity = Convert.ToInt32(reader["stock_quantity"])
        };
    }
}
