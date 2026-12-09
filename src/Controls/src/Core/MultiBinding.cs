#nullable disable
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using Microsoft.Maui.Controls.Internals;
using Microsoft.Maui.Controls.Xaml.Diagnostics;

namespace Microsoft.Maui.Controls
{
	/// <summary>
	/// A binding that combines multiple source bindings into a single target value using an <see cref="IMultiValueConverter"/>.
	/// </summary>
	[ContentProperty(nameof(Bindings))]
	public sealed class MultiBinding : BindingBase
	{
		IMultiValueConverter _converter;
		CultureInfo _converterCulture;
		object _converterParameter;
		IList<BindingBase> _bindings;
		BindableProperty _targetProperty;
		WeakReference<BindableObject> _weakTarget;
		SetterSpecificity _specificity;
		BindableObject _proxyObject;
		BindableProperty[] _bpProxies;
		BindingBase[] _appliedBindings;
		bool _applying;

		/// <summary>
		/// Gets or sets the <see cref="IMultiValueConverter"/> used to combine the source values into a target value.
		/// </summary>
		public IMultiValueConverter Converter
		{
			get { return _converter; }
			set
			{
				ThrowIfApplied();
				_converter = value;
			}
		}

		/// <summary>
		/// Gets or sets the culture used by the <see cref="Converter"/> and for <see cref="BindingBase.StringFormat"/>.
		/// </summary>
		/// <remarks>If unset, the converter uses <see cref="CultureInfo.CurrentUICulture"/> and formatting uses <see cref="CultureInfo.CurrentCulture"/>.</remarks>
		[TypeConverter(typeof(CultureInfoConverter))]
		public CultureInfo ConverterCulture
		{
			get { return _converterCulture ?? CultureInfo.CurrentUICulture; }
			set
			{
				ThrowIfApplied();
				_converterCulture = value;
			}
		}

		internal override CultureInfo StringFormatCulture => _converterCulture;

		/// <summary>
		/// Gets or sets an optional parameter to pass to the <see cref="Converter"/>.
		/// </summary>
		public object ConverterParameter
		{
			get { return _converterParameter; }
			set
			{
				ThrowIfApplied();
				_converterParameter = value;
			}
		}

		/// <summary>
		/// Gets or sets the collection of <see cref="BindingBase"/> objects whose values are combined by this multi-binding.
		/// </summary>
		public IList<BindingBase> Bindings
		{
			get => _bindings ?? (_bindings = new List<BindingBase>());
			set
			{
				ThrowIfApplied();
				_bindings = value;
			}
		}

		internal override BindingBase Clone()
		{
			var bindingsclone = new List<BindingBase>(Bindings.Count);
			foreach (var b in Bindings)
				bindingsclone.Add(b.Clone());

			var clone = new MultiBinding()
			{
				Converter = Converter,
				ConverterCulture = _converterCulture,
				ConverterParameter = ConverterParameter,
				Bindings = bindingsclone,
				FallbackValue = FallbackValue,
				Mode = Mode,
				TargetNullValue = TargetNullValue,
				StringFormat = StringFormat,
			};

			if (VisualDiagnostics.IsEnabled && VisualDiagnostics.GetSourceInfo(this) is SourceInfo info)
				VisualDiagnostics.RegisterSourceInfo(clone, info.SourceUri, info.LineNumber, info.LinePosition);

			return clone;
		}

		internal static readonly object DoNothing = new object(); // this object instance must be the same as Binding.DoNothing

