using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace TravelTech.Shared.Models;

public class FareModel
{
    public decimal BaseFare { get; set; }

    public decimal Taxes { get; set; }

    public decimal ServiceCharge { get; set; }

    public decimal Discount { get; set; }

    public decimal TotalFare { get; set; }

    public string Currency { get; set; } = "";

    // Convenience Property
    public string DisplayTotal =>
        $"{Currency} {TotalFare:N2}";
}