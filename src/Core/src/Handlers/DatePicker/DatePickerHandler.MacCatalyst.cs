using System;
using System.Diagnostics.CodeAnalysis;
using CoreGraphics;
using Foundation;
using Microsoft.Maui.Graphics;
using UIKit;

namespace Microsoft.Maui.Handlers
{
	public partial class DatePickerHandler : ViewHandler<IDatePicker, UIDatePicker>
	{
		readonly UIDatePickerProxy _proxy = new();
		CatalystPickerPopover? _popover;

		static DatePickerHandler()
		{
			// IDatePicker does not implement IPicker, so Focus/Unfocus overrides must
			// run through an IView mapper instead of DatePickerHandler.CommandMapper entries.
			var macCatalystOverrides = new CommandMapper<IView, IViewHandler>(CommandMapper.Chained ?? ViewCommandMapper)
			{
				[nameof(IView.Focus)] = MapMacCatalystFocus,
				[nameof(IView.Unfocus)] = MapMacCatalystUnfocus,
			};

			CommandMapper.Chained = macCatalystOverrides;
		}

		protected override UIDatePicker CreatePlatformView()
		{
			return new CalendarAnchor { Mode = UIDatePickerMode.Date, TimeZone = new NSTimeZone("UTC") };
		}

		bool _syncingOpenState;
		bool _nativeOpenState;

		internal bool UpdateImmediately { get; set; } = true;

		protected override void ConnectHandler(UIDatePicker platformView)
		{
			_proxy.Connect(this, VirtualView, platformView);

			var date = VirtualView?.Date;
			if (date is not null && date is DateTime dt)
			{
				platformView.Date = dt.ToNSDate();
			}

			if (platformView is CalendarAnchor anchor)
				anchor.Button.TouchUpInside += OnCalendarClicked;

			base.ConnectHandler(platformView);
		}

		protected override void DisconnectHandler(UIDatePicker platformView)
		{
			_proxy.Disconnect(platformView);

			if (platformView is CalendarAnchor anchor)
				anchor.Button.TouchUpInside -= OnCalendarClicked;
			CloseCalendar();

			base.DisconnectHandler(platformView);
		}


		internal bool UsesCalendarPopover => PlatformView is CalendarAnchor;
		internal bool IsCalendarPresented => _popover?.IsPresented == true;

		internal bool SetCalendarPresentation(IDatePicker view, bool open)
		{
			if (!open)
			{
				CloseCalendar();
				return false;
			}
			if (_popover is null && PlatformView is CalendarAnchor anchor)
			{
				_popover = CatalystPickerPopover.Show(anchor, view, this, static (handler, popover, presented) => handler.OnCalendarPresentationChanged(popover, presented));
				if (_popover is not null)
					_popover.Picker.ValueChanged += OnCalendarDateChanged;
			}
			return _popover is not null;
		}

		void CloseCalendar()
		{
			if (_popover is not { } popover)
				return;
			_popover = null;
			popover.Picker.ValueChanged -= OnCalendarDateChanged;
			popover.DismissViewController(false, null);
		}

		void OnCalendarPresentationChanged(CatalystPickerPopover popover, bool presented)
		{
			if (_popover != popover)
				return;
			if (!presented)
			{
				_popover = null;
				popover.Picker.ValueChanged -= OnCalendarDateChanged;
			}
			SetVirtualOpenState(presented);
		}

		void OnCalendarClicked(object? sender, EventArgs e)
		{
			SyncOpenState(true, refreshIfAlreadyFirstResponder: false);
		}

		void OnCalendarDateChanged(object? sender, EventArgs e)
		{
			if (UpdateImmediately && VirtualView is { } view && sender is UIDatePicker picker)
				view.Date = picker.Date.ToDateTime();
		}

