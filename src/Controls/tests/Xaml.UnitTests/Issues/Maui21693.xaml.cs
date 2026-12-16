using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls.Core.UnitTests;
using Microsoft.Maui.Graphics;
using Xunit;

namespace Microsoft.Maui.Controls.Xaml.UnitTests;

public partial class Maui21693 : ContentPage
{
	public Maui21693() => InitializeComponent();

	[Collection("Xaml Inflation")]
	public class Tests : BaseTestFixture
	{
		readonly MockApplication _app;

		public Tests()
		{
			AppInfo.SetCurrent(new MockAppInfo());
			Application.Current = _app = new MockApplication();
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing)
			{
				Application.Current = null;
				AppInfo.SetCurrent(null);
			}

			base.Dispose(disposing);
		}

		[Theory]
		[XamlInflatorData]
		internal void DynamicResourceAppliesAppThemeBinding(XamlInflator inflator)
		{
			_app.UserAppTheme = AppTheme.Light;
			var page = new Maui21693(inflator);
			_app.LoadPage(page);

			Assert.Equal(Colors.Black, page.FirstLabel.TextColor);
			Assert.Equal(Colors.Black, page.SecondLabel.TextColor);
			Assert.Equal(Colors.Black, page.LiteralLabel.TextColor);

			_app.UserAppTheme = AppTheme.Dark;
			Assert.Equal(Colors.White, page.FirstLabel.TextColor);
			Assert.Equal(Colors.White, page.SecondLabel.TextColor);
			Assert.Equal(Colors.White, page.LiteralLabel.TextColor);

			page.FirstLabel.TextColor = Colors.Red;
			page.Resources["ThemedTextColor"] = Colors.Blue;
			_app.UserAppTheme = AppTheme.Light;

			Assert.Equal(Colors.Red, page.FirstLabel.TextColor);
			Assert.Equal(Colors.Blue, page.SecondLabel.TextColor);
			Assert.Equal(Colors.Black, page.LiteralLabel.TextColor);
		}
	}
}
