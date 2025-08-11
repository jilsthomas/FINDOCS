namespace HRM.ViewModels
{
    public class BranchDashboardViewModel
    {
        public int BranchId { get; set; }
        public string BranchName { get; set; }
        public string BranchDistrict { get; set; }
        public string BranchLocation { get; set; }
        public List<EmployeeViewModel> Employees { get; set; }
    }

    public class EmployeeViewModel
    {
        public string EmployeeCode { get; set; }
        public string EmployeeName { get; set; }
        public string Post { get; set; }
        public DateTime? JoinDate { get; set; }
    }
}