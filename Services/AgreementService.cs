using System.Text.Json;
using ContractCompanionFileApi.Models;

namespace ContractCompanionFileApi.Services;

public class AgreementService : IAgreementService
{
    private readonly string _filePath;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private readonly JsonSerializerOptions _jsonOptions;

    public AgreementService(IConfiguration configuration)
    {
        var fileName = configuration["Storage:AgreementsFile"] ?? "agreements.json";
        _filePath = Path.Combine(AppContext.BaseDirectory, fileName);

        // If not in output directory, try the project directory
        if (!File.Exists(_filePath))
        {
            _filePath = Path.Combine(Directory.GetCurrentDirectory(), fileName);
        }

        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            WriteIndented = true
        };
    }

    private async Task<AgreementDataWrapper> ReadDataAsync()
    {
        if (!File.Exists(_filePath))
        {
            return new AgreementDataWrapper
            {
                ODataMetadata = "local://contract-companion-file-api/$metadata#Agreements",
                Value = new List<Agreement>()
            };
        }

        var json = await File.ReadAllTextAsync(_filePath);
        return JsonSerializer.Deserialize<AgreementDataWrapper>(json, _jsonOptions)
               ?? new AgreementDataWrapper { Value = new List<Agreement>() };
    }

    private async Task WriteDataAsync(AgreementDataWrapper data)
    {
        var json = JsonSerializer.Serialize(data, _jsonOptions);
        await File.WriteAllTextAsync(_filePath, json);
    }

    public async Task<IEnumerable<Agreement>> GetAllAsync()
    {
        await _lock.WaitAsync();
        try
        {
            var data = await ReadDataAsync();
            return data.Value;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<Agreement?> GetByIdAsync(int id)
    {
        await _lock.WaitAsync();
        try
        {
            var data = await ReadDataAsync();
            return data.Value.FirstOrDefault(a => a.Id == id);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<IEnumerable<Agreement>> GetByCompanyIdAsync(int companyId)
    {
        await _lock.WaitAsync();
        try
        {
            var data = await ReadDataAsync();
            return data.Value.Where(a => a.WpParentId == companyId);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<Agreement> CreateAsync(Agreement agreement)
    {
        await _lock.WaitAsync();
        try
        {
            var data = await ReadDataAsync();

            // Generate new ID
            var maxId = data.Value.Any() ? data.Value.Max(a => a.Id) : 0;
            var newId = maxId + 1;

            agreement.Id = newId;
            agreement.ODataType = "SP.Data.AgreementsListItem";
            agreement.ODataId = Guid.NewGuid().ToString();
            agreement.ODataEtag = "\"1\"";
            agreement.WpSite = $"/storage/agreements/Agreement{newId}";
            agreement.WpSiteCollection = Guid.NewGuid().ToString();
            agreement.WpWebId = Guid.NewGuid().ToString();
            agreement.WpBusinessModule = "Agreements";
            agreement.Created = DateTime.UtcNow;
            agreement.Modified = DateTime.UtcNow;
            agreement.GUID = Guid.NewGuid().ToString();

            data.Value.Add(agreement);
            await WriteDataAsync(data);

            return agreement;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<Agreement?> UpdateAsync(int id, Agreement agreement)
    {
        await _lock.WaitAsync();
        try
        {
            var data = await ReadDataAsync();
            var index = data.Value.FindIndex(a => a.Id == id);

            if (index == -1)
            {
                return null;
            }

            var existing = data.Value[index];

            // Update fields while preserving system fields
            agreement.Id = existing.Id;
            agreement.ODataType = existing.ODataType;
            agreement.ODataId = existing.ODataId;
            agreement.WpSite = existing.WpSite;
            agreement.WpSiteCollection = existing.WpSiteCollection;
            agreement.WpWebId = existing.WpWebId;
            agreement.Created = existing.Created;
            agreement.GUID = existing.GUID;
            agreement.Modified = DateTime.UtcNow;

            // Increment etag
            if (int.TryParse(existing.ODataEtag?.Trim('"'), out var etag))
            {
                agreement.ODataEtag = $"\"{etag + 1}\"";
            }

            data.Value[index] = agreement;
            await WriteDataAsync(data);

            return agreement;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<bool> DeleteAsync(int id)
    {
        await _lock.WaitAsync();
        try
        {
            var data = await ReadDataAsync();
            var agreement = data.Value.FirstOrDefault(a => a.Id == id);

            if (agreement == null)
            {
                return false;
            }

            data.Value.Remove(agreement);
            await WriteDataAsync(data);

            return true;
        }
        finally
        {
            _lock.Release();
        }
    }
}
