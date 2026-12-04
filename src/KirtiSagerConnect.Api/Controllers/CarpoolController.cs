using KirtiSagerConnect.Core.DTOs;
using KirtiSagerConnect.Core.Entities;
using KirtiSagerConnect.Core.Interfaces;
using KirtiSagerConnect.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;
namespace KirtiSagerConnect.Api.Controllers;
[ApiController,Route("api/v1/carpool/listings"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class CarpoolController(CarpoolService rides,ActivityReportService reports,ISessionService sessions,IWebHostEnvironment environment):ActivityControllerBase(sessions,environment)
{
    [HttpGet]public Task<CommunityPage<RideDto>> Browse([FromQuery]RideQuery q,CancellationToken ct)=>rides.Browse(UserId,q,false,ct);
    [HttpGet("mine")]public Task<CommunityPage<RideDto>> Mine([FromQuery]RideQuery q,CancellationToken ct)=>rides.Browse(UserId,q,true,ct);
    [HttpGet("{id:guid}")]public Task<RideDto> Detail(Guid id,CancellationToken ct)=>rides.Detail(UserId,id,ct);
    [HttpPost]public async Task<IActionResult> Create(RideInput input,CancellationToken ct){var r=await rides.Save(UserId,null,input,ct);return CreatedAtAction(nameof(Detail),new{id=r.Id},r);}
    [HttpPut("{id:guid}")]public Task<RideDto> Edit(Guid id,RideInput input,CancellationToken ct)=>rides.Save(UserId,id,input,ct);
    [HttpPatch("{id:guid}/status")]public Task<RideDto> Status(Guid id,RideStatusInput input,CancellationToken ct)=>rides.Status(UserId,id,input,false,ct);
    [HttpPost("{id:guid}/renew")]public Task<RideDto> Renew(Guid id,ActivityVersionInput input,CancellationToken ct)=>rides.Status(UserId,id,new(RideStatus.Active,input.ConcurrencyVersion),true,ct);
    [HttpPost("{id:guid}/reports")]public Task<CommunityReportReceipt> Report(Guid id,CommunityReportInput input,CancellationToken ct)=>reports.Report(UserId,id,false,input,ct);
}
