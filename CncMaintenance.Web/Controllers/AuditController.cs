namespace CncMaintenance.Web.Controllers;

using CncMaintenance.Web.Services;
using Microsoft.AspNetCore.Mvc;

public class AuditController : Controller
{
    private readonly AuditService _auditService;

    public AuditController(AuditService auditService)
    {
        _auditService = auditService;
    }

    public IActionResult Index()
    {
        return View(_auditService.GetLogs());
    }
}
