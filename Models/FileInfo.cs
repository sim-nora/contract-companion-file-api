namespace ContractCompanionFileApi.Models;

public class StoredFileInfo
{
    public string Name { get; set; } = string.Empty;
    public bool IsDirectory { get; set; }
    public long Size { get; set; }
    public DateTime Modified { get; set; }
    public DateTime Created { get; set; }
    public string Path { get; set; } = string.Empty;
    public string? MimeType { get; set; }
}

public class FileUploadResult
{
    public string Name { get; set; } = string.Empty;
    public long Size { get; set; }
    public DateTime Modified { get; set; }
    public DateTime Created { get; set; }
    public string Path { get; set; } = string.Empty;
    public string? MimeType { get; set; }
}
