#if ANDROID
using System;
using System.Collections.Generic;
using NUnit.Framework;
using OpenQA.Selenium.Appium.Android;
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
	public void KeyboardDoneSubmitsWhenOptedIn()
	{
		OpenPrompt("ShowPromptWithKeyboardAccept");

		PerformKeyboardDone();

		AssertPromptAccepted();
	}

	[Test]
	[Category(UITestCategories.DisplayAlert)]
	public void EnterKeySubmitsWhenOptedIn()
	{
		OpenPrompt("ShowPromptWithKeyboardAccept");

		App.PressEnter();

		AssertPromptAccepted();
	}

	[Test]
	[Category(UITestCategories.DisplayAlert)]
	public void NumpadEnterSubmitsWhenOptedIn()
	{
		OpenPrompt("ShowPromptWithKeyboardAccept");

		((AndroidDriver)((AppiumApp)App).Driver).PressKeyCode(160);

		AssertPromptAccepted();
	}

	[Test]
	[Category(UITestCategories.DisplayAlert)]
	public void KeyboardDoneKeepsDefaultPromptOpen()
	{
		OpenPrompt("ShowPrompt");

		PerformKeyboardDone();

		Assert.That(App.WaitForKeyboardToHide(), Is.True);
		App.WaitForElement(AppiumQuery.ByXPath("//android.widget.EditText"));
		App.TapDisplayAlertButton("Cancel");
		Assert.That(App.WaitForTextEqualToElement("PromptResult", "Cancelled"), Is.True);
	}

	[TestCase("ShowCancelOnlyPrompt")]
	[TestCase("ShowEmptyAcceptPrompt")]
	[Category(UITestCategories.DisplayAlert)]
	public void KeyboardDoneDoesNotAcceptWhenAcceptButtonIsMissing(string buttonAutomationId)
	{
		OpenPrompt(buttonAutomationId);

		PerformKeyboardDone();

		Assert.That(App.WaitForKeyboardToHide(), Is.True);
		App.WaitForElement(AppiumQuery.ByXPath("//android.widget.EditText"));
		App.TapDisplayAlertButton("Cancel");
		Assert.That(App.WaitForTextEqualToElement("PromptResult", "Cancelled"), Is.True);
	}

	void OpenPrompt(string buttonAutomationId)
	{
		App.WaitForElement(buttonAutomationId);
		App.Tap(buttonAutomationId);
		App.WaitForElement("Test");
		Assert.That(App.WaitForKeyboardToShow(), Is.True);
		App.WaitForElement(AppiumQuery.ByXPath("//android.widget.EditText")).SendKeys("123");
	}

	void PerformKeyboardDone() =>
		((AppiumApp)App).Driver.ExecuteScript("mobile: performEditorAction",
			new Dictionary<string, object> { ["action"] = "done" });

	void AssertPromptAccepted()
	{
		App.WaitForNoElement(AppiumQuery.ByXPath("//android.widget.EditText"), timeout: TimeSpan.FromSeconds(10));
		Assert.That(App.WaitForTextEqualToElement("PromptResult", "Accepted: 123"), Is.True);
	}
}
#endif
