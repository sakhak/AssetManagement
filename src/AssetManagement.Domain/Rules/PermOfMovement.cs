namespace AssetManagement.Domain.Rules
{
    public class PermOfMovement
    {
        public bool Transter { get; set; } = false;
        public bool Repair { get; set; } = false;
        public bool Deposal { get; set; } = false;
    }
}
