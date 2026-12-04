#if ANDROID
using System;
using System.Collections.Generic;
using NUnit.Framework;
using UITest.Appium;
using UITest.Core;

namespace Microsoft.Maui.TestCases.Tests.Issues;

public class Issue17867 : _IssuesUITest
{
	public Issue17867(TestDevice device) : base(device) { }

	public override string Issue => "Android prompt submits when the keyboard action is pressed";

	[TearDown]
	public void DismissOpenPrompt()
	{
		var cancel = AppiumQuery.ByXPath("//android.widget.Button[@text='Cancel']");
		if (App.FindElements(cancel).Count > 0)
			App.Tap(cancel);
	}

	[Test]
	[Category(UITestCategories.DisplayAlert)]
	public void KeyboardDoneSubmitsPrompt()
	{
		OpenPrompt();

		((AppiumApp)App).Driver.ExecuteScript("mobile: performEditorAction",
			new Dictionary<string, object> { ["action"] = "done" });

		AssertPromptAccepted();
	}

	[Test]
	[Category(UITestCategories.DisplayAlert)]
	public void EnterKeySubmitsPrompt()
	{
		OpenPrompt();

		App.PressEnter();

		AssertPromptAccepted();
	}

	void OpenPrompt()
	{
		App.WaitForElement("ShowPrompt");
		App.Tap("ShowPrompt");
		App.WaitForElement("Test");
		Assert.That(App.WaitForKeyboardToShow(), Is.True);
		App.WaitForElement(AppiumQuery.ByXPath("//android.widget.EditText")).SendKeys("123");
	}

	void AssertPromptAccepted()
	{
		App.WaitForNoElement(AppiumQuery.ByXPath("//android.widget.EditText"), timeout: TimeSpan.FromSeconds(10));
		Assert.That(App.WaitForTextEqualToElement("PromptResult", "Accepted: 123"), Is.True);
	}
}
#endif
