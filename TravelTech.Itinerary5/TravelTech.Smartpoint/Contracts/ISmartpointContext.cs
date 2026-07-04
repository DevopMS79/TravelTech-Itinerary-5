using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Travelport.TravelData.Factory;

namespace TravelTech.Smartpoint.Contracts
{
    public interface ISmartpointContext
    {
        GalileoDesktopFactory DesktopFactory { get; }
    }
}