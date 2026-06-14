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
    public bool AllowFareEditing { get; set; }
}
