using KirtiSagerConnect.Core.DTOs;
using KirtiSagerConnect.Core.Interfaces;
using KirtiSagerConnect.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;
namespace KirtiSagerConnect.Api.Controllers;
[ApiController,Route("api/v1/events"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class EventsController(EventService events,ActivityImageService images,ActivityReportService reports,ISessionService sessions,IWebHostEnvironment environment):ActivityControllerBase(sessions,environment)
{
    [HttpGet]public Task<CommunityPage<EventDto>> Browse([FromQuery]EventQuery query,CancellationToken ct)=>events.Browse(UserId,query,"list",ct);
    [HttpGet("mine")]public Task<CommunityPage<EventDto>> Mine([FromQuery]EventQuery query,CancellationToken ct)=>events.Browse(UserId,query,"mine",ct);
    [HttpGet("manage")]public Task<CommunityPage<EventDto>> Manage([FromQuery]EventQuery query,CancellationToken ct)=>events.Browse(UserId,query,"manage",ct);
    [HttpGet("attending")]public Task<CommunityPage<EventDto>> Attending([FromQuery]EventQuery query,CancellationToken ct)=>events.Browse(UserId,query,"attending",ct);
    [HttpGet("{id:guid}")]public Task<EventDto> Detail(Guid id,CancellationToken ct)=>events.Detail(UserId,id,ct);
    [HttpPost]public async Task<IActionResult> Create(EventInput input,CancellationToken ct){var e=await events.Save(UserId,null,input,ct);return CreatedAtAction(nameof(Detail),new{id=e.Id},e);}
    [HttpPut("{id:guid}")]public Task<EventDto> Edit(Guid id,EventInput input,CancellationToken ct)=>events.Save(UserId,id,input,ct);
    [HttpPatch("{id:guid}/status")]public Task<EventDto> Status(Guid id,EventStatusInput input,CancellationToken ct)=>events.Status(UserId,id,input,ct);
    [HttpPut("{id:guid}/participation")]public Task<EventDto> Participate(Guid id,ParticipationInput input,CancellationToken ct)=>events.Participate(UserId,id,input.Status,ct);
    [HttpDelete("{id:guid}/participation")]public Task<EventDto> Withdraw(Guid id,CancellationToken ct)=>events.Participate(UserId,id,null,ct);
    [HttpPost("{id:guid}/reports")]public Task<CommunityReportReceipt> Report(Guid id,CommunityReportInput input,CancellationToken ct)=>reports.Report(UserId,id,true,input,ct);
    [HttpGet("{id:guid}/images")]public Task<IReadOnlyList<CommunityImageDto>> ImageList(Guid id,CancellationToken ct)=>images.List(UserId,id,true,ct);
    [HttpGet("{id:guid}/images/{imageId:guid}")]public async Task<IActionResult> Image(Guid id,Guid imageId,CancellationToken ct)=>File(await images.Read(UserId,id,true,imageId,ct),"image/jpeg");
    [HttpPost("{id:guid}/images"),RequestSizeLimit(6*1024*1024),RequestFormLimits(MultipartBodyLengthLimit=6*1024*1024)]
    public async Task<object> Upload(Guid id,[FromForm]IFormFile file,[FromForm]Guid concurrencyVersion,[FromForm]Guid clientRequestId,CancellationToken ct){await using var stream=file.OpenReadStream();return await images.Upload(UserId,id,true,concurrencyVersion,clientRequestId,stream,ct);}
    [HttpDelete("{id:guid}/images/{imageId:guid}")]public Task<object> Remove(Guid id,Guid imageId,CancellationToken ct)=>images.Remove(UserId,id,true,imageId,Version(),ct);
}
