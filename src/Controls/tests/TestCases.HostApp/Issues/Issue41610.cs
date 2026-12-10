namespace Maui.Controls.Sample.Issues;

[Issue(IssueTracker.Github, 41610, "CollectionView keeps the highlight on an initially selected off-screen item", PlatformAffected.UWP)]
public class Issue41610 : ContentPage
{
	public Issue41610()
	{
		var rows = Enumerable.Range(1, 100).Select(number => new Row(number)).ToArray();
		var collectionView = new CollectionView
		{
			AutomationId = "Issue41610CollectionView",
			// Keep the last row off-screen initially and leave room for its neighbor after scrolling.
			HeightRequest = 180,
			VerticalOptions = LayoutOptions.Start,
			SelectionMode = SelectionMode.Single,
			ItemTemplate = new DataTemplate(CreateItemView),
			ItemsSource = rows,
			SelectedItem = rows[^1]
		};

		var scrollButton = new Button
		{
			AutomationId = "Issue41610ScrollToSelected",
			Text = "Scroll to selected row"
		};
		scrollButton.Clicked += (_, _) => collectionView.ScrollTo(rows.Length - 1, position: ScrollToPosition.End, animate: false);
		Content = new VerticalStackLayout { Children = { scrollButton, collectionView } };
	}

	static Grid CreateItemView()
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

		VisualStateManager.SetVisualStateGroups(grid, new VisualStateGroupList
		{
			new VisualStateGroup
			{
				Name = nameof(VisualStateManager.CommonStates),
				States =
				{
					new VisualState
					{
						Name = VisualStateManager.CommonStates.Normal,
						Setters = { new Setter { Property = BackgroundColorProperty, Value = Colors.Transparent } }
					},
					new VisualState
					{
						Name = VisualStateManager.CommonStates.Selected,
						Setters = { new Setter { Property = BackgroundColorProperty, Value = Colors.Red } }
					}
				}
			}
		});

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
				Colors.Transparent.Equals(color) ? "Transparent" :
				color?.ToHex() ?? "Unset";
			label.Text = $"Row {row.Number}: {name}";
		}
	}

	sealed record Row(int Number);
}
