using System;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Hosting;
using Xunit;

namespace Microsoft.Maui.DeviceTests
{
	[Category(TestCategory.WebView)]
	public partial class WebViewTests : ControlsHandlerTestBase
	{
		void SetupBuilder()
		{
			EnsureHandlerCreated(builder =>
			{
				builder.ConfigureMauiHandlers(handlers =>
				{
					handlers.AddHandler<WebView, WebViewHandler>();
				});
			});
		}

		[Fact(DisplayName = "EvaluateJavaScriptAsync can rerun scripts declaring the same let variables")]
		public async Task EvaluateJavaScriptAsyncCanRedeclareLetVariables()
		{
			SetupBuilder();

			var webView = new WebView
			{
				WidthRequest = 100,
				HeightRequest = 100,
				Source = new HtmlWebViewSource { Html = "<html><body>Issue42701</body></html>" }
			};

			var navigated = new TaskCompletionSource<WebNavigationResult>(TaskCreationOptions.RunContinuationsAsynchronously);
			webView.Navigated += (_, e) => navigated.TrySetResult(e.Result);

			await AttachAndRun<WebViewHandler>(webView, async _ =>
			{
				Assert.Equal(WebNavigationResult.Success, await navigated.Task.WaitAsync(TimeSpan.FromSeconds(10)));

				Assert.Equal("3", await webView.EvaluateJavaScriptAsync("let a = 1; let b = 2; c = a + b;"));
				Assert.Equal("3", await webView.EvaluateJavaScriptAsync("let a = 1;\nlet b = 2;\nc = a + b;"));
				Assert.Equal("3", await webView.EvaluateJavaScriptAsync("let a = 1; // first operand\nlet b = 2;\nc = a + b;"));

				// Global (var) state still persists across evaluations
				Assert.Equal("3", await webView.EvaluateJavaScriptAsync("c"));
				Assert.Equal("Issue42701", await webView.EvaluateJavaScriptAsync("document.body.textContent // trailing comment"));
				Assert.Contains("test", await webView.EvaluateJavaScriptAsync("({name: 'test'})"), StringComparison.Ordinal);
			});
		}
	}
}
