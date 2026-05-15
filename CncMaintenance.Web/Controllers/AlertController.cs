namespace CncMaintenance.Web.Controllers;

using CncMaintenance.Web.Models.Alerts;
using CncMaintenance.Web.Services;
using Microsoft.AspNetCore.Mvc;

public class AlertController : Controller
{
    private readonly AlertService _alertService;
    private readonly LookupService _lookupService;

    public AlertController(AlertService alertService, LookupService lookupService)
    {
        _alertService = alertService;
        _lookupService = lookupService;
    }

    public IActionResult Index()
    {
        ViewBag.Technicians = _lookupService.GetTechnicians();
        return View(_alertService.GetAlerts());
    }

    public IActionResult ReportBreakdown()
    {
        ViewBag.Machines = _lookupService.GetMachines();
        return View(new ReportBreakdownViewModel());
    }

    [HttpPost]
    public IActionResult ReportBreakdown(ReportBreakdownViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.IssueDescription))
        {
            ViewBag.Machines = _lookupService.GetMachines();
            ModelState.AddModelError(nameof(model.IssueDescription), "Vui lòng nhập mô tả sự cố.");
            return View(model);
        }

        _alertService.ReportBreakdown(model);
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult CreateRepair(long id, long technicianId)
    {
        _alertService.CreateRepairLogFromAlert(id, technicianId);
        return RedirectToAction("Index", "Maintenance");
    }

    [HttpPost]
    public IActionResult GenerateOverdue()
    {
        _alertService.GenerateOverdueMaintenanceAlerts();
        return RedirectToAction("Index");
    }
}
