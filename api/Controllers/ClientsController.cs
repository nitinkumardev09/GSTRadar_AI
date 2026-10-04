using Microsoft.AspNetCore.Mvc;

namespace GSTRadar.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ClientsController : ControllerBase
{
    [HttpGet]
    public IActionResult GetClients()
    {
        return Ok(new[]
        {
            new {
                id = Guid.NewGuid(),
                tradeName = "Rajesh Trading Co.",
                legalName = "Rajesh Trading Private Limited",
                gstin = "07AAAAA0000A1Z5",
                pan = "AAAAA0000A",
                contactPhone = "+919876500001",
                pendingDiscrepancies = 4,
                blockedItc = 118450m
            },
            new {
                id = Guid.NewGuid(),
                tradeName = "Vikas Global Polymers",
                legalName = "Vikas Global Polymers LLP",
                gstin = "06BBBBB1111B1Z3",
                pan = "BBBBB1111B",
                contactPhone = "+919876500002",
                pendingDiscrepancies = 1,
                blockedItc = 28600m
            }
        });
    }
}
