using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace HRM.Models
{
    public class FormSubmission
    {
        public long FormId { get; set; }
        public int BranchId { get; set; }
        [Required]
        public string EmployeeCode { get; set; }
        [Required]
        public string EmployeeName { get; set; }
        [Required]
        public string HREmployeeCode { get; set; }
        public string Comment { get; set; }
        [Required]
        public string BranchName { get; set; }
        [Required]
        public string BranchDistrict { get; set; }
        [Required]
        public string BranchLocation { get; set; }
        [Required]
        public string Status { get; set; }
        public string HRComment { get; set; }
        public DateTime SubmissionDate { get; set; }
        public DateTime? VerifiedAt { get; set; }
        public Branch Branch { get; set; }
        public HRUser HREmployee { get; set; }
        public List<FormFile> Files { get; set; } = new List<FormFile>();
    }
}