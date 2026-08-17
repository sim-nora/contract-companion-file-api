using System.Text.Json.Serialization;

namespace ContractCompanionFileApi.Models;

/// <summary>
/// Represents the current status of a contract.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ContractStatus
{
    Draft,
    Pending,
    Active,
    Expired,
    Terminated
}

/// <summary>
/// Represents the type/category of a contract.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ContractType
{
    Service,
    Employment,
    Nda,
    Lease,
    Partnership,
    Vendor,
    Other
}

/// <summary>
/// Supported currency codes (ISO 4217).
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum Currency
{
    USD,
    EUR,
    GBP,
    CAD,
    AUD
}

/// <summary>
/// Represents the role of a party in a contract.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PartyRole
{
    Client,
    Vendor,
    Partner,
    Employee
}

/// <summary>
/// Represents a party involved in a contract.
/// </summary>
public class Party
{
    [JsonPropertyName("id")]
    public Guid Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("email")]
    public string? Email { get; set; }

    [JsonPropertyName("role")]
    public PartyRole Role { get; set; }
}

/// <summary>
/// Represents a status change entry in a contract's history.
/// </summary>
public class StatusHistoryEntry
{
    [JsonPropertyName("id")]
    public Guid Id { get; set; }

    [JsonPropertyName("fromStatus")]
    public ContractStatus FromStatus { get; set; }

    [JsonPropertyName("toStatus")]
    public ContractStatus ToStatus { get; set; }

    [JsonPropertyName("changedAt")]
    public DateTime ChangedAt { get; set; }

    [JsonPropertyName("changedBy")]
    public string? ChangedBy { get; set; }

    [JsonPropertyName("note")]
    public string? Note { get; set; }
}

/// <summary>
/// Represents a contract entity.
/// </summary>
public class Contract
{
    [JsonPropertyName("id")]
    public Guid Id { get; set; }

    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("status")]
    public ContractStatus Status { get; set; }

    [JsonPropertyName("type")]
    public ContractType Type { get; set; }

    [JsonPropertyName("value")]
    public double Value { get; set; }

    [JsonPropertyName("currency")]
    public Currency Currency { get; set; }

    [JsonPropertyName("startDate")]
    public DateOnly StartDate { get; set; }

    [JsonPropertyName("endDate")]
    public DateOnly EndDate { get; set; }

    [JsonPropertyName("renewalDate")]
    public DateOnly? RenewalDate { get; set; }

    [JsonPropertyName("parties")]
    public List<Party>? Parties { get; set; }

    [JsonPropertyName("companyIds")]
    public List<Guid>? CompanyIds { get; set; }

    [JsonPropertyName("documents")]
    public List<ContractDocument>? Documents { get; set; }

    [JsonPropertyName("statusHistory")]
    public List<StatusHistoryEntry>? StatusHistory { get; set; }

    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; set; }

    [JsonPropertyName("updatedAt")]
    public DateTime UpdatedAt { get; set; }

    [JsonPropertyName("tags")]
    public List<string>? Tags { get; set; }

    [JsonPropertyName("contractNumber")]
    public string? ContractNumber { get; set; }

    [JsonPropertyName("workspaceSiteUrl")]
    public string? WorkspaceSiteUrl { get; set; }
}

/// <summary>
/// Response containing a list of contracts with pagination and optional metrics.
/// </summary>
public class ContractListResponse
{
    [JsonPropertyName("data")]
    public List<Contract>? Data { get; set; }

    [JsonPropertyName("total")]
    public int Total { get; set; }

    [JsonPropertyName("page")]
    public int Page { get; set; }

    [JsonPropertyName("limit")]
    public int Limit { get; set; }

    [JsonPropertyName("metrics")]
    public ContractMetrics? Metrics { get; set; }
}

/// <summary>
/// Aggregate metrics for all contracts.
/// </summary>
public class ContractMetrics
{
    [JsonPropertyName("totalContracts")]
    public int TotalContracts { get; set; }

    [JsonPropertyName("activeContracts")]
    public int ActiveContracts { get; set; }

    [JsonPropertyName("pendingContracts")]
    public int PendingContracts { get; set; }

    [JsonPropertyName("expiredContracts")]
    public int ExpiredContracts { get; set; }

    [JsonPropertyName("expiringContracts")]
    public int ExpiringContracts { get; set; }

    [JsonPropertyName("totalValue")]
    public double TotalValue { get; set; }
}

