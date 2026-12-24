using Microsoft.AspNetCore.Components;
using Osrs.Web.Features.Sync;

namespace Osrs.Web.Features.Tracking;

/// <summary>Base for pages: loads the dashboard, reloads it after changes and syncs, and shows entry problems.</summary>
public abstract class TrackedPage : ComponentBase, IDisposable
{
    [Inject] protected TrackingService Tracking { get; set; } = null!;
    [Inject] protected SyncService Sync { get; set; } = null!;
    [Inject] private ILogger<TrackedPage> Log { get; set; } = null!;

    protected Dashboard? Data { get; private set; }
    protected string? Problem { get; private set; }

    protected override async Task OnInitializedAsync()
    {
        Sync.Changed += Refresh;
        await ReloadAsync();
    }

    protected async Task ReloadAsync() => Data = await Tracking.LoadAsync();

    /// <summary>Runs a change and reloads. Returns false when the entry was not valid.</summary>
    protected async Task<bool> SaveAsync(Func<Task> change)
    {
        Problem = null;
        try
        {
            await change();
        }
        catch (InvalidEntryException e)
        {
            Log.LogInformation("Entry rejected on {Page}: {Reason}", GetType().Name, e.Message);
            Problem = e.Message;
            StateHasChanged();
            return false;
        }
        await ReloadAsync();
        // Child forms call this directly, so Blazor doesn't know that the page itself has to render again.
        StateHasChanged();
        return true;
    }

    private void Refresh() => _ = RefreshAsync();

    /// <summary>Nobody waits for this, so an error has to be logged here or it would disappear.</summary>
    private async Task RefreshAsync()
    {
        try
        {
            await InvokeAsync(async () =>
            {
                await ReloadAsync();
                StateHasChanged();
            });
        }
        catch (Exception e)
        {
            Log.LogError(e, "{Page} couldn't be refreshed after a sync", GetType().Name);
        }
    }

    public void Dispose()
    {
        Sync.Changed -= Refresh;
        GC.SuppressFinalize(this);
    }
}
