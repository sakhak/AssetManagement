namespace AssetManagement.Application.Contracts;

    public class TotalAssetsViewModel
    {
        public decimal? TotalAssetsKhr { get; set; }
        public decimal? TotalAssetsUsd { get; set; }
        public int? TotalAssetsCount { get; set; }
        public int? TotalAssetsDisposal { get; set; }
        public int? TotalAssetsDeleted { get; set; }
        public decimal? TotalDepreciatedKhr { get; set; }
        public decimal? TotalDepreciatedUsd { get; set; }
        public decimal? TotalBookValueKhr { get; set; }
        public decimal? TotalBookValueUsd { get; set; }
    }
