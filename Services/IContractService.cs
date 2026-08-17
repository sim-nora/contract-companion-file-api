using ContractCompanionFileApi.Models;

namespace ContractCompanionFileApi.Services;

public interface IContractService
{
    Task<ContractListResponse> GetAllAsync(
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
        int limit);
    Task<Contract?> GetByIdAsync(Guid id);
    Task<IEnumerable<Contract>> GetByCompanyIdAsync(Guid companyId);
    Task<Contract> CreateAsync(CreateContractRequest request);
    Task<Contract?> UpdateAsync(Guid id, UpdateContractRequest request);
    Task<bool> DeleteAsync(Guid id);
    Task<List<StatusHistoryEntry>> GetStatusHistoryAsync(Guid contractId);
    Task<ContractMetrics> GetMetricsAsync();
    Guid? GetContractGuidByInternalId(int internalId);
}
