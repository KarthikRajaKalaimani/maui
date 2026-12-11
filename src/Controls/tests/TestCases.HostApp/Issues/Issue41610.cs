namespace Maui.Controls.Sample.Issues;

[Issue(IssueTracker.Github, 41610, "CollectionView keeps the highlight on an initially selected off-screen item", PlatformAffected.UWP)]
public class Issue41610 : ContentPage
{
	const int InitiallySelectedRow = 100;

	public Issue41610()
	{
		var rows = Enumerable.Range(1, InitiallySelectedRow).Select(number => new Row(number)).ToArray();
		Content = CreateScenarioContent(rows, bindIsEnabled: false, includeUnfocusedState: false);
	}

	void ShowScenario(bool bindIsEnabled, bool isSelectedRowEnabled, bool includeUnfocusedState)
	{
		var rows = Enumerable.Range(1, InitiallySelectedRow)
			.Select(number => new Row(number, number != InitiallySelectedRow || isSelectedRowEnabled))
			.ToArray();
		Content = CreateScenarioContent(rows, bindIsEnabled, includeUnfocusedState);
	}

	VerticalStackLayout CreateScenarioContent(Row[] rows, bool bindIsEnabled, bool includeUnfocusedState)
	{
		var collectionView = new CollectionView
		{
			AutomationId = "Issue41610ScenarioCollectionView",
			HeightRequest = 180,
			VerticalOptions = LayoutOptions.Start,
			SelectionMode = SelectionMode.Single,
			ItemTemplate = new DataTemplate(() => CreateItemView(bindIsEnabled, includeUnfocusedState)),
			ItemsSource = rows,
			SelectedItem = rows[^1]
		};

		var baselineScenarioButton = new Button
		{
			AutomationId = "Issue41610BaselineScenario",
			Text = "Show baseline selected row"
		};
		baselineScenarioButton.Clicked += (_, _) => ShowScenario(bindIsEnabled: false, isSelectedRowEnabled: true, includeUnfocusedState: false);

		var disabledScenarioButton = new Button
		{
			AutomationId = "Issue41610DisabledScenario",
			Text = "Show disabled selected row"
		};
		disabledScenarioButton.Clicked += (_, _) => ShowScenario(bindIsEnabled: true, isSelectedRowEnabled: false, includeUnfocusedState: false);

		var unfocusedScenarioButton = new Button
		{
			AutomationId = "Issue41610UnfocusedScenario",
			Text = "Show selected row with Unfocused state"
		};
		unfocusedScenarioButton.Clicked += (_, _) => ShowScenario(bindIsEnabled: false, isSelectedRowEnabled: true, includeUnfocusedState: true);

		var scrollButton = new Button
		{
			AutomationId = "Issue41610ScrollToSelected",
			Text = "Scroll to selected row"
		};
		scrollButton.Clicked += (_, _) => collectionView.ScrollTo(rows.Length - 1, position: ScrollToPosition.End, animate: false);

		return new VerticalStackLayout
		{
			Children = { baselineScenarioButton, disabledScenarioButton, unfocusedScenarioButton, scrollButton, collectionView }
		};
	}

	static Grid CreateItemView(bool bindIsEnabled = false, bool includeUnfocusedState = false)
	{
		var label = new Label { VerticalTextAlignment = TextAlignment.Center };
		label.SetBinding(AutomationIdProperty, new Binding(nameof(Row.Number), stringFormat: "Issue41610Row{0}"));

		var grid = new Grid
		{
			HeightRequest = 40,
			Padding = new Thickness(10, 0),
			BackgroundColor = Colors.Transparent,
			Children = { label }
		};

		if (bindIsEnabled)
		{
			grid.SetBinding(IsEnabledProperty, nameof(Row.IsEnabled));
		}

		var commonStates = new VisualStateGroup { Name = nameof(VisualStateManager.CommonStates) };
		commonStates.States.Add(new VisualState
		{
			Name = VisualStateManager.CommonStates.Normal,
			Setters = { new Setter { Property = BackgroundColorProperty, Value = Colors.Transparent } }
		});
		commonStates.States.Add(new VisualState
		{
			Name = VisualStateManager.CommonStates.Selected,
			Setters = { new Setter { Property = BackgroundColorProperty, Value = Colors.Red } }
		});

		if (includeUnfocusedState)
		{
			commonStates.States.Add(new VisualState
			{
				Name = VisualStateManager.CommonStates.Unfocused,
				Setters = { new Setter { Property = BackgroundColorProperty, Value = Colors.Blue } }
			});
		}

		VisualStateManager.SetVisualStateGroups(grid, new VisualStateGroupList { commonStates });

		// Report the realized Grid's actual background, not the CollectionView's selection.
		grid.BindingContextChanged += (_, _) => UpdateLabel();
		grid.PropertyChanged += (_, args) =>
		{
			if (args.PropertyName == nameof(Grid.BackgroundColor))
			{
				UpdateLabel();
			}
		};

		return grid;

		void UpdateLabel()
		{
			if (grid.BindingContext is not Row row)
			{
				label.Text = string.Empty;
				return;
			}

			var color = grid.BackgroundColor;
			var name = Colors.Red.Equals(color) ? "Red" :
				Colors.Blue.Equals(color) ? "Blue" :
				Colors.Transparent.Equals(color) ? "Transparent" :
				color?.ToHex() ?? "Unset";
			label.Text = $"Row {row.Number}: {name}";
		}
	}

	sealed record Row(int Number, bool IsEnabled = true);
}
