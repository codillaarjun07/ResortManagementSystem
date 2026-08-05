namespace ResortManagementSystem.Services;

public static class GuestReservationLaunchContext
{
    private static readonly object Sync = new();
    private static readonly Dictionary<string, int> PendingGuestIds = new(StringComparer.OrdinalIgnoreCase);

    public static void Set(string target, int guestId)
    {
        if (guestId <= 0 || string.IsNullOrWhiteSpace(target)) return;
        lock (Sync) PendingGuestIds[target] = guestId;
    }

    public static int? Consume(string target)
    {
        lock (Sync)
        {
            if (!PendingGuestIds.TryGetValue(target, out int guestId)) return null;
            PendingGuestIds.Remove(target);
            return guestId;
        }
    }
}
