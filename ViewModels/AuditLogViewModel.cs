namespace HRM.ViewModels
{
    public class AuditLogViewModel
    {
        public long LogId { get; set; }
        public string Action { get; set; }
        public string UserId { get; set; }
        public string UserRole { get; set; }
        public string Details { get; set; }
        public DateTime ActionDate { get; set; }
    }
}