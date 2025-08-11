using System;
using System.ComponentModel.DataAnnotations;

namespace HRM.ViewModels
{
    public class HRUserViewModel
    {
        [Required]
        public string EmployeeCode { get; set; }
        [Required]
        public string EmployeeName { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool ManualEntry { get; set; } // Added for manual entry checkbox
    }
}