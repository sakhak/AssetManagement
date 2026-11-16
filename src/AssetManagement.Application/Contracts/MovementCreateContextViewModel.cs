using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Contracts;

    public class MovementCreateContextViewModel
    {
        public AssetMovement AssetMovement { get; set; } = null!;
        public RepairRecord RepairRecord { get; set; } = null!;
        public DisposalRecord DisposalRecord { get; set; } = null!;
        public bool IsMovementPending { get; set; }
        public bool IsPendingApproval { get; set; }
        public bool ApprovalRequired { get; set; }
    }
