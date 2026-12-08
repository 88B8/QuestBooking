namespace QuestBooking.Constants.Database;

public static class Persistence
{
    public const string HistorySchema = "questbooking_meta";
    public const string SessionsUniqueStart = "sessions_active_start";
    public const string BookingsUniqueSession = "one_booking_per_session";
    public const int TransactionAttempts = 3;
}
