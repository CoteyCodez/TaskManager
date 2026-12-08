using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Identity.Client;
using TaskManager.Business.IServices;
using TaskManager.Business.Services;
using TaskManager.Models;
using TaskManager.Models.ViewModels;
using TaskManager.Utilities;

namespace TaskManager.Areas.User.Controllers
{
    [Area("User")]
    public class SettingsController : Controller
    {
        private readonly ITaskItemService _taskItemService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IApplicationUserService _applicationUserService;
        private readonly IOrganizationService _organizationService;
        public SettingsController(
            ITaskItemService taskItemService, 
            UserManager<ApplicationUser> userManager, 
            IApplicationUserService applicationUserService, 
            IOrganizationService organizationService)
        {
            _taskItemService = taskItemService;
            _userManager = userManager;
            _applicationUserService = applicationUserService;
            _organizationService = organizationService;
        }

        public async Task<ActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);

            if(string.IsNullOrEmpty(userId))
            {
                return NotFound(); 
            }

            //Need to include organization in the query with lazy loading to access it in the view
            var user = await _userManager.Users
                .Include(u => u.Organization)
                .FirstOrDefaultAsync(u => u.Id == userId);


            if (user.OrganizationId.HasValue)
            {
                return RedirectToAction("Leave");
            }

            // This should return a view where it just shows that they already have one, maybe i can move the if logic into the view

            return RedirectToAction("JoinOrCreate");

        }


        public IActionResult Leave()
        {
            return View();
        }

        [HttpPost]
        [ActionName("Leave")]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> LeavePOST(string userId)
        {
            LeaveSettingsVM vm = new LeaveSettingsVM
            {
                Caller = await _userManager.GetUserAsync(User),
                Target = await _userManager.FindByIdAsync(userId),
                //OrganizationUsers = await _applicationUserService.GetAllUsersInOrganizationAsync(userId)
                //OrganizationUsers = await _applicationUserService.GetOrganizationUsersSelectListAsync(userId)
            };
            var caller = await _userManager.GetUserAsync(User);
            var target = await _userManager.FindByIdAsync(userId);
            var organization = await _organizationService.GetOrganizationByUserId(userId);

            if (target == null)
            {
                return BadRequest("The target user is not part of an organization.");
            }

            if (User.IsInRole(SD.RoleLeader))
            {
                await _organizationService.RemoveAllUsersFromOrganization(userId);
                await _organizationService.DeleteOrganization(organization.Id);
            }
            else
            {
                       // public async Task<bool> LeaveOrganization(string callerId, string? targetId)
                try
                {
                    await _organizationService.LeaveOrganization(caller.Id, target.Id);
                }
                catch (Exception ex)
                {
                    // Handle the exception (e.g., log it)
                }

            }

            return RedirectToAction("Index", "Home", new { area = "User" });
        }

        //JoinOrCreate
        public IActionResult JoinOrCreate()
        {
            return View();
        }

        [HttpPost]
        [ActionName("Join")]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> JoinPOST(string orgJoinKey)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return BadRequest("You are not part of an organization.");
            }

            var idHolder = user.Id;            

            if (User.IsInRole(SD.RoleLeader) || User.IsInRole(SD.RoleMember))
            {
                return BadRequest("You are already part of an organization.");
            }

            var joinResult = await _organizationService.JoinOrganizationWithRoleMember(user.Id, orgJoinKey);
            
            if (!joinResult) //gonna need to fix this
            {
                return BadRequest("You are already part of an organization.");
            }

            return RedirectToAction("Index", "Home", new { area = "User" });
        }
    }
}
