using ContractCompanionFileApi.Models;

namespace ContractCompanionFileApi.Services;

public interface IAgreementService
{
    Task<IEnumerable<Agreement>> GetAllAsync();
    Task<Agreement?> GetByIdAsync(int id);
    Task<IEnumerable<Agreement>> GetByCompanyIdAsync(int companyId);
    Task<Agreement> CreateAsync(Agreement agreement);
    Task<Agreement?> UpdateAsync(int id, Agreement agreement);
    Task<bool> DeleteAsync(int id);
}
