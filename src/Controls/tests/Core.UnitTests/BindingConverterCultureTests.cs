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
		public void SingleBindingStringFormatUsesExplicitConverterCultureOnlyWithoutConverter(bool compiled, bool explicitCulture, bool useConverter)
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

				Assert.Equal(explicitCulture && !useConverter ? "1.234,5" : "1,234.5", bindable.Text);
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
		[InlineData(nameof(Binding))]
		[InlineData(nameof(TypedBindingBase))]
		[InlineData(nameof(MultiBinding))]
		public void StringFormatAfterConversionKeepsCurrentCulture(string bindingType)
		{
			var originalCulture = CultureInfo.CurrentCulture;
			var originalUICulture = CultureInfo.CurrentUICulture;
			try
			{
				CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
				CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture;
				var converterCulture = CultureInfo.GetCultureInfo("en-US");
				var converter = new ParsingConverter();
				var target = new MockBindable { BindingContext = new MockViewModel { Text = "1234.5" } };
				const string format = "{0:N1}";
				BindingBase binding = bindingType switch
				{
					nameof(Binding) => new Binding(nameof(MockViewModel.Text), BindingMode.OneWay, converter, stringFormat: format)
					{
						ConverterCulture = converterCulture
					},
					nameof(TypedBindingBase) => new TypedBinding<MockViewModel, string>(vm => (vm.Text, true), null, null)
					{
						Mode = BindingMode.OneWay,
						Converter = converter,
						ConverterCulture = converterCulture,
						StringFormat = format
					},
					nameof(MultiBinding) => new MultiBinding
					{
						Mode = BindingMode.OneWay,
						Converter = converter,
						ConverterCulture = converterCulture,
						StringFormat = format,
						Bindings = { new Binding(nameof(MockViewModel.Text)) }
					},
					_ => throw new ArgumentOutOfRangeException(nameof(bindingType))
				};

				target.SetBinding(MockBindable.TextProperty, binding);

				Assert.Equal("1.234,5", target.Text);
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
		public void MultiBindingStringFormatUsesExplicitConverterCultureOnlyWithoutConverter(bool explicitCulture, bool useConverter)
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

				var expected = explicitCulture && !useConverter ? "1.234,5" : "1,234.5";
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
		[InlineData(0, false)]
		[InlineData(0, true)]
		[InlineData(1, false)]
		[InlineData(1, true)]
		[InlineData(2, false)]
		[InlineData(2, true)]
		[InlineData(3, false)]
		[InlineData(3, true)]
		public void StringFormatUsesConverterCultureForFormattedText(int bindingKind, bool explicitCulture)
		{
			var originalCulture = CultureInfo.CurrentCulture;
			try
			{
				CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
				var culture = explicitCulture ? CultureInfo.GetCultureInfo("de-DE") : null;
				BindingBase binding = bindingKind switch
				{
					0 => new Binding(nameof(NumberViewModel.Number), stringFormat: "{0:N1}") { ConverterCulture = culture },
					1 => new TypedBinding<NumberViewModel, double>(vm => (vm.Number, true), null, null)
					{
						StringFormat = "{0:N1}",
						ConverterCulture = culture
					},
					2 => new MultiBinding
					{
						Bindings = { new Binding(nameof(NumberViewModel.Number)) },
						StringFormat = "{0:N1}",
						ConverterCulture = culture
					},
					_ => new MultiBinding
					{
						Bindings =
						{
							new Binding(nameof(NumberViewModel.Number), stringFormat: "{0:N1}") { ConverterCulture = culture }
						},
						StringFormat = "{0}"
					}
				};
				var label = new Label { BindingContext = new NumberViewModel() };
				label.SetBinding(Label.FormattedTextProperty, binding);

				Assert.Equal(explicitCulture ? "1.234,5" : "1,234.5", label.FormattedText.ToString());
			}
			finally
			{
				CultureInfo.CurrentCulture = originalCulture;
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

		[Theory]
		[InlineData(false, 1)]
		[InlineData(false, 2)]
		[InlineData(true, 1)]
		[InlineData(true, 2)]
		public void NestedStringFormatWithConverterCultureDoesNotCorruptNonStringTarget(bool multiBinding, int depth)
		{
			var originalCulture = CultureInfo.CurrentCulture;
			try
			{
				CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
				var label = new Label { BindingContext = new SizeViewModel() };
				label.SetBinding(Label.FontSizeProperty, CreateNestedMultiBinding(multiBinding, depth));

				Assert.Equal(12.5, label.FontSize);
			}
			finally
			{
				CultureInfo.CurrentCulture = originalCulture;
			}
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void NestedStringFormatWithConverterCultureFormatsStringTarget(bool multiBinding)
		{
			var originalCulture = CultureInfo.CurrentCulture;
			try
			{
				CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
				var label = new Label { BindingContext = new SizeViewModel() };
				label.SetBinding(Label.TextProperty, CreateNestedMultiBinding(multiBinding, 2));

				Assert.Equal("12,5", label.Text);
			}
			finally
			{
				CultureInfo.CurrentCulture = originalCulture;
			}
		}

		[Fact]
		public void NestedStringFormatKeepsTargetCultureAfterBindingContextChanges()
		{
			var originalCulture = CultureInfo.CurrentCulture;
			try
			{
				CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
				var label = new Label { BindingContext = new SizeViewModel() };
				label.SetBinding(Label.FontSizeProperty, CreateNestedMultiBinding(false, 2));
				label.BindingContext = new SizeViewModel { Size = 13.5 };

				Assert.Equal(13.5, label.FontSize);
			}
			finally
			{
				CultureInfo.CurrentCulture = originalCulture;
			}
		}

		[Theory]
		[InlineData(false, 0)]
		[InlineData(false, 1)]
		[InlineData(false, 2)]
		[InlineData(true, 0)]
		[InlineData(true, 1)]
		public void ParsingMultiBindingConverterReceivesLocalizedChildStringForNumericTarget(bool multiBinding, int depth)
		{
			var originalCulture = CultureInfo.CurrentCulture;
			try
			{
				CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
				var converter = new GermanParsingMultiValueConverter();
				var label = new Label { BindingContext = new SizeViewModel() };
				label.SetBinding(Label.FontSizeProperty, new MultiBinding
				{
					Bindings = { CreateNestedMultiBinding(multiBinding, depth) },
					Converter = converter
				});

				Assert.Equal("12,5", converter.LastInput);
				Assert.Equal(12.5, label.FontSize);

				label.BindingContext = new SizeViewModel { Size = 13.5 };

				Assert.Equal("13,5", converter.LastInput);
				Assert.Equal(13.5, label.FontSize);
			}
			finally
			{
				CultureInfo.CurrentCulture = originalCulture;
			}
		}

		[Theory]
		[InlineData(false, 0)]
		[InlineData(false, 1)]
		[InlineData(false, 2)]
		[InlineData(true, 0)]
		[InlineData(true, 1)]
		public void PassThroughMultiBindingConverterUsesCurrentCultureForNumericTarget(bool multiBinding, int depth)
		{
			var originalCulture = CultureInfo.CurrentCulture;
			try
			{
				CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
				var label = new Label { BindingContext = new SizeViewModel() };
				label.SetBinding(Label.FontSizeProperty, new MultiBinding
				{
					Bindings = { CreateNestedMultiBinding(multiBinding, depth) },
					Converter = new PassThroughMultiValueConverter()
				});

				Assert.Equal(125, label.FontSize);
			}
			finally
			{
				CultureInfo.CurrentCulture = originalCulture;
			}
		}

		[Theory]
		[InlineData(false, false, null)]
		[InlineData(false, true, null)]
		[InlineData(false, false, "{0:N0}")]
		[InlineData(false, true, "{0:N0}")]
		[InlineData(true, false, null)]
		[InlineData(true, true, null)]
		[InlineData(true, false, "{0:N0}")]
		[InlineData(true, true, "{0:N0}")]
		public void MultiBindingConverterPreservesStringConversionOrderForNumericTarget(bool multiBinding, bool copyString, string outerFormat)
		{
			var originalCulture = CultureInfo.CurrentCulture;
			try
			{
				CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
				var label = new Label { BindingContext = new SizeViewModel() };
				label.SetBinding(Label.FontSizeProperty, new MultiBinding
				{
					Bindings = { CreateNestedMultiBinding(multiBinding, 0) },
					Converter = new PassThroughMultiValueConverter(copyString),
					StringFormat = outerFormat
				});

				Assert.Equal(125, label.FontSize);

				label.BindingContext = new SizeViewModel { Size = 13.5 };

				Assert.Equal(135, label.FontSize);
			}
			finally
			{
				CultureInfo.CurrentCulture = originalCulture;
			}
		}

		[Theory]
		[InlineData(false, 0, false)]
		[InlineData(false, 0, true)]
		[InlineData(false, 1, false)]
		[InlineData(false, 1, true)]
		[InlineData(true, 1, false)]
		[InlineData(true, 1, true)]
		public void PassThroughMultiBindingConverterFormatsStringTarget(bool multiBinding, int depth, bool copyString)
		{
			var originalCulture = CultureInfo.CurrentCulture;
			try
			{
				CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
				var label = new Label { BindingContext = new SizeViewModel() };
				label.SetBinding(Label.TextProperty, new MultiBinding
				{
					Bindings = { CreateNestedMultiBinding(multiBinding, depth) },
					Converter = new PassThroughMultiValueConverter(copyString),
					StringFormat = "{0:N0}"
				});

				Assert.Equal("12,5", label.Text);
			}
			finally
			{
				CultureInfo.CurrentCulture = originalCulture;
			}
		}

		[Theory]
		[InlineData(false, 0)]
		[InlineData(false, 1)]
		[InlineData(true, 0)]
		[InlineData(true, 1)]
		public void MultiBindingConverterReceivesLocalizedChildStringForTextTarget(bool multiBinding, int depth)
		{
			var originalCulture = CultureInfo.CurrentCulture;
			try
			{
				CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
				var label = new Label { BindingContext = new SizeViewModel { Size = 1234.5 } };
				label.SetBinding(Label.TextProperty, new MultiBinding
				{
					Bindings = { CreateNestedMultiBinding(multiBinding, depth, "{0:N1}") },
					Converter = new GermanParsingMultiValueConverter()
				});

				Assert.Equal("1234.5", label.Text);
			}
			finally
			{
				CultureInfo.CurrentCulture = originalCulture;
			}
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void RemovedMultiBindingChildFormatsForItsNewTarget(bool removeFromBindingsFirst)
		{
			var originalCulture = CultureInfo.CurrentCulture;
			try
			{
				CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
				var child = new Binding(nameof(SizeViewModel.Size), stringFormat: "{0:F1}")
				{
					ConverterCulture = CultureInfo.GetCultureInfo("de-DE")
				};
				var multiBinding = new MultiBinding { Bindings = { child }, StringFormat = "{0}" };
				var label = new Label { BindingContext = new SizeViewModel() };
				label.SetBinding(Label.FontSizeProperty, multiBinding);
				if (removeFromBindingsFirst)
					multiBinding.Bindings.Remove(child);
				label.RemoveBinding(Label.FontSizeProperty);
				label.SetBinding(Label.TextProperty, child);

				Assert.Equal("12,5", label.Text);
			}
			finally
			{
				CultureInfo.CurrentCulture = originalCulture;
			}
		}

		static BindingBase CreateNestedMultiBinding(bool multiBinding, int depth, string stringFormat = "{0:F1}")
		{
			var culture = CultureInfo.GetCultureInfo("de-DE");
			BindingBase binding = multiBinding
				? new MultiBinding
				{
					Bindings = { new Binding(nameof(SizeViewModel.Size)) },
					StringFormat = stringFormat,
					ConverterCulture = culture
				}
				: new Binding(nameof(SizeViewModel.Size), stringFormat: stringFormat) { ConverterCulture = culture };
			for (var i = 0; i < depth; i++)
				binding = new MultiBinding { Bindings = { binding }, StringFormat = "{0}" };
			return binding;
		}

		class SizeViewModel
		{
			public double Size { get; set; } = 12.5;
		}

		class GermanParsingMultiValueConverter : IMultiValueConverter
		{
			public string LastInput { get; private set; }

			public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
			{
				LastInput = (string)values[0];
				return double.Parse(LastInput, NumberStyles.Number, CultureInfo.GetCultureInfo("de-DE"));
			}

			public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => throw new NotSupportedException();
		}

		class PassThroughMultiValueConverter : IMultiValueConverter
		{
			readonly bool _copyString;

			public PassThroughMultiValueConverter(bool copyString = false) => _copyString = copyString;

			public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
				=> _copyString ? new string(((string)values[0]).ToCharArray()) : values[0];

			public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => throw new NotSupportedException();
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

		class ParsingConverter : IValueConverter, IMultiValueConverter
		{
			public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
				=> double.Parse((string)value, culture);

			public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();

			public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
				=> Convert(values[0], targetType, parameter, culture);

			public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => throw new NotSupportedException();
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
