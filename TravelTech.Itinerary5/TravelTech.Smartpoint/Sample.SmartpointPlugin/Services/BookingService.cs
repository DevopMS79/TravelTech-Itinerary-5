using System.Diagnostics;
using Travelport.TravelData;
using TravelTech.Smartpoint.Bridge;

namespace TravelTech.Smartpoint.Services
{
    public class BookingService
    {
        public BookingFile CurrentBooking { get; private set; }

        public void SetCurrentBooking(BookingFile bookingFile)
        {
            CurrentBooking = bookingFile;

            Debug.WriteLine("========== TT5 ==========");
            Debug.WriteLine($"PNR: {bookingFile.RecordLocator}");
            Debug.WriteLine($"Passengers: {bookingFile.Passengers.Count}");
            Debug.WriteLine($"Segments: {bookingFile.AirSegments.Count}");

            Bridge.CurrentBookingExporter.Export(bookingFile);

            Debug.WriteLine("TT5 Export Complete");
        }

        //<----------------TEST CODES--------------->

        //        public void SetCurrentBooking(BookingFile bookingFile)
        //        {
        //            CurrentBooking = bookingFile;
        //            Debug.WriteLine("TT5 EXPORT STARTED");
        //            CurrentBookingExporter.Export(bookingFile);
        //            Debug.WriteLine("TT5 EXPORT FINISHED");
        //
        //            Debug.WriteLine("========== TT5 ==========");
        //            Debug.WriteLine("========== PASSENGERS ==========");
        //
        //            foreach (var passenger in bookingFile.Passengers)
        //            {
        //                Debug.WriteLine(passenger.GetType().FullName);
        //
        //                foreach (var prop in passenger.GetType().GetProperties())
        //                {
        //                    try
        //                    {
        //                        Debug.WriteLine($"{prop.Name} = {prop.GetValue(passenger)}");
        //                    }
        //                    catch
        //                    {
        //                    }
        //                }
        //
        //                Debug.WriteLine("--------------------------------");
        //            }
        //
        //            Debug.WriteLine("========== SEGMENTS ==========");
        //
        //            foreach (var segment in bookingFile.AirSegments)
        //            {
        //                Debug.WriteLine(segment.GetType().FullName);
        //
        //                foreach (var prop in segment.GetType().GetProperties())
        //                {
        //                    try
        //                    {
        //                        Debug.WriteLine($"{prop.Name} = {prop.GetValue(segment)}");
        //                    }
        //                    catch
        //                    {
        //                    }
        //                }
        //
        //                Debug.WriteLine("--------------------------------");
        //            }
        //
        //            Debug.WriteLine("========== PHONE NUMBERS ==========");
        //
        //            foreach (var phone in bookingFile.PhoneNumbers)
        //            {
        //                Debug.WriteLine(phone.GetType().FullName);
        //
        //                foreach (var prop in phone.GetType().GetProperties())
        //                {
        //                    try
        //                    {
        //                        Debug.WriteLine($"{prop.Name} = {prop.GetValue(phone)}");
        //                    }
        //                    catch
        //                    {
        //                    }
        //                }
        //
        //                Debug.WriteLine("--------------------------------");
        //            }
        //
        //            Debug.WriteLine("========== EMAIL ADDRESSES ==========");
        //
        //            foreach (var email in bookingFile.EmailAddresses)
        //            {
        //                Debug.WriteLine(email.GetType().FullName);
        //
        //                foreach (var prop in email.GetType().GetProperties())
        //                {
        //                    try
        //                    {
        //                        Debug.WriteLine($"{prop.Name} = {prop.GetValue(email)}");
        //                    }
        //                    catch
        //                    {
        //                    }
        //                }
        //
        //                Debug.WriteLine("--------------------------------");
        //            }
        //
        //            Debug.WriteLine("========== REMARKS ==========");
        //
        //            foreach (var remark in bookingFile.Remarks)
        //            {
        //                Debug.WriteLine(remark.GetType().FullName);
        //
        //                foreach (var prop in remark.GetType().GetProperties())
        //                {
        //                    try
        //                    {
        //                        Debug.WriteLine($"{prop.Name} = {prop.GetValue(remark)}");
        //                    }
        //                    catch
        //                    {
        //                    }
        //                }
        //
        //                Debug.WriteLine("--------------------------------");
        //            }
        //
        //            Debug.WriteLine("========== SEGMENT ASSOCIATED REMARKS ==========");
        //
        //            foreach (var segment in bookingFile.AirSegments)
        //            {
        //                foreach (var remark in segment.AssociateRemarks)
        //                {
        //                    Debug.WriteLine(remark.GetType().FullName);
        //
        //                    foreach (var prop in remark.GetType().GetProperties())
        //                    {
        //                        try
        //                        {
        //                            Debug.WriteLine($"{prop.Name} = {prop.GetValue(remark)}");
        //                        }
        //                        catch
        //                        {
        //                        }
        //                    }
        //
        //                    Debug.WriteLine("--------------------------------");
        //                }
        //            }
        //
        //            Debug.WriteLine("========== BOOKINGFILE COLLECTIONS ==========");
        //
        //            foreach (var prop in bookingFile.GetType().GetProperties())
        //            {
        //                try
        //                {
        //                    var value = prop.GetValue(bookingFile);
        //
        //                    if (value != null)
        //                    {
        //                        Debug.WriteLine($"{prop.Name} : {value.GetType().FullName}");
        //                    }
        //                }
        //                catch
        //                {
        //                }
        //            }
        //
        //            Debug.WriteLine("========== VENDOR REMARKS ==========");
        //
        //            foreach (var remark in bookingFile.VendorRemarks)
        //            {
        //                Debug.WriteLine(remark.GetType().FullName);
        //
        //                foreach (var prop in remark.GetType().GetProperties())
        //                {
        //                    try
        //                    {
        //                        Debug.WriteLine($"{prop.Name} = {prop.GetValue(remark)}");
        //                    }
        //                    catch
        //                    {
        //                    }
        //                }
        //
        //                Debug.WriteLine("--------------------------------");
        //            }
        //
        //            Debug.WriteLine("========== MANUAL SSRS ==========");
        //
        //            foreach (var ssr in bookingFile.ManualSsrs)
        //            {
        //                Debug.WriteLine(ssr.GetType().FullName);
        //
        //                foreach (var prop in ssr.GetType().GetProperties())
        //                {
        //                    try
        //                    {
        //                        Debug.WriteLine($"{prop.Name} = {prop.GetValue(ssr)}");
        //                    }
        //                    catch
        //                    {
        //                    }
        //                }
        //
        //                Debug.WriteLine("--------------------------------");
        //            }
        //
        //            Debug.WriteLine("========== TICKET ISSUE ==========");
        //
        //            var ticketIssue = bookingFile.TicketIssue;
        //
        //            if (ticketIssue != null)
        //            {
        //                Debug.WriteLine(ticketIssue.GetType().FullName);
        //
        //                foreach (var prop in ticketIssue.GetType().GetProperties())
        //                {
        //                    try
        //                    {
        //                        Debug.WriteLine($"{prop.Name} = {prop.GetValue(ticketIssue)}");
        //                    }
        //                    catch
        //                    {
        //                    }
        //                }
        //            }
        //            else
        //            {
        //                Debug.WriteLine("TicketIssue = null");
        //            }
        //        }
    }
}