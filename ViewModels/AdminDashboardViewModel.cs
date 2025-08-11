using System.Collections.Generic;

namespace HRM.ViewModels
{
    public class AdminDashboardViewModel
    {
        public List<BranchViewModel> Branches { get; set; }
        public List<HRUserViewModel> HRUsers { get; set; }
    }
}