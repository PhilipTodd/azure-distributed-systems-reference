using ParameterPilot.Aquarium.Api.Middleware;
using System.Buffers;
using System.Globalization;
using System.Text.Json;
using Microsoft.Net.Http.Headers;
using ParameterPilot.Aquarium.Application.Features.Tanks;
using ParameterPilot.Aquarium.Domain.Tanks;

namespace ParameterPilot.Aquarium.Api.Endpoints;

internal static class AquariumRequestBody
{
    private const int MaxBytes = 64 * 1024;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerOptions.Web)
    {
        AllowDuplicateProperties = false,
        PropertyNameCaseInsensitive = false,
        RespectNullableAnnotations = true,
        UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow
    };

    public static async Task<T> ReadAsync<T>(HttpRequest request, CancellationToken cancellationToken) where T : class
    {
        if (request.ContentLength > MaxBytes)
        {
            throw new BadHttpRequestException("Request body is too large.", StatusCodes.Status413PayloadTooLarge);
        }

        if (request.Headers.ContainsKey(HeaderNames.ContentEncoding) ||
            !request.HasJsonContentType() ||
            !MediaTypeHeaderValue.TryParse(request.ContentType, out var contentType) ||
            (contentType.Charset.HasValue && !contentType.Charset.Equals("utf-8", StringComparison.OrdinalIgnoreCase)))
        {
            throw new BadHttpRequestException("Expected uncompressed UTF-8 JSON.", StatusCodes.Status415UnsupportedMediaType);
        }

        var buffer = ArrayPool<byte>.Shared.Rent(MaxBytes + 1);
        try
        {
            var length = await request.Body.ReadAtLeastAsync(
                buffer.AsMemory(0, MaxBytes + 1), MaxBytes + 1, false, cancellationToken);
            if (length > MaxBytes)
            {
                throw new BadHttpRequestException("Request body is too large.", StatusCodes.Status413PayloadTooLarge);
            }

            return JsonSerializer.Deserialize<T>(buffer.AsSpan(0, length), JsonOptions)
                ?? throw new BadHttpRequestException("Expected a JSON object.");
        }
        catch (JsonException)
        {
            throw new BadHttpRequestException("Malformed JSON or invalid request shape.");
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer, clearArray: true);
        }
    }

    public static CreateTankVolumeInput? ReadVolume(JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Undefined)
        {
            return null;
        }

        if (value.ValueKind != JsonValueKind.Object)
        {
            throw new BadHttpRequestException("Expected an operating water volume object.");
        }

        TankVolumeRequest input;
        try
        {
            input = value.Deserialize<TankVolumeRequest>(JsonOptions)!;
        }
        catch (JsonException)
        {
            throw new BadHttpRequestException("Invalid operating water volume shape.");
        }

        if (input.Value.ValueKind != JsonValueKind.Number)
        {
            throw new BadHttpRequestException("Expected a numeric operating water volume.");
        }

        if (!input.Value.TryGetDecimal(out var amount) ||
            amount is < WaterVolume.MinAmount or > WaterVolume.MaxAmount ||
            HasExcessPrecision(input.Value.GetRawText()))
        {
            throw new AquariumSemanticException("tank-volume-out-of-range");
        }

        var unit = input.UnitCode switch
        {
            "L" => VolumeUnit.Litres,
            "gal-US" => VolumeUnit.UsGallons,
            "gal-UK" => VolumeUnit.UkImperialGallons,
            _ => throw new AquariumSemanticException("tank-volume-unit-invalid")
        };
        return new CreateTankVolumeInput(amount, unit);
    }

    private static bool HasExcessPrecision(ReadOnlySpan<char> number)
    {
        // Inspect the original JSON number to catch precision that decimal parsing itself could round away.
        var exponentMarker = number.IndexOfAny('e', 'E');
        var exponent = 0;
        if (exponentMarker >= 0)
        {
            if (!int.TryParse(number[(exponentMarker + 1)..], NumberStyles.AllowLeadingSign,
                    CultureInfo.InvariantCulture, out exponent))
            {
                return true;
            }

            number = number[..exponentMarker];
        }

        var point = number.IndexOf('.');
        var fractionalDigits = point < 0 ? 0 : number.Length - point - 1;
        var trailingZeros = 0;
        for (var index = number.Length - 1; index >= 0; index--)
        {
            if (number[index] == '0')
            {
                trailingZeros++;
            }
            else if (number[index] != '.')
            {
                break;
            }
        }

        return fractionalDigits - trailingZeros - (long)exponent > 6;
    }
}