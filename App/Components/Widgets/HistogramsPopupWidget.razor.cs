namespace App.Components.Widgets;

public partial class HistogramsPopupWidget : Widget
{
    public override bool HasContent() => HistogramSingleton.Entries.Count > 0;

    public void TryRemove(string hash)
    {
        if (HistogramSingleton.Remove(hash))
            NotificationsService.Info("Usunięto histogram.");
    }

    private static string Points(int[] values, int max)
    {
        double m = max == 0 ? 1 : max;

        return string.Join(
            " ",
            values.Select(
                (v, i) =>
                {
                    double ratio = (double)v / m;

                    return FormattableString.Invariant($"{i},{100 - ratio * 100:0.##}");
                }
            )
        );
    }
}
