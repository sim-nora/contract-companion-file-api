using System.Text.Json;
using ContractCompanionFileApi.Models;

namespace ContractCompanionFileApi.Services;

public class CompanyService : ICompanyService
{
    private readonly string _filePath;
    private readonly IContractService _contractService;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private readonly JsonSerializerOptions _jsonOptions;

    public CompanyService(IConfiguration configuration, IContractService contractService)
    {
        var fileName = configuration["Storage:CompaniesFile"] ?? "companies.json";
        _filePath = Path.Combine(Directory.GetCurrentDirectory(), fileName);
        _contractService = contractService;

        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            WriteIndented = true
        };
    }

    private async Task<CompanyDataWrapper> ReadDataAsync()
    {
        if (!File.Exists(_filePath))
        {
            return new CompanyDataWrapper { Value = new List<CompanyStorageModel>() };
        }

        var json = await File.ReadAllTextAsync(_filePath);
        return JsonSerializer.Deserialize<CompanyDataWrapper>(json, _jsonOptions)
               ?? new CompanyDataWrapper { Value = new List<CompanyStorageModel>() };
    }

    private async Task WriteDataAsync(CompanyDataWrapper data)
    {
        var json = JsonSerializer.Serialize(data, _jsonOptions);
        await File.WriteAllTextAsync(_filePath, json);
    }

    private Company MapToCompany(CompanyStorageModel storage)
    {
        var address = BuildAddress(storage.WpAddress1, storage.SimAddress2, storage.SimPostalCode, storage.SimCity, storage.SimCountry);

        return new Company
        {
            Id = Guid.TryParse(storage.GUID, out var guid) ? guid : Guid.NewGuid(),
            Name = storage.Title,
            Industry = storage.SimCompanyType,
            Website = storage.SimWebsite?.Url,
            Email = storage.WpEmail,
            Phone = storage.WpPhone,
            Address = address,
            Logo = null,
            CreatedAt = storage.Created ?? DateTime.UtcNow,
            UpdatedAt = storage.Modified ?? DateTime.UtcNow,
            VatNumber = storage.WpVAT,
            AccountNumber = storage.WpAccountNumber,
            SiteUrl = storage.WpSite
        };
    }

    private async Task<CompanyWithMetricsResponse> MapToCompanyWithMetricsAsync(CompanyStorageModel storage)
    {
        var company = MapToCompany(storage);
        var contracts = await _contractService.GetByCompanyIdAsync(company.Id);
        var contractsList = contracts.ToList();

        return new CompanyWithMetricsResponse
        {
            Id = company.Id,
            Name = company.Name,
            Industry = company.Industry,
            Website = company.Website,
            Email = company.Email,
            Phone = company.Phone,
            Address = company.Address,
            Logo = company.Logo,
            CreatedAt = company.CreatedAt,
            UpdatedAt = company.UpdatedAt,
            WpSite = storage.WpSite,
            ContractCount = contractsList.Count,
            ActiveContractCount = contractsList.Count(c => c.Status == ContractStatus.Active),
            TotalContractValue = contractsList.Sum(c => c.Value),
            Contracts = null // Only populated if expanded
        };
    }

    private string? BuildAddress(string? address1, string? address2, string? postalCode, string? city, string? country)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(address1)) parts.Add(address1);
        if (!string.IsNullOrWhiteSpace(address2)) parts.Add(StripHtml(address2));
        if (!string.IsNullOrWhiteSpace(postalCode) || !string.IsNullOrWhiteSpace(city))
        {
            var cityPart = $"{postalCode} {city}".Trim();
            if (!string.IsNullOrWhiteSpace(cityPart)) parts.Add(cityPart);
        }
        if (!string.IsNullOrWhiteSpace(country)) parts.Add(country);
        return parts.Count > 0 ? string.Join(", ", parts) : null;
    }

    private string StripHtml(string html)
    {
        return System.Text.RegularExpressions.Regex.Replace(html, "<.*?>", " ")
            .Replace("&#58;", ":")
            .Replace("&nbsp;", " ")
            .Trim();
    }

    public async Task<CompanyListResponse> GetAllAsync(string? search, string? industry, int page, int limit)
    {
        await _lock.WaitAsync();
        try
        {
            var data = await ReadDataAsync();
            var companies = data.Value.AsEnumerable();

            // Filter by search
            if (!string.IsNullOrWhiteSpace(search))
            {
                companies = companies.Where(c =>
                    (c.Title?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (c.WpEmail?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (c.WpAccountNumber?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false));
            }

            // Filter by industry
            if (!string.IsNullOrWhiteSpace(industry))
            {
                companies = companies.Where(c =>
                    c.SimCompanyType?.Equals(industry, StringComparison.OrdinalIgnoreCase) ?? false);
            }

            var total = companies.Count();

            // Pagination
            if (page > 0 && limit > 0)
            {
                companies = companies.Skip((page - 1) * limit).Take(limit);
            }

            var companiesWithMetrics = new List<CompanyWithMetricsResponse>();
            foreach (var c in companies)
            {
                companiesWithMetrics.Add(await MapToCompanyWithMetricsAsync(c));
            }

            return new CompanyListResponse
            {
                Data = companiesWithMetrics,
                Total = total
            };
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<CompanyWithMetricsResponse?> GetByIdAsync(Guid id)
    {
        await _lock.WaitAsync();
        try
        {
            var data = await ReadDataAsync();
            var storage = data.Value.FirstOrDefault(c =>
                Guid.TryParse(c.GUID, out var guid) && guid == id);

            if (storage == null)
                return null;

            return await MapToCompanyWithMetricsAsync(storage);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<CompanyWithMetricsResponse?> GetByInternalIdAsync(int internalId)
    {
        await _lock.WaitAsync();
        try
        {
            var data = await ReadDataAsync();
            var storage = data.Value.FirstOrDefault(c => c.Id == internalId);

            if (storage == null)
                return null;

            return await MapToCompanyWithMetricsAsync(storage);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<Company> CreateAsync(CreateCompanyRequest request)
    {
        await _lock.WaitAsync();
        try
        {
            var data = await ReadDataAsync();
            var maxId = data.Value.Any() ? data.Value.Max(c => c.Id) : 0;
            var newId = maxId + 1;
            var newGuid = Guid.NewGuid();

            var storage = new CompanyStorageModel
            {
                ODataType = "SP.Data.CompaniesListItem",
                ODataId = newGuid.ToString(),
                Id = newId,
                WpSite = $"/storage/companies/Company{newId}",
                Title = request.Name,
                SimCompanyType = request.Industry,
                SimWebsite = !string.IsNullOrEmpty(request.Website) ? new WebsiteLink { Url = request.Website, Description = request.Website } : null,
                WpEmail = request.Email,
                WpPhone = request.Phone,
                WpAddress1 = request.Address,
                Created = DateTime.UtcNow,
                Modified = DateTime.UtcNow,
                GUID = newGuid.ToString()
            };

            data.Value.Add(storage);
            await WriteDataAsync(data);

            return MapToCompany(storage);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<Company?> UpdateAsync(Guid id, UpdateCompanyRequest request)
    {
        await _lock.WaitAsync();
        try
        {
            var data = await ReadDataAsync();
            var index = data.Value.FindIndex(c =>
                Guid.TryParse(c.GUID, out var guid) && guid == id);

            if (index == -1)
                return null;

            var storage = data.Value[index];

            if (request.Name != null) storage.Title = request.Name;
            if (request.Industry != null) storage.SimCompanyType = request.Industry;
            if (request.Website != null) storage.SimWebsite = new WebsiteLink { Url = request.Website, Description = request.Website };
            if (request.Email != null) storage.WpEmail = request.Email;
            if (request.Phone != null) storage.WpPhone = request.Phone;
            if (request.Address != null) storage.WpAddress1 = request.Address;
            storage.Modified = DateTime.UtcNow;

            data.Value[index] = storage;
            await WriteDataAsync(data);

            return MapToCompany(storage);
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
            var data = await ReadDataAsync();
            var company = data.Value.FirstOrDefault(c =>
                Guid.TryParse(c.GUID, out var guid) && guid == id);

            if (company == null)
                return false;

            data.Value.Remove(company);
            await WriteDataAsync(data);
            return true;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<List<Contract>> GetCompanyContractsAsync(Guid companyId, string? status)
    {
        var contracts = await _contractService.GetByCompanyIdAsync(companyId);
        var contractsList = contracts.ToList();

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ContractStatus>(status, true, out var statusEnum))
        {
            contractsList = contractsList.Where(c => c.Status == statusEnum).ToList();
        }

        return contractsList;
    }
}
