using System;
using System.Globalization;
using System.Threading;
using Microsoft.Maui.Controls.Internals;
using Xunit;

namespace Microsoft.Maui.Controls.Core.UnitTests
{
	public class BindingConverterCultureTests : BaseTestFixture
	{
		[Fact]
		public void BindingConverterCultureOverridesCurrentUICulture()
		{
			var originalCulture = Thread.CurrentThread.CurrentUICulture;

			try
			{
				Thread.CurrentThread.CurrentUICulture = new CultureInfo("en-US");

				var vm = new MockViewModel { Text = "Text" };
				var bindable = new MockBindable { BindingContext = vm };
				bindable.SetBinding(MockBindable.TextProperty, new Binding("Text", converter: new CultureNameConverter())
				{
					ConverterCulture = new CultureInfo("nl-NL")
				});

				Assert.Equal("nl-NL", bindable.Text);

				bindable.SetValueFromRenderer(MockBindable.TextProperty, "Updated");

				Assert.Equal("nl-NL", vm.Text);
			}
			finally
			{
				Thread.CurrentThread.CurrentUICulture = originalCulture;
			}
		}

		[Fact]
		public void TypedBindingConverterCultureOverridesCurrentUICulture()
		{
			var originalCulture = Thread.CurrentThread.CurrentUICulture;

			try
			{
				Thread.CurrentThread.CurrentUICulture = new CultureInfo("en-US");

				var vm = new MockViewModel { Text = "Text" };
				var bindable = new MockBindable { BindingContext = vm };
				bindable.SetBinding(MockBindable.TextProperty, CreateTypedBinding(new CultureInfo("nl-NL")));

				Assert.Equal("nl-NL", bindable.Text);

				bindable.SetValueFromRenderer(MockBindable.TextProperty, "Updated");

				Assert.Equal("nl-NL", vm.Text);
			}
			finally
			{
				Thread.CurrentThread.CurrentUICulture = originalCulture;
			}
		}

		[Fact]
		public void ClonesPreserveExplicitConverterCulture()
		{
			var culture = new CultureInfo("nl-NL");

			var bindingClone = (Binding)new Binding(".", converter: new CultureNameConverter())
			{
				ConverterCulture = culture
			}.Clone();

			var typedBindingClone = (TypedBinding<MockViewModel, string>)CreateTypedBinding(culture).Clone();

			Assert.Same(culture, bindingClone.ConverterCulture);
			Assert.Same(culture, typedBindingClone.ConverterCulture);
		}

		[Fact]
		public void ClonesKeepUnsetConverterCultureDynamic()
		{
			var originalCulture = Thread.CurrentThread.CurrentUICulture;

			try
			{
				Thread.CurrentThread.CurrentUICulture = new CultureInfo("en-US");

				var bindingClone = (Binding)new Binding(".", converter: new CultureNameConverter()).Clone();
				var typedBindingClone = (TypedBinding<MockViewModel, string>)CreateTypedBinding().Clone();

				Thread.CurrentThread.CurrentUICulture = new CultureInfo("nl-NL");

				Assert.Equal("nl-NL", bindingClone.ConverterCulture.Name);
				Assert.Equal("nl-NL", typedBindingClone.ConverterCulture.Name);
			}
			finally
			{
				Thread.CurrentThread.CurrentUICulture = originalCulture;
			}
		}

		[Theory]
		[InlineData(false, false, false)]
		[InlineData(false, false, true)]
		[InlineData(false, true, false)]
		[InlineData(false, true, true)]
		[InlineData(true, false, false)]
		[InlineData(true, false, true)]
		[InlineData(true, true, false)]
		[InlineData(true, true, true)]
		public void SingleBindingStringFormatUsesExplicitConverterCulture(bool compiled, bool explicitCulture, bool useConverter)
		{
			var originalCulture = CultureInfo.CurrentCulture;
			var originalUICulture = CultureInfo.CurrentUICulture;
			try
			{
				CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
				CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr-FR");
				var culture = explicitCulture ? CultureInfo.GetCultureInfo("de-DE") : null;
				var converter = useConverter ? new NumberConverter() : null;
				BindingBase binding;
				if (compiled)
				{
					var typedBinding = new TypedBinding<NumberViewModel, double>(
						vm => (vm.Number, true), null, null)
					{
						StringFormat = "{0:N1}",
						Converter = converter
					};
					if (explicitCulture)
						typedBinding.ConverterCulture = culture;
					binding = typedBinding;
				}
				else
				{
					var classicBinding = new Binding(nameof(NumberViewModel.Number), converter: converter, stringFormat: "{0:N1}");
					if (explicitCulture)
						classicBinding.ConverterCulture = culture;
					binding = classicBinding;
				}

				var bindable = new MockBindable { BindingContext = new NumberViewModel() };
				bindable.SetBinding(MockBindable.TextProperty, binding);

				Assert.Equal(explicitCulture ? "1.234,5" : "1,234.5", bindable.Text);
				if (useConverter)
					Assert.Equal(explicitCulture ? "de-DE" : "fr-FR", converter.Culture.Name);
			}
			finally
			{
				CultureInfo.CurrentCulture = originalCulture;
				CultureInfo.CurrentUICulture = originalUICulture;
			}
		}

