namespace CncMaintenance.Web.Models.SpareParts;

public class SparePartViewModel
{
    public long Id { get; set; }
    public string PartCode { get; set; } = "";
    public string PartName { get; set; } = "";
    public string? Unit { get; set; }
    public decimal UnitPrice { get; set; }
    public int StockQuantity { get; set; }
}
