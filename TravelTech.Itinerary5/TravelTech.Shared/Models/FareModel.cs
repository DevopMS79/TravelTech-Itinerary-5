using System.Collections.Generic;


namespace TravelTech.Shared.Models;

public class TaxLineItem
{
    public string Code { get; set; } = "";
    public decimal Amount { get; set; }
}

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

    // Individual tax codes/amounts (e.g. YQ 6.800, YR 8.800). Taxes
    // (above) remains the summed total.
    public List<TaxLineItem> TaxBreakdown { get; set; } = new List<TaxLineItem>();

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