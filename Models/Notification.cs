namespace HRM.Models
{
    public class Notification
    {
        public long NotificationId { get; set; }
        public string UserId { get; set; }
        public string UserRole { get; set; }
        public string Message { get; set; }
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}