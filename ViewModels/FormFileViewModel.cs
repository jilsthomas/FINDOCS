using System;

namespace HRM.ViewModels
{
    public class FormFileViewModel
    {
        public long FileId { get; set; }
        public long FormId { get; set; } // Changed from int to long
        public string FileName { get; set; }
        public long FileSize { get; set; }
        public DateTime UploadedAt { get; set; }
    }
}