		[Theory]
		[InlineData(false, false)]
		[InlineData(false, true)]
		[InlineData(true, false)]
		[InlineData(true, true)]
		public void MultiBindingStringFormatUsesExplicitConverterCulture(bool explicitCulture, bool useConverter)
		{
			var originalCulture = CultureInfo.CurrentCulture;
			var originalUICulture = CultureInfo.CurrentUICulture;
			try
			{
				CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
				CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr-FR");
				var converter = useConverter ? new MultiNumberConverter() : null;
				var binding = new MultiBinding
				{
					Bindings =
					{
						new Binding(nameof(NumberViewModel.Number)),
						new Binding(nameof(NumberViewModel.OtherNumber))
					},
					StringFormat = useConverter ? "{0:N1}" : "{0:N1}|{1:N2}",
					Converter = converter
				};
				if (explicitCulture)
					binding.ConverterCulture = CultureInfo.GetCultureInfo("de-DE");

				var bindable = new MockBindable { BindingContext = new NumberViewModel() };
				bindable.SetBinding(MockBindable.TextProperty, binding);

				var expected = explicitCulture ? "1.234,5" : "1,234.5";
				if (!useConverter)
					expected += explicitCulture ? "|2,25" : "|2.25";
				Assert.Equal(expected, bindable.Text);
				if (useConverter)
					Assert.Equal(explicitCulture ? "de-DE" : "fr-FR", converter.Culture.Name);
			}
			finally
			{
				CultureInfo.CurrentCulture = originalCulture;
				CultureInfo.CurrentUICulture = originalUICulture;
			}
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void StringFormatWithConverterCultureDoesNotCorruptNonStringTarget(bool multiBinding)
		{
			var originalCulture = CultureInfo.CurrentCulture;
			try
			{
				CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
				var culture = CultureInfo.GetCultureInfo("de-DE");
				BindingBase binding = multiBinding
					? new MultiBinding
					{
						Bindings = { new Binding(nameof(SizeViewModel.Size)) },
						StringFormat = "{0:F1}",
						ConverterCulture = culture
					}
					: new Binding(nameof(SizeViewModel.Size), stringFormat: "{0:F1}") { ConverterCulture = culture };

				var label = new Label { BindingContext = new SizeViewModel() };
				label.SetBinding(Label.FontSizeProperty, binding);

				Assert.Equal(12.5, label.FontSize);
			}
			finally
			{
				CultureInfo.CurrentCulture = originalCulture;
			}
		}

		class SizeViewModel
		{
			public double Size => 12.5;
		}

		static TypedBinding<MockViewModel, string> CreateTypedBinding(CultureInfo culture = null)
		{
			var binding = new TypedBinding<MockViewModel, string>(
				getter: vm => (vm.Text, true),
				setter: (vm, value) => vm.Text = value,
				handlers: new[]
				{
					new Tuple<Func<MockViewModel, object>, string>(vm => vm, nameof(MockViewModel.Text))
				})
			{
				Converter = new CultureNameConverter()
			};

			if (culture is not null)
				binding.ConverterCulture = culture;

			return binding;
		}

		class CultureNameConverter : IValueConverter
		{
			public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => culture.Name;

			public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => culture.Name;
		}

		class NumberViewModel
		{
			public double Number => 1234.5;

			public double OtherNumber => 2.25;
		}

		class NumberConverter : IValueConverter
		{
			public CultureInfo Culture { get; private set; }

			public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
			{
				Culture = culture;
				return value;
			}

			public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
		}

		class MultiNumberConverter : IMultiValueConverter
		{
			public CultureInfo Culture { get; private set; }

			public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
			{
				Culture = culture;
				return values[0];
			}

			public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => throw new NotSupportedException();
		}
	}
}