/// <summary>
/// Request to create a party in a contract.
/// </summary>
public class CreatePartyRequest
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("email")]
    public string? Email { get; set; }

    [JsonPropertyName("role")]
    public PartyRole Role { get; set; }
}

/// <summary>
/// Request to create a new contract.
/// </summary>
public class CreateContractRequest
{
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("status")]
    public ContractStatus Status { get; set; }

    [JsonPropertyName("type")]
    public ContractType Type { get; set; }

    [JsonPropertyName("value")]
    public double Value { get; set; }

    [JsonPropertyName("currency")]
    public Currency Currency { get; set; }

    [JsonPropertyName("startDate")]
    public DateOnly StartDate { get; set; }

    [JsonPropertyName("endDate")]
    public DateOnly EndDate { get; set; }

    [JsonPropertyName("renewalDate")]
    public DateOnly? RenewalDate { get; set; }

    [JsonPropertyName("parties")]
    public List<CreatePartyRequest>? Parties { get; set; }

    [JsonPropertyName("companyIds")]
    public List<Guid>? CompanyIds { get; set; }

    [JsonPropertyName("tags")]
    public List<string>? Tags { get; set; }
}

/// <summary>
/// Request to update an existing contract.
/// </summary>
public class UpdateContractRequest
{
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("status")]
    public ContractStatus? Status { get; set; }

    [JsonPropertyName("type")]
    public ContractType? Type { get; set; }

    [JsonPropertyName("value")]
    public double? Value { get; set; }

    [JsonPropertyName("currency")]
    public Currency? Currency { get; set; }

    [JsonPropertyName("startDate")]
    public DateOnly? StartDate { get; set; }

    [JsonPropertyName("endDate")]
    public DateOnly? EndDate { get; set; }

    [JsonPropertyName("renewalDate")]
    public DateOnly? RenewalDate { get; set; }

    [JsonPropertyName("parties")]
    public List<CreatePartyRequest>? Parties { get; set; }

    [JsonPropertyName("companyIds")]
    public List<Guid>? CompanyIds { get; set; }

    [JsonPropertyName("tags")]
    public List<string>? Tags { get; set; }
}

/// <summary>
/// Internal storage model for agreement data (maps to SharePoint-like JSON structure)
/// </summary>
public class AgreementStorageModel
{
    [JsonPropertyName("odata.type")]
    public string? ODataType { get; set; }

    [JsonPropertyName("odata.id")]
    public string? ODataId { get; set; }

    [JsonPropertyName("Id")]
    public int Id { get; set; }

    [JsonPropertyName("wpSite")]
    public string? WpSite { get; set; }

    [JsonPropertyName("Title")]
    public string? Title { get; set; }

    [JsonPropertyName("wpParentId")]
    public int? WpParentId { get; set; }

    [JsonPropertyName("Description")]
    public string? Description { get; set; }

    [JsonPropertyName("wpStage")]
    public string? WpStage { get; set; }

    [JsonPropertyName("Supplier_x0020_contract_x0020_ty")]
    public string? SupplierContractType { get; set; }

    [JsonPropertyName("Contract_x0020_sum")]
    public decimal? ContractSum { get; set; }

    [JsonPropertyName("Date_x0020_of_x0020_commencement")]
    public DateTime? DateOfCommencement { get; set; }

    [JsonPropertyName("Date_x0020_of_x0020_expiry")]
    public DateTime? DateOfExpiry { get; set; }

    [JsonPropertyName("Follow_x002d_up_x0020_date")]
    public DateTime? FollowUpDate { get; set; }

    [JsonPropertyName("ContractNumber")]
    public string? ContractNumber { get; set; }

    [JsonPropertyName("wp_stageHistory")]
    public string? WpStageHistory { get; set; }

    [JsonPropertyName("Modified")]
    public DateTime? Modified { get; set; }

    [JsonPropertyName("Created")]
    public DateTime? Created { get; set; }

    [JsonPropertyName("GUID")]
    public string? GUID { get; set; }
}

/// <summary>
/// Wrapper for agreement storage data (maps to SharePoint OData format)
/// </summary>
public class AgreementStorageDataWrapper
{
    [JsonPropertyName("odata.metadata")]
    public string? ODataMetadata { get; set; }

    [JsonPropertyName("value")]
    public List<AgreementStorageModel> Value { get; set; } = new();
}
