using TekniTek.AppBlazor.Components.Tech.Services.Api;

namespace TekniTek.AppBlazor.Components.Tech.Services;

public sealed class NavigationBadgeService
{
    public event Action? Changed;
    public int UnreadMessages { get; private set; }
    public int NewOpportunities { get; private set; }

    public async Task RefreshMessagesAsync(ChatService chat, CancellationToken ct = default)
    {
        try
        {
            var conversations = await chat.GetConversationsAsync(ct);
            SetMessages(conversations.Sum(x => x.UnreadCount));
        }
        catch (ApiException)
        {
            // El badge no debe convertir una falla temporal en un error de navegación.
        }
    }

    public void SetMessages(int count)
    {
        var value = Math.Max(0, count);
        if (UnreadMessages == value)
            return;
        UnreadMessages = value;
        Changed?.Invoke();
    }

    public void SetOpportunities(int count)
    {
        var value = Math.Max(0, count);
        if (NewOpportunities == value)
            return;
        NewOpportunities = value;
        Changed?.Invoke();
    }
}
