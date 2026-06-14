using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TravelTech.Shared.Models;

public class FareSettingsModel
{
    public bool ShowFare { get; set; }

    public bool ShowTaxes { get; set; }

    public bool ShowServiceCharges { get; set; }

    public bool ShowNetFare { get; set; }

    public bool ShowSellingFare { get; set; }

    public bool HideFareCompletely { get; set; }

    public bool AllowFareEditing { get; set; }

    public bool AllowServiceChargeEditing { get; set; }

    public bool LockFareAfterSave { get; set; }

    public string DisplayMode { get; set; } = "FullFare";
}
