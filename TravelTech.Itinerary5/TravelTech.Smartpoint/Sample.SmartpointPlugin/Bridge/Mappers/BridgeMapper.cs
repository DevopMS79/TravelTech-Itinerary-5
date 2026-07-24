using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using Travelport.Smartpoint.Controls;
using Travelport.TravelData;
using Travelport.TravelData.UniversalApiAir;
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
            // Ticket Number Lookup
            // --------------------------------------------------------

            //TEST//

            //int fareIndex = 1;
            //
            //foreach (var fare in bookingFile.FiledFares)
            //{
            //    foreach (var p in fare.AdditionalPassengerInformation)
            //    {
            //        MessageBox.Show(
            //            $"TicketHaveBeenIssued : {bookingFile.TicketIssue.TicketHaveBeenIssued}\n" +
            //            $"ETicketExists        : {bookingFile.TicketIssue.ETicketExists}\n" +
            //            $"IssuanceType         : {bookingFile.TicketIssue.IssuanceType}\n" +
            //            $"ActionDate           : {bookingFile.TicketIssue.ActionDateTime}",
            //            "TicketIssue");
            //    }
            //
            //    fareIndex++;
            //}

            var ticketLookup = bookingFile.FiledFares
                .SelectMany(q => q.AdditionalPassengerInformation)
                .Where(p => p.Passenger != null)
                .GroupBy(p => p.Passenger)
                .ToDictionary(
                    g => g.Key,
                    g => g.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x.TicketNumber))
                          ?.TicketNumber ?? "");


            // --------------------------------------------------------
            // TKNE (Schedule Change / Reissue) Lookup
            // --------------------------------------------------------

            var tkneLookup = bookingFile.ProgrammaticSsrs
                .Where(s =>
                    s.Code == "TKNE" &&
                    !string.IsNullOrWhiteSpace(s.Text))
                .SelectMany(s => s.Passengers.Select(p => new
                {
                    Passenger = p,
                    Ticket = ExtractTicketNumber(s.Text)
                }))
                .GroupBy(x => x.Passenger)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(x => x.Ticket).FirstOrDefault());

                        
            // --------------------------------------------------------
            // Document.Tickets
            // --------------------------------------------------------

            // Filed Fare tickets
            foreach (var fare in bookingFile.FiledFares)
            {
                foreach (var info in fare.AdditionalPassengerInformation)
                {
                    if (info.Passenger == null ||
                        string.IsNullOrWhiteSpace(info.TicketNumber))
                    {
                        continue;
                    }

                    document.Tickets.Add(new BridgeTicket
                    {
                        TicketNumber = info.TicketNumber,
                        PassengerName =
                            $"{info.Passenger.FirstName} {info.Passenger.LastName}".Trim(),
                        Coupon = 0,
                        Airline = "",
                        Status = "Issued"
                    });
                }
            }

            // TKNE tickets (Schedule Change / Reissue)
            foreach (var ssr in bookingFile.ProgrammaticSsrs.Where(s =>
                         s.Code == "TKNE" &&
                         !string.IsNullOrWhiteSpace(s.Text)))
            {
                //MessageBox.Show(
                //    $"Code       : {ssr.Code}\n" +
                //    $"VendorCode : '{ssr.VendorCode}'\n" +
                //    $"StatusCode : {ssr.StatusCode}\n" +
                //    $"Text       : {ssr.Text}",
                //    "TKNE SSR");

                string ticketNumber = ExtractTicketNumber(ssr.Text);

                int coupon = 0;

                int couponIndex = ssr.Text.IndexOf('C');
                if (couponIndex >= 0 &&
                    couponIndex + 1 < ssr.Text.Length)
                {
                    int.TryParse(ssr.Text.Substring(couponIndex + 1), out coupon);
                }

                foreach (var passenger in ssr.Passengers)
                {
                    document.Tickets.Add(new BridgeTicket
                    {
                        TicketNumber = ticketNumber,
                        PassengerName =
                            $"{passenger.FirstName} {passenger.LastName}".Trim(),

                        Coupon = coupon,

                        SegmentNumber = ssr.Segment.SegmentNumber,

                        Airline = ssr.Segment.Carrier.Code,

                        Status = ssr.StatusCode
                    });

                    var carrier = ssr.Segment.Carrier;
                    
                }
            }


            // --------------------------------------------------------
            // Passengers
            // --------------------------------------------------------

            foreach (var passenger in bookingFile.Passengers)
            {
                string ticketNumber = "";

                if (ticketLookup.TryGetValue(passenger, out var filedFareTicket) &&
                    !string.IsNullOrWhiteSpace(filedFareTicket))
                {
                    ticketNumber = filedFareTicket;
                }
                else if (tkneLookup.TryGetValue(passenger, out var tkneTicket) &&
                         !string.IsNullOrWhiteSpace(tkneTicket))
                {
                    ticketNumber = tkneTicket;
                }

                document.Passengers.Add(
                    new BridgePassenger
                    {
                        Title = passenger.Prefix ?? "",
                        FirstName = passenger.FirstName,
                        MiddleName = passenger.MiddleName ?? "",
                        LastName = passenger.LastName,
                        PassengerType = passenger.PassengerType.ToString(),

                        TicketNumber = ticketNumber,

                        Email = ""
                    });
            }

            // --------------------------------------------------------
            // Segments
            // --------------------------------------------------------

            var firstReturnSegment = bookingFile.GetAirFirstReturnSegment();
            
            //MessageBox.Show(
            //    firstReturnSegment == null
            //        ? "First Return = NULL"
            //        : $"First Return = {firstReturnSegment.Origin} -> {firstReturnSegment.Destination}");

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
                        SegmentNumber = segment.SegmentNumber,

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

        private static string ExtractTicketNumber(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return "";

            int couponIndex = text.IndexOf('C');

            if (couponIndex > 0)
                return text.Substring(0, couponIndex);

            return text;
        }


    }
}