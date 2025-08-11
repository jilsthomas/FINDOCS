namespace HRM.ViewModels
{
    public class NotificationViewModel
    {
        public long NotificationId { get; set; }
        public string Message { get; set; }
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}