		internal override void Apply(bool fromTarget)
		{
			if (_applying)
				return;

			base.Apply(fromTarget);

			if (this.GetRealizedMode(_targetProperty) == BindingMode.OneTime)
				return;

			if (fromTarget && this.GetRealizedMode(_targetProperty) == BindingMode.OneWay)
				return;

			if (!fromTarget && this.GetRealizedMode(_targetProperty) == BindingMode.OneWayToSource)
				return;

			if (_weakTarget is null || !_weakTarget.TryGetTarget(out var targetObject))
				return;

			if (!fromTarget)
			{
				var value = GetSourceValue(GetValueArray(), _targetProperty.ReturnType);
				if (value != DoNothing)
				{
					_applying = true;
					if (!BindingExpressionHelper.TryConvert(ref value, _targetProperty, _targetProperty.ReturnType, true))
					{
						BindingDiagnostics.SendBindingFailure(this, null, targetObject, _targetProperty, "MultiBinding", BindingExpression.CannotConvertTypeErrorMessage, value, _targetProperty.ReturnType);
						return;
					}
					// ManualValueSetter specificity ensures TwoWay bindings continue updating after ConvertBack.
					// BindingContext is the exception: a ManualValueSetter value there would stop the inherited
					// binding context from flowing in (see BindableObject.SetInheritedBindingContext, #10792).
					var specificity = ReferenceEquals(_targetProperty, BindableObject.BindingContextProperty) ? _specificity : SetterSpecificity.ManualValueSetter;
					targetObject.SetValueCore(_targetProperty, value, SetValueFlags.ClearDynamicResource, BindableObject.SetValuePrivateFlags.Default | BindableObject.SetValuePrivateFlags.Converted, specificity: specificity);
					_applying = false;
				}
			}
			else
			{
				try
				{
					_applying = true;

					//https://docs.microsoft.com/en-us/dotnet/api/system.windows.data.imultivalueconverter.convertback?view=netframework-4.8#remarks
					if (!(GetTargetValue(targetObject.GetValue(_targetProperty), null) is object[] values)) //converter failed
						return;
					for (var i = 0; i < Math.Min(_bpProxies.Length, values.Length); i++)
					{
						if (ReferenceEquals(values[i], DoNothing) || ReferenceEquals(values[i], BindableProperty.UnsetValue))
							continue;
						_proxyObject.SetValue(_bpProxies[i], values[i]);
					}
				}
				finally
				{
					_applying = false;
				}

			}
		}

		internal override void Apply(object context, BindableObject targetObject, BindableProperty targetProperty, bool fromBindingContextChanged, SetterSpecificity specificity)
		{
			if (_bindings == null)
				throw new InvalidOperationException("Bindings is null");

			if (Converter == null && StringFormat == null)
				throw new InvalidOperationException("Cannot apply MultiBinding because both Converter and StringFormat are null.");

			base.Apply(context, targetObject, targetProperty, fromBindingContextChanged, specificity);

			BindableObject currentTarget = null;
			if (_weakTarget != null)
				_weakTarget.TryGetTarget(out currentTarget);
			if (!ReferenceEquals(currentTarget, targetObject))
			{
				_weakTarget = new WeakReference<BindableObject>(targetObject);
				_proxyObject = new ProxyElement() { Parent = targetObject as Element };
				_targetProperty = targetProperty;

				if (_bpProxies == null)
				{
					_bpProxies = new BindableProperty[Bindings.Count];
					_appliedBindings = new BindingBase[Bindings.Count];
					_applying = true;
					var bindingMode = Mode == BindingMode.Default ? targetProperty.DefaultBindingMode : Mode;
					for (var i = 0; i < Bindings.Count; i++)
					{
						var binding = _appliedBindings[i] = Bindings[i];
						binding.RelativeSourceTargetOverride = targetObject as Element;
						// Without a converter, children format for the eventual target rather than the object proxy, since the
						// composited string may be parsed with CurrentCulture. A converter consumes the children's strings, so they
						// keep their culture and GetSourceValue parses a passed-through string with it.
						binding.StringFormatTargetTypeOverride = Converter is null ? StringFormatTargetTypeOverride ?? targetProperty.ReturnType : typeof(string);
						var bp = _bpProxies[i] = BindableProperty.Create($"mb-proxy{i}", typeof(object), typeof(MultiBinding), null, bindingMode, propertyChanged: OnBindingChanged);
						_proxyObject.SetBinding(bp, binding);
					}
					_applying = false;
				}
			}
			_specificity = specificity;

			if (ReferenceEquals(_targetProperty, BindableObject.BindingContextProperty))
			{
				// When bound to BindingContextProperty, the context passed in is the target's own BindingContext
				// (i.e. the result of this binding); the inherited context is stored in Context instead (#10792).
				// The target value is computed right below, so don't let each child binding update it on its own.
				// This is restricted to BindingContext: for other targets, child updates must keep flowing so that
				// a value previously written at ManualValueSetter specificity gets replaced by the new context's one.
				var wasApplying = _applying;
				_applying = true;
				try
				{
					_proxyObject.BindingContext = Context ?? context;
				}
				finally
				{
					_applying = wasApplying;
				}
			}
			else
			{
				_proxyObject.BindingContext = context;
			}

			if (this.GetRealizedMode(_targetProperty) == BindingMode.OneWayToSource)
				return;

			var value = GetSourceValue(GetValueArray(), _targetProperty.ReturnType);
			if (value != DoNothing)
			{
				_applying = true;
				if (!BindingExpressionHelper.TryConvert(ref value, _targetProperty, _targetProperty.ReturnType, true))
				{
					BindingDiagnostics.SendBindingFailure(this, context, targetObject, _targetProperty, "MultiBinding", BindingExpression.CannotConvertTypeErrorMessage, value, _targetProperty.ReturnType);
					return;
				}
				targetObject.SetValueCore(_targetProperty, value, SetValueFlags.ClearDynamicResource, BindableObject.SetValuePrivateFlags.Default | BindableObject.SetValuePrivateFlags.Converted, specificity);
				_applying = false;
			}
		}

