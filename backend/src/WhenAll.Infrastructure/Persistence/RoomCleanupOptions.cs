using System.ComponentModel.DataAnnotations;

namespace WhenAll.Infrastructure.Persistence;

// Options pattern: validates lazy room retention configuration on startup.
public sealed class RoomCleanupOptions
{
    public const string SectionName = "RoomCleanup";

    [Range(1, 90)]
    public int RetentionDaysAfterLastDay { get; init; } = 7;
}
