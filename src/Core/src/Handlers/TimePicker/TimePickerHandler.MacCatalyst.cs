using System;
using Foundation;
using Microsoft.Maui.Graphics;
using UIKit;

namespace Microsoft.Maui.Handlers
{
	public partial class TimePickerHandler : ViewHandler<ITimePicker, UIDatePicker>
	{
		readonly UIDatePickerProxy _proxy = new();
		CatalystPickerPopover? _popover;

		protected override UIDatePicker CreatePlatformView()
		{
			return new UIDatePicker { Mode = UIDatePickerMode.Time, TimeZone = new NSTimeZone("UTC") };
		}

		internal bool UpdateImmediately { get; set; } = true;

		protected override void ConnectHandler(UIDatePicker platformView)
		{
			base.ConnectHandler(platformView);

			_proxy.Connect(this, VirtualView, platformView);
		}

		protected override void DisconnectHandler(UIDatePicker platformView)
		{
			CloseTimePopover();
			base.DisconnectHandler(platformView);

			_proxy.Disconnect(platformView);
		}

		public static void MapFormat(ITimePickerHandler handler, ITimePicker timePicker)
		{
			handler.PlatformView?.UpdateFormat(timePicker);
			if (handler is TimePickerHandler { _popover: { } popover })
				popover.Picker.UpdateFormat(timePicker);
		}

		public static void MapTime(ITimePickerHandler handler, ITimePicker timePicker)
		{
			handler.PlatformView?.UpdateTime(timePicker);
			if (handler is TimePickerHandler { _popover: { } popover })
				popover.Picker.UpdateTime(timePicker);
		}

		public static void MapCharacterSpacing(ITimePickerHandler handler, ITimePicker timePicker)
		{
			//handler.PlatformView?.UpdateCharacterSpacing(timePicker);
		}

		public static void MapFont(ITimePickerHandler handler, ITimePicker timePicker)
		{
			var fontManager = handler.GetRequiredService<IFontManager>();

			//handler.PlatformView?.UpdateFont(timePicker, fontManager);
		}

		public static void MapTextColor(ITimePickerHandler handler, ITimePicker timePicker)
		{
			handler.PlatformView?.UpdateTextColor(timePicker);
		}

		public static void MapFlowDirection(TimePickerHandler handler, ITimePicker timePicker)
		{
			// handler.PlatformView?.UpdateFlowDirection(timePicker);
			// handler.PlatformView?.UpdateTextAlignment(timePicker);
		}

		internal static void MapIsOpen(ITimePickerHandler handler, ITimePicker timePicker)
		{
			if (handler is TimePickerHandler timeHandler && timeHandler.UsesTimePopover)
			{
				var presented = timeHandler.SetTimePresentation(timePicker, timePicker.IsOpen);
				if (timePicker.IsOpen != presented)
					timePicker.IsOpen = presented;
			}
		}

		internal bool UsesTimePopover => PlatformView?.GetType() == typeof(UIDatePicker);
		internal bool IsTimePresented => _popover?.IsPresented == true;

		internal bool SetTimePresentation(ITimePicker view, bool open)
		{
			if (!open)
			{
				CloseTimePopover();
				return false;
			}
			if (_popover is null && PlatformView is { } anchor)
			{
				_popover = CatalystPickerPopover.Show(anchor, view, this, static (handler, popover, presented) => handler.OnTimePopoverPresentationChanged(popover, presented));
				if (_popover is not null)
					_popover.Picker.ValueChanged += OnPopoverTimeChanged;
			}
			return _popover is not null;
		}

		void CloseTimePopover()
		{
			if (_popover is not { } popover)
				return;
			_popover = null;
			popover.Picker.ValueChanged -= OnPopoverTimeChanged;
			popover.DismissViewController(false, null);
		}

		void OnTimePopoverPresentationChanged(CatalystPickerPopover popover, bool presented)
		{
			if (_popover != popover)
				return;
			if (!presented)
			{
				_popover = null;
				popover.Picker.ValueChanged -= OnPopoverTimeChanged;
			}
			if (VirtualView is { } view && view.IsOpen != presented)
				view.IsOpen = presented;
		}

		void OnPopoverTimeChanged(object? sender, EventArgs e)
		{
			if (UpdateImmediately && VirtualView is { } view && sender is UIDatePicker picker)
			{
				var time = picker.Date.ToDateTime();
				view.Time = new TimeSpan(time.Hour, time.Minute, 0);
			}
		}

		void SetVirtualViewTime()
		{
			if (VirtualView == null || PlatformView == null)
				return;

			var datetime = PlatformView.Date.ToDateTime();
			VirtualView.Time = new TimeSpan(datetime.Hour, datetime.Minute, 0);
		}

		class UIDatePickerProxy
		{
			WeakReference<TimePickerHandler>? _handler;
			WeakReference<ITimePicker>? _virtualView;

			ITimePicker? VirtualView => _virtualView is not null && _virtualView.TryGetTarget(out var v) ? v : null;

			public void Connect(TimePickerHandler handler, ITimePicker virtualView, UIDatePicker platformView)
			{
				_handler = new(handler);
				_virtualView = new(virtualView);

				platformView.EditingDidBegin += OnStarted;
				platformView.EditingDidEnd += OnEnded;
				platformView.ValueChanged += OnValueChanged;
			}

			public void Disconnect(UIDatePicker platformView)
			{
				_virtualView = null;

				platformView.EditingDidBegin -= OnStarted;
				platformView.EditingDidEnd -= OnEnded;
				platformView.ValueChanged -= OnValueChanged;
				platformView.RemoveFromSuperview();
			}

			void OnStarted(object? sender, EventArgs eventArgs)
			{
				if (VirtualView is ITimePicker virtualView)
					virtualView.IsFocused = true;
			}

			void OnEnded(object? sender, EventArgs eventArgs)
			{
				if (VirtualView is ITimePicker virtualView)
					virtualView.IsFocused = false;
			}

			void OnValueChanged(object? sender, EventArgs e)
			{
				if (_handler is not null && _handler.TryGetTarget(out var handler) && handler.UpdateImmediately)
				{
					handler.SetVirtualViewTime();
				}
			}
		}

		//TODO: Make it public in .NET 11.
		internal static void MapBackground(ITimePickerHandler handler, ITimePicker timePicker)
		{
			if (handler.PlatformView is not UIDatePicker platformView)
			{
				return;
			}

			if (timePicker.Background is ImageSourcePaint image)
			{
				var provider = handler.GetRequiredService<IImageSourceServiceProvider>();
				platformView.UpdateBackgroundImageSourceAsync(image.ImageSource, provider)
					.FireAndForget(handler);
			}
			else if (timePicker.Background.IsNullOrEmpty())
			{
				platformView.RemoveBackgroundLayer();
				platformView.BackgroundColor = null;
			}
			else
			{
				platformView.UpdateBackground(timePicker);
			}
		}
	}
}