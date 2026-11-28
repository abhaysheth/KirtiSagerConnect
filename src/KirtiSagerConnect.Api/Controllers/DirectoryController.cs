using KirtiSagerConnect.Core.DTOs;
using KirtiSagerConnect.Core.Exceptions;
using KirtiSagerConnect.Core.Interfaces;
using KirtiSagerConnect.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace KirtiSagerConnect.Api.Controllers;

[ApiController, Route("api/v1"), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DirectoryController(DirectoryService directory, ISessionService sessions, IWebHostEnvironment environment) : Controller
{
    private Guid resident;
    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var token = Request.Cookies[AuthController.SessionCookieName];
        var session = token == null ? null : await sessions.ValidateAndTouchSessionAsync(token, HttpContext.RequestAborted);
        if (session == null) throw new AppException(401, "UNAUTHORIZED", "Sign in to access the directory.");
        resident = session.UserId;
        Response.Cookies.Append(AuthController.SessionCookieName, token!, new CookieOptions
        {
            Path = "/",
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Secure = Request.IsHttps || !environment.IsDevelopment(),
            Expires = session.ExpiresAt
        });
        await next();
    }

    [HttpGet("businesses")]
    public Task<IEnumerable<Listing>> Businesses(string? q, string? category, int page = 1) => directory.Businesses(q, category, page);

    [HttpGet("me/businesses")]
    public Task<IEnumerable<Listing>> Mine() => directory.Mine(resident);

    [HttpGet("businesses/{id:guid}")]
    public Task<Listing> Business(Guid id) => directory.Business(resident, id);

    [HttpPost("businesses")]
    public async Task<IActionResult> Create(BusinessEdit input)
    {
        var item = await directory.Create(resident, input);
        return CreatedAtAction(nameof(Business), new { id = item.Id }, item);
    }

    [HttpPatch("businesses/{id:guid}")]
    public Task<Listing> Update(Guid id, BusinessEdit input) => directory.Update(resident, id, input);

    [HttpGet("vendors")]
    public Task<List<Provider>> Vendors(string? q, string? category, int page = 1) => directory.Vendors(q, category, page);

    [HttpGet("vendors/{id:guid}")]
    public Task<Provider> VendorDetails(Guid id) => directory.VendorDetails(id);

    [HttpGet("me/vendor-recommendations")]
    public Task<List<PersonalRecommendation>> MyRecommendations() => directory.MyRecommendations(resident);

    [HttpPost("vendor-recommendations")]
    public async Task<IActionResult> Recommend(RecommendationInput input, CancellationToken ct)
    {
        var result = await directory.Recommend(resident, input, ct);
        if (result.Candidates != null)
            return Conflict(new { error = "CONFIRM_VENDOR", message = "Confirm the provider identity or enter a distinct name and category.", candidates = result.Candidates });
        return StatusCode(result.Created ? 201 : 200, new { result.VendorId });
    }
}
