using Humanizer;
using N3O.Umbraco.Context;
using N3O.Umbraco.Extensions;
using N3O.Umbraco.Financial;
using System.Globalization;

namespace N3O.Umbraco.Localization;

public class NumberFormatter : INumberFormatter {
    private readonly ICultureAccessor _cultureAccessor;
    private readonly ILocalizationSettingsAccessor _settingsAccessor;
    private readonly LocalizationSettings _settings;
    
    private NumberFormat _numberFormat;

    public NumberFormatter(ICultureAccessor cultureAccessor, ILocalizationSettingsAccessor settingsAccessor) {
        _cultureAccessor = cultureAccessor;
        _settingsAccessor = settingsAccessor;
    }

    private NumberFormatter(LocalizationSettings settings) {
        _settings = settings;
        _numberFormat = settings.NumberFormat;
    }

    public string FormatOrdinal(int number) {
        var cultureInfo = CultureInfo.GetCultureInfo(GetCultureCode());

        var ordinal = number.Ordinalize(cultureInfo);

        return ordinal;
    }

    public string Format(int? amount, NumberFormat numberFormat = null) {
        return Format(amount, 0, numberFormat);
    }

    public string Format(long? amount, NumberFormat numberFormat = null) {
        return Format(amount, 0, numberFormat);
    }

    public string Format(decimal? amount, NumberFormat numberFormat = null) {
        return Format(amount, 2, numberFormat);
    }

    public string FormatMoney(Money money, NumberFormat numberFormat = null) {
        if (money == null) {
            return null;
        }

        return FormatMoney(money, numberFormat, false);
    }

    public string FormatMoney(decimal amount, Currency currency, NumberFormat numberFormat = null) {
        return FormatMoney(new Money(amount, currency), numberFormat);
    }

    public string FormatPercentage(decimal number, int decimalPlaces = 2, NumberFormat numberFormat = null) {
        var localFormat = GetNumberFormatInfo(numberFormat);

        return string.Format(localFormat, number % 1m == 0m ? "{0:P0}" : $"{{0:P{decimalPlaces}}}", number);
    }

    public NumberFormat NumberFormat => _numberFormat ??= _settingsAccessor.GetSettings().NumberFormat;

    public string FormatMoneyAbbreviated(Money money, NumberFormat numberFormat = null) {
        if (money == null) {
            return null;
        }
    
        return FormatMoney(money, numberFormat, true);
    }

    private string Format(decimal? amount, int decimalDigits, NumberFormat numberFormat = null) {
        if (amount == null) {
            return null;
        }

        var localFormat = GetNumberFormatInfo(numberFormat);

        return amount.Value.ToString($"N{decimalDigits}", localFormat);
    }

    private string FormatMoney(Money money, NumberFormat numberFormat, bool abbreviated) {
        var localFormat = GetNumberFormatInfo(numberFormat);

        localFormat.CurrencySymbol = money.Currency.Symbol;

        var formatProvider = abbreviated ? AbbreviatedNumberFormatter.Provider(localFormat) : localFormat;

        return string.Format(formatProvider, money.Amount % 1m == 0m ? "{0:C0}" : "{0:C}", money.Amount);
    }

    private string GetCultureCode() {
        var settings = _settings ?? _settingsAccessor.GetSettings();
        var cultureCode = _cultureAccessor?.GetCulture();

        return settings.AllCultureCodes.Contains(cultureCode, true) ? cultureCode : settings.DefaultCultureCode;
    }

    private NumberFormatInfo GetNumberFormatInfo(NumberFormat numberFormat) {
        if (numberFormat == null) {
            numberFormat = NumberFormat;
        }

        var numberFormatInfo = numberFormat.GetNumberFormatInfo();

        return numberFormatInfo;
    }

    public static readonly INumberFormatter Default =
        Create(DefaultLocalizationSettingsAccessor.Instance.GetSettings());

    public static INumberFormatter Create(LocalizationSettings settings) {
        return new NumberFormatter(settings);
    }
}
