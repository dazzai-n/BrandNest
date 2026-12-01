using System.Collections.Generic;
using System.Threading.Tasks;

namespace BrandNest.Services;

/// <summary>
/// Contract for notification operations. Minimal implementation; teammates may extend.
/// </summary>
public interface INotificationService
{
    Task CreateAsync(string userId, string message);
    Task<List<NotificationDto>> GetForUserAsync(string userId);
    Task MarkAsReadAsync(int notificationId);
}

/// <summary>
/// Data transfer object for notifications shown in views.
/// </summary>
public class NotificationDto
{
    public int Id { get; set; }
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
}
