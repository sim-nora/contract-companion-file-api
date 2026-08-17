using ContractCompanionFileApi.Models;

namespace ContractCompanionFileApi.Services;

public interface ICompanyService
{
    Task<CompanyListResponse> GetAllAsync(string? search, string? industry, int page, int limit);
    Task<CompanyWithMetricsResponse?> GetByIdAsync(Guid id);
    Task<CompanyWithMetricsResponse?> GetByInternalIdAsync(int internalId);
    Task<Company> CreateAsync(CreateCompanyRequest request);
    Task<Company?> UpdateAsync(Guid id, UpdateCompanyRequest request);
    Task<bool> DeleteAsync(Guid id);
    Task<List<Contract>> GetCompanyContractsAsync(Guid companyId, string? status);
}
