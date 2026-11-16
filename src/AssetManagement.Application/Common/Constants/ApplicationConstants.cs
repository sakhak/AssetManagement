namespace AssetManagement.Application.Common.Constants;

public static class ApplicationConstants
{
    public static class AssetFunctionKey
    {
        public const string AssetDetails = "ASSET_DETAIL";
        public const string AssetCreate = "ASSET_CREATE";
        public const string AssetDelete = "ASSET_DELETE";
        public const string AssetGenerateQR = "ASSET_GENERATE_QR";
        public const string AssetEdit = "ASSET_EDIT";
    }

    public static class ClaimKey
    {
        public const string Permission = "Permission";
    }

    public static class ClaimType
    {
        public const string StaffId = "StaffId";
        public const string DisplayName = "DisplayName";
    }

    public static class MessageResponse
    {
        public const string Got = "The record has been retrieved successfully.";
        public const string Created = "The record has been created successfully.";
        public const string Failed = "There was an error saving the record. Please try again.";
        public const string Updated = "The record has been updated successfully.";
        public const string Deleted = "The record has been deleted successfully.";
        public const string NotFound = "The record you requested could not be found.";
        public const string Exists = "A record with the same information already exists.";
        public const string LoginSuccess = "You have successfully logged in!";
    }

    public static class TriggerEventName
    {
        public const string Create = "CREATE";
        public const string Update = "UPDATE";
        public const string Delete = "DELETE";
    }

    public static class LogKey
    {
        public const string Description = "LogDescription";
    }
}
