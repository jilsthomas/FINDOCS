using System;
using System.ComponentModel.DataAnnotations;

namespace HRM.ViewModels
{
    public class BranchViewModel
    {
        [Required]
        public int BranchId { get; set; }
        [Required]
        public string BranchName { get; set; }
        [Required]
        public string BranchDistrict { get; set; }
        [Required]
        public string BranchLocation { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool ManualEntry { get; set; } // Added for manual entry checkbox
    }
}