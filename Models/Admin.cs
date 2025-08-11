namespace HRM.Models
{
    public class Admin
    {
        public string EmployeeCode { get; set; }
        public string EmployeeName { get; set; }
        public string PasswordHash { get; set; }
        public string Role { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}