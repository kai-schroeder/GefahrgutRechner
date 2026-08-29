using CsvHelper.Configuration.Attributes;
using System;
using System.Collections.Generic;
using System.Text;

namespace GefahrgutRechner.Import
{
    public class BamAdrRecord
    {
        [Name("S_UNNR")]
        public string? UnNumber { get; set; }

        [Name("N_LFDNR")]
        public int SequenceNumber { get; set; }

        [Name("S_NAME")]
        public string? Name { get; set; }

        [Name("S_SPEZIFIKATION")]
        public string? Specification { get; set; }

        [Name("S_KLASSE")]
        public string? HazardClass { get; set; }

        [Name("S_KLASSIFIZIERUNGSCODE")]
        public string? ClassificationCode { get; set; }

        [Name("S_VP_GRUPPE")]
        public string? PackingGroup { get; set; }

        [Name("S_BEFOERDERUNGSKATEGORIE")]
        public string? TransportCategory { get; set; }

        [Name("N_MULTIPLIKATOR")]
        public decimal? CalculationFactor { get; set; }
    }
}
