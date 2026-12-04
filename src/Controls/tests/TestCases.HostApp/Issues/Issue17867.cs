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
			Text = "Show prompt"
		};
		promptButton.Clicked += async (_, _) =>
		{
			var result = await DisplayPromptAsync("Test", "Test", "Ok", "Cancel", "Placeholder", 3, Keyboard.Numeric);
			resultLabel.Text = result is null ? "Cancelled" : $"Accepted: {result}";
		};

		Content = new VerticalStackLayout
		{
			Children = { promptButton, resultLabel }
		};
	}
}
