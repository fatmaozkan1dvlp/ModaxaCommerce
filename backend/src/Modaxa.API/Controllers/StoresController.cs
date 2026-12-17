using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Modaxa.Application.DTOs.Stores;
using Modaxa.Application.Interfaces.Services;


namespace Modaxa.API.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/workspaces/{workspaceId:guid}/stores")]
    public class StoresController : ControllerBase
    {
        private readonly IStoreService _storeService;

        public StoresController(IStoreService storeService)
        {
            _storeService = storeService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(
            Guid workspaceId,
            CancellationToken cancellationToken)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized();

            var stores = await _storeService.GetAllAsync(
                workspaceId,
                userId,
                cancellationToken);

            return Ok(stores);
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(
            Guid workspaceId,
            Guid id,
            CancellationToken cancellationToken)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized();

            var store = await _storeService.GetByIdAsync(
                workspaceId,
                userId,
                id,
                cancellationToken);

            if (store is null)
                return NotFound();

            return Ok(store);
        }

        [HttpPost]
        public async Task<IActionResult> Create(
            Guid workspaceId,
            [FromBody] CreateStoreDto request,
            CancellationToken cancellationToken)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized();

            var store = await _storeService.CreateAsync(
                workspaceId,
                userId,
                request,
                cancellationToken);

            return CreatedAtAction(
                nameof(GetById),
                new { workspaceId, id = store.Id },
                store);
        }

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(
            Guid workspaceId,
            Guid id,
            [FromBody] UpdateStoreDto request,
            CancellationToken cancellationToken)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized();

            var result = await _storeService.UpdateAsync(
                workspaceId,
                userId,
                id,
                request,
                cancellationToken);

            if (!result)
                return NotFound();

            return NoContent();
        }

        [HttpPut("{id:guid}/deactivate")]
        public async Task<IActionResult> Deactivate(
            Guid workspaceId,
            Guid id,
            CancellationToken cancellationToken)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized();

            var result = await _storeService.DeactivateAsync(
                workspaceId,
                userId,
                id,
                cancellationToken);

            if (!result)
                return NotFound();

            return NoContent();
        }

        [HttpPut("{id:guid}/activate")]
        public async Task<IActionResult> Activate(
            Guid workspaceId,
            Guid id,
            CancellationToken cancellationToken)
        {
            if (!TryGetUserId(out var userId))
                return Unauthorized();

            var result = await _storeService.ActivateAsync(
                workspaceId,
                userId,
                id,
                cancellationToken);

            if (!result)
                return NotFound();

            return NoContent();
        }

        private bool TryGetUserId(out Guid userId)
        {
            return Guid.TryParse(
                User.FindFirstValue("sub"),
                out userId);
        }
    }
}
