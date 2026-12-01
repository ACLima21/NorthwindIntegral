namespace NorthwindIntegral.Models;

public partial class EmployeeTerritory
{
    public short EmployeeId { get; set; }
    public string TerritoryId { get; set; } = null!;

    public virtual Employee Employee { get; set; } = null!;
    public virtual Territory Territory { get; set; } = null!;
}