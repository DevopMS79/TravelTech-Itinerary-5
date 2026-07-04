using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using TravelTech.Smartpoint.Contracts;
using Travelport.TravelData.Factory;

namespace TravelTech.Smartpoint.Services
{
    public class SmartpointContext : ISmartpointContext
    {
        public GalileoDesktopFactory DesktopFactory { get; }

        public SmartpointContext(GalileoDesktopFactory desktopFactory)
        {
            DesktopFactory = desktopFactory;
        }
    }
}