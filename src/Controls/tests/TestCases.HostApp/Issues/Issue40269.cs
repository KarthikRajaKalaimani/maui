using System.Globalization;

namespace Maui.Controls.Sample.Issues;

[Issue(IssueTracker.Github, 40269, "Bottom SoftInput safe area leaves the last entry behind the keyboard", PlatformAffected.Android)]
public class Issue40269 : ContentPage
{
	public Issue40269()
	{
		// Leave Android's window soft input mode at its default (AdjustPan).
		SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.None, SafeAreaRegions.None, SafeAreaRegions.None, SafeAreaRegions.SoftInput);

		var rows = new VerticalStackLayout { Padding = 16, Spacing = 12 };
		for (int row = 1; row <= 20; row++)
		{
			var number = row.ToString(CultureInfo.InvariantCulture);
			rows.Children.Add(new UITestEntry { Placeholder = number, AutomationId = $"Entry{number}" });
		}

		Content = new ScrollView { AutomationId = "EntryScrollView", Content = rows };
	}
}