		class ProxyElement : Element
		{
		}

		object[] GetValueArray()
		{
			var valuearray = new object[_bpProxies.Length];
			for (var i = 0; i < _bpProxies.Length; i++)
				valuearray[i] = _proxyObject.GetValue(_bpProxies[i]);
			return valuearray;
		}

		internal override object GetSourceValue(object value, Type targetPropertyType)
		{
			var valuearray = value as object[];
			if (valuearray != null && Converter != null)
				value = ConvertPassThroughValue(Converter.Convert(valuearray, targetPropertyType, ConverterParameter, ConverterCulture), valuearray, targetPropertyType);

			if (valuearray != null && Converter == null && StringFormat != null)
			{
				var culture = GetStringFormatCulture(targetPropertyType);
				if (BindingBase.TryFormat(StringFormat, valuearray, culture, out var formatted))
					return SetFormattedValueCulture(formatted, culture ?? GetCompositeCulture(valuearray));
			}

			if (ReferenceEquals(BindableProperty.UnsetValue, value))
				return FallbackValue;

			return base.GetSourceValue(value, targetPropertyType);
		}

		// A composite without its own culture carries its children's culture only when it is unambiguous:
		// other formattable values were formatted with CurrentCulture.
		CultureInfo GetCompositeCulture(object[] valuearray)
		{
			if (_appliedBindings is null)
				return null;

			CultureInfo compositeCulture = null;
			for (var i = 0; i < valuearray.Length; i++)
			{
				var culture = i < _appliedBindings.Length ? _appliedBindings[i].GetFormattedValueCulture(valuearray[i]) : null;
				if (culture is null)
				{
					if (valuearray[i] is IFormattable)
						return null;
				}
				else if (compositeCulture is null)
					compositeCulture = culture;
				else if (!Equals(compositeCulture, culture))
					return null;
			}
			return compositeCulture;
		}

		// A converter may return a child's culture-formatted string unchanged. Parse it with that culture, since
		// BindingExpressionHelper.TryConvert would use CurrentCulture (e.g. de-DE "12,5" would become 125 in en-US).
		object ConvertPassThroughValue(object value, object[] valuearray, Type targetPropertyType)
		{
			if (value is not string text || _appliedBindings is null)
				return value;

			CultureInfo culture = null;
			for (var i = 0; i < Math.Min(valuearray.Length, _appliedBindings.Length) && culture is null; i++)
				if (ReferenceEquals(valuearray[i], text))
					culture = _appliedBindings[i].GetFormattedValueCulture(text);
			if (culture is null)
				return value;

			var targetType = StringFormatTargetTypeOverride ?? targetPropertyType;
			if (AcceptsFormattedString(targetType))
				return SetFormattedValueCulture(text, culture);

			targetType = Nullable.GetUnderlyingType(targetType) ?? targetType;
			if (targetType.IsEnum || !typeof(IConvertible).IsAssignableFrom(targetType))
				return value;

			try
			{
				return Convert.ChangeType(text, targetType, culture);
			}
			catch (Exception ex) when (ex is FormatException || ex is InvalidCastException || ex is OverflowException)
			{
				return value;
			}
		}

		internal override object GetTargetValue(object value, Type sourcePropertyType)
		{
			if (Converter != null)
			{
				var values = GetValueArray();
				var types = new Type[_bpProxies.Length];
				for (var i = 0; i < _bpProxies.Length; i++)
					types[i] = values[i]?.GetType() ?? typeof(object);
				return Converter.ConvertBack(value, types, ConverterParameter, ConverterCulture);
			}

			return base.GetTargetValue(value, sourcePropertyType);
		}

		void OnBindingChanged(BindableObject bindable, object oldValue, object newValue)
		{
			if (!_applying)
				Apply(fromTarget: false);
		}

		internal override void Unapply(bool fromBindingContextChanged = false)
		{
			if (!fromBindingContextChanged)
			{
				if (_bpProxies != null && _proxyObject != null)
					foreach (var proxybp in _bpProxies)
						_proxyObject.RemoveBinding(proxybp);

				// Bindings can be mutated while applied, so clear the children that were actually applied.
				if (_appliedBindings != null)
					foreach (var binding in _appliedBindings)
						binding.StringFormatTargetTypeOverride = null;

				_appliedBindings = null;
				_bpProxies = null;
				_proxyObject = null;
				_weakTarget = null;
			}

			base.Unapply(fromBindingContextChanged: fromBindingContextChanged);
		}
	}
}
