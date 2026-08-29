using System;
using System.Collections.Generic;
using System.Text;

namespace GefahrgutRechner.Models
{
    public class DangerousGood
    {
        public int Id { get; set; }

        public string UnNumber { get; set; } = string.Empty;

        public int SequenceNumber { get; set; }

        public string? Name { get; set; } = string.Empty;

        public string? Specification { get; set; }

        public string? HazardClass { get; set; }

        public string? ClassificationCode { get; set; }

        public string? PackingGroup { get; set; }

        public int? TransportCategory { get; set; }

        //public decimal? AdrLimit { get; set; }

        //public string? QuantityUnit { get; set; }

        public decimal? CalculationFactor { get; set; }

        //public string? PhysicalState { get; set; }

        public string AdrVersion { get; set; } = "2025";
    }
}
