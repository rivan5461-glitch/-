using System.Globalization;
using System.Windows.Data;
using Alchemist.Application.Models;

namespace Alchemist.Desktop.Converters;

/// <summary>Показывает направление сортировки только в заголовке активного столбца.</summary>
public sealed class SortGlyphConverter : IMultiValueConverter
{
    /// <summary>Сопоставляет выбранный столбец с параметрами текущего запроса.</summary>
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) =>
        values is [CustomerQuery query, CustomerOrder order] && query.Order == order
            ? query.Descending ? "↓" : "↑"
            : "";

    /// <summary>Обратная запись не поддерживается у индикатора сортировки.</summary>
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
