namespace TravelTech.Smartpoint.Bridge.Models
{
    internal sealed class FqBaggageAllowance
    {
        public string CarrierCode { get; set; }

        public string OriginAirport { get; set; }

        public string DestinationAirport { get; set; }

        public int PieceCount { get; set; }

        public int BagNumber { get; set; }

        public int WeightKg { get; set; }

        public int WeightLb { get; set; }
    }
}