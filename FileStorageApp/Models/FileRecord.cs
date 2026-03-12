namespace FileStorageApp.Models
{
    public class FileRecord
    {
        public int Id { get; set; }

        public string FileName { get; set; } = "";

        public string FilePath { get; set; } = "";

        public long FileSize { get; set; }

        public string FileType { get; set; } = "";

        public DateTime UploadDate { get; set; }

        public string UserId { get; set; } = "";

        public int? FolderId { get; set; }

        public Folder? Folder { get; set; }
    }
}