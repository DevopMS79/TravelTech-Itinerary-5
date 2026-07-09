using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TravelTech.Shared.DTOs;

public class RemarkContract
{
    public string Category { get; set; } = "";

    public string VendorCode { get; set; } = "";

    public string Text { get; set; } = "";

    public DateTime CreatedDate { get; set; }
}