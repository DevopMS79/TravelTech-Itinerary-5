using System.Collections.Generic;

namespace TravelTech.Smartpoint.Bridge.Models
{
    public class BridgeDocument
    {
        public string SchemaVersion { get; set; } = "1.0";

        public BridgeBooking Booking { get; set; } = new BridgeBooking();

        public List<BridgePassenger> Passengers { get; set; } = new List<BridgePassenger>();

        public List<BridgeSegment> Segments { get; set; } = new List<BridgeSegment>();

        public List<BridgeTicket> Tickets { get; set; } = new List<BridgeTicket>();

        public List<BridgeContact> Contacts { get; set; } = new List<BridgeContact>();

        public List<BridgeRemark> Remarks { get; set; } = new List<BridgeRemark>();

        public List<BridgeService> Services { get; set; } = new List<BridgeService>();

        public List<BridgeEmd> Emds { get; set; } = new List<BridgeEmd>();
    }
}