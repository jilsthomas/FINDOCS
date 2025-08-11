using System;
using System.Collections.Generic;

namespace HRM.Models
{
    public class HRUser
    {
        public string EmployeeCode { get; set; }
        public string EmployeeName { get; set; }
        public string PasswordHash { get; set; }
        public string Role { get; set; }
        public bool IsActive { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; } // Added to match schema
        public List<FormSubmission> FormSubmissions { get; set; } = new List<FormSubmission>();
    }
}