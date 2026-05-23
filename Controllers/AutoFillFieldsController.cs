using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class AutoFillFieldsController : ControllerBase
{
    private readonly AutoFillFieldsService _service;

    public AutoFillFieldsController(AutoFillFieldsService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<AutoFillFields>>> GetAllAutoFillFields()
    {
        var fields = await _service.GetAllAsync();
        return Ok(fields);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetAutoFillField(int id)
    {
        var field = await _service.GetByIdAsync(id);
        if (field == null)
            return NotFound(new { message = "Record not found." });

        return Ok(field);
    }

    [HttpPost]
    public async Task<IActionResult> CreateAutoFillField([FromBody] AutoFillFields autoFillField)
    {
        LoggerHelper.Log("POST request received.");
        if (autoFillField == null)
        {
            LoggerHelper.Log("Error: Received null data.");
            return BadRequest(new { message = "Invalid data." });
        }
        LoggerHelper.Log(
            $"Received Data: JsonKey = {autoFillField.JsonKey}, FriendlyName = {autoFillField.FriendlyName}, Order = {autoFillField.Order}"
        );
        var createdField = await _service.CreateAsync(autoFillField);
        return CreatedAtAction(
            nameof(GetAutoFillField),
            new { id = createdField.Id },
            createdField
        );
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateAutoFillField(
        int id,
        [FromBody] AutoFillFields updatedField
    )
    {
        if (updatedField == null || id != updatedField.Id)
            return BadRequest(new { message = "Invalid request." });

        var updated = await _service.UpdateAsync(id, updatedField);
        if (updated == null)
            return NotFound(new { message = "Record not found." });
        // Get the updated list of all fields
        var allFields = await _service.GetAllAsync();

        return Ok(
            new
            {
                message = "Record updated successfully.",
                updatedField = updated,
                allFields = allFields,
            }
        );
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteAutoFillField(int id)
    {
        var deleted = await _service.DeleteAsync(id);
        if (!deleted)
            return NotFound(new { message = "Record not found." });

        return Ok(new { message = "Record deleted successfully." });
    }
}
