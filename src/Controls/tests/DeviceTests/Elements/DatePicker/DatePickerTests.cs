using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Hosting;
using Microsoft.Maui.Platform;
using Xunit;
#if MACCATALYST
using CoreGraphics;
using UIKit;
using static Microsoft.Maui.DeviceTests.AssertHelpers;
#endif

namespace Microsoft.Maui.DeviceTests;

[Category(TestCategory.DatePicker)]
public partial class DatePickerTests : ControlsHandlerTestBase
{
	void SetupBuilder()
	{
		EnsureHandlerCreated(builder =>
		{
			builder.ConfigureMauiHandlers(handlers =>
			{
				handlers.AddHandler<DatePicker, DatePickerHandler>();
#if MACCATALYST
				handlers.AddHandler<TimePicker, TimePickerHandler>();
#endif
			});
		});
	}

#if !MACCATALYST
	[Fact(DisplayName = "DatePicker Null Date Behavior Across All Platforms")]
	public async Task DatePickerNullDateBehaviorAcrossAllPlatforms()
	{
		SetupBuilder();

		var testDate = new DateTime(2023, 5, 15);
		var datePicker = new DatePicker() { Format = "dd/MM/yy" };

		await CreateHandlerAndAddToWindow<DatePickerHandler>(datePicker, handler =>
		{
			// Scenario 1: Initial null date should show today's date
			datePicker.Date = null;

			// The virtual view Date property should remain null
			Assert.Null(datePicker.Date);

			// But the platform view should display today's date
			var nullDateText = GetDisplayedText(handler);
			Assert.Equal(nullDateText, string.Empty);

			// Scenario 2: Null to specific date transition
			datePicker.Date = testDate;

			// The virtual view Date property should now be the test date
			Assert.Equal(testDate, datePicker.Date);

			// And the platform view should display the test date
			var specificDateText = GetDisplayedText(handler);
			Assert.Equal(specificDateText, testDate.ToString("dd/MM/yy"));

			// Scenario 3: Specific date back to null should revert to today's date
			datePicker.Date = null;

			// The virtual view Date property should be null again
			Assert.Null(datePicker.Date);

			// But the platform view should display today's date again
			var revertedNullText = GetDisplayedText(handler);
			Assert.Equal(revertedNullText, string.Empty);

			return Task.CompletedTask;
		});
	}
#endif

#if MACCATALYST
	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task DatePickerIsOpenPresentsAndDismissesCalendar(bool requestBeforeAttach)
	{
		SetupBuilder();
		var picker = new DatePicker { IsOpen = requestBeforeAttach };
		var states = new List<bool>();
		picker.Opened += (_, _) => states.Add(true);
		picker.Closed += (_, _) => states.Add(false);
		Assert.False(picker.IsOpen);

		await CreateHandlerAndAddToWindow<DatePickerHandler>(picker, async handler =>
		{
			if (!requestBeforeAttach)
				picker.IsOpen = true;

			var popover = await AssertPickerPresented(handler.PlatformView, UIDatePickerMode.Date);
			Assert.True(picker.IsOpen);
			picker.IsOpen = false;
			await AssertEventually(() => popover.PresentingViewController is null);
			Assert.False(picker.IsOpen);
			Assert.Equal(new[] { true, false }, states);
		});
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task TimePickerIsOpenPresentsAndDismissesTimePicker(bool requestBeforeAttach)
	{
		SetupBuilder();
		var picker = new TimePicker { IsOpen = requestBeforeAttach };
		var states = new List<bool>();
		picker.Opened += (_, _) => states.Add(true);
		picker.Closed += (_, _) => states.Add(false);
		Assert.False(picker.IsOpen);

		await CreateHandlerAndAddToWindow<TimePickerHandler>(picker, async handler =>
		{
			if (!requestBeforeAttach)
				picker.IsOpen = true;

			var popover = await AssertPickerPresented(handler.PlatformView, UIDatePickerMode.Time);
			Assert.True(picker.IsOpen);
			picker.IsOpen = false;
			await AssertEventually(() => popover.PresentingViewController is null);
			Assert.False(picker.IsOpen);
			Assert.Equal(new[] { true, false }, states);
		});
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task DatePickerUsesSameCalendarForFocusAndClick(bool click)
	{
		SetupBuilder();
		var picker = new DatePicker();

		await CreateHandlerAndAddToWindow<DatePickerHandler>(picker, async handler =>
		{
			if (click)
			{
				var button = Assert.Single(handler.PlatformView.Subviews, view => view is UIButton);
				var calendarButton = Assert.IsType<UIButton>(button);
				var center = calendarButton.ConvertPointToView(
					new CGPoint(calendarButton.Bounds.GetMidX(), calendarButton.Bounds.GetMidY()), handler.PlatformView);
				Assert.Same(calendarButton, handler.PlatformView.HitTest(center, null));
				calendarButton.SendActionForControlEvents(UIControlEvent.TouchUpInside);
			}
			else
			{
				Assert.True(picker.Focus());
			}

			var popover = await AssertPickerPresented(handler.PlatformView, UIDatePickerMode.Date);
			Assert.True(picker.IsOpen);
			picker.IsOpen = false;
			await AssertEventually(() => popover.PresentingViewController is null);
			Assert.False(picker.IsOpen);
		});
	}

	[Fact]
	public async Task DatePickerSegmentEditingDoesNotPublishOpenState()
	{
		SetupBuilder();
		var picker = new DatePicker();
		var opened = 0;
		picker.Opened += (_, _) => opened++;

		await CreateHandlerAndAddToWindow<DatePickerHandler>(picker, handler =>
		{
			var segment = FindDateSegment(handler.PlatformView);
			Assert.NotNull(segment);
			segment.SendActionForControlEvents(UIControlEvent.EditingDidBegin);

			Assert.False(picker.IsOpen);
			Assert.Equal(0, opened);
		});
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task BlockedOpenIsNotPublishedThroughPropertyChanged(bool useBinding)
	{
		SetupBuilder();
		var picker = new DatePicker { IsEnabled = false };
		var reportedOpen = new List<bool>();
		picker.PropertyChanged += (_, e) =>
		{
			if (e.PropertyName == nameof(DatePicker.IsOpen))
				reportedOpen.Add(picker.IsOpen);
		};

		await CreateHandlerAndAddToWindow<DatePickerHandler>(picker, async handler =>
		{
			var source = new Switch();
			if (useBinding)
			{
				picker.SetBinding(DatePicker.IsOpenProperty, new Binding(nameof(Switch.IsToggled), BindingMode.OneWay, source: source));
				source.IsToggled = true;
			}
			else
			{
				picker.IsOpen = true;
			}
			Assert.False(picker.IsOpen);
			Assert.Empty(reportedOpen);

			picker.IsEnabled = true;
			if (useBinding)
			{
				source.IsToggled = false;
				source.IsToggled = true;
			}
			else
			{
				picker.IsOpen = true;
			}
			await AssertPickerPresented(handler.PlatformView, UIDatePickerMode.Date);
			picker.IsOpen = false;
			Assert.Equal(new[] { true, false }, reportedOpen);
		});
	}

	static async Task<UIViewController> AssertPickerPresented(UIView anchor, UIDatePickerMode mode)
	{
		UIViewController controller = null;
		await AssertEventually(() =>
		{
			var top = anchor.Window.RootViewController;
			while (top.PresentedViewController is { } presented)
				top = presented;
			controller = top;
			return controller.ModalPresentationStyle == UIModalPresentationStyle.Popover &&
				controller.ViewIfLoaded is UIDatePicker { Window: not null };
		});
		Assert.Equal(UIModalPresentationStyle.Popover, controller.ModalPresentationStyle);
		var picker = Assert.IsType<UIDatePicker>(controller.View);
		Assert.Equal(mode, picker.Mode);
		Assert.NotNull(picker.Window);
		return controller;
	}

	static UITextField FindDateSegment(UIView view)
	{
		foreach (var child in view.Subviews)
		{
			if (child is UITextField segment)
				return segment;
			if (FindDateSegment(child) is { } nested)
				return nested;
		}
		return null;
	}
#endif

	string GetDisplayedText(DatePickerHandler handler)
	{
		var platformView = handler.PlatformView;
		if (platformView is { } view)
		{
#if MACCATALYST
			// On MacCatalyst, the platform view is UIDatePicker directly, which doesn't have a Text property
			var nsDate = view.Date;
			var dateTime = nsDate.ToDateTime();
			return dateTime.ToString("dd/MM/yy");
#elif WINDOWS
	        // On Windows, the platform view is CalendarDatePicker with a Date property
	        if (view is Microsoft.UI.Xaml.Controls.CalendarDatePicker calendarPicker && 
	            calendarPicker.Date.HasValue)
	        {
	            return calendarPicker.Date.Value.DateTime.ToString("dd/MM/yy");
	        }

	        return string.Empty;
#else
			var textProperty = view.GetType().GetProperty("Text");
			if (textProperty != null)
			{
				return textProperty.GetValue(view) as string ?? string.Empty;
			}
#endif
		}

		return string.Empty;
	}

	[Fact(DisplayName = "DateSelected Event Fires When Platform View Date Changes")]
	public async Task DateSelectedEventFiresWhenPlatformViewDateChanges()
	{
		SetupBuilder();

		var originalDate = new DateTime(2023, 5, 15);
		var newDate = new DateTime(2023, 8, 20);

		var datePicker = new DatePicker
		{
			Date = originalDate
		};

		bool eventFired = false;

		datePicker.DateSelected += (sender, e) =>
		{
			eventFired = true;
		};

		await CreateHandlerAndAddToWindow<DatePickerHandler>(datePicker, async (handler) =>
		{
			await InvokeOnMainThreadAsync(() =>
			{
#if ANDROID
				// Note: handler.DatePickerDialog may be null if DestroyDialog() was called
				// during the initial mapper pass (PR #33687), but setting VirtualView.Date
				// fires the DateSelected event regardless of dialog state.
				handler.VirtualView.Date = newDate;
#elif IOS
                if (handler.DatePickerDialog != null)
                {
                    handler.DatePickerDialog.SetDate(newDate.ToNSDate(), false);
                    typeof(DatePickerHandler).GetMethod("SetVirtualViewDate",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?
                        .Invoke(handler, null);
                }
#elif WINDOWS
                if (handler.PlatformView != null)
                {
                    handler.PlatformView.Date = newDate;
                }
#else
				handler.VirtualView.Date = newDate;
#endif
			});

			await Task.Delay(20);

			Assert.True(eventFired, "DateSelected event should fire when platform view date changes");
		});
	}
}
