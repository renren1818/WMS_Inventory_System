using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.DependencyInjection;
using WMS.Data;

public class ValidSlotNumberAttribute : ValidationAttribute
{
    protected override ValidationResult IsValid(object value, ValidationContext validationContext)
    {
        var dbContext = validationContext.GetService(typeof(WMSDBContext)) as WMSDBContext;
        var slotNo = value as string;

        if (string.IsNullOrWhiteSpace(slotNo) || dbContext == null)
            return new ValidationResult("Invalid slot number.");

        bool exists = dbContext.PickingSlots.Any(s => s.SlotNumber == slotNo);
        if (!exists)
            return new ValidationResult("Slot number does not exist in PickingSlots.");

        return ValidationResult.Success;
    }
}