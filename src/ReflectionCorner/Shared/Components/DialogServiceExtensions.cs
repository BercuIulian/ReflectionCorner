using MudBlazor;

namespace ReflectionCorner.Shared.Components;

public static class DialogServiceExtensions
{
    /// <summary>Shows <see cref="ConfirmDialog"/> and returns true only when the user confirms.</summary>
    public static async Task<bool> ConfirmAsync(
        this IDialogService dialogs, string title, string body, string confirmText, bool danger = true)
    {
        var parameters = new DialogParameters<ConfirmDialog>
        {
            { x => x.Body, body },
            { x => x.ConfirmText, confirmText },
            { x => x.Danger, danger },
        };
        var options = new DialogOptions { MaxWidth = MaxWidth.ExtraSmall, FullWidth = true, CloseOnEscapeKey = true };

        var dialog = await dialogs.ShowAsync<ConfirmDialog>(title, parameters, options);
        var result = await dialog.Result;
        return result is { Canceled: false };
    }
}
