namespace Maui.Controls.Sample.Issues;

[Issue(IssueTracker.Github, 17867, "Android prompt submits when the keyboard action is pressed", PlatformAffected.Android)]
public class Issue17867 : ContentPage
{
	public Issue17867()
	{
		var resultLabel = new Label
		{
			AutomationId = "PromptResult",
			Text = "Waiting"
		};

		var promptButton = new Button
		{
			AutomationId = "ShowPrompt",
			Text = "Show prompt (default keyboard behavior)"
		};
		promptButton.Clicked += async (_, _) =>
		{
			resultLabel.Text = "Waiting";
			var result = await DisplayPromptAsync("Test", "Test", "Ok", "Cancel", "Placeholder", 3, Keyboard.Numeric);
			resultLabel.Text = result is null ? "Cancelled" : $"Accepted: {result}";
		};

		var promptWithKeyboardAcceptButton = new Button
		{
			AutomationId = "ShowPromptWithKeyboardAccept",
			Text = "Show prompt (keyboard accepts)"
		};
		promptWithKeyboardAcceptButton.Clicked += async (_, _) =>
		{
			resultLabel.Text = "Waiting";
			var result = await DisplayPromptAsync("Test", "Test", "Ok", "Cancel", "Placeholder", 3, Keyboard.Numeric, "", acceptOnKeyboardDone: true);
			resultLabel.Text = result is null ? "Cancelled" : $"Accepted: {result}";
		};

		var cancelOnlyPromptButton = new Button
		{
			AutomationId = "ShowCancelOnlyPrompt",
			Text = "Show cancel-only prompt"
		};
		cancelOnlyPromptButton.Clicked += async (_, _) =>
		{
			resultLabel.Text = "Waiting";
			var result = await DisplayPromptAsync("Test", "Test", null, "Cancel", "Placeholder", 3, Keyboard.Numeric, "", acceptOnKeyboardDone: true);
			resultLabel.Text = result is null ? "Cancelled" : $"Accepted: {result}";
		};

		var emptyAcceptPromptButton = new Button
		{
			AutomationId = "ShowEmptyAcceptPrompt",
			Text = "Show prompt with empty accept text"
		};
		emptyAcceptPromptButton.Clicked += async (_, _) =>
		{
			resultLabel.Text = "Waiting";
			var result = await DisplayPromptAsync("Test", "Test", "", "Cancel", "Placeholder", 3, Keyboard.Numeric, "", acceptOnKeyboardDone: true);
			resultLabel.Text = result is null ? "Cancelled" : $"Accepted: {result}";
		};

		Content = new VerticalStackLayout
		{
			Children = { promptButton, promptWithKeyboardAcceptButton, cancelOnlyPromptButton, emptyAcceptPromptButton, resultLabel }
		};
	}
}
