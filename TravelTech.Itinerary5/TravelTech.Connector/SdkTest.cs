using System;
using System.Windows;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TravelTech.Connector.Providers;

namespace TravelTech.Connector;

public static class SdkTest
{
    public static string Test()
    {
        try
        {
            var provider = new TravelportBookingProvider();

            var booking = provider.GetBooking("ABC123");

            if (booking == null)
                return "Booking not found.";

            return $"SUCCESS!\n\nRecord Locator: {booking.RecordLocator}";
        }
        catch (Exception ex)
        {
            return ex.ToString();
        }
    }
}