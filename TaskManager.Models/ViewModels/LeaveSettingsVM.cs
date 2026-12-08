using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;


namespace TaskManager.Models.ViewModels
{
    public class LeaveSettingsVM
    {
        public ApplicationUser Caller { get; set; }
        public ApplicationUser Target { get; set; }

        [ValidateNever]
        public IEnumerable<SelectListItem> OrganizationUsers { get; set; }
    }
}
