using System.Text.Json.Serialization;

namespace ContractCompanionFileApi.Models;

/// <summary>
/// Represents a company entity.
/// </summary>
public class Company
{
    [JsonPropertyName("id")]
    public Guid Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("industry")]
    public string? Industry { get; set; }

    [JsonPropertyName("website")]
    public string? Website { get; set; }

    [JsonPropertyName("email")]
    public string? Email { get; set; }

    [JsonPropertyName("phone")]
    public string? Phone { get; set; }

    [JsonPropertyName("address")]
    public string? Address { get; set; }

    [JsonPropertyName("logo")]
    public string? Logo { get; set; }

    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; set; }

    [JsonPropertyName("updatedAt")]
    public DateTime UpdatedAt { get; set; }

    [JsonPropertyName("vatNumber")]
    public string? VatNumber { get; set; }

    [JsonPropertyName("accountNumber")]
    public string? AccountNumber { get; set; }

    [JsonPropertyName("siteUrl")]
    public string? SiteUrl { get; set; }
}

/// <summary>
/// Company response with metrics.
/// </summary>
public class CompanyWithMetricsResponse
{
    [JsonPropertyName("id")]
    public Guid Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("industry")]
    public string? Industry { get; set; }

    [JsonPropertyName("website")]
    public string? Website { get; set; }

    [JsonPropertyName("email")]
    public string? Email { get; set; }

    [JsonPropertyName("phone")]
    public string? Phone { get; set; }

    [JsonPropertyName("address")]
    public string? Address { get; set; }

    [JsonPropertyName("logo")]
    public string? Logo { get; set; }

    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; set; }

    [JsonPropertyName("updatedAt")]
    public DateTime UpdatedAt { get; set; }

    [JsonPropertyName("wpSite")]
    public string? WpSite { get; set; }

    [JsonPropertyName("contractCount")]
    public int ContractCount { get; set; }

    [JsonPropertyName("activeContractCount")]
    public int ActiveContractCount { get; set; }

    [JsonPropertyName("totalContractValue")]
    public double TotalContractValue { get; set; }

    [JsonPropertyName("contracts")]
    public List<Contract>? Contracts { get; set; }
}

/// <summary>
/// Response containing a list of companies with pagination.
/// </summary>
public class CompanyListResponse
{
    [JsonPropertyName("data")]
    public List<CompanyWithMetricsResponse>? Data { get; set; }

    [JsonPropertyName("total")]
    public int Total { get; set; }
}

/// <summary>
/// Request to create a new company.
/// </summary>
public class CreateCompanyRequest
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("industry")]
    public string? Industry { get; set; }

    [JsonPropertyName("website")]
    public string? Website { get; set; }

    [JsonPropertyName("email")]
    public string? Email { get; set; }

    [JsonPropertyName("phone")]
    public string? Phone { get; set; }

    [JsonPropertyName("address")]
    public string? Address { get; set; }

    [JsonPropertyName("logo")]
    public string? Logo { get; set; }
}

/// <summary>
/// Request to update an existing company.
/// </summary>
public class UpdateCompanyRequest
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("industry")]
    public string? Industry { get; set; }

    [JsonPropertyName("website")]
    public string? Website { get; set; }

    [JsonPropertyName("email")]
    public string? Email { get; set; }

    [JsonPropertyName("phone")]
    public string? Phone { get; set; }

    [JsonPropertyName("address")]
    public string? Address { get; set; }

    [JsonPropertyName("logo")]
    public string? Logo { get; set; }
}

/// <summary>
/// Internal storage model for company data (maps to SharePoint-like JSON structure)
/// </summary>
public class CompanyStorageModel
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

    [JsonPropertyName("simCompanyType")]
    public string? SimCompanyType { get; set; }

    [JsonPropertyName("simWebsite")]
    public WebsiteLink? SimWebsite { get; set; }

    [JsonPropertyName("wpEmail")]
    public string? WpEmail { get; set; }

    [JsonPropertyName("wpPhone")]
    public string? WpPhone { get; set; }

    [JsonPropertyName("wpAddress1")]
    public string? WpAddress1 { get; set; }

    [JsonPropertyName("simAddress2")]
    public string? SimAddress2 { get; set; }

    [JsonPropertyName("simPostalCode")]
    public string? SimPostalCode { get; set; }

    [JsonPropertyName("simCity")]
    public string? SimCity { get; set; }

    [JsonPropertyName("simCountry")]
    public string? SimCountry { get; set; }

    [JsonPropertyName("wpVAT")]
    public string? WpVAT { get; set; }

    [JsonPropertyName("wpAccountNumber")]
    public string? WpAccountNumber { get; set; }

    [JsonPropertyName("Modified")]
    public DateTime? Modified { get; set; }

    [JsonPropertyName("Created")]
    public DateTime? Created { get; set; }

    [JsonPropertyName("GUID")]
    public string? GUID { get; set; }
}

public class WebsiteLink
{
    [JsonPropertyName("Description")]
    public string? Description { get; set; }

    [JsonPropertyName("Url")]
    public string? Url { get; set; }
}

public class CompanyDataWrapper
{
    [JsonPropertyName("odata.metadata")]
    public string? ODataMetadata { get; set; }

    [JsonPropertyName("value")]
    public List<CompanyStorageModel> Value { get; set; } = new();
}
