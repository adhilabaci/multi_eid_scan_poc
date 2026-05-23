using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

public class ApiFieldsService
{
    private readonly ApplicationDbContext _context;

    public ApiFieldsService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<APIFields>> GetAllAsync()
    {
        return await _context.APIFields.OrderBy(f => f.Order).ToListAsync();
    }

    public async Task<APIFields> GetByIdAsync(int id)
    {
        return await _context.APIFields.FindAsync(id);
    }

    public async Task<APIFields> CreateAsync(APIFields apiField)
    {
        // Get the current maximum order
        var maxOrder = await _context.APIFields.CountAsync();

        // If provided order is greater than max+1, set it to max+1
        if (apiField.Order > maxOrder + 1)
        {
            apiField.Order = maxOrder + 1;
        }

        // Get all records that need to be shifted
        var fieldsToUpdate = await _context
            .APIFields.Where(f => f.Order >= apiField.Order)
            .OrderByDescending(f => f.Order)
            .ToListAsync();

        // Shift the order of existing records
        foreach (var field in fieldsToUpdate)
        {
            field.Order += 1;
        }

        _context.APIFields.Add(apiField);
        await _context.SaveChangesAsync();
        return apiField;
    }

    public async Task<APIFields> UpdateAsync(int id, APIFields updatedField)
    {
        var existingField = await _context.APIFields.FindAsync(id);
        if (existingField == null)
            return null;

        var maxOrder = await _context.APIFields.CountAsync();
        var originalOrder = existingField.Order;

        // If new order is greater than max, set it to max
        if (updatedField.Order > maxOrder)
        {
            updatedField.Order = maxOrder;
        }

        if (originalOrder != updatedField.Order)
        {
            if (updatedField.Order > originalOrder)
            {
                // Moving down the list - shift items up
                var fieldsToUpdate = await _context
                    .APIFields.Where(f =>
                        f.Order > originalOrder && f.Order <= updatedField.Order && f.Id != id
                    )
                    .ToListAsync();
                foreach (var field in fieldsToUpdate)
                {
                    field.Order -= 1;
                }
            }
            else
            {
                // Moving up the list - shift items down
                var fieldsToUpdate = await _context
                    .APIFields.Where(f =>
                        f.Order >= updatedField.Order && f.Order < originalOrder && f.Id != id
                    )
                    .ToListAsync();
                foreach (var field in fieldsToUpdate)
                {
                    field.Order += 1;
                }
            }
        }

        existingField.JsonKey = updatedField.JsonKey;
        existingField.FriendlyName = updatedField.FriendlyName;
        existingField.CustomJsonKey = updatedField.CustomJsonKey;
        existingField.Order = updatedField.Order;

        await _context.SaveChangesAsync();
        return existingField;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var field = await _context.APIFields.FindAsync(id);
        if (field == null)
            return false;

        _context.APIFields.Remove(field);

        // Get remaining fields and reorder them
        var remainingFields = await _context
            .APIFields.Where(f => f.Id != id)
            .OrderBy(f => f.Order)
            .ToListAsync();

        // Reset order from 1 to n
        for (int i = 0; i < remainingFields.Count; i++)
        {
            remainingFields[i].Order = i + 1;
        }

        await _context.SaveChangesAsync();
        return true;
    }
}