		sealed class CalendarAnchor : UIDatePicker
		{
			[UnconditionalSuppressMessage("Memory", "MEM0002", Justification = "This button is owned by the native view hierarchy; the handler unsubscribes on disconnect.")]
			internal UIButton Button { get; } = new(UIButtonType.System);

			public CalendarAnchor()
			{
				AddSubview(Button);
			}

			public override void LayoutSubviews()
			{
				base.LayoutSubviews();
				// Keep the public UIDatePicker platform type, but expose only the MAUI calendar trigger.
				foreach (var child in Subviews)
					if (child != Button)
						child.Hidden = true;
				Button.Frame = Bounds;
				Button.Enabled = Enabled;
				BringSubviewToFront(Button);
			}

			public override CGSize SizeThatFits(CGSize size) => Button.SizeThatFits(size);

			public override UIView? HitTest(CGPoint point, UIEvent? uievent)
			{
				// The stock picker's hit testing only targets its own date segments.
				if (Hidden || !Enabled || !UserInteractionEnabled || Alpha < 0.01f || !Bounds.Contains(point))
					return null;

				return Button.HitTest(ConvertPointToView(point, Button), uievent);
			}
		}

		public static partial void MapFormat(IDatePickerHandler handler, IDatePicker datePicker)
		{
			handler.PlatformView?.UpdateFormat(datePicker);
			UpdateCalendarTitle(handler, datePicker);
			if (handler is DatePickerHandler { _popover: { } popover })
				popover.Picker.UpdateFormat(datePicker);
		}

		public static partial void MapDate(IDatePickerHandler handler, IDatePicker datePicker)
		{
			handler.PlatformView?.UpdateDate(datePicker);
			UpdateCalendarTitle(handler, datePicker);
			if (handler is DatePickerHandler { _popover: { } popover })
				popover.Picker.UpdateDate(datePicker);
		}

		static void UpdateCalendarTitle(IDatePickerHandler handler, IDatePicker view)
		{
			if (handler.PlatformView is CalendarAnchor anchor)
				anchor.Button.SetTitle((view.Date ?? DateTime.Today).ToString(view.Format), UIControlState.Normal);
		}

		public static partial void MapMinimumDate(IDatePickerHandler handler, IDatePicker datePicker)
		{
			handler.PlatformView?.UpdateMinimumDate(datePicker);
			if (handler is DatePickerHandler { _popover: { } popover })
				popover.Picker.UpdateMinimumDate(datePicker);
		}

		public static partial void MapMaximumDate(IDatePickerHandler handler, IDatePicker datePicker)
		{
			handler.PlatformView?.UpdateMaximumDate(datePicker);
			if (handler is DatePickerHandler { _popover: { } popover })
				popover.Picker.UpdateMaximumDate(datePicker);
		}

		public static partial void MapCharacterSpacing(IDatePickerHandler handler, IDatePicker datePicker)
		{
		}

		public static partial void MapFont(IDatePickerHandler handler, IDatePicker datePicker)
		{

		}

		public static partial void MapTextColor(IDatePickerHandler handler, IDatePicker datePicker)
		{
			if (handler.PlatformView is CalendarAnchor anchor)
				anchor.Button.SetTitleColor(datePicker.TextColor?.ToPlatform(), UIControlState.Normal);
			else
				handler.PlatformView?.UpdateTextColor(datePicker);
		}

		public static partial void MapFlowDirection(IDatePickerHandler handler, IDatePicker datePicker)
		{

		}

		internal static partial void MapIsOpen(IDatePickerHandler handler, IDatePicker datePicker)
		{
			if (handler is DatePickerHandler datePickerHandler)
				datePickerHandler.SyncOpenState(datePicker.IsOpen, refreshIfAlreadyFirstResponder: datePicker.IsOpen);
		}

