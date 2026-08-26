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
}