using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.Interfaces;
using Student_Information_Management_System.Models;

namespace Student_Information_Management_System.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IDashboardService _dashboardService;

        public HomeController(ILogger<HomeController> logger, IDashboardService dashboardService)
        {
            _logger = logger;
            _dashboardService = dashboardService;
        }

        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var model = new DashboardViewModel();

            if (User.IsInRole("Administrator"))
                model = new DashboardViewModel
                {
                    Administrator = await _dashboardService.GetAdministratorDashboardAsync()
                };
            else if (User.IsInRole("Faculty") && userId is not null)
                model = new DashboardViewModel
                {
                    Faculty = await _dashboardService.GetFacultyDashboardAsync(userId)
                };
            else if (User.IsInRole("Student") && userId is not null)
                model = new DashboardViewModel
                {
                    Student = await _dashboardService.GetStudentDashboardAsync(userId)
                };

            return View(model);
        }

        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
