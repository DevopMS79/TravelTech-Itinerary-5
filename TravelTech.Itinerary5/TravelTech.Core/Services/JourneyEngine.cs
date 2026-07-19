using System.Collections.Generic;
using TravelTech.Shared.Models;

namespace TravelTech.Core.Services;

public class JourneyEngine
{
    public List<JourneyModel> BuildJourneys(BookingModel booking)
    {
        var journeys = new List<JourneyModel>();

        if (booking == null || booking.Segments.Count == 0)
            return journeys;

        var currentJourney = new JourneyModel
        {
            JourneyNumber = 1,
            IsOutbound = true
        };

        foreach (var segment in booking.Segments)
        {
            currentJourney.Segments.Add(segment);
        }

        journeys.Add(currentJourney);

        return journeys;
    }
}