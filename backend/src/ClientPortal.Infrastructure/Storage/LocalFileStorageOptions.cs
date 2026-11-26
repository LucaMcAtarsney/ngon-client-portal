namespace ClientPortal.Infrastructure.Storage;

/// <summary>Settings for the development local-disk file store (the "FileStorage" section).</summary>
public class LocalFileStorageOptions
{
    public const string SectionName = "FileStorage";

    /// <summary>Directory where uploaded blobs are written. Created on first use.</summary>
    public string LocalPath { get; set; } = "App_Data/uploads";
}
