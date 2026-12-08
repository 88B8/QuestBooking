namespace QuestBooking.Entities.Identity;

public sealed class User : AuditedEntity
{
    public string FullName { get; set; } = null!;
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public long? TelegramId { get; set; }
    public string? Login { get; set; }
    public string? PasswordHash { get; set; }
    public UserRole Role { get; set; }
}
