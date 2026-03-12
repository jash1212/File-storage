namespace FileStorageApp.Models
{
    public class Folder
    {
        public int Id { get; set; }

        public string FolderName { get; set; } = "";

        public string UserId { get; set; } = "";

        public DateTime CreatedDate { get; set; } = DateTime.Now;

        public List<FileRecord>? Files { get; set; }
    }
}