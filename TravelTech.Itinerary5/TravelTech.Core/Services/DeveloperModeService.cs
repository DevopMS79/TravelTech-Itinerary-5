using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TravelTech.Core.Services;

public static class DeveloperModeService
{
    // Change this to false before customer releases.
    public static bool Enabled { get; set; } = true;
}