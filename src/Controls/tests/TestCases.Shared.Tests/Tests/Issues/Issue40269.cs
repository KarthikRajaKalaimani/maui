#if ANDROID
using NUnit.Framework;
using UITest.Appium;
using UITest.Core;

namespace Microsoft.Maui.TestCases.Tests.Issues;

public class Issue40269 : _IssuesUITest
{
	public Issue40269(TestDevice device) : base(device) { }

	public override string Issue => "Bottom SoftInput safe area leaves the last entry behind the keyboard";

	[Test]
	[Category(UITestCategories.SafeAreaEdges)]
	public void LastEntryCanBeFocusedWithKeyboardOpen()
	{
		App.WaitForElement("Entry1");
		App.WaitForElement("EntryScrollView");

		try
		{
			App.Tap("Entry1");
			Assert.That(App.WaitForKeyboardToShow(), Is.True, "Tapping Entry 1 should open the keyboard.");

			// Start gestures in the upper half: without the fix, the reported ScrollView bounds extend behind the IME.
			for (int swipe = 0; swipe < 10; swipe++)
				App.ScrollDown("EntryScrollView", ScrollStrategy.Gesture, swipePercentage: 0.45, swipeSpeed: 350);

			Assert.That(App.IsKeyboardShown(), Is.True, "The keyboard should still be open after scrolling.");
			var lastEntry = App.WaitForElement("Entry20", timeoutMessage: "Entry 20 should be reachable by scrolling with the keyboard open.");
			var bounds = lastEntry.GetRect();

			// Tap the screen, not the accessibility element: finding it alone does not prove the IME isn't covering it.
			App.TapCoordinates(bounds.X + bounds.Width / 2f, bounds.Y + bounds.Height / 2f);
			App.RetryAssert(() =>
			{
				Assert.That(lastEntry.GetAttribute<string>("focused"), Is.EqualTo("true").IgnoreCase,
					"Entry 20 should take focus when tapped with the keyboard open.");
				Assert.That(App.IsKeyboardShown(), Is.True, "The keyboard should remain open when Entry 20 takes focus.");
			});
		}
		finally
		{
			App.DismissKeyboard();
		}
	}
}
#endif
