using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Travelport.TravelData;
using Travelport.TravelData.Factory;

namespace TravelTech.Connector.Providers;

public class TravelportBookingProvider
{
    private readonly CommunicationFactory _factory;

    public TravelportBookingProvider()
    {
        _factory =
            CommunicationFactory.CreateFactoryFromConfigFile();
    }

    public BookingFile? GetBooking(string pnr)
    {
        if (string.IsNullOrWhiteSpace(pnr))
            return null;

        try
        {
            return _factory.RetrieveBookingFile(pnr);
        }
        catch (Exception ex)
        {
            throw new Exception(
                $"RetrieveBookingFile failed: {ex.Message}", ex);
        }
    }
}