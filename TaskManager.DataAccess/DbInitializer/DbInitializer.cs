using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskManager.Models;
using TaskManager.Utilities;


namespace TaskManager.Data.DbInitializer
{
    public class DbInitializer : IDbInitializer
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ApplicationDbContext _context;

        //private readonly ITaskItemService _taskItemService;

        public DbInitializer(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            ApplicationDbContext context)
        {
            _roleManager = roleManager;
            _userManager = userManager;
            _context = context;
        }
        public async Task InitializeAsync()
        {
            try
            {
                if ((await _context.Database.GetPendingMigrationsAsync()).Any())
                {
                    await _context.Database.MigrateAsync();
                }
            }
            catch (Exception)

            {
                throw;
            }


            if (!await _roleManager.RoleExistsAsync(SD.RoleLeader))
            {
                await _roleManager.CreateAsync(new IdentityRole(SD.RoleLeader));
            }

            if (!await _roleManager.RoleExistsAsync(SD.RoleMember))
            {
                await _roleManager.CreateAsync(new IdentityRole(SD.RoleMember));
            }


            #region Initialize organization
            Organization organization = _context.Organizations.FirstOrDefault();
            if (organization == null)
            {
                organization = new Organization  {  Name = "Sample Organization"  };
                _context.Organizations.Add(organization);
                await _context.SaveChangesAsync();
            }
            #endregion 

            #region Initialize sample leader
            ApplicationUser sampleAdmin = await _userManager.FindByEmailAsync("sampleadmin@fakemail.com");

            if (sampleAdmin == null)
            {
                var result = await _userManager.CreateAsync(new ApplicationUser
                {
                    UserName = "sampleadmin@fakemail.com",
                    Email = "sampleadmin@fakemail.com",
                    EmailConfirmed = true,
                    OrganizationId = organization.Id, 

                }, "Admin123*");

                if (result.Succeeded)
                {
                    sampleAdmin = await _userManager.FindByEmailAsync("sampleadmin@fakemail.com");
                    await _userManager.AddToRoleAsync(sampleAdmin, SD.RoleLeader);
                }
                else
                {
                    throw new InvalidOperationException(
                        $"Unable to create the sample admin: {string.Join(", ", result.Errors.Select(error => error.Description))}");
                }
                await _context.SaveChangesAsync();

            }

            if (!_context.TaskItems.Any())
            {
                _context.TaskItems.Add(new TaskItem
                {
                    Title = "Personal Task",
                    Description = "This is a sample personal task",
                    Status = "Assigned",
                    CreatedAt = DateTime.UtcNow,
                    DueDate = DateTime.UtcNow.AddDays(7),
                    AssignedToUserId = sampleAdmin.Id,
                    CreatedById = sampleAdmin.Id,
                    OrganizationId = organization.Id,
                });

                await _context.SaveChangesAsync();
            }
            #endregion

            #region Initialize sample member

            ApplicationUser sampleUser = await _userManager.FindByEmailAsync("sampleuser@fakemail.com");

            if (sampleUser == null)
            {
                var result = await _userManager.CreateAsync(new ApplicationUser
                {
                    UserName = "sampleuser@fakemail.com",
                    Email = "sampleuser@fakemail.com",
                    EmailConfirmed = true,
                    OrganizationId = organization.Id,

                }, "User123*");

                if (result.Succeeded)
                {
                    sampleUser = await _userManager.FindByEmailAsync("sampleuser@fakemail.com");
                    await _userManager.AddToRoleAsync(sampleUser, SD.RoleMember);
                    await _context.SaveChangesAsync();

                }

                sampleUser.OrganizationId = (await _context.Organizations.FirstOrDefaultAsync())?.Id; 
                _context.TaskItems.Add(new TaskItem
                {
                    Title = "User Task",
                    Description = "This is a user task",
                    Status = "Assigned",
                    CreatedAt = DateTime.UtcNow,
                    DueDate = DateTime.UtcNow.AddDays(7),
                    OrganizationId = (int)sampleUser.OrganizationId,
                    AssignedToUserId = sampleUser.Id,
                    CreatedById = sampleUser.Id
                });
                await _context.SaveChangesAsync();
            }
            #endregion

        }
    }
}
            