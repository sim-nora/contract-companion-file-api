using System.Text.Json;
using ContractCompanionFileApi.Models;

namespace ContractCompanionFileApi.Services;

public class ContractService : IContractService
{
    private readonly string _agreementsFilePath;
    private readonly string _companiesFilePath;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private readonly JsonSerializerOptions _jsonOptions;

    public ContractService(IConfiguration configuration)
    {
        var agreementsFile = configuration["Storage:AgreementsFile"] ?? "agreements.json";
        var companiesFile = configuration["Storage:CompaniesFile"] ?? "companies.json";
        _agreementsFilePath = Path.Combine(Directory.GetCurrentDirectory(), agreementsFile);
        _companiesFilePath = Path.Combine(Directory.GetCurrentDirectory(), companiesFile);

        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            WriteIndented = true
        };
    }

    private async Task<AgreementStorageDataWrapper> ReadAgreementsAsync()
    {
        if (!File.Exists(_agreementsFilePath))
        {
            return new AgreementStorageDataWrapper { Value = new List<AgreementStorageModel>() };
        }

        var json = await File.ReadAllTextAsync(_agreementsFilePath);
        return JsonSerializer.Deserialize<AgreementStorageDataWrapper>(json, _jsonOptions)
               ?? new AgreementStorageDataWrapper { Value = new List<AgreementStorageModel>() };
    }

    private async Task<CompanyDataWrapper> ReadCompaniesAsync()
    {
        if (!File.Exists(_companiesFilePath))
        {
            return new CompanyDataWrapper { Value = new List<CompanyStorageModel>() };
        }

        var json = await File.ReadAllTextAsync(_companiesFilePath);
        return JsonSerializer.Deserialize<CompanyDataWrapper>(json, _jsonOptions)
               ?? new CompanyDataWrapper { Value = new List<CompanyStorageModel>() };
    }

    private async Task WriteAgreementsAsync(AgreementStorageDataWrapper data)
    {
        var json = JsonSerializer.Serialize(data, _jsonOptions);
        await File.WriteAllTextAsync(_agreementsFilePath, json);
    }

    private async Task<Contract> MapToContractAsync(AgreementStorageModel storage)
    {
        var companyIds = new List<Guid>();
        if (storage.WpParentId.HasValue)
        {
            var companies = await ReadCompaniesAsync();
            var company = companies.Value.FirstOrDefault(c => c.Id == storage.WpParentId.Value);
            if (company != null && Guid.TryParse(company.GUID, out var companyGuid))
            {
                companyIds.Add(companyGuid);
            }
        }

        return new Contract
        {
            Id = Guid.TryParse(storage.GUID, out var guid) ? guid : Guid.NewGuid(),
            Title = storage.Title,
            Description = StripHtml(storage.Description),
            Status = MapStatus(storage.WpStage),
            Type = MapContractType(storage.SupplierContractType),
            Value = (double)(storage.ContractSum ?? 0),
            Currency = Currency.EUR,
            StartDate = storage.DateOfCommencement.HasValue
                ? DateOnly.FromDateTime(storage.DateOfCommencement.Value)
                : DateOnly.FromDateTime(DateTime.UtcNow),
            EndDate = storage.DateOfExpiry.HasValue
                ? DateOnly.FromDateTime(storage.DateOfExpiry.Value)
                : DateOnly.FromDateTime(DateTime.UtcNow.AddYears(1)),
            RenewalDate = storage.FollowUpDate.HasValue
                ? DateOnly.FromDateTime(storage.FollowUpDate.Value)
                : null,
            CompanyIds = companyIds,
            ContractNumber = storage.ContractNumber,
            WorkspaceSiteUrl = storage.WpSite,
            CreatedAt = storage.Created ?? DateTime.UtcNow,
            UpdatedAt = storage.Modified ?? DateTime.UtcNow,
            StatusHistory = ParseStatusHistory(storage.WpStageHistory) ?? new List<StatusHistoryEntry>(),
            Parties = new List<Party>(),
            Documents = new List<ContractDocument>(),
            Tags = new List<string>()
        };
    }

    private ContractStatus MapStatus(string? wpStage)
    {
        return wpStage?.ToLowerInvariant() switch
        {
            "active" => ContractStatus.Active,
            "draft" => ContractStatus.Draft,
            "terminated" => ContractStatus.Terminated,
            "expired" => ContractStatus.Expired,
            "under negotiation" => ContractStatus.Pending,
            "pending" => ContractStatus.Pending,
            _ => ContractStatus.Draft
        };
    }

    private string MapStatusToWpStage(ContractStatus status)
    {
        return status switch
        {
            ContractStatus.Active => "Active",
            ContractStatus.Draft => "Draft",
            ContractStatus.Terminated => "Terminated",
            ContractStatus.Expired => "Expired",
            ContractStatus.Pending => "Under negotiation",
            _ => "Draft"
        };
    }

    private ContractType MapContractType(string? supplierType)
    {
        return supplierType?.ToLowerInvariant() switch
        {
            "service agreement" => ContractType.Service,
            "supplier agreement" => ContractType.Vendor,
            "leasing agreement" => ContractType.Lease,
            "cooperation agreement" => ContractType.Partnership,
            "consultant agreement" => ContractType.Service,
            "annual agreement" => ContractType.Service,
            "customer agreement" => ContractType.Service,
            "project agreement" => ContractType.Service,
            "support agreement" => ContractType.Service,
            "building and construction agreement" => ContractType.Other,
            _ => ContractType.Other
        };
    }

    private string? StripHtml(string? html)
    {
        if (string.IsNullOrEmpty(html)) return null;
        return System.Text.RegularExpressions.Regex.Replace(html, "<.*?>", " ")
            .Replace("&#58;", ":")
            .Replace("&nbsp;", " ")
            .Trim();
    }

    private List<StatusHistoryEntry>? ParseStatusHistory(string? wpStageHistory)
    {
        if (string.IsNullOrEmpty(wpStageHistory)) return null;

        try
        {
            var entries = JsonSerializer.Deserialize<List<StageHistoryItem>>(wpStageHistory, _jsonOptions);
            return entries?.Select(e => new StatusHistoryEntry
            {
                Id = Guid.NewGuid(),
                FromStatus = MapStatus(e.FromStage),
                ToStatus = MapStatus(e.ToStage),
                ChangedAt = e.Time,
                ChangedBy = e.RequesterName,
                Note = null
            }).ToList();
        }
        catch
        {
            return null;
        }
    }

    public async Task<ContractListResponse> GetAllAsync(
        string? search,
        string? status,
        string? type,
        Guid? companyId,
        DateOnly? dateFrom,
        DateOnly? dateTo,
        string? dateField,
        string? sortBy,
        string? sortOrder,
        int page,
        int limit)
    {
        await _lock.WaitAsync();
        try
        {
            var data = await ReadAgreementsAsync();
            var contracts = new List<Contract>();

            foreach (var a in data.Value)
            {
                contracts.Add(await MapToContractAsync(a));
            }

            // Filter by search
            if (!string.IsNullOrWhiteSpace(search))
            {
                contracts = contracts.Where(c =>
                    (c.Title?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (c.ContractNumber?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (c.Description?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
            }

            // Filter by status
            if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ContractStatus>(status, true, out var statusEnum))
            {
                contracts = contracts.Where(c => c.Status == statusEnum).ToList();
            }

            // Filter by type
            if (!string.IsNullOrWhiteSpace(type) && Enum.TryParse<ContractType>(type, true, out var typeEnum))
            {
                contracts = contracts.Where(c => c.Type == typeEnum).ToList();
            }

            // Filter by company
            if (companyId.HasValue)
            {
                contracts = contracts.Where(c => c.CompanyIds?.Contains(companyId.Value) ?? false).ToList();
            }

            // Filter by date
            if (dateFrom.HasValue || dateTo.HasValue)
            {
                var field = dateField?.ToLowerInvariant() ?? "startdate";
                contracts = contracts.Where(c =>
                {
                    var date = field switch
                    {
                        "enddate" => c.EndDate,
                        "renewaldate" => c.RenewalDate ?? c.EndDate,
                        _ => c.StartDate
                    };
                    if (dateFrom.HasValue && date < dateFrom.Value) return false;
                    if (dateTo.HasValue && date > dateTo.Value) return false;
                    return true;
                }).ToList();
            }

            // Sorting
            var ascending = sortOrder?.ToLowerInvariant() != "desc";
            contracts = (sortBy?.ToLowerInvariant() switch
            {
                "title" => ascending ? contracts.OrderBy(c => c.Title) : contracts.OrderByDescending(c => c.Title),
                "value" => ascending ? contracts.OrderBy(c => c.Value) : contracts.OrderByDescending(c => c.Value),
                "startdate" => ascending ? contracts.OrderBy(c => c.StartDate) : contracts.OrderByDescending(c => c.StartDate),
                "enddate" => ascending ? contracts.OrderBy(c => c.EndDate) : contracts.OrderByDescending(c => c.EndDate),
                "status" => ascending ? contracts.OrderBy(c => c.Status) : contracts.OrderByDescending(c => c.Status),
                _ => contracts.OrderByDescending(c => c.UpdatedAt)
            }).ToList();

            var total = contracts.Count;

            // Pagination
            if (page > 0 && limit > 0)
            {
                contracts = contracts.Skip((page - 1) * limit).Take(limit).ToList();
            }

            var metrics = CalculateMetrics(contracts, total);

            return new ContractListResponse
            {
                Data = contracts,
                Total = total,
                Page = page > 0 ? page : 1,
                Limit = limit > 0 ? limit : total,
                Metrics = metrics
            };
        }
        finally
        {
            _lock.Release();
        }
    }

    private ContractMetrics CalculateMetrics(List<Contract> contracts, int total)
    {
        var thirtyDaysFromNow = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30));
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        return new ContractMetrics
        {
            TotalContracts = total,
            ActiveContracts = contracts.Count(c => c.Status == ContractStatus.Active),
            PendingContracts = contracts.Count(c => c.Status == ContractStatus.Pending),
            ExpiredContracts = contracts.Count(c => c.Status == ContractStatus.Expired),
            ExpiringContracts = contracts.Count(c => c.Status == ContractStatus.Active && c.EndDate <= thirtyDaysFromNow && c.EndDate >= today),
            TotalValue = contracts.Where(c => c.Status == ContractStatus.Active).Sum(c => c.Value)
        };
    }

    public async Task<Contract?> GetByIdAsync(Guid id)
    {
        await _lock.WaitAsync();
        try
        {
            var data = await ReadAgreementsAsync();
            var storage = data.Value.FirstOrDefault(a =>
                Guid.TryParse(a.GUID, out var guid) && guid == id);

            if (storage == null)
                return null;

            return await MapToContractAsync(storage);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<IEnumerable<Contract>> GetByCompanyIdAsync(Guid companyId)
    {
        await _lock.WaitAsync();
        try
        {
            var companies = await ReadCompaniesAsync();
            var company = companies.Value.FirstOrDefault(c =>
                Guid.TryParse(c.GUID, out var guid) && guid == companyId);

            if (company == null)
                return Enumerable.Empty<Contract>();

            var data = await ReadAgreementsAsync();
            var contracts = new List<Contract>();

            foreach (var a in data.Value.Where(a => a.WpParentId == company.Id))
            {
                contracts.Add(await MapToContractAsync(a));
            }

            return contracts;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<Contract> CreateAsync(CreateContractRequest request)
    {
        await _lock.WaitAsync();
        try
        {
            var data = await ReadAgreementsAsync();
            var maxId = data.Value.Any() ? data.Value.Max(a => a.Id) : 0;
            var newId = maxId + 1;
            var newGuid = Guid.NewGuid();

            int? wpParentId = null;
            if (request.CompanyIds?.Any() == true)
            {
                var companies = await ReadCompaniesAsync();
                var company = companies.Value.FirstOrDefault(c =>
                    Guid.TryParse(c.GUID, out var guid) && guid == request.CompanyIds.First());
                wpParentId = company?.Id;
            }

            var storage = new AgreementStorageModel
            {
                ODataType = "SP.Data.AgreementsListItem",
                ODataId = newGuid.ToString(),
                Id = newId,
                WpSite = $"/storage/agreements/Agreement{newId}",
                Title = request.Title,
                Description = request.Description,
                WpStage = MapStatusToWpStage(request.Status),
                SupplierContractType = request.Type.ToString(),
                ContractSum = (decimal)request.Value,
                DateOfCommencement = request.StartDate.ToDateTime(TimeOnly.MinValue),
                DateOfExpiry = request.EndDate.ToDateTime(TimeOnly.MinValue),
                FollowUpDate = request.RenewalDate?.ToDateTime(TimeOnly.MinValue),
                WpParentId = wpParentId,
                Created = DateTime.UtcNow,
                Modified = DateTime.UtcNow,
                GUID = newGuid.ToString()
            };

            data.Value.Add(storage);
            await WriteAgreementsAsync(data);

            return await MapToContractAsync(storage);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<Contract?> UpdateAsync(Guid id, UpdateContractRequest request)
    {
        await _lock.WaitAsync();
        try
        {
            var data = await ReadAgreementsAsync();
            var index = data.Value.FindIndex(a =>
                Guid.TryParse(a.GUID, out var guid) && guid == id);

            if (index == -1)
                return null;

            var storage = data.Value[index];
            var oldStatus = MapStatus(storage.WpStage);

            if (request.Title != null) storage.Title = request.Title;
            if (request.Description != null) storage.Description = request.Description;
            if (request.Status.HasValue) storage.WpStage = MapStatusToWpStage(request.Status.Value);
            if (request.Value.HasValue) storage.ContractSum = (decimal)request.Value.Value;
            if (request.StartDate.HasValue) storage.DateOfCommencement = request.StartDate.Value.ToDateTime(TimeOnly.MinValue);
            if (request.EndDate.HasValue) storage.DateOfExpiry = request.EndDate.Value.ToDateTime(TimeOnly.MinValue);
            if (request.RenewalDate.HasValue) storage.FollowUpDate = request.RenewalDate.Value.ToDateTime(TimeOnly.MinValue);

            if (request.CompanyIds?.Any() == true)
            {
                var companies = await ReadCompaniesAsync();
                var company = companies.Value.FirstOrDefault(c =>
                    Guid.TryParse(c.GUID, out var guid) && guid == request.CompanyIds.First());
                storage.WpParentId = company?.Id;
            }

            // Track status history
            if (request.Status.HasValue && request.Status.Value != oldStatus)
            {
                var historyEntry = new StageHistoryItem
                {
                    FromStage = oldStatus.ToString(),
                    ToStage = request.Status.Value.ToString(),
                    Time = DateTime.UtcNow,
                    RequesterName = "API User"
                };

                var history = string.IsNullOrEmpty(storage.WpStageHistory)
                    ? new List<StageHistoryItem>()
                    : JsonSerializer.Deserialize<List<StageHistoryItem>>(storage.WpStageHistory, _jsonOptions) ?? new List<StageHistoryItem>();

                history.Add(historyEntry);
                storage.WpStageHistory = JsonSerializer.Serialize(history, _jsonOptions);
            }

            storage.Modified = DateTime.UtcNow;
            data.Value[index] = storage;
            await WriteAgreementsAsync(data);

            return await MapToContractAsync(storage);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        await _lock.WaitAsync();
        try
        {
            var data = await ReadAgreementsAsync();
            var contract = data.Value.FirstOrDefault(a =>
                Guid.TryParse(a.GUID, out var guid) && guid == id);

            if (contract == null)
                return false;

            data.Value.Remove(contract);
            await WriteAgreementsAsync(data);
            return true;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<List<StatusHistoryEntry>> GetStatusHistoryAsync(Guid contractId)
    {
        var contract = await GetByIdAsync(contractId);
        return contract?.StatusHistory ?? new List<StatusHistoryEntry>();
    }

    public async Task<ContractMetrics> GetMetricsAsync()
    {
        var response = await GetAllAsync(null, null, null, null, null, null, null, null, null, 0, 0);
        return response.Metrics ?? new ContractMetrics();
    }

    public Guid? GetContractGuidByInternalId(int internalId)
    {
        var data = ReadAgreementsAsync().Result;
        var agreement = data.Value.FirstOrDefault(a => a.Id == internalId);
        if (agreement != null && Guid.TryParse(agreement.GUID, out var guid))
            return guid;
        return null;
    }
}

internal class StageHistoryItem
{
    public string? FromStage { get; set; }
    public string? ToStage { get; set; }
    public DateTime Time { get; set; }
    public string? RequesterName { get; set; }
}
