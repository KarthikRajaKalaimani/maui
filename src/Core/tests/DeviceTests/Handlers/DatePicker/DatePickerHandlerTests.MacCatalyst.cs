#if MACCATALYST
using System;
using System.Threading.Tasks;
using Foundation;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Platform;
using Microsoft.Maui.DeviceTests.Stubs;
using UIKit;
using Xunit;
using static Microsoft.Maui.DeviceTests.AssertHelpers;

namespace Microsoft.Maui.DeviceTests
{
	[Category(TestCategory.DatePicker)]
	public partial class DatePickerHandlerTests : CoreHandlerTestBase
	{
		[Fact(DisplayName = "Default Handler Uses Public Command Mapper")]
		public void DefaultHandlerUsesPublicCommandMapper()
		{
			var handler = new DatePickerHandler();

			Assert.Same(DatePickerHandler.CommandMapper, handler._commandMapper);
		}

		[Fact(DisplayName = "Focus Reuses the Presented Calendar")]
		public async Task FocusReusesPresentedCalendar()
		{
			var datePicker = new DatePickerStub
			{
				Date = new DateTime(2026, 5, 20),
				Width = 200,
				Height = 44
			};

			await AttachAndRun<DatePickerHandler>(datePicker, async handler =>
			{
				datePicker.IsFocused = true;

				Assert.True(handler.InvokeWithResult(nameof(IView.Focus), new FocusRequest()));
				var controller = handler.PlatformView.Window!.RootViewController!.PresentedViewController;
				Assert.Equal(UIModalPresentationStyle.Popover, controller?.ModalPresentationStyle);
				await AssertEventually(() => datePicker.IsOpen);

				Assert.True(handler.InvokeWithResult(nameof(IView.Focus), new FocusRequest()));
				Assert.Same(controller, handler.PlatformView.Window.RootViewController.PresentedViewController);
				Assert.True(datePicker.IsFocused);
				Assert.True(datePicker.IsOpen);

				handler.Invoke(nameof(IView.Unfocus), null);
				await AssertEventually(() => controller!.PresentingViewController is null);
				Assert.False(datePicker.IsFocused);
				Assert.False(datePicker.IsOpen);
			});
		}

		[Fact(DisplayName = "Native Focus Refusal Keeps DatePicker Closed")]
		public async Task NativeFocusRefusalKeepsDatePickerClosed()
		{
			var datePicker = new DatePickerStub
			{
				Date = new DateTime(2026, 5, 20),
				Width = 200,
				Height = 44
			};

			DatePickerHandler.PlatformViewFactory = _ => new NonFocusableDatePicker();

			try
			{
				await AttachAndRun<DatePickerHandler>(datePicker, async handler =>
				{
					var focusResult = handler.InvokeWithResult(nameof(IView.Focus), new FocusRequest());

					Assert.False(focusResult);
					Assert.False(handler.PlatformView.IsFirstResponder);
					Assert.False(datePicker.IsFocused);
					Assert.False(datePicker.IsOpen);

					datePicker.IsOpen = true;
					handler.UpdateValue(nameof(IDatePicker.IsOpen));

					await AssertEventually(
						() => !handler.PlatformView.IsFirstResponder && !datePicker.IsFocused && !datePicker.IsOpen,
						message: "DatePicker should remain closed when native focus is refused.");
				});
			}
			finally
			{
				DatePickerHandler.PlatformViewFactory = null;
			}
		}

		[Fact(DisplayName = "Native Close Runs After Accepted Open Without First Responder")]
		public async Task NativeCloseRunsAfterAcceptedOpenWithoutFirstResponder()
		{
			var datePicker = new DatePickerStub
			{
				Date = new DateTime(2026, 5, 20),
				Width = 200,
				Height = 44
			};
			DatePickerHandler.PlatformViewFactory = _ => new NonFirstResponderOpenDatePicker();

			try
			{
				await AttachAndRun<DatePickerHandler>(datePicker, async handler =>
				{
					var platformView = Assert.IsType<NonFirstResponderOpenDatePicker>(handler.PlatformView);
					await AssertOpenState(datePicker, handler, true);

					Assert.Equal(1, platformView.BecomeFirstResponderCount);
					Assert.False(handler.PlatformView.IsFirstResponder);
					Assert.Equal(0, platformView.ResignFirstResponderCount);

					await AssertOpenState(datePicker, handler, false);

					Assert.False(datePicker.IsFocused);
					Assert.False(datePicker.IsOpen);
					Assert.Equal(1, platformView.ResignFirstResponderCount);
				});
			}
			finally
			{
				DatePickerHandler.PlatformViewFactory = null;
			}
		}

		static async Task AssertOpenState(DatePickerStub datePicker, DatePickerHandler handler, bool isOpen)
		{
			datePicker.IsOpen = isOpen;
			handler.UpdateValue(nameof(IDatePicker.IsOpen));

			await AssertEventually(
				() => datePicker.IsFocused == isOpen && datePicker.IsOpen == isOpen,
				message: $"DatePicker did not update focused/open state to {isOpen}.");
		}

		[Fact(DisplayName = "TextColor Applies To Date Text")]
		public async Task TextColorAppliesToDateText()
		{
			var datePicker = new DatePickerStub
			{
				Date = new DateTime(2026, 5, 20),
				TextColor = Colors.Red,
				Width = 200,
				Height = 44
			};

			await AttachAndRun<DatePickerHandler>(datePicker, async handler =>
			{
				await AssertTextColor(handler.PlatformView, Colors.Red);

				datePicker.TextColor = Colors.Blue;
				handler.UpdateValue(nameof(IDatePicker.TextColor));
				datePicker.Date = new DateTime(2027, 12, 31);
				handler.UpdateValue(nameof(IDatePicker.Date));

				await AssertTextColor(handler.PlatformView, Colors.Blue);
			});
		}

		static Task AssertTextColor(UIView platformView, Color expected)
		{
			var button = Assert.Single(platformView.Subviews, view => view is UIButton);
			var dateButton = Assert.IsType<UIButton>(button);
			return AssertEventually(
				() => expected.Equals(dateButton.TitleColor(UIControlState.Normal)?.ToColor()),
				message: $"DatePicker text was not drawn with {expected}.");
		}

		class NonFocusableDatePicker : UIDatePicker
		{
			public NonFocusableDatePicker()
			{
				Mode = UIDatePickerMode.Date;
				TimeZone = new NSTimeZone("UTC");
			}

			public override bool CanBecomeFirstResponder => false;

			public override bool BecomeFirstResponder() => false;
		}

		class NonFirstResponderOpenDatePicker : UIDatePicker
		{
			public NonFirstResponderOpenDatePicker()
			{
				Mode = UIDatePickerMode.Date;
				TimeZone = new NSTimeZone("UTC");
			}

			public int BecomeFirstResponderCount { get; private set; }

			public int ResignFirstResponderCount { get; private set; }

			public override bool BecomeFirstResponder()
			{
				BecomeFirstResponderCount++;
				return true;
			}

			public override bool ResignFirstResponder()
			{
				ResignFirstResponderCount++;
				return true;
			}
		}
	}
}
#endif
