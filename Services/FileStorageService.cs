using System.Text.Json;
using ContractCompanionFileApi.Models;

namespace ContractCompanionFileApi.Services;

public class FileStorageService : IFileStorageService
{
    private readonly string _storageBasePath;
    private readonly string _metadataFile;
    private readonly IContractService _contractService;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private readonly JsonSerializerOptions _jsonOptions;

    public FileStorageService(IConfiguration configuration, IContractService contractService)
    {
        var basePath = configuration["Storage:BasePath"] ?? "storage";
        _storageBasePath = Path.IsPathRooted(basePath)
            ? basePath
            : Path.Combine(Directory.GetCurrentDirectory(), basePath);
        _metadataFile = Path.Combine(_storageBasePath, "documents-metadata.json");
        _contractService = contractService;

        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            WriteIndented = true
        };

        Directory.CreateDirectory(_storageBasePath);
    }

    public string GetStoragePath(string? wpSite)
    {
        if (string.IsNullOrEmpty(wpSite))
            return _storageBasePath;

        if (wpSite.StartsWith("/storage/"))
        {
            var relativePath = wpSite["/storage/".Length..];
            return Path.Combine(_storageBasePath, relativePath.Replace('/', Path.DirectorySeparatorChar));
        }

        var parts = wpSite.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var lastPart = parts.LastOrDefault() ?? "misc";

        if (lastPart.StartsWith("Agreement", StringComparison.OrdinalIgnoreCase))
        {
            return Path.Combine(_storageBasePath, "agreements", lastPart);
        }
        else if (lastPart.StartsWith("Company", StringComparison.OrdinalIgnoreCase))
        {
            return Path.Combine(_storageBasePath, "companies", lastPart);
        }

        return Path.Combine(_storageBasePath, "misc", lastPart);
    }

    private async Task<Dictionary<string, DocumentMetadata>> LoadMetadataAsync()
    {
        if (!File.Exists(_metadataFile))
            return new Dictionary<string, DocumentMetadata>();

        var json = await File.ReadAllTextAsync(_metadataFile);
        return JsonSerializer.Deserialize<Dictionary<string, DocumentMetadata>>(json, _jsonOptions)
               ?? new Dictionary<string, DocumentMetadata>();
    }

    private async Task SaveMetadataAsync(Dictionary<string, DocumentMetadata> metadata)
    {
        var json = JsonSerializer.Serialize(metadata, _jsonOptions);
        await File.WriteAllTextAsync(_metadataFile, json);
    }

    public async Task<List<ContractDocument>> ListDocumentsAsync(Guid contractId, string? path)
    {
        await _lock.WaitAsync();
        try
        {
            var contract = await _contractService.GetByIdAsync(contractId);
            if (contract == null)
                return new List<ContractDocument>();

            var basePath = GetStoragePath(contract.WorkspaceSiteUrl);
            var fullPath = string.IsNullOrEmpty(path)
                ? basePath
                : Path.Combine(basePath, path.Replace('/', Path.DirectorySeparatorChar));

            if (!Directory.Exists(fullPath))
            {
                Directory.CreateDirectory(fullPath);
                return new List<ContractDocument>();
            }

            var metadata = await LoadMetadataAsync();
            var documents = new List<ContractDocument>();
            var entries = new DirectoryInfo(fullPath).GetFileSystemInfos();

            foreach (var entry in entries)
            {
                var relativePath = GetRelativePath(basePath, entry.FullName);
                var docId = GetOrCreateDocumentId(metadata, entry.FullName, contractId);

                if (entry is DirectoryInfo dir)
                {
                    var childCount = dir.GetFileSystemInfos().Length;
                    documents.Add(new ContractDocument
                    {
                        Id = docId,
                        ContractId = contractId,
                        Name = entry.Name,
                        Type = null,
                        Size = 0,
                        Url = $"/api/contracts/{contractId}/documents?path={Uri.EscapeDataString(relativePath)}",
                        UploadedAt = entry.CreationTimeUtc,
                        UploadedBy = "System",
                        IsFolder = true,
                        ChildCount = childCount,
                        Path = relativePath
                    });
                }
                else if (entry is FileInfo file)
                {
                    documents.Add(new ContractDocument
                    {
                        Id = docId,
                        ContractId = contractId,
                        Name = entry.Name,
                        Type = GetMimeType(file.Extension),
                        Size = file.Length,
                        Url = $"/api/contracts/{contractId}/documents/{docId}",
                        UploadedAt = entry.CreationTimeUtc,
                        UploadedBy = metadata.TryGetValue(entry.FullName, out var m) ? m.UploadedBy : "System",
                        IsFolder = false,
                        ChildCount = null,
                        Path = relativePath
                    });
                }
            }

            await SaveMetadataAsync(metadata);
            return documents;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<ContractDocument> UploadDocumentAsync(Guid contractId, string? path, string fileName, Stream content, string? mimeType)
    {
        await _lock.WaitAsync();
        try
        {
            var contract = await _contractService.GetByIdAsync(contractId);
            if (contract == null)
                throw new InvalidOperationException("Contract not found");

            var basePath = GetStoragePath(contract.WorkspaceSiteUrl);
            var targetDir = string.IsNullOrEmpty(path)
                ? basePath
                : Path.Combine(basePath, path.Replace('/', Path.DirectorySeparatorChar));

            Directory.CreateDirectory(targetDir);

            var filePath = Path.Combine(targetDir, fileName);
            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await content.CopyToAsync(fileStream);
            }

            var fileInfo = new FileInfo(filePath);
            var docId = Guid.NewGuid();
            var relativePath = GetRelativePath(basePath, filePath);

            var metadata = await LoadMetadataAsync();
            metadata[filePath] = new DocumentMetadata
            {
                Id = docId,
                ContractId = contractId,
                UploadedBy = "API User",
                UploadedAt = DateTime.UtcNow
            };
            await SaveMetadataAsync(metadata);

            return new ContractDocument
            {
                Id = docId,
                ContractId = contractId,
                Name = fileName,
                Type = mimeType ?? GetMimeType(fileInfo.Extension),
                Size = fileInfo.Length,
                Url = $"/api/contracts/{contractId}/documents/{docId}",
                UploadedAt = DateTime.UtcNow,
                UploadedBy = "API User",
                IsFolder = false,
                ChildCount = null,
                Path = relativePath
            };
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<(byte[] Content, ContractDocument Info)?> DownloadDocumentAsync(Guid contractId, Guid documentId)
    {
        await _lock.WaitAsync();
        try
        {
            var metadata = await LoadMetadataAsync();
            var entry = metadata.FirstOrDefault(m => m.Value.Id == documentId && m.Value.ContractId == contractId);

            if (entry.Key == null || !File.Exists(entry.Key))
                return null;

            var content = await File.ReadAllBytesAsync(entry.Key);
            var fileInfo = new FileInfo(entry.Key);

            var contract = await _contractService.GetByIdAsync(contractId);
            var basePath = GetStoragePath(contract?.WorkspaceSiteUrl);
            var relativePath = GetRelativePath(basePath, entry.Key);

            var doc = new ContractDocument
            {
                Id = documentId,
                ContractId = contractId,
                Name = fileInfo.Name,
                Type = GetMimeType(fileInfo.Extension),
                Size = fileInfo.Length,
                Url = $"/api/contracts/{contractId}/documents/{documentId}",
                UploadedAt = entry.Value.UploadedAt,
                UploadedBy = entry.Value.UploadedBy,
                IsFolder = false,
                Path = relativePath
            };

            return (content, doc);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<bool> DeleteDocumentAsync(Guid contractId, Guid documentId)
    {
        await _lock.WaitAsync();
        try
        {
            var metadata = await LoadMetadataAsync();
            var entry = metadata.FirstOrDefault(m => m.Value.Id == documentId && m.Value.ContractId == contractId);

            if (entry.Key == null)
                return false;

            if (File.Exists(entry.Key))
            {
                File.Delete(entry.Key);
            }
            else if (Directory.Exists(entry.Key))
            {
                Directory.Delete(entry.Key, recursive: true);
            }
            else
            {
                return false;
            }

            metadata.Remove(entry.Key);
            await SaveMetadataAsync(metadata);
            return true;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<bool> DeleteDocumentDirectAsync(Guid documentId)
    {
        await _lock.WaitAsync();
        try
        {
            var metadata = await LoadMetadataAsync();
            var entry = metadata.FirstOrDefault(m => m.Value.Id == documentId);

            if (entry.Key == null)
                return false;

            if (File.Exists(entry.Key))
            {
                File.Delete(entry.Key);
            }
            else if (Directory.Exists(entry.Key))
            {
                Directory.Delete(entry.Key, recursive: true);
            }
            else
            {
                return false;
            }

            metadata.Remove(entry.Key);
            await SaveMetadataAsync(metadata);
            return true;
        }
        finally
        {
            _lock.Release();
        }
    }

    private string GetRelativePath(string basePath, string fullPath)
    {
        if (fullPath.StartsWith(basePath))
        {
            var relative = fullPath.Substring(basePath.Length).TrimStart(Path.DirectorySeparatorChar);
            return relative.Replace(Path.DirectorySeparatorChar, '/');
        }
        return Path.GetFileName(fullPath);
    }

    private Guid GetOrCreateDocumentId(Dictionary<string, DocumentMetadata> metadata, string filePath, Guid contractId)
    {
        if (metadata.TryGetValue(filePath, out var existing))
            return existing.Id;

        var newId = Guid.NewGuid();
        metadata[filePath] = new DocumentMetadata
        {
            Id = newId,
            ContractId = contractId,
            UploadedBy = "System",
            UploadedAt = File.GetCreationTimeUtc(filePath)
        };
        return newId;
    }

    public async Task<List<StoredFileInfo>> ListFilesAsync(string wpSite)
    {
        await _lock.WaitAsync();
        try
        {
            var fullPath = GetStoragePath(wpSite);

            if (!Directory.Exists(fullPath))
            {
                Directory.CreateDirectory(fullPath);
                return new List<StoredFileInfo>();
            }

            var files = new List<StoredFileInfo>();
            var entries = new DirectoryInfo(fullPath).GetFileSystemInfos();

            foreach (var entry in entries)
            {
                if (entry is DirectoryInfo dir)
                {
                    files.Add(new StoredFileInfo
                    {
                        Name = dir.Name,
                        IsDirectory = true,
                        Size = 0,
                        Modified = dir.LastWriteTimeUtc,
                        Created = dir.CreationTimeUtc,
                        Path = GetRelativePath(fullPath, dir.FullName),
                        MimeType = null
                    });
                }
                else if (entry is FileInfo file)
                {
                    files.Add(new StoredFileInfo
                    {
                        Name = file.Name,
                        IsDirectory = false,
                        Size = file.Length,
                        Modified = file.LastWriteTimeUtc,
                        Created = file.CreationTimeUtc,
                        Path = GetRelativePath(fullPath, file.FullName),
                        MimeType = GetMimeType(file.Extension)
                    });
                }
            }

            return files;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<(byte[] Content, StoredFileInfo Info)?> GetFileAsync(string wpSite, string fileName)
    {
        await _lock.WaitAsync();
        try
        {
            var basePath = GetStoragePath(wpSite);
            var filePath = Path.Combine(basePath, fileName);

            if (!File.Exists(filePath))
                return null;

            var content = await File.ReadAllBytesAsync(filePath);
            var fileInfo = new FileInfo(filePath);

            var info = new StoredFileInfo
            {
                Name = fileInfo.Name,
                IsDirectory = false,
                Size = fileInfo.Length,
                Modified = fileInfo.LastWriteTimeUtc,
                Created = fileInfo.CreationTimeUtc,
                Path = fileName,
                MimeType = GetMimeType(fileInfo.Extension)
            };

            return (content, info);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<FileUploadResult> UploadFileAsync(string wpSite, string fileName, Stream content, string? mimeType)
    {
        await _lock.WaitAsync();
        try
        {
            var basePath = GetStoragePath(wpSite);
            Directory.CreateDirectory(basePath);

            var filePath = Path.Combine(basePath, fileName);

            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await content.CopyToAsync(fileStream);
            }

            var fileInfo = new FileInfo(filePath);

            return new FileUploadResult
            {
                Name = fileInfo.Name,
                Size = fileInfo.Length,
                Modified = fileInfo.LastWriteTimeUtc,
                Created = fileInfo.CreationTimeUtc,
                Path = fileName,
                MimeType = mimeType ?? GetMimeType(fileInfo.Extension)
            };
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<StoredFileInfo> CreateFolderAsync(string wpSite, string folderName)
    {
        await _lock.WaitAsync();
        try
        {
            var basePath = GetStoragePath(wpSite);
            var folderPath = Path.Combine(basePath, folderName);

            Directory.CreateDirectory(folderPath);
            var dirInfo = new DirectoryInfo(folderPath);

            return new StoredFileInfo
            {
                Name = dirInfo.Name,
                IsDirectory = true,
                Size = 0,
                Modified = dirInfo.LastWriteTimeUtc,
                Created = dirInfo.CreationTimeUtc,
                Path = folderName,
                MimeType = null
            };
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<bool> DeleteFileAsync(string wpSite, string fileName)
    {
        await _lock.WaitAsync();
        try
        {
            var basePath = GetStoragePath(wpSite);
            var filePath = Path.Combine(basePath, fileName);

            if (!File.Exists(filePath))
                return false;

            File.Delete(filePath);
            return true;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<bool> DeleteFolderAsync(string wpSite, string folderName)
    {
        await _lock.WaitAsync();
        try
        {
            var basePath = GetStoragePath(wpSite);
            var folderPath = Path.Combine(basePath, folderName);

            if (!Directory.Exists(folderPath))
                return false;

            Directory.Delete(folderPath, recursive: true);
            return true;
        }
        finally
        {
            _lock.Release();
        }
    }

    private static string GetMimeType(string extension)
    {
        return extension.ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",
            ".doc" => "application/msword",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".xls" => "application/vnd.ms-excel",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".ppt" => "application/vnd.ms-powerpoint",
            ".pptx" => "application/vnd.openxmlformats-officedocument.presentationml.presentation",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".gif" => "image/gif",
            ".svg" => "image/svg+xml",
            ".txt" => "text/plain",
            ".json" => "application/json",
            ".xml" => "application/xml",
            ".html" or ".htm" => "text/html",
            ".css" => "text/css",
            ".js" => "application/javascript",
            ".zip" => "application/zip",
            ".csv" => "text/csv",
            _ => "application/octet-stream"
        };
    }
}

internal class DocumentMetadata
{
    public Guid Id { get; set; }
    public Guid ContractId { get; set; }
    public string? UploadedBy { get; set; }
    public DateTime UploadedAt { get; set; }
}
