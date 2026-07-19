using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.Collections.Generic;

namespace TravelTech.Shared.Models;

public class JourneyModel
{
    public int JourneyNumber { get; set; }

    public List<SegmentModel> Segments { get; set; } = new();

    public bool IsOutbound { get; set; }

    public bool IsReturn { get; set; }

    public bool IsMultiCity { get; set; }
}