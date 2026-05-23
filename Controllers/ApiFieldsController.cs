using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;

[ApiController]
[Route("api/[controller]")]
public class ApiFieldsController : ControllerBase
{
    private readonly ApiFieldsService _service;

    public ApiFieldsController(ApiFieldsService service)
    {
        _service = service;
    }

    // GET: api/ApiFields - Get all records
    [HttpGet]
    public async Task<ActionResult<IEnumerable<APIFields>>> GetAllApiFields()
    {
        var fields = await _service.GetAllAsync();
        return Ok(fields);
    }

    // GET: api/ApiFields/{id} - Get a single record by ID
    [HttpGet("{id}")]
    public async Task<IActionResult> GetApiField(int id)
    {
        var field = await _service.GetByIdAsync(id);
        if (field == null)
            return NotFound(new { message = "Record not found." });

        return Ok(field);
    }

    // POST: api/ApiFields - Create a new record
    [HttpPost]
    public async Task<IActionResult> CreateApiField([FromBody] APIFields apiField)
    {
        if (apiField == null)
            return BadRequest(new { message = "Invalid data." });

        var createdField = await _service.CreateAsync(apiField);
        return CreatedAtAction(nameof(GetApiField), new { id = createdField.Id }, createdField);
    }

    // PUT: api/ApiFields/{id} - Update an existing record
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateApiField(int id, [FromBody] APIFields updatedField)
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

    // DELETE: api/ApiFields/{id} - Delete a record by ID
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteApiField(int id)
    {
        var deleted = await _service.DeleteAsync(id);
        if (!deleted)
            return NotFound(new { message = "Record not found." });

        return Ok(new { message = "Record deleted successfully." });
    }

    [HttpPost("testapipost")]
    [AllowAnonymous]
    public IActionResult TestApiPost([FromBody] JsonElement json)
    {
        // Log the received JSON object as a string
        LoggerHelper.Log("JSON received and logged." + json.ToString());

        return Ok(new { message = "JSON received and logged.", received = json });
    }
}
