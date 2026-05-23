using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

public class AutoFillFieldsService
{
    private readonly ApplicationDbContext _context;

    public AutoFillFieldsService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<AutoFillFields>> GetAllAsync()
    {
        return await _context.AutoFillFields.OrderBy(f => f.Order).ToListAsync();
    }

    public async Task<AutoFillFields> GetByIdAsync(int id)
    {
        return await _context.AutoFillFields.FindAsync(id);
    }

    public async Task<AutoFillFields> CreateAsync(AutoFillFields autoFillField)
    {
        // Get the current maximum order
        var maxOrder = await _context.AutoFillFields.CountAsync();

        // If provided order is greater than max+1, set it to max+1
        if (autoFillField.Order > maxOrder + 1)
        {
            autoFillField.Order = maxOrder + 1;
        }

        // Get all records that need to be shifted
        var fieldsToUpdate = await _context
            .AutoFillFields.Where(f => f.Order >= autoFillField.Order)
            .OrderByDescending(f => f.Order)
            .ToListAsync();

        // Shift the order of existing records
        foreach (var field in fieldsToUpdate)
        {
            field.Order += 1;
        }

        // Add the new record
        _context.AutoFillFields.Add(autoFillField);
        await _context.SaveChangesAsync();
        return autoFillField;
    }

    public async Task<AutoFillFields> UpdateAsync(int id, AutoFillFields updatedField)
    {
        var existingField = await _context.AutoFillFields.FindAsync(id);
        if (existingField == null)
            return null;

        var maxOrder = await _context.AutoFillFields.CountAsync();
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
                    .AutoFillFields.Where(f =>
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
                    .AutoFillFields.Where(f =>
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
        existingField.Order = updatedField.Order;

        await _context.SaveChangesAsync();
        return existingField;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var field = await _context.AutoFillFields.FindAsync(id);
        if (field == null)
            return false;

        _context.AutoFillFields.Remove(field);

        // Get remaining fields and reorder them
        var remainingFields = await _context
            .AutoFillFields.Where(f => f.Id != id)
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
