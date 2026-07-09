using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TravelTech.Shared.DTOs;

public class ServiceContract
{
    public string Code { get; set; } = "";

    public string Description { get; set; } = "";

    public string PassengerName { get; set; } = "";

    public string Status { get; set; } = "";

    public string VendorCode { get; set; } = "";

    public string RawText { get; set; } = "";

    public string PassportNumber { get; set; } = "";

    public string Nationality { get; set; } = "";

    public string PassportExpiry { get; set; } = "";

    public string Email { get; set; } = "";

    public string Mobile { get; set; } = "";
}