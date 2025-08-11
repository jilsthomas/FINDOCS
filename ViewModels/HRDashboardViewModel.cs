using System.Collections.Generic;

namespace HRM.ViewModels
{
    public class HRDashboardViewModel
    {
        public List<FormSubmissionViewModel> Forms { get; set; } = new List<FormSubmissionViewModel>();
    }
}