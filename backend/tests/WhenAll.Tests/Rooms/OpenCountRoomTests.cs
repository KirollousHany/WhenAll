using WhenAll.Domain.Entities;
using WhenAll.Domain.Enums;
using WhenAll.Domain.Exceptions;
using WhenAll.Domain.ValueObjects;

namespace WhenAll.Tests.Rooms;

public sealed class OpenCountRoomTests
{
    private const string Token = "abcdefghijklmnopqrstuvwxyz1234567890ABCDEFG";

    [Fact]
    public void OpenCountRoom_AcceptsNewNamesUntilFullThenTransitionsToReady()
    {
        var day = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1));
        var room = Room.Create(
            ownerId: 1,
            publicToken: Token,
            title: "Big Hangout",
            timeZoneId: "Africa/Cairo",
            window: new DailyTimeWindow(17, 22),
            days: [day],
            hostDisplayName: "Kirollous",
            friendNames: [],
            createdAtUtc: DateTime.UtcNow,
            joinMode: RoomJoinMode.OpenCount,
            expectedParticipants: 3);

        Assert.Equal(3, room.ExpectedParticipants);
        Assert.Equal(RoomStatus.Collecting, room.GetStatus());

        room.JoinOpenRoom("Sara", "hash-sara", [(day, 1020)], DateTime.UtcNow);
        room.JoinOpenRoom("Omar", "hash-omar", [(day, 1020)], DateTime.UtcNow);

        // 2 friends submitted while host spot is reserved -> a 3rd friend must be rejected.
        Assert.Throws<ConflictException>(() =>
            room.JoinOpenRoom("Mona", "hash-mona", [(day, 1020)], DateTime.UtcNow));

        // Once the host submits, room hits 3/3 and transitions automatically to Ready.
        room.Participants.First(p => p.IsHost).SaveHostAvailability([(day, 1020)], room, DateTime.UtcNow);
        Assert.Equal(3, room.SubmittedCount);
        Assert.Equal(RoomStatus.Ready, room.GetStatus());
    }

    [Fact]
    public void OpenCountRoom_RejectsDuplicateNamesCaseInsensitively()
    {
        var day = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1));
        var room = Room.Create(
            ownerId: 1,
            publicToken: Token,
            title: "Open Room",
            timeZoneId: "Africa/Cairo",
            window: new DailyTimeWindow(17, 22),
            days: [day],
            hostDisplayName: "Kirollous",
            friendNames: [],
            createdAtUtc: DateTime.UtcNow,
            joinMode: RoomJoinMode.OpenCount,
            expectedParticipants: 4);

        room.JoinOpenRoom("Ahmed", "hash-1", [(day, 1020)], DateTime.UtcNow);

        Assert.Throws<ConflictException>(() =>
            room.JoinOpenRoom("  ahmed ", "hash-2", [(day, 1050)], DateTime.UtcNow));

        Assert.Throws<ConflictException>(() =>
            room.JoinOpenRoom("kirollous", "hash-3", [(day, 1050)], DateTime.UtcNow));
    }
}
