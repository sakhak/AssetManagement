namespace AssetManagement.Infrastructure.Options;

public sealed class SystemLogOptions
{
    public const string SectionName = "SystemLog";

    public string Directory { get; set; } = "wwwroot/logs";
    public bool WriteToFile { get; set; } = true;
    public bool WriteToDatabase { get; set; } = true;
}
