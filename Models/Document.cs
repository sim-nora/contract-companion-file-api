using System.Text.Json.Serialization;

namespace ContractCompanionFileApi.Models;

/// <summary>
/// Represents a document or folder associated with a contract.
/// </summary>
public class ContractDocument
{
    [JsonPropertyName("id")]
    public Guid Id { get; set; }

    [JsonPropertyName("contractId")]
    public Guid ContractId { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("type")]
    public string? Type { get; set; }

    [JsonPropertyName("size")]
    public long Size { get; set; }

    [JsonPropertyName("url")]
    public string? Url { get; set; }

    [JsonPropertyName("uploadedAt")]
    public DateTime UploadedAt { get; set; }

    [JsonPropertyName("uploadedBy")]
    public string? UploadedBy { get; set; }

    [JsonPropertyName("isFolder")]
    public bool IsFolder { get; set; }

    [JsonPropertyName("childCount")]
    public int? ChildCount { get; set; }

    [JsonPropertyName("path")]
    public string? Path { get; set; }
}
