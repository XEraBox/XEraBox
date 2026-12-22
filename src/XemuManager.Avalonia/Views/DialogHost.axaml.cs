using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace XemuManager.Ui.Views;

/// <summary>A message on top of the window: it fades in, the box rises and grows a little.</summary>
public partial class DialogHost : UserControl
{
    private readonly SemaphoreSlim _one = new(1, 1);
    private TaskCompletionSource<bool>? _answer;

    public DialogHost()
    {
        InitializeComponent();
        IsVisible = false;      // hidden until a message is shown; otherwise its scrim would catch every click
        Focusable = true;
        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
                Close(false);
            else if (e.Key == Key.Enter)
                Close(true);
        };
    }

    /// <returns>True if the user chose the yes button. A message with one button always gives true.</returns>
    public async Task<bool> ShowAsync(string title, string message, string? yes, string? no)
    {
        await _one.WaitAsync();
        try
        {
            TitleText.Text = title;
            MessageText.Text = message;
            YesButton.Content = yes;
            NoButton.Content = no;
            NoButton.IsVisible = no is not null;

            _answer = new TaskCompletionSource<bool>();
            IsVisible = true;
            Focus();
            await Task.Delay(16);          // one frame, so the opening is animated
            Classes.Set("open", true);

            var result = await _answer.Task;

            Classes.Set("open", false);
            await Task.Delay(240);
            IsVisible = false;
            return result;
        }
        finally
        {
            _one.Release();
        }
    }

    private void Close(bool result) => _answer?.TrySetResult(result);

    private void OnYes(object? sender, RoutedEventArgs e) => Close(true);

    private void OnNo(object? sender, RoutedEventArgs e) => Close(false);
}
