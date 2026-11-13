using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TravelTech.Shared.Models;

public enum MarkupType
{
    FixedAmount,
    Percentage
}

public class FareSettingsModel
{
    public bool ShowFare { get; set; } = true;

    public bool AllowFareEditing { get; set; }

    public MarkupType MarkupType { get; set; } = MarkupType.FixedAmount;

    public decimal MarkupValue { get; set; }

    // Which fare lines are shown when ShowFare is on. All default to true
    // so existing settings files (which don't have these keys yet) keep
    // showing everything, exactly as before.
    public bool ShowBaseFare { get; set; } = true;

    public bool ShowTaxes { get; set; } = true;

    public bool ShowTaxBreakdown { get; set; } = true;

    public bool ShowServiceCharges { get; set; } = true;

    public bool ShowSellingFare { get; set; } = true;
}