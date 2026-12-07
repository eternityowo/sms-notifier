using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SmsNotifier.Api.Domain;

namespace SmsNotifier.Api.Data;

public sealed class PhoneNumberConverter() : ValueConverter<PhoneNumber, string>(
    phone => phone.Value,
    value => FromDatabase(value))
{
    private static PhoneNumber FromDatabase(string value)
    {
        var phone = PhoneNumber.Create(value);
        return phone.IsError
            ? throw new InvalidOperationException($"Invalid phone number in database: {phone.FirstError.Description}")
            : phone.Value;
    }
}
