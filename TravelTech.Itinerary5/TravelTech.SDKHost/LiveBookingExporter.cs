using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TravelTech.SDKHost
{
    public class LiveBookingExporter
    {
        public void Export()
        {
            var session = new SmartpointSession();

            var factory = session.GetCommunicationFactory();

            if (factory == null)
            {
                Console.WriteLine("No active Smartpoint session found.");
                return;
            }

            Console.WriteLine(factory.GetType().FullName);
        }
    }
}