		static void MapMacCatalystFocus(IViewHandler handler, IView view, object? args)
		{
			if (args is not FocusRequest request)
				return;

			if (handler is not DatePickerHandler datePickerHandler ||
				datePickerHandler.VirtualView is not IDatePicker datePicker)
			{
				request.TrySetResult(false);
				return;
			}

			var didOpen = datePickerHandler.SyncOpenState(shouldBeOpen: true, refreshIfAlreadyFirstResponder: !datePicker.IsOpen);
			request.TrySetResult(didOpen);
		}

		static void MapMacCatalystUnfocus(IViewHandler handler, IView view, object? args)
		{
			if (handler is not DatePickerHandler datePickerHandler)
				return;

			datePickerHandler.SyncOpenState(shouldBeOpen: false, refreshIfAlreadyFirstResponder: false);
		}

		bool SyncOpenState(bool shouldBeOpen, bool refreshIfAlreadyFirstResponder)
		{
			if (_syncingOpenState)
				return _nativeOpenState || PlatformView.IsFirstResponder;

			_syncingOpenState = true;
			try
			{
				var platformView = PlatformView;
				if (platformView is CalendarAnchor && VirtualView is { } view)
				{
					var accepted = SetCalendarPresentation(view, shouldBeOpen);
					if (!accepted || IsCalendarPresented)
						SetVirtualOpenState(accepted);
					return accepted;
				}

				bool actualOpen;
				if (shouldBeOpen)
				{
					if (platformView.IsFirstResponder && refreshIfAlreadyFirstResponder)
						platformView.ResignFirstResponder();

					var didBecomeFirstResponder = platformView.IsFirstResponder;
					if (!platformView.IsFirstResponder)
						didBecomeFirstResponder = platformView.BecomeFirstResponder();

					actualOpen = platformView.IsFirstResponder || didBecomeFirstResponder;
				}
				else
				{
					if (platformView.IsFirstResponder || _nativeOpenState)
						platformView.ResignFirstResponder();

					actualOpen = platformView.IsFirstResponder;
				}

				SetVirtualOpenState(actualOpen);
				return actualOpen;
			}
			finally
			{
				_syncingOpenState = false;
			}
		}

		void SetVirtualOpenState(bool isOpen)
		{
			_nativeOpenState = isOpen;

			if (VirtualView is IDatePicker virtualView)
			{
				if (virtualView.IsOpen != isOpen)
					virtualView.IsOpen = isOpen;
				virtualView.IsFocused = isOpen;
			}
		}

		void SetVirtualViewDate()
		{
			if (VirtualView is null)
			{
				return;
			}

			VirtualView.Date = PlatformView.Date.ToDateTime();
		}

		class UIDatePickerProxy
		{
			WeakReference<DatePickerHandler>? _handler;

			public void Connect(DatePickerHandler handler, IDatePicker virtualView, UIDatePicker platformView)
			{
				_handler = new(handler);

				platformView.ValueChanged += OnValueChanged;
			}

			public void Disconnect(UIDatePicker platformView)
			{
				platformView.ValueChanged -= OnValueChanged;
			}

			void OnValueChanged(object? sender, EventArgs? e)
			{
				if (_handler is not null && _handler.TryGetTarget(out var handler))
				{
					if (handler.UpdateImmediately)
						handler.SetVirtualViewDate();
				}
			}
		}
		
		//TODO: Make it public in .NET 11.
		internal static void MapBackground(IDatePickerHandler handler, IDatePicker datePicker)
		{
			if (handler.PlatformView is not UIDatePicker platformView)
			{
				return;
			}

			if (datePicker.Background is ImageSourcePaint image)
			{
				var provider = handler.GetRequiredService<IImageSourceServiceProvider>();
				platformView.UpdateBackgroundImageSourceAsync(image.ImageSource, provider)
					.FireAndForget(handler);
			}
			else if (datePicker.Background.IsNullOrEmpty())
			{
				platformView.RemoveBackgroundLayer();
				platformView.BackgroundColor = null;
			}
			else
			{
				platformView.UpdateBackground(datePicker);
			}
		}
	}
}
