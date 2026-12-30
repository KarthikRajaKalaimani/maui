using System;
using System.Diagnostics.CodeAnalysis;
using CoreGraphics;
using UIKit;

namespace Microsoft.Maui.Handlers;

sealed class CatalystPickerPopover : UIViewController
{
	[UnconditionalSuppressMessage("Memory", "MEM0002", Justification = "The callback only holds a weak reference to its handler and is cleared on dismissal.")]
	Action<CatalystPickerPopover, bool>? _presentationChanged;

	CatalystPickerPopover(UIDatePicker picker, Action<CatalystPickerPopover, bool> presentationChanged)
	{
		_presentationChanged = presentationChanged;
		ModalPresentationStyle = UIModalPresentationStyle.Popover;
		PreferredContentSize = new CGSize(340, picker.Mode == UIDatePickerMode.Date ? 340 : 216);
		picker.BackgroundColor = UIColor.SystemBackground;
		View = picker;
	}

	internal UIDatePicker Picker => (UIDatePicker)View!;
	internal bool IsPresented { get; private set; }

	internal static CatalystPickerPopover? Show<THandler>(UIDatePicker source, IView view, THandler handler, Action<THandler, CatalystPickerPopover, bool> presentationChanged)
		where THandler : class
	{
		if (source.Window?.RootViewController is not { } presenter || !source.Enabled ||
			!source.UserInteractionEnabled || !view.IsEnabled || view.Visibility != Visibility.Visible)
			return null;

		while (presenter.PresentedViewController is { } presented)
			presenter = presented;

		if (presenter.IsBeingPresented || presenter.IsBeingDismissed ||
			presenter.ModalPresentationStyle == UIModalPresentationStyle.Popover)
			return null;

		var picker = new UIDatePicker
		{
			Mode = source.Mode,
			PreferredDatePickerStyle = source.Mode == UIDatePickerMode.Date ? UIDatePickerStyle.Inline : UIDatePickerStyle.Wheels,
			TimeZone = source.TimeZone,
			Locale = source.Locale,
			MinimumDate = source.MinimumDate,
			MaximumDate = source.MaximumDate,
			Date = source.Date,
		};
		var owner = new WeakReference<THandler>(handler);
		var controller = new CatalystPickerPopover(picker, (popover, presented) =>
		{
			if (owner.TryGetTarget(out var target))
				presentationChanged(target, popover, presented);
		});
		var popover = controller.PopoverPresentationController!;
		popover.SourceView = source;
		popover.SourceRect = source.Bounds;
		presenter.PresentViewController(controller, false, null);
		return controller.PresentingViewController is not null ? controller : null;
	}

	public override void ViewDidAppear(bool animated)
	{
		base.ViewDidAppear(animated);
		IsPresented = true;
		_presentationChanged?.Invoke(this, true);
	}

	public override void ViewDidDisappear(bool animated)
	{
		base.ViewDidDisappear(animated);
		IsPresented = false;
		var presentationChanged = _presentationChanged;
		_presentationChanged = null;
		presentationChanged?.Invoke(this, false);
	}
}
