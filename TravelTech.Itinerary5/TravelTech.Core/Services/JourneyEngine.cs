using System;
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

        int journeyNumber = 1;

        var currentJourney = new JourneyModel
        {
            JourneyNumber = journeyNumber,
            IsOutbound = true
        };

        SegmentModel? previous = null;

        for (int i = 0; i < booking.Segments.Count; i++)
        {
            var segment = booking.Segments[i];

            // Start a new journey whenever the current segment
            // departs from somewhere other than the previous arrival.
            if (segment.IsFirstReturnSegment &&
                currentJourney.Segments.Count > 0)
            {
                journeys.Add(currentJourney);

                journeyNumber++;

                currentJourney = new JourneyModel
                {
                    JourneyNumber = journeyNumber,
                    IsReturn = true
                };

                previous = null;
            }

            if (previous == null)
            {
                segment.IsConnection = false;
                segment.IsStopover = false;
                segment.LayoverDuration = TimeSpan.Zero;
            }
            else
            {
                segment.LayoverDuration =
                    segment.DepartureTime - previous.ArrivalTime;

                segment.IsConnection =
                    !segment.IsFirstReturnSegment;

                segment.IsStopover =
                    segment.IsConnection &&
                    segment.LayoverDuration > TimeSpan.FromHours(24);
            }

            segment.JourneyNumber = journeyNumber;

            currentJourney.Segments.Add(segment);

            previous = segment;
        }

        journeys.Add(currentJourney);

        return journeys;
    }
}