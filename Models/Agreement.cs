using System.Text.Json.Serialization;

namespace ContractCompanionFileApi.Models;

public class AgreementDataWrapper
{
    [JsonPropertyName("odata.metadata")]
    public string? ODataMetadata { get; set; }

    [JsonPropertyName("value")]
    public List<Agreement> Value { get; set; } = new();
}

public class Agreement
{
    [JsonPropertyName("odata.type")]
    public string? ODataType { get; set; }

    [JsonPropertyName("odata.id")]
    public string? ODataId { get; set; }

    [JsonPropertyName("odata.etag")]
    public string? ODataEtag { get; set; }

    [JsonPropertyName("odata.editLink")]
    public string? ODataEditLink { get; set; }

    [JsonPropertyName("FileSystemObjectType")]
    public int FileSystemObjectType { get; set; }

    [JsonPropertyName("Id")]
    public int Id { get; set; }

    [JsonPropertyName("ServerRedirectedEmbedUri")]
    public string? ServerRedirectedEmbedUri { get; set; }

    [JsonPropertyName("ServerRedirectedEmbedUrl")]
    public string? ServerRedirectedEmbedUrl { get; set; }

    [JsonPropertyName("ContentTypeId")]
    public string? ContentTypeId { get; set; }

    [JsonPropertyName("Title")]
    public string? Title { get; set; }

    [JsonPropertyName("ComplianceAssetId")]
    public string? ComplianceAssetId { get; set; }

    [JsonPropertyName("wpParentId")]
    public int? WpParentId { get; set; }

    [JsonPropertyName("wpSite")]
    public string? WpSite { get; set; }

    [JsonPropertyName("wpSiteCollection")]
    public string? WpSiteCollection { get; set; }

    [JsonPropertyName("wpWebId")]
    public string? WpWebId { get; set; }

    [JsonPropertyName("wpItemLocation")]
    public string? WpItemLocation { get; set; }

    [JsonPropertyName("wpBusinessModule")]
    public string? WpBusinessModule { get; set; }

    [JsonPropertyName("wpSecurityReplicationDate")]
    public DateTime? WpSecurityReplicationDate { get; set; }

    [JsonPropertyName("wpSecurityReplicationResult")]
    public string? WpSecurityReplicationResult { get; set; }

    [JsonPropertyName("wpSecurityReplicationLog")]
    public string? WpSecurityReplicationLog { get; set; }

    [JsonPropertyName("wpEntityLocked")]
    public bool? WpEntityLocked { get; set; }

    [JsonPropertyName("wpMasterSiteSyncDate")]
    public DateTime? WpMasterSiteSyncDate { get; set; }

    [JsonPropertyName("wpMasterSiteSyncResult")]
    public string? WpMasterSiteSyncResult { get; set; }

    [JsonPropertyName("wpMasterSiteSyncLog")]
    public string? WpMasterSiteSyncLog { get; set; }

    [JsonPropertyName("wp_stageHistory")]
    public string? WpStageHistory { get; set; }

    [JsonPropertyName("wp_stageDeadline")]
    public DateTime? WpStageDeadline { get; set; }

    [JsonPropertyName("wpStage")]
    public string? WpStage { get; set; }

    [JsonPropertyName("OData__x0031__x0020_year_x0020_inspect")]
    public DateTime? OneYearInspect { get; set; }

    [JsonPropertyName("OData__x0035__x0020_year_x0020_inspect")]
    public DateTime? FiveYearInspect { get; set; }

    [JsonPropertyName("Billing_x0020_frequence")]
    public string? BillingFrequence { get; set; }

    [JsonPropertyName("Budget_x0020_amount")]
    public decimal? BudgetAmount { get; set; }

    [JsonPropertyName("Contract_x0020_replaced")]
    public bool? ContractReplaced { get; set; }

    [JsonPropertyName("Contractors_x0020_insurance_x002")]
    public string? ContractorsInsurance { get; set; }

    [JsonPropertyName("Credit_x0020_max")]
    public decimal? CreditMax { get; set; }

    [JsonPropertyName("Date_x0020_of_x0020_commencement")]
    public DateTime? DateOfCommencement { get; set; }

    [JsonPropertyName("Date_x0020_of_x0020_expiry")]
    public DateTime? DateOfExpiry { get; set; }

    [JsonPropertyName("Description")]
    public string? Description { get; set; }

    [JsonPropertyName("Replaced_x0020_byId")]
    public int? ReplacedById { get; set; }

    [JsonPropertyName("Discount_x0020_percentage")]
    public decimal? DiscountPercentage { get; set; }

    [JsonPropertyName("End_x0020_of_x0020_period")]
    public DateTime? EndOfPeriod { get; set; }

    [JsonPropertyName("End_x0020_of_x0020_minimum_x0020")]
    public DateTime? EndOfMinimum { get; set; }

    [JsonPropertyName("Handover_x0020_procedure")]
    public DateTime? HandoverProcedure { get; set; }

    [JsonPropertyName("Payment_x0020_terms")]
    public string? PaymentTerms { get; set; }

    [JsonPropertyName("Person_x0020_responsibleId")]
    public int? PersonResponsibleId { get; set; }

    [JsonPropertyName("Person_x0020_responsibleStringId")]
    public string? PersonResponsibleStringId { get; set; }

    [JsonPropertyName("Termination_x0020_date")]
    public DateTime? TerminationDate { get; set; }

    [JsonPropertyName("Start_x0020_of_x0020_period")]
    public DateTime? StartOfPeriod { get; set; }

    [JsonPropertyName("Term_x0020_of_x0020_notice")]
    public string? TermOfNotice { get; set; }

    [JsonPropertyName("Supplier_x0020_contract_x0020_ty")]
    public string? SupplierContractType { get; set; }

    [JsonPropertyName("Contract_x0020_sum")]
    public decimal? ContractSum { get; set; }

    [JsonPropertyName("Negotioation_x0020_ended")]
    public DateTime? NegotiationEnded { get; set; }

    [JsonPropertyName("ProjectnameId")]
    public int? ProjectnameId { get; set; }

    [JsonPropertyName("ContractNumber")]
    public string? ContractNumber { get; set; }

    [JsonPropertyName("wpAccountNumber")]
    public string? WpAccountNumber { get; set; }

    [JsonPropertyName("Follow_x002d_up_x0020_date")]
    public DateTime? FollowUpDate { get; set; }

    [JsonPropertyName("Credit")]
    public decimal? Credit { get; set; }

    [JsonPropertyName("OData__ColorTag")]
    public string? ColorTag { get; set; }

    [JsonPropertyName("AuthorId")]
    public int? AuthorId { get; set; }

    [JsonPropertyName("EditorId")]
    public int? EditorId { get; set; }

    [JsonPropertyName("simPreviousStage")]
    public string? SimPreviousStage { get; set; }

    [JsonPropertyName("Modified")]
    public DateTime? Modified { get; set; }

    [JsonPropertyName("Created")]
    public DateTime? Created { get; set; }

    [JsonPropertyName("OData__UIVersionString")]
    public string? UIVersionString { get; set; }

    [JsonPropertyName("Attachments")]
    public bool Attachments { get; set; }

    [JsonPropertyName("GUID")]
    public string? GUID { get; set; }
}
