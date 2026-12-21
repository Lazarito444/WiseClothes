namespace WiseClothes.Application;

/// <summary>
/// Push notification port (FCM/APNs adapters plug in here once credentials
/// and a device-token store exist). No adapter sends anything in v1.
/// </summary>
public interface IPushSender
{
    /// <summary>Sends a push notification to a user's devices.</summary>
    /// <param name="userId">Target user.</param>
    /// <param name="title">Notification title (already localized).</param>
    /// <param name="body">Notification body (already localized).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task representing the send.</returns>
    Task SendAsync(Guid userId, string title, string body, CancellationToken cancellationToken = default);
}
