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
}