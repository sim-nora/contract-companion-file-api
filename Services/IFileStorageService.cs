using ContractCompanionFileApi.Models;

namespace ContractCompanionFileApi.Services;

public interface IFileStorageService
{
    // Contract-based document operations (uses contractId to find wpSite)
    Task<List<ContractDocument>> ListDocumentsAsync(Guid contractId, string? path);
    Task<ContractDocument> UploadDocumentAsync(Guid contractId, string? path, string fileName, Stream content, string? mimeType);
    Task<(byte[] Content, ContractDocument Info)?> DownloadDocumentAsync(Guid contractId, Guid documentId);
    Task<bool> DeleteDocumentAsync(Guid contractId, Guid documentId);
    Task<bool> DeleteDocumentDirectAsync(Guid documentId);

    // Direct file operations using wpSite path
    Task<List<StoredFileInfo>> ListFilesAsync(string wpSite);
    Task<(byte[] Content, StoredFileInfo Info)?> GetFileAsync(string wpSite, string fileName);
    Task<FileUploadResult> UploadFileAsync(string wpSite, string fileName, Stream content, string? mimeType);
    Task<StoredFileInfo> CreateFolderAsync(string wpSite, string folderName);
    Task<bool> DeleteFileAsync(string wpSite, string fileName);
    Task<bool> DeleteFolderAsync(string wpSite, string folderName);

    string GetStoragePath(string? wpSite);
}
