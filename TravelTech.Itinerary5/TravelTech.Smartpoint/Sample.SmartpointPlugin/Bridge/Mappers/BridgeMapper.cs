using System;
using System.Linq;
using System.Windows;
using Travelport.Smartpoint.Controls;
using Travelport.TravelData;
using TravelTech.Smartpoint.Bridge.Models;
using TravelTech.Smartpoint.Services;

namespace TravelTech.Smartpoint.Bridge.Mappers
{
    public static class BridgeMapper
    {
        public static BridgeDocument Map(BookingFile bookingFile)
        {
            var document = new BridgeDocument();

                        

            var references = new ReferenceProvider();
                        
            // --------------------------------------------------------4
            // Booking
            // --------------------------------------------------------

            document.Booking.PNR = bookingFile.RecordLocator;

            document.Booking.CreatedDate =
                bookingFile.CreationDate.ToString("yyyy-MM-ddTHH:mm:ss");

            // --------------------------------------------------------
            // Ticketing
            // --------------------------------------------------------

            document.Booking.TicketHasBeenIssued =
                bookingFile.TicketIssue.TicketHaveBeenIssued;

            document.Booking.ETicketExists =
                bookingFile.TicketIssue.ETicketExists;

            document.Booking.TicketIssuanceType =
                bookingFile.TicketIssue.IssuanceType.ToString();

            document.Booking.TicketActionDate =
                bookingFile.TicketIssue.ActionDateTime
                    .ToString("yyyy-MM-ddTHH:mm:ss");

            // --------------------------------------------------------
            // Passengers
            // --------------------------------------------------------

            foreach (var passenger in bookingFile.Passengers)
            {
                document.Passengers.Add(
                    new BridgePassenger
                    {
                        Title = passenger.Prefix ?? "",
                        FirstName = passenger.FirstName,
                        MiddleName = passenger.MiddleName ?? "",
                        LastName = passenger.LastName,
                        PassengerType = passenger.PassengerType.ToString(),
                        TicketNumber = "",
                        Email = ""
                    });
            }

            // --------------------------------------------------------
            // Segments
            // --------------------------------------------------------

            var firstReturnSegment = bookingFile.GetAirFirstReturnSegment();

            MessageBox.Show(
                firstReturnSegment == null
                    ? "First Return = NULL"
                    : $"First Return = {firstReturnSegment.Origin} -> {firstReturnSegment.Destination}");

            foreach (var segment in bookingFile.AirSegments)
            {
                var fromAirport = references.GetAirport(segment.Origin.ToString());
                var toAirport = references.GetAirport(segment.Destination.ToString());
                
                var aircraft = references.GetAircraft(segment.EquipmentType?.ToString());

                //MessageBox.Show(
                //    $"OperatingFlightName: {segment.OperatingFlightName}\n" +
                //    $"EquipmentType: {segment.EquipmentType}\n" +
                //    $"Carrier: {segment.Carrier}\n" +
                //    $"FlightNumber: {segment.FlightNumber}",
                //    "Air Segment");

                //MessageBox.Show(
                //    $"EquipmentType Null: {segment.EquipmentType == null}\n" +
                //    $"EquipmentType Type: {segment.EquipmentType?.GetType().FullName}\n" +
                //    $"EquipmentType ToString: {segment.EquipmentType}");

                document.Segments.Add(
                    new BridgeSegment
                    {
                        MarketingAirline = segment.Carrier.ToString(),
                        OperatingAirline = segment.Carrier.ToString(),
                        FlightNumber = segment.FlightNumber.ToString(),

                        IsFirstReturnSegment =
                            firstReturnSegment != null &&
                            ReferenceEquals(segment, firstReturnSegment),

                        BookingClass = segment.BookingClass ?? "",
                        Status = segment.SegmentStatusCode,

                        Aircraft = aircraft?.Name ?? segment.EquipmentType?.ToString() ?? "",

                        FromAirport = segment.Origin.ToString(),
                        FromAirportName = fromAirport?.AirportName ?? "",
                        FromCity = fromAirport?.CityName ?? "",
                        FromCountry = fromAirport?.CountryName ?? "",

                        ToAirport = segment.Destination.ToString(),
                        ToAirportName = toAirport?.AirportName ?? "",
                        ToCity = toAirport?.CityName ?? "",
                        ToCountry = toAirport?.CountryName ?? "",

                        DepartureTerminal = segment.OriginTerminal ?? "",
                        ArrivalTerminal = segment.DestinationTerminal ?? "",

                        DepartureTime = segment.StartDateTime.ToString("yyyy-MM-ddTHH:mm:ss"),
                        ArrivalTime = segment.EndDateTime.ToString("yyyy-MM-ddTHH:mm:ss"),
                                                
                    });
            }

            // --------------------------------------------------------
            // Contacts
            // --------------------------------------------------------

            foreach (var phone in bookingFile.PhoneNumbers)
            {
                if (!string.IsNullOrWhiteSpace(phone.PhoneNumber))
                {
                    document.Contacts.Add(
                        new BridgeContact
                        {
                            Type = "Phone",
                            Value = phone.PhoneNumber
                        });
                }
            }

            foreach (var email in bookingFile.EmailAddresses)
            {
                if (!string.IsNullOrWhiteSpace(email.Address))
                {
                    document.Contacts.Add(
                        new BridgeContact
                        {
                            Type = "Email",
                            Value = email.Address
                        });
                }
            }

            // --------------------------------------------------------
            // Vendor Remarks
            // --------------------------------------------------------

            foreach (var remark in bookingFile.VendorRemarks)
            {
                document.Remarks.Add(
                    new BridgeRemark
                    {
                        Category = remark.VendorType.ToString(),

                        VendorCode = remark.VendorCode ?? "",

                        Text = remark.Remark ?? "",

                        CreatedDate =
                            remark.CreatedDateTime
                                .ToString("yyyy-MM-ddTHH:mm:ss")
                    });
            }

            // --------------------------------------------------------
            // Manual SSRs
            // --------------------------------------------------------

            foreach (var ssr in bookingFile.ManualSsrs)
            {
                document.Services.Add(
                    new BridgeService
                    {
                        Code = ssr.Code ?? "",

                        Status = ssr.StatusCode ?? "",

                        VendorCode = ssr.VendorCode ?? "",

                        PassengerName =
                            $"{ssr.TextFirstName} {ssr.TextLastName}".Trim(),

                        RawText = ssr.Text ?? "",

                        PassportNumber =
                            ssr.TextMaskedPassportNumber ?? "",

                        Nationality =
                            ssr.TextNationalityCode ?? "",

                        PassportExpiry =
                            ssr.TextPassportExpirationDate ?? "",

                        Email =
                            ssr.TextEmailAddress ?? "",

                        Mobile =
                            ssr.TextMobileNumber ?? ""
                    });
            }

            
            return document;
        }


    }
}