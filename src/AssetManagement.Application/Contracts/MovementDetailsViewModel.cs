using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Contracts;

    public class MovementDetailsViewModel
    {
        public AssetMovement AssetMovement { get; set; } = null!;
        public RepairRecord? RepairRecord { get; set; }
        public DisposalRecord? DisposalRecord { get; set; }
    }
