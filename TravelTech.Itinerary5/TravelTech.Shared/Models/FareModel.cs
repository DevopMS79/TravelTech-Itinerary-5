namespace TravelTech.Shared.Models;

public class FareModel
{
    // ============================================================
    // Currency
    // ============================================================

    public string Currency { get; set; } = "";

    // ============================================================
    // Fare Breakdown
    // ============================================================

    public decimal BaseFare { get; set; }

    public decimal Taxes { get; set; }

    public decimal ServiceCharge { get; set; }

    public decimal Discount { get; set; }

    public decimal TotalFare { get; set; }

    // ============================================================
    // Fare Rules
    // ============================================================

    public bool IsRefundable { get; set; }

    public bool IsExchangeable { get; set; }

    // ============================================================
    // Computed
    // ============================================================

    public string DisplayTotal =>
        $"{Currency} {TotalFare:N2}";
}