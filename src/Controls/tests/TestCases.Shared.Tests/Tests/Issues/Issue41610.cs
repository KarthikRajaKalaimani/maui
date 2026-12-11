#if WINDOWS // The regression is in the WinUI CollectionView2 item factory.
using NUnit.Framework;
using UITest.Appium;
using UITest.Core;

namespace Microsoft.Maui.TestCases.Tests.Issues;

public class Issue41610 : _IssuesUITest
{
	const int InitiallySelectedRow = 100;
	const int NextRow = 99;

	public Issue41610(TestDevice device) : base(device) { }

	public override string Issue => "CollectionView keeps the highlight on an initially selected off-screen item";

	[Test]
	[ShardedTestCategory(UITestCategories.CollectionView)]
	public void SelectingAnotherRowClearsInitiallySelectedRowHighlight()
	{
		this.IgnoreOnWindowsCV1("The regression is in the WinUI CollectionView2 item factory.");

		ShowScenario("Issue41610BaselineScenario");

		AssertRowBackground(InitiallySelectedRow, "Red");
		AssertRowBackground(NextRow, "Transparent");

		App.Click(RowId(NextRow));

		AssertRowBackground(NextRow, "Red");
		AssertRowBackground(InitiallySelectedRow, "Transparent");
	}

	[Test]
	[ShardedTestCategory(UITestCategories.CollectionView)]
	public void SelectedDisabledRowUsesSelectedStateWhenDisabledStateIsMissing()
	{
		this.IgnoreOnWindowsCV1("The regression is in the WinUI CollectionView2 item factory.");

		ShowScenario("Issue41610DisabledScenario");

		AssertRowBackground(InitiallySelectedRow, "Red");
		AssertRowBackground(NextRow, "Transparent");
	}

	[Test]
	[ShardedTestCategory(UITestCategories.CollectionView)]
	public void SelectedStateTakesPrecedenceOverUnfocusedStateInTheSameGroup()
	{
		this.IgnoreOnWindowsCV1("The regression is in the WinUI CollectionView2 item factory.");

		ShowScenario("Issue41610UnfocusedScenario");

		AssertRowBackground(InitiallySelectedRow, "Red");
	}

	void ShowScenario(string scenarioButton)
	{
		App.WaitForElement(scenarioButton);
		App.Click(scenarioButton);
		App.WaitForElement("Issue41610ScrollToSelected");
		App.Click("Issue41610ScrollToSelected");
		WaitForVisibleRow(InitiallySelectedRow);
		WaitForVisibleRow(NextRow);
	}

	void WaitForVisibleRow(int row) =>
		App.WaitForElement(AppiumQuery.ByXPath($"//*[@AutomationId='{RowId(row)}' and @IsOffscreen='False']"),
			timeoutMessage: $"Timed out waiting for row {row} to scroll into view.");

	void AssertRowBackground(int row, string color) =>
		App.RetryAssert(() => Assert.That(App.FindElement(RowId(row))?.GetText(), Is.EqualTo($"Row {row}: {color}")));

	static string RowId(int row) => $"Issue41610Row{row}";
}
#endif
