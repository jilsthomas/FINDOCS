namespace HRM.Models
{
    public class FormFile
    {
        public long FileId { get; set; }
        public long FormId { get; set; } // Changed from int to long
        public string FileName { get; set; }
        public long FileSize { get; set; }
        public DateTime UploadedAt { get; set; }
        public byte[] FileContent { get; set; }
        public FormSubmission FormSubmission { get; set; }
    